using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Una opción de la caja de diálogo.</summary>
public sealed record TalkOption(FontAwesomeIcon Icon, string Text, Action Do);

/// <summary>
/// La caja de diálogo del pueblo: nombre, texto que se va escribiendo y, al acabar, opciones. Se pasa pulsando en la escena o con la
/// barra espaciadora.
/// </summary>
public sealed class TownDialogue
{
    private readonly record struct Page(string Name, uint Color, string Text, bool Mine, string? Voice);

    private readonly List<Page> pages = new();
    private readonly List<TalkOption> options = new();
    private Action? after;
    private int index;
    private float typed;
    private float opened;
    private string? told;
    private bool waiting;
    private bool skipped;
    private float slid;

    public bool Open => pages.Count > 0;

    /// <summary>Quién está hablando ahora mismo (nulo: nadie, o ya lo ha dicho todo).</summary>
    public bool Speaking => Open && index < pages.Count && typed < pages[index].Text.Length;

    /// <summary>La página de ahora la dice tu moogle.</summary>
    public bool Mine => Open && pages[Math.Min(index, pages.Count - 1)].Mine;

    /// <summary>El vecino con el que se habla (nulo: es un cartel o una cosa).</summary>
    public string? With { get; private set; }

    /// <summary>La caja está encima del ratón: el clic es para ella.</summary>
    public bool Hovered { get; private set; }

    public void Begin(string? neighbor)
    {
        Close();
        With = neighbor;
    }

    public void Close()
    {
        pages.Clear();
        options.Clear();
        after = null;
        index = 0;
        typed = 0;
        With = null;
    }

    /// <summary><paramref name="voice"/>: con qué voz se oye (nulo: la del vecino con el que se habla; los carteles no suenan).</summary>
    public void Say(string name, uint color, string text, bool mine = false, string? voice = null)
    {
        if (!Open)
            opened = 0;
        pages.Add(new Page(name, color, text, mine, mine || name.Length == 0 ? null : voice ?? With));
    }

    /// <summary>Lo que se puede elegir cuando acaben las páginas.</summary>
    public void Choices(IEnumerable<TalkOption> list)
    {
        options.Clear();
        options.AddRange(list);
        slid = 0;
    }

    /// <summary>Lo que pasa al cerrar la última página (si no hay opciones).</summary>
    public void Then(Action action) => after = action;

    private bool Last => index >= pages.Count - 1;

    private bool Full => typed >= pages[index].Text.Length;

    private bool Asking => Last && Full && options.Count > 0;

    public void Update(float dt, Sounds sounds)
    {
        if (!Open)
        {
            Quiet(sounds);
            return;
        }

        opened += dt;
        var page = pages[index];
        if (!ReferenceEquals(page.Text, told))
        {
            Quiet(sounds);
            told = page.Text;
            waiting = true;
        }

        if (Full)
        {
            // Se ha pulsado para leerlo de golpe: no sigue hablando solo.
            if (waiting || skipped)
                Quiet(sounds);
            waiting = skipped = false;
            return;
        }

        // Empieza a hablar en cuanto acaba lo que estuviera sonando (una fanfarria, unas monedas).
        if (waiting && !sounds.Busy)
        {
            waiting = false;
            if (page.Mine)
                sounds.Play(SoundCue.Speak);
            else if (page.Voice != null)
                sounds.PlayNeighbor(page.Voice, page.Text[(int)typed..], (page.Text.Length - typed) / 46);
        }

        typed += dt * 46;
    }

    private void Quiet(Sounds sounds)
    {
        if (told == null)
            return;
        told = null;
        waiting = false;
        sounds.Hush();
    }

    /// <summary>Pasa página, o acaba de escribir la que hay.</summary>
    public void Advance()
    {
        if (!Open || opened < 0.12f)
            return;
        if (!Full)
        {
            typed = pages[index].Text.Length;
            skipped = true;
            return;
        }

        if (!Last)
        {
            index++;
            typed = 0;
            return;
        }

        if (options.Count > 0)
            return;
        var next = after;
        after = null;
        if (next != null)
        {
            // Lo siguiente puede abrir otra página: se vacía la caja, pero se sigue hablando con el mismo.
            var with = With;
            pages.Clear();
            index = 0;
            typed = 0;
            next();
            if (Open)
                With ??= with;
            return;
        }

        Close();
    }

