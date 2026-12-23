using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Un concierto en el Teatro del Pompón o en el quiosco de la plaza: las notas llegan rodando por cuatro cuerdas y hay que tocarlas al pasar por su aro, con las
/// flechas o pulsando el aro. Mide lo mismo que el pueblo: nada cambia de sitio al empezar.
/// </summary>
public sealed class TownConcert
{
    private const float Lead = 2.6f;
    private const float Good = 0.17f;
    private const float Perfect = 0.075f;

    private sealed class Note
    {
        public float At;
        public int Pitch;
        public int Lane;
        public float Hit = -1;
        public bool Missed;
        public bool Best;
    }

    private readonly Plugin plugin;
    private readonly List<Note> notes;
    private readonly float end;
    private float time = -3.2f;
    private float last = -1;
    private float points;
    private int combo;
    private int best;
    private float cheerAt = -9;
    private float wrongAt = -9;
    private string cheer = string.Empty;
    private readonly float[] pressed = { -9, -9, -9, -9 };

    /// <summary>El pueblo, si se toca en el quiosco de la plaza; nulo en el teatro.</summary>
    private readonly TownView? plaza;

    public TownConcert(Plugin plugin, SongDef song, TownView? plaza = null)
    {
        this.plugin = plugin;
        this.plaza = plaza;
        Song = song;
        var beats = song.Beats.ToList();
        notes = beats.Select((b, i) => new Note { At = b.At, Pitch = b.Pitch, Lane = LaneOf(beats, i) }).ToList();
        end = notes[^1].At + 1.8f;
    }

    public SongDef Song { get; }

    public bool Outdoors => plaza != null;

    /// <summary>De 0 a 100.</summary>
    public int Score => (int)MathF.Round(100 * points / notes.Count);

    public int Best => best;

    public bool Over => time >= end;

    public bool Quit { get; private set; }

    /// <summary>Las notas graves van por las cuerdas de abajo y las agudas por las de arriba.</summary>
    private static int LaneOf(List<(float At, int Pitch)> beats, int i) => beats[i].Pitch switch { 0 => 3, 1 or 2 => 2, 3 or 4 => 1, _ => 0 };

