using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using PocketMog.Localization;

namespace PocketMog.UI;

/// <summary>
/// Un rompecabezas de una historia, encima de una mesa: frases que poner en orden («lines»), un dibujo a trozos («map», «fossil») o una
/// melodía («tune»). Se cambian dos piezas pulsando una y luego la otra, o arrastrándola encima.
/// </summary>
public sealed class StoryPuzzle
{
    private const int Cols = 3;
    private const int Rows = 2;
    private const float ArtW = 240;
    private const float ArtH = 150;

    private readonly Plugin plugin;
    private readonly string kind;
    private readonly string title;
    private readonly string[] lines;
    private readonly int[] tune;
    private readonly int[] order;
    private readonly Vector2[] shown;
    private readonly float[] rang;
    private int? chosen;
    private int? grabbed;
    private Vector2 grabAt;
    private bool started;
    private float time;
    private float last = -1;
    private float solvedAt = -1;
    private float playFrom = -1;
    private int played;

    public StoryPuzzle(Plugin plugin, string kind, string title, string[] lines, int[] tune, Random rng)
    {
        this.plugin = plugin;
        this.kind = kind;
        this.title = title;
        this.lines = lines;
        this.tune = tune;
        var n = Math.Max(2, kind switch { "lines" => lines.Length, "tune" => tune.Length, _ => Cols * Rows });
        order = Enumerable.Range(0, n).ToArray();
        for (var tries = 0; tries < 200 && (tries == 0 || Placed > n / 3); tries++)
        {
            for (var i = n - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
        }

        shown = new Vector2[n];
        rang = Enumerable.Repeat(-9f, n).ToArray();
        if (kind == "tune")
            playFrom = 0.8f;
    }

    public bool Solved => solvedAt >= 0;

    /// <summary>Se ha acabado, con la mesa celebrándolo un momento, o se ha dejado para luego.</summary>
    public bool Over => (Solved && time - solvedAt > 1.7f) || Quit;

    public bool Quit { get; private set; }

    /// <summary>Está bien puesta la pieza de ese hueco (dos notas iguales valen lo mismo).</summary>
    private bool Right(int slot) => order[slot] == slot || (kind == "tune" && tune[order[slot]] == tune[slot]);

    private int Placed => Enumerable.Range(0, order.Length).Count(Right);

    public void Draw(Vector2 size)
    {
        var now = (float)plugin.Service.Now;
        time += last < 0 ? 0 : Math.Clamp(now - last, 0, 0.1f);
        var dt = last < 0 ? 1 : Math.Clamp(now - last, 0, 0.1f);
        last = now;
        var s = ImGuiHelpers.GlobalScale;
        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##storypuzzle", size);
        var click = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        var mouse = ImGui.GetMousePos();
        var line = ImGui.GetTextLineHeight();

        dl.PushClipRect(min, min + size, true);
        Table(dl, min, size, now);

        // Arriba, el nombre de la historia y lo que hay que hacer.
        var top = min.Y + (12 * s);
        var head = MathF.Min(1.45f, (size.X - (150 * s)) / MathF.Max(1, ImGui.CalcTextSize(title).X));
        Ink(dl, title, new Vector2(min.X + ((size.X - (ImGui.CalcTextSize(title).X * head)) / 2), top), Vg.Col(255, 236, 170), head, s);
        top += (line * head) + (5 * s);
        foreach (var row in UiKit.WrapToWidth(Loc.T("town.puzzle." + kind), size.X - (40 * s)))
        {
            Ink(dl, row, new Vector2(min.X + ((size.X - ImGui.CalcTextSize(row).X) / 2), top), Vg.Col(255, 250, 236), 1, s);
            top += line + (2 * s);
        }

        top += 8 * s;
        var foot = min.Y + size.Y - (line + (26 * s));
        var area = new Vector2(size.X - (28 * s), foot - top);
        var boxes = Layout(new Vector2(min.X + (14 * s), top), area, s, line);
        var over = -1;
        for (var i = 0; i < boxes.Length; i++)
        {
            if (mouse.X >= boxes[i].A.X && mouse.X <= boxes[i].B.X && mouse.Y >= boxes[i].A.Y && mouse.Y <= boxes[i].B.Y)
                over = i;
        }

        if (!Solved)
            Handle(over, click, mouse, s);

        // Las piezas van hacia su hueco; la que se lleva en la mano, encima de todas.
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < boxes.Length; i++)
            {
                var piece = order[i];
                var hand = grabbed == i && Vector2.Distance(mouse, grabAt) > 6 * s;
                if (hand != (pass == 1))
                    continue;
                var goal = hand ? boxes[i].A + mouse - grabAt : boxes[i].A;
                shown[piece] = started && !hand ? Vector2.Lerp(shown[piece], goal, 1 - MathF.Exp(-14 * dt)) : goal;
                Piece(dl, shown[piece], boxes[i].B - boxes[i].A, i, piece, over == i && !Solved, s, line, now);
            }
        }