    /// <summary>Dibuja la caja al pie de la escena y atiende sus opciones. <paramref name="click"/>: se ha pulsado en la escena.</summary>
    public void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, float t, bool click, bool key)
    {
        Hovered = false;
        if (!Open)
            return;
        var s = ImGuiHelpers.GlobalScale;
        var page = pages[index];
        var line = ImGui.GetTextLineHeight();
        var mouse = ImGui.GetMousePos();
        var wide = MathF.Min(size.X - (16 * s), 620 * s);
        var pad = 13 * s;
        var portrait = 0f;
        var lines = UiKit.WrapToWidth(page.Text, wide - (pad * 2) - portrait);

        // Las páginas largas crecen hacia arriba; mínimo tres líneas, para que la caja no baile.
        // Si hay mucho que elegir y poco sitio, la caja se encoge hasta lo justo para lo que dice.
        var tight = Asking && options.Count * (line + (15 * s)) / 2 > size.Y - (3 * (line + (2 * s))) - (62 * s);
        var rows = Math.Max(tight ? 1 : 3, lines.Count);
        var height = (rows * (line + (2 * s))) + (pad * 1.6f) + (6 * s);
        var ease = 1 - MathF.Pow(1 - Math.Clamp(opened / 0.22f, 0, 1), 3);
        var a = new Vector2(min.X + ((size.X - wide) / 2), min.Y + size.Y - height - (9 * s) + ((1 - ease) * height * 0.5f));
        var b = a + new Vector2(wide, height);

        dl.AddRectFilled(a + new Vector2(2, 4) * s, b + new Vector2(2, 4) * s, Vg.Col(20, 14, 30, 90), 17 * s);
        dl.AddRectFilled(a, b, Vg.Col(255, 249, 234, 250), 16 * s);
        dl.AddRect(a, b, Vg.Darken(page.Color, 0.3f), 16 * s, ImDrawFlags.None, 2.6f * s);
        dl.AddRect(a + new Vector2(4 * s), b - new Vector2(4 * s), Vg.WithAlpha(page.Color, 0.45f), 13 * s, ImDrawFlags.None, 1.2f * s);

        // Placa del nombre.
        if (page.Name.Length > 0)
        {
            var ns = ImGui.CalcTextSize(page.Name);
            var na = a + new Vector2(16 * s, -line * 0.72f);
            if (page.Mine)
                na.X = b.X - ns.X - (38 * s);
            var nb = na + ns + new Vector2(22, 6) * s;
            dl.AddRectFilled(na + new Vector2(1, 2) * s, nb + new Vector2(1, 2) * s, Vg.Col(20, 14, 30, 90), 10 * s);
            dl.AddRectFilled(na, nb, page.Color, 10 * s);
            dl.AddRect(na, nb, Vg.Col(255, 249, 234), 10 * s, ImDrawFlags.None, 1.8f * s);
            dl.AddText(na + new Vector2(12, 4) * s, Vg.Col(40, 24, 40, 130), page.Name);
            dl.AddText(na + new Vector2(11, 3) * s, Vg.Col(255, 255, 255), page.Name);
        }

        // El texto, letra a letra.
        var left = (int)typed;
        for (var i = 0; i < lines.Count && left > 0; i++)
        {
            var part = left >= lines[i].Length ? lines[i] : lines[i][..left];
            dl.AddText(a + new Vector2(pad, (pad * 0.95f) + (i * (line + (2 * s)))), Vg.Col(74, 54, 60), part);
            left -= lines[i].Length + 1;
        }

        if (Full && !Asking)
        {
            var p = b - new Vector2(18, 14 - (MathF.Sin(t * 5) * 2)) * s;
            dl.AddTriangleFilled(p + new Vector2(-6, -5) * s, p + new Vector2(6, -5) * s, p + new Vector2(0, 4) * s, page.Color);
        }

        Hovered = mouse.X >= a.X && mouse.X <= b.X && mouse.Y >= a.Y && mouse.Y <= b.Y;
        if (Asking)
        {
            Options(dl, min, size, a, b, click, key, mouse, s, line, page.Color);
            return;
        }

        if (click || key)
            Advance();
    }

    private void Options(ImDrawListPtr dl, Vector2 min, Vector2 size, Vector2 a, Vector2 b, bool click, bool key, Vector2 mouse, float s, float line, uint color)
    {
        // Encima de la caja, a la derecha. Si no caben en una columna, en dos.
        var row = line + (11 * s);
        var room = a.Y - min.Y - (26 * s);
        var columns = options.Count * (row + (4 * s)) > room ? 2 : 1;
        var icon = line * 0.95f;
        var widest = options.Max(o => ImGui.CalcTextSize(o.Text).X) + icon + (30 * s);
        var w = MathF.Min(widest, ((size.X - (24 * s)) / columns) - (4 * s));
        var rows = (options.Count + columns - 1) / columns;
        var heights = options.Select(o => Math.Max(row, (UiKit.WrapToWidth(o.Text, w - icon - (28 * s)).Count * line) + (11 * s))).ToArray();
        TalkOption? chosen = null;

        // Lo que no quepa, se desplaza con la rueda o con las flechas.
        var foot = a.Y - (20 * s);
        var tall = Enumerable.Range(0, columns).Max(c => heights.Skip(c * rows).Take(rows).Sum(h => h + (4 * s)));
        var roof = min.Y + (5 * s);
        var hidden = MathF.Max(0, tall - (foot - roof));
        var arrows = hidden > 1 ? 24 * s : 0;
        if (hidden > 1)
        {
            w = MathF.Min(w, ((size.X - (24 * s) - arrows) / columns) - (4 * s));
            heights = options.Select(o => Math.Max(row, (UiKit.WrapToWidth(o.Text, w - icon - (28 * s)).Count * line) + (11 * s))).ToArray();
            tall = Enumerable.Range(0, columns).Max(c => heights.Skip(c * rows).Take(rows).Sum(h => h + (4 * s)));
            hidden = MathF.Max(0, tall - (foot - roof));
            var inside = mouse.X >= min.X && mouse.X <= min.X + size.X && mouse.Y >= min.Y && mouse.Y <= min.Y + size.Y;
            if (inside && ImGui.GetIO().MouseWheel is not 0 and var wheel)
                slid -= wheel * row;
            for (var i = 0; i < 2; i++)
            {
                var c = new Vector2(b.X - (arrows / 2), i == 0 ? roof + (13 * s) : foot - (13 * s));
                var able = i == 0 ? slid > 1 : slid < hidden - 1;
                var on = able && Vector2.Distance(mouse, c) < 12 * s;
                dl.AddCircleFilled(c, 10 * s, on ? color : Vg.Col(255, 249, 234, able ? 250 : 130), 20);
                dl.AddCircle(c, 10 * s, Vg.WithAlpha(Vg.Darken(color, 0.2f), able ? 1 : 0.4f), 20, 1.8f * s);
                var way = i == 0 ? -1f : 1f;
                dl.AddTriangleFilled(c + (new Vector2(-5, -3 * way) * s), c + (new Vector2(5, -3 * way) * s), c + (new Vector2(0, 5 * way) * s), on ? Vg.Col(255, 255, 255) : Vg.WithAlpha(Vg.Col(74, 54, 60), able ? 1 : 0.4f));
                if (!on)
                    continue;
                Hovered = true;
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                if (click)
                    slid += way * row * 1.5f;
            }
        }

        slid = Math.Clamp(slid, 0, hidden);
        dl.PushClipRect(new Vector2(min.X, hidden > 1 ? roof - (2 * s) : min.Y), new Vector2(min.X + size.X, foot + (3 * s)), true);
        for (var c = 0; c < columns; c++)
        {
            var y = hidden > 1 ? roof - slid + heights.Skip(c * rows).Take(rows).Sum(h => h + (4 * s)) : a.Y - (22 * s);
            for (var r = rows - 1; r >= 0; r--)
            {
                var i = (c * rows) + r;
                if (i >= options.Count)
                    continue;
                var o = options[i];
                y -= heights[i];
                var x = b.X - (4 * s) - arrows - ((columns - c) * (w + (4 * s)));
                var (p, q) = (new Vector2(x, y), new Vector2(x + w, y + heights[i]));
                var over = mouse.X >= p.X && mouse.X <= q.X && mouse.Y >= p.Y && mouse.Y <= q.Y && mouse.Y >= min.Y && mouse.Y <= foot;
                dl.AddRectFilled(p + new Vector2(1, 3) * s, q + new Vector2(1, 3) * s, Vg.Col(20, 14, 30, 80), 11 * s);
                dl.AddRectFilled(p, q, over ? color : Vg.Col(255, 249, 234, 250), 11 * s);
                dl.AddRect(p, q, over ? Vg.Col(255, 249, 234) : Vg.Darken(color, 0.2f), 11 * s, ImDrawFlags.None, 1.8f * s);
                UiKit.CenteredIcon(dl, o.Icon, new Vector2(p.X + (11 * s) + (icon / 2), (p.Y + q.Y) / 2), icon, over ? Vg.Col(255, 255, 255) : Vg.Darken(color, 0.15f));
                var text = UiKit.WrapToWidth(o.Text, w - icon - (28 * s));
                for (var k = 0; k < text.Count; k++)
                    dl.AddText(new Vector2(p.X + icon + (19 * s), ((p.Y + q.Y - (text.Count * line)) / 2) + (k * line)), over ? Vg.Col(255, 255, 255) : Vg.Col(74, 54, 60), text[k]);
                y -= 4 * s;
                if (!over)
                    continue;
                Hovered = true;
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                if (click)
                    chosen = o;
            }
        }

        dl.PopClipRect();
        if (key && options.Count == 1)
            chosen = options[0];
        if (chosen == null)
            return;
        var with = With;
        pages.Clear();
        options.Clear();
        after = null;
        index = 0;
        typed = 0;
        chosen.Do();
        if (Open)
            With ??= with;
        else
            With = null;
    }
}