    public void Draw(Vector2 size)
    {
        var now = (float)plugin.Service.Now;
        var dt = last < 0 ? 0 : Math.Clamp(now - last, 0, 0.1f);
        last = now;
        time += dt;
        var s = ImGuiHelpers.GlobalScale;
        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##concert", size);
        var click = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        var mouse = ImGui.GetMousePos();

        dl.PushClipRect(min, min + size, true);
        if (plaza != null)
        {
            // El quiosco entero, por encima del pentagrama, con el pueblo alrededor.
            using var crop = Vg.Crop(dl);
            var stand = TownMap.WorkSpots["stage"].At();
            var scale = size.Y / 338;
            var cam = new TownCam(min, size, new Vector2(stand.X - (size.X / scale / 2), stand.Y - 176), scale);
            plaza.DrawConcert(dl, cam, now, Math.Clamp(combo / 14f, 0, 1), () => Players(dl, cam, now, stand + new Vector2(38, -13), stand + new Vector2(-24, -4), 0.8f, stand + new Vector2(-58, -30), 17));
        }
        else
        {
            var room = TownRooms.Get("theatre");
            var scale = MathF.Max(size.Y / TownRoom.Height, size.X / room.Width);
            var cam = new TownCam(min, size, new Vector2((room.Width - (size.X / scale)) / 2, 0), scale);
            ScenePainter.TownInterior(dl, cam, room, plugin.Service.Sim.Town, now, false);
            Players(dl, cam, now, new Vector2(482, 218), new Vector2(300, 216), 0.95f, new Vector2(210, 190), 34);
        }

        // El pentagrama ocupa la parte de abajo.
        var top = min.Y + (size.Y * 0.62f);
        var lane = (size.Y * 0.36f) / 4;
        var ring = min.X + MathF.Max(size.X * 0.14f, lane);
        dl.AddRectFilled(new Vector2(min.X, top - (5 * s)), min + size, Vg.Col(36, 22, 52, 226));
        dl.AddLine(new Vector2(min.X, top - (5 * s)), new Vector2(min.X + size.X, top - (5 * s)), Vg.Col(240, 200, 104), 2.4f * s);
        var fast = (size.X - (ring - min.X)) / Lead;
        for (var i = 0; i < 4; i++)
        {
            var y = top + ((i + 0.5f) * lane);
            var col = LaneColor(i);
            dl.AddLine(new Vector2(min.X, y), new Vector2(min.X + size.X, y), Vg.WithAlpha(col, 0.35f), 2 * s);
            var over = MathF.Abs(mouse.Y - y) < lane / 2 && mouse.X < ring + (lane * 1.3f) && mouse.X >= min.X;
            if (over)
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if ((over && click) || Key(i))
                Press(i);
            var kick = Math.Clamp(1 - ((time - pressed[i]) / 0.2f), 0, 1);
            var r = lane * (0.38f + (0.07f * kick));
            dl.AddCircleFilled(new Vector2(ring, y), r, Vg.WithAlpha(col, 0.2f + (0.45f * kick)), 32);
            dl.AddCircle(new Vector2(ring, y), r, over ? Vg.Col(255, 255, 255) : col, 32, 3 * s);
            Arrow(dl, new Vector2(ring, y), r * 0.55f, i, Vg.Col(255, 255, 255, 230));
        }

        foreach (var n in notes)
        {
            if (n.Hit < 0 && !n.Missed && time - n.At > Good)
            {
                n.Missed = true;
                combo = 0;
            }

            var x = ring + ((n.At - time) * fast);
            var y = top + ((n.Lane + 0.5f) * lane);
            if (n.Hit >= 0)
            {
                // Tocada: sale volando en estrellitas.
                var k = (time - n.Hit) / 0.45f;
                if (k >= 1)
                    continue;
                var v = new Vg(dl, new Vector2(ring, y), lane / 40);
                for (var j = 0; j < (n.Best ? 8 : 5); j++)
                {
                    var a = (j * MathF.Tau / (n.Best ? 8 : 5)) + 0.3f;
                    v.Star(MathF.Cos(a) * (12 + (k * 34)), MathF.Sin(a) * (12 + (k * 34)), 5 * (1 - k), n.Best ? Vg.Col(255, 230, 130) : Vg.Lighten(LaneColor(n.Lane), 0.4f));
                }

                continue;
            }

            if (x < min.X - lane || x > min.X + size.X + lane)
                continue;
            Pompom(dl, new Vector2(x, y + (MathF.Sin((x / lane) * 1.4f) * lane * 0.05f)), lane, n, n.Missed ? 0.35f : 1);
        }

        Texts(dl, min, size, s, top, mouse, click);
        dl.PopClipRect();
    }

    private static uint LaneColor(int lane) => lane switch { 0 => Vg.Col(248, 206, 96), 1 => Vg.Col(120, 208, 140), 2 => Vg.Col(116, 178, 246), _ => Vg.Col(240, 122, 160) };

    private static bool Key(int lane)
    {
        var (key, game) = lane switch
        {
            0 => (ImGuiKey.UpArrow, VirtualKey.UP),
            1 => (ImGuiKey.RightArrow, VirtualKey.RIGHT),
            2 => (ImGuiKey.LeftArrow, VirtualKey.LEFT),
            _ => (ImGuiKey.DownArrow, VirtualKey.DOWN),
        };
        if (!ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
            return false;
        if (ImGui.IsKeyDown(key))
            Plugin.Quiet(game);
        return ImGui.IsKeyPressed(key, false);
    }

    private static void Arrow(ImDrawListPtr dl, Vector2 c, float r, int lane, uint col)
    {
        var d = lane switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(-1, 0), _ => new Vector2(0, 1) };
        var n = new Vector2(-d.Y, d.X);
        dl.AddTriangleFilled(c + (d * r), c - (d * r * 0.5f) + (n * r * 0.8f), c - (d * r * 0.5f) - (n * r * 0.8f), col);
    }