        started = true;
        Melody();
        Footer(dl, min, size, foot, mouse, click, s, line);
        if (!Solved && grabbed == null && Placed == order.Length)
        {
            solvedAt = time;
            plugin.Service.Sounds.Play(Game.SoundCue.Celebrate);
            if (kind == "tune")
                playFrom = time;
        }

        if (Solved)
            Cheer(dl, min, size, s);
        dl.PopClipRect();
    }

    private void Handle(int over, bool click, Vector2 mouse, float s)
    {
        if (over >= 0)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        if (click && over >= 0)
        {
            (grabbed, grabAt) = (over, mouse);
            Ring(order[over]);
        }

        if (grabbed is not { } from || ImGui.IsMouseDown(ImGuiMouseButton.Left))
            return;
        grabbed = null;
        if (over < 0)
            return;
        if (over != from)
        {
            Swap(from, over);
        }
        else if (chosen is { } other && other != from)
        {
            Swap(other, from);
        }
        else
        {
            chosen = chosen == from ? null : from;
            plugin.Service.Sounds.Play(Game.SoundCue.Click);
        }
    }

    private void Swap(int a, int b)
    {
        (order[a], order[b]) = (order[b], order[a]);
        chosen = null;
        plugin.Service.Sounds.Play(Game.SoundCue.Coin);
    }

    private void Ring(int piece)
    {
        if (kind != "tune")
            return;
        rang[piece] = time;
        plugin.Service.Sounds.PlayNote(tune[piece]);
    }

    /// <summary>Toca la melodía buena, nota a nota.</summary>
    private void Melody()
    {
        if (playFrom < 0 || kind != "tune")
            return;
        var k = (int)((time - playFrom) / 0.42f);
        if (time < playFrom || k < played)
            return;
        if (played >= tune.Length)
        {
            (playFrom, played) = (-1, 0);
            return;
        }

        plugin.Service.Sounds.PlayNote(tune[played]);
        if (Solved)
            rang[order[played]] = time;
        played++;
    }

    private (Vector2 A, Vector2 B)[] Layout(Vector2 at, Vector2 area, float s, float line)
    {
        var n = order.Length;
        var boxes = new (Vector2 A, Vector2 B)[n];
        if (kind == "lines")
        {
            var wide = MathF.Min(area.X, 560 * s);
            var gap = MathF.Min(6 * s, area.Y * 0.02f);
            var rows = lines.Max(l => UiKit.WrapToWidth(l, wide - (58 * s)).Count);
            var h = MathF.Min((rows * line) + (18 * s), (area.Y - (gap * (n - 1))) / n);
            var y = at.Y + MathF.Max(0, (area.Y - (n * h) - ((n - 1) * gap)) / 2);
            for (var i = 0; i < n; i++)
            {
                var a = new Vector2(at.X + ((area.X - wide) / 2), y + (i * (h + gap)));
                boxes[i] = (a, a + new Vector2(wide, h));
            }

            return boxes;
        }

        if (kind == "tune")
        {
            var gap = 9 * s;
            var w = MathF.Min(MathF.Min(96 * s, area.Y * 0.62f), (area.X - (gap * (n - 1))) / n);
            var x = at.X + ((area.X - (n * w) - ((n - 1) * gap)) / 2);
            for (var i = 0; i < n; i++)
            {
                var a = new Vector2(x + (i * (w + gap)), at.Y + ((area.Y - (w * 1.28f)) / 2));
                boxes[i] = (a, a + new Vector2(w, w * 1.28f));
            }

            return boxes;
        }

        var k = MathF.Min(area.X / (ArtW + 12), area.Y / (ArtH + 8));
        var cell = new Vector2(ArtW / Cols, ArtH / Rows) * k;
        var space = 3 * s;
        var from = at + ((area - new Vector2((cell.X * Cols) + (space * (Cols - 1)), (cell.Y * Rows) + space)) / 2);
        for (var i = 0; i < n; i++)
        {
            var a = from + new Vector2(i % Cols * (cell.X + space), i / Cols * (cell.Y + space));
            boxes[i] = (a, a + cell);
        }

        return boxes;
    }

    private void Piece(ImDrawListPtr dl, Vector2 a, Vector2 size, int slot, int piece, bool over, float s, float line, float now)
    {
        var picked = chosen == slot || grabbed == slot;
        var b = a + size;
        var lift = picked ? 5 * s : 2.5f * s;
        dl.AddRectFilled(a + new Vector2(lift * 0.6f, lift), b + new Vector2(lift * 0.6f, lift), Vg.Col(20, 10, 14, 110), 5 * s);
        var edge = Solved ? Vg.Col(120, 210, 120) : picked ? Vg.Col(255, 206, 90) : over ? Vg.Col(255, 246, 214) : Vg.Col(94, 60, 46);
        switch (kind)
        {
            case "lines":
                Strip(dl, a, b, slot, piece, s, line);
                break;
            case "tune":
                NoteCard(dl, a, b, piece, s);
                break;
            default:
            {
                var k = size.X / (ArtW / Cols);
                var shift = new Vector2(piece % Cols * (ArtW / Cols), piece / Cols * (ArtH / Rows)) * k;
                dl.PushClipRect(a, b, true);
                ScenePainter.PuzzleArt(new Vg(dl, a - shift, k), kind, now);
                dl.PopClipRect();
                break;
            }
        }

        dl.AddRect(a, b, edge, 5 * s, ImDrawFlags.None, (picked || Solved ? 3 : 1.8f) * s);
    }

    /// <summary>Una tira de papel con su frase y el número del hueco en el que está.</summary>
    private void Strip(ImDrawListPtr dl, Vector2 a, Vector2 b, int slot, int piece, float s, float line)
    {
        var paper = Vg.Mix(Vg.Col(253, 243, 214), Vg.Col(244, 226, 186), (piece * 0.37f) % 1);
        dl.AddRectFilled(a, b, paper, 5 * s);
        dl.AddRectFilled(a, new Vector2(b.X, a.Y + (4 * s)), Vg.Col(255, 255, 255, 120), 5 * s);
        for (var i = 0; i < 5; i++)
        {
            // Manchitas de haber dado muchas vueltas.
            var p = new Vector2(a.X + ((b.X - a.X) * ((0.17f + (piece * 0.23f) + (i * 0.19f)) % 1)), a.Y + ((b.Y - a.Y) * ((0.3f + (piece * 0.31f) + (i * 0.43f)) % 1)));
            dl.AddCircleFilled(p, (2 + (i % 3)) * s, Vg.Col(196, 150, 96, 34), 12);
        }

        var mid = (a.Y + b.Y) / 2;
        var c = new Vector2(a.X + (21 * s), mid);
        var r = MathF.Min(12 * s, (b.Y - a.Y) * 0.44f);
        dl.AddCircleFilled(c, r, Solved ? Vg.Col(104, 184, 104) : Vg.Col(178, 92, 72), 24);
        dl.AddCircle(c, r, Vg.Col(94, 50, 44), 24, 1.6f * s);
        var n = (slot + 1).ToString();
        var small = r / (12 * s);
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * small, c - (ImGui.CalcTextSize(n) * small / 2), Vg.Col(255, 250, 236), n);
        // El mismo tamaño de letra en todas las tiras: el mayor con el que cabe la más larga.
        var wide = b.X - a.X - (54 * s);
        var k = 1f;
        while (k > 0.5f && lines.Any(l => UiKit.WrapToWidth(l, wide / k).Count * line * k > b.Y - a.Y - (4 * s)))
            k -= 0.04f;
        var text = UiKit.WrapToWidth(lines[piece], wide / k);
        for (var i = 0; i < text.Count; i++)
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * k, new Vector2(a.X + (42 * s), mid - (text.Count * line * k / 2) + (i * line * k)), Vg.Col(78, 52, 50), text[i]);
    }

    /// <summary>Una nota en su pentagrama; al sonar da un brinco.</summary>
    private void NoteCard(ImDrawListPtr dl, Vector2 a, Vector2 b, int piece, float s)
    {
        dl.AddRectFilled(a, b, Vg.Col(253, 246, 226), 5 * s);
        var h = b.Y - a.Y;
        for (var i = 0; i < 5; i++)
        {
            var y = a.Y + (h * (0.3f + (i * 0.11f)));
            dl.AddLine(new Vector2(a.X + (6 * s), y), new Vector2(b.X - (6 * s), y), Vg.Col(176, 150, 140), 1.2f * s);
        }

        var pitch = tune[piece];
        var kick = Math.Clamp(1 - ((time - rang[piece]) / 0.4f), 0, 1);
        var col = Vg.Hsv(0.94f + (pitch * 0.105f), 0.55f, 0.95f);
        var v = new Vg(dl, new Vector2((a.X + b.X) / 2, a.Y + (h * (0.76f - (pitch * 0.058f))) - (kick * h * 0.06f)), (b.X - a.X) / 74);
        if (kick > 0)
            v.Circle(0, 0, 13 + (14 * (1 - kick)), Vg.WithAlpha(col, 0.4f * kick));
        v.Line(9, -2, 9, -32, Craft.L, 3.2f);
        v.Curve(9, -32, 19, -27, 18, -16, Craft.L, 3.2f);
        v.Circle(0, 0, 12, col, Craft.L, 2);
        v.Ellipse(-3.6f, -4.4f, 4, 2.8f, Vg.Col(255, 255, 255, 180));
        v.Circle(-3.4f, 1, 1.2f, Craft.L);
        v.Circle(3.4f, 1, 1.2f, Craft.L);
        v.Curve(-2.4f, 4, 0, 6, 2.4f, 4, Craft.L, 1.2f);
    }

    /// <summary>La mesa: tablas, un tapete y cuatro cosas de quien está trabajando en ella.</summary>
    private static void Table(ImDrawListPtr dl, Vector2 min, Vector2 size, float t)
    {
        var s = MathF.Max(0.6f, MathF.Min(size.X / 640, size.Y / 420));
        var wood = Vg.Col(124, 80, 56);
        var h = size.Y / 6;
        for (var i = 0; i < 6; i++)
        {
            var y = min.Y + (i * h);
            dl.AddRectFilled(new Vector2(min.X, y), new Vector2(min.X + size.X, y + h), i % 2 == 0 ? wood : Vg.Darken(wood, 0.08f));
            dl.AddLine(new Vector2(min.X, y), new Vector2(min.X + size.X, y), Vg.Darken(wood, 0.34f), 2 * s);
            dl.AddLine(new Vector2(min.X, y + (2 * s)), new Vector2(min.X + size.X, y + (2 * s)), Vg.WithAlpha(Vg.Lighten(wood, 0.3f), 0.4f), 1.2f * s);
            var v = new Vg(dl, new Vector2(min.X, y), s);
            for (var j = 0; j < 4; j++)
            {
                var x = ((i * 173) + (j * 211)) % (int)MathF.Max(1, size.X / s);
                v.Curve(x, (h / s) * 0.4f, x + 44, (h / s) * (0.3f + (j * 0.06f)), x + 96, (h / s) * 0.46f, Vg.Darken(wood, 0.16f), 1.3f);
            }
        }

        // Lámpara de aceite en una esquina, con su luz bailando, y un tintero con su pluma en la otra.
        var glow = 1 + (MathF.Sin(t * 7) * 0.02f);
        new Vg(dl, min + new Vector2(size.X * 0.5f, size.Y * 0.44f), s).Soft(0, 0, size.X / s * 0.56f * glow, size.Y / s * 0.6f * glow, Vg.Col(255, 214, 140), 0.2f);
        var lamp = new Vg(dl, min + new Vector2(34 * s, size.Y - (16 * s)), s);
        lamp.Ellipse(2, 3, 23, 6, Vg.Col(30, 14, 12, 110));
        Craft.Round(lamp, -16, -9, 16, 2, 4, Craft.Gold, Craft.L, 1.6f);
        Craft.Flame(lamp, 0, -12, 9, 22, t, 1);
        Craft.Round(lamp, -12, -40, 12, -9, 6, Vg.Col(255, 246, 214, 70), Craft.L, 1.5f);
        Craft.Round(lamp, -10, -46, 10, -39, 2, Craft.Gold, Craft.L, 1.5f);
        lamp.Arc(0, -46, 8, 8, MathF.PI, MathF.Tau, Craft.L, 2);
        var ink = new Vg(dl, min + new Vector2(size.X - (36 * s), size.Y - (14 * s)), s);
        ink.Ellipse(2, 3, 19, 5, Vg.Col(30, 14, 12, 110));
        ink.Curve(2, -14, 16, -40, 28, -60, Craft.L, 3.6f);
        ink.Fan(new Vector2(17, -44), Craft.Soft(new(6, -24), new(8, -44), new(27, -66), new(31, -52), new(20, -30)), Vg.Col(236, 240, 252), Craft.L, 1.5f);
        ink.Curve(8, -28, 16, -44, 27, -60, Vg.Col(170, 184, 214), 1.3f);
        Craft.Round(ink, -13, -15, 13, 2, 4, Vg.Col(86, 96, 150), Craft.L, 1.7f);
        ink.Ellipse(0, -15, 8, 2.6f, Vg.Col(34, 30, 60), Craft.L, 1.2f);
        ink.Line(-9, -11, -9, -3, Vg.Col(255, 255, 255, 120), 2);
    }

    private static void Ink(ImDrawListPtr dl, string text, Vector2 p, uint col, float k, float s)
    {
        var fs = ImGui.GetFontSize() * k;
        foreach (var d in new[] { new Vector2(-1.6f, 0), new Vector2(1.6f, 0), new Vector2(0, -1.6f), new Vector2(0, 1.6f) })
            dl.AddText(ImGui.GetFont(), fs, p + (d * s), Vg.Col(52, 28, 26), text);
        dl.AddText(ImGui.GetFont(), fs, p, col, text);
    }

    private void Footer(ImDrawListPtr dl, Vector2 min, Vector2 size, float y, Vector2 mouse, bool click, float s, float line)
    {
        if (Solved)
            return;
        var later = (Icon: FontAwesomeIcon.Clock, Text: Loc.T("town.later"));
        var listen = (Icon: FontAwesomeIcon.Music, Text: Loc.T("town.puzzle.listen"));
        var list = kind == "tune" ? new[] { listen, later } : new[] { later };
        float Wide(string text) => ImGui.CalcTextSize(text).X + line + (26 * s);
        var count = Loc.T("town.puzzle.placed", Placed, order.Length);
        var total = ImGui.CalcTextSize(count).X + (14 * s) + list.Sum(o => Wide(o.Text) + (8 * s));
        var x = min.X + ((size.X - total) / 2);
        Ink(dl, count, new Vector2(x, y + (9 * s)), Vg.Col(255, 236, 170), 1, s);
        x += ImGui.CalcTextSize(count).X + (14 * s);
        foreach (var (icon, text) in list)
        {
            var a = new Vector2(x, y + (4 * s));
            var b = a + new Vector2(Wide(text), line + (12 * s));
            var over = mouse.X >= a.X && mouse.X <= b.X && mouse.Y >= a.Y && mouse.Y <= b.Y;
            UiKit.Plate(dl, a, b, over ? UiKit.ChosenColor : UiKit.BeamColor, 49, over ? UiKit.ChosenEdge : Vg.Col(255, 210, 80, 210), 1.5f, 7, 0.6f);
            var col = over ? UiKit.ChosenText : Vg.Col(255, 236, 190);
            UiKit.CenteredIcon(dl, icon, new Vector2(a.X + (10 * s) + (line / 2), (a.Y + b.Y) / 2), line * 0.9f, col);
            dl.AddText(a + new Vector2(line + (17 * s), 6 * s), col, text);
            x = b.X + (8 * s);
            if (!over)
                continue;
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (!click)
                continue;
            if (icon == FontAwesomeIcon.Music)
                (playFrom, played) = (time, 0);
            else
                Quit = true;
        }
    }

    private void Cheer(ImDrawListPtr dl, Vector2 min, Vector2 size, float s)
    {
        var k = Math.Clamp((time - solvedAt) / 1.6f, 0, 1);
        for (var i = 0; i < 26; i++)
        {
            var (sn, cs) = MathF.SinCos(i * 2.4f);
            var far = (0.2f + ((i % 5) * 0.12f)) * k;
            var p = min + (size / 2) + new Vector2(cs * size.X * far, (sn * size.Y * far) + (k * k * 40 * s));
            new Vg(dl, p, s).Star(0, 0, 9 * (1 - k), Vg.Hsv((i * 0.13f) % 1, 0.45f, 1), time + i);
        }
    }
}