    private void Pompom(ImDrawListPtr dl, Vector2 p, float lane, Note n, float alpha)
    {
        var v = new Vg(dl, p, lane / 40);
        var col = Vg.WithAlpha(LaneColor(n.Lane), alpha);
        var ink = Vg.WithAlpha(Vg.Col(52, 32, 62), alpha);
        v.Line(9, -2, 9, -25, ink, 3.4f);
        v.Curve(9, -25, 17, -22, 17, -13, ink, 3.4f);
        v.Circle(0, 0, 12.6f, col, ink, 2.2f);
        v.Ellipse(-4, -4.6f, 4, 2.8f, Vg.Col(255, 255, 255, (int)(170 * alpha)));
        Arrow(dl, p, lane * 0.15f, n.Lane, ink);
    }

    private void Press(int lane)
    {
        if (time < -0.5f || Over)
            return;
        pressed[lane] = time;
        var n = notes.Where(x => x.Lane == lane && x.Hit < 0 && !x.Missed && MathF.Abs(x.At - time) <= Good).OrderBy(x => x.At).FirstOrDefault();
        if (n == null)
        {
            combo = 0;
            wrongAt = time;
            return;
        }

        var off = MathF.Abs(n.At - time);
        n.Hit = time;
        n.Best = off <= Perfect;
        points += n.Best ? 1 : 0.6f;
        combo++;
        best = Math.Max(best, combo);
        plugin.Service.Sounds.PlayNote(n.Pitch);
        if (n.Best || combo % 10 == 0)
        {
            cheer = combo > 0 && combo % 10 == 0 ? Loc.T("town.concert.combo", combo) : Loc.T("town.concert.perfect");
            cheerAt = time;
        }
    }

    /// <summary>Momimo acompañando y tu moogle cantando al micrófono; <paramref name="notesAt"/> y <paramref name="gap"/>, por dónde suben los corazones.</summary>
    private void Players(ImDrawListPtr dl, TownCam cam, float now, Vector2 band, Vector2 singer, float body, Vector2 notesAt, float gap)
    {
        var nb = TownView.Neighbor("momimo");
        var look = TownView.LookOf(nb);
        var pose = MogPose.Neutral;
        pose.Bob = MathF.Abs(MathF.Sin(now * 5)) * 2;
        pose.LookX = -1;
        pose.Eyes = Eyes.Happy;
        pose.Mouth = Mouth.Smile;
        NeighborPainter.Hold(ref pose, nb.Id, now, NeighborPainter.Place.Street);
        var v = new Vg(dl, cam.ToScreen(band), cam.Scale * 0.8f);
        MogPainter.Draw(v, look, pose, now);
        NeighborPainter.Front(v, look, pose, nb.Id, now);

        var sing = notes.Any(n => n.Hit >= 0 && time - n.Hit < 0.22f);
        var me = MogPose.Neutral;
        var shake = time - wrongAt < 0.25f ? MathF.Sin(time * 60) * 2.5f : 0;
        me.Bob = sing ? 4 : MathF.Abs(MathF.Sin(now * 4)) * 1.4f;
        me.Mouth = sing ? Mouth.Open : Mouth.Smile;
        me.Eyes = combo >= 10 ? Eyes.Happy : Eyes.Open;
        me.Wing = MathF.Sin(now * 6) * 0.2f;
        var p = new Vg(dl, cam.ToScreen(singer + new Vector2(shake, 0)), cam.Scale * body);
        p.Ellipse(0, 1, 24, 5, Vg.Col(20, 10, 40, 80));
        var mine = plugin.Service.Look();
        MogPainter.Draw(p, mine, me, now);
        p.Line(27, 0, 27, -52, Vg.Col(60, 50, 80), 2.6f);
        p.Ellipse(27, 0, 9, 2.6f, Vg.Col(60, 50, 80));
        p.Line(27, -50, 19, -55, Vg.Col(60, 50, 80), 2.6f);
        p.Circle(17, -56, 4.4f, Vg.Col(206, 212, 230), Vg.Col(60, 50, 80), 1.6f);
        if (combo < 5)
            return;

        // Con racha, notas y corazones por el escenario.
        for (var i = 0; i < Math.Min(8, combo / 4); i++)
        {
            var k = ((now * 0.4f) + (i * 0.37f)) % 1;
            var q = new Vg(dl, cam.ToScreen(notesAt + new Vector2((i * gap) + (MathF.Sin((k * 6) + i) * 8), -k * 130)), cam.Scale);
            q.Heart(0, 0, 6 * MathF.Sin(k * MathF.PI), Vg.Hsv((i * 0.13f) + 0.9f, 0.5f, 1));
        }
    }

    private void Texts(ImDrawListPtr dl, Vector2 min, Vector2 size, float s, float top, Vector2 mouse, bool click)
    {
        var line = ImGui.GetTextLineHeight();
        void Center(string text, float y, uint col, float k)
        {
            var fs = ImGui.GetFontSize() * k;
            var w = ImGui.CalcTextSize(text).X * k;
            if (w > size.X - (20 * s))
                (fs, w) = (fs * (size.X - (20 * s)) / w, size.X - (20 * s));
            var p = new Vector2(min.X + ((size.X - w) / 2), y);
            foreach (var d in new[] { new Vector2(-2, 0), new Vector2(2, 0), new Vector2(0, -2), new Vector2(0, 2) })
                dl.AddText(ImGui.GetFont(), fs, p + (d * s), Vg.Col(44, 24, 56, (int)(col >> 24)), text);
            dl.AddText(ImGui.GetFont(), fs, p, col, text);
        }

        if (time < 0)
        {
            Center(Loc.T(Song.NameKey), min.Y + (size.Y * 0.16f), Vg.Col(255, 236, 170), 1.7f);
            Center(Loc.T("town.concert.how"), min.Y + (size.Y * 0.16f) + (line * 2.1f), Vg.Col(255, 255, 255), 1);
            var n = (int)MathF.Ceiling(-time);
            if (n <= 3)
                Center(n.ToString(), min.Y + (size.Y * 0.34f), Vg.Col(255, 255, 255), 2.6f + ((-time % 1) * 0.6f));
        }
        else if (time - cheerAt < 0.6f)
        {
            Center(cheer, top - (line * 2.2f) - ((time - cheerAt) * 26 * s), Vg.Col(255, 236, 150, (int)(255 * (1 - ((time - cheerAt) / 0.6f)))), 1.35f);
        }

        // Marcador y barra de la canción.
        var info = Loc.T("town.concert.score", Score, combo);
        var a = min + (new Vector2(8, 7) * s);
        var box = ImGui.CalcTextSize(info) + (new Vector2(18, 8) * s);
        UiKit.Plate(dl, a, a + box, UiKit.BeamColor, 47, Vg.Col(255, 210, 80, 210), 1.5f, 7, 0.6f);
        dl.AddText(a + (new Vector2(9, 4) * s), Vg.Col(255, 250, 236), info);
        var done = Math.Clamp(time / end, 0, 1);
        dl.AddRectFilled(new Vector2(min.X, top - (9 * s)), new Vector2(min.X + (size.X * done), top - (5 * s)), Vg.Col(255, 220, 120));

        var quit = Loc.T("town.concert.quit");
        var qb = new Vector2(ImGui.CalcTextSize(quit).X + line + (22 * s), line + (8 * s));
        var qa = new Vector2(min.X + size.X - qb.X - (8 * s), min.Y + (7 * s));
        var over = mouse.X >= qa.X && mouse.X <= qa.X + qb.X && mouse.Y >= qa.Y && mouse.Y <= qa.Y + qb.Y;
        UiKit.Plate(dl, qa, qa + qb, over ? UiKit.ChosenColor : UiKit.BeamColor, 49, over ? UiKit.ChosenEdge : Vg.Col(255, 210, 80, 210), 1.5f, 7, 0.6f);
        var col = over ? UiKit.ChosenText : Vg.Col(255, 236, 190);
        UiKit.CenteredIcon(dl, FontAwesomeIcon.DoorOpen, new Vector2(qa.X + (8 * s) + (line / 2), qa.Y + (qb.Y / 2)), line * 0.9f, col);
        dl.AddText(qa + new Vector2(line + (14 * s), 4 * s), col, quit);
        if (!over)
            return;
        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        if (click)
            Quit = true;
    }
}
