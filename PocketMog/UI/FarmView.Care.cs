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

/// <summary>El rato de mimos: de cerca, se le acaricia frotando con la mano, se le quitan las pajas con el cepillo y se le da una manzana.</summary>
public sealed partial class FarmView
{
    private enum CareTool
    {
        Hand,
        Brush,
        Apple,
    }

    private sealed class Tuft
    {
        public Vector2 At;
        public float Turn;
        public float? Off;
        public Vector2 Fly;
    }

    private Critter? care;
    private CareTool careTool;
    private float careZoom;
    private Vector2 careEye;
    private float rub;
    private float purr;
    private float strokeIn;
    private float bite = -9;
    private float heartAt;
    private Vector2 careMouse;
    private readonly List<Tuft> tufts = new();
    private const int Straws = 6;

    private readonly record struct Spark(Vector2 At, float Start, float Size, float Drift);

    private readonly List<Spark> hearts = new();

    private void StartCare(Critter c)
    {
        care = c;
        c.Joy = t;
        c.Eating = c.Moving = false;
        c.To = c.At;
        rub = 0;
        purr = strokeIn = 0;
        bite = -9;
        hearts.Clear();
        tufts.Clear();
        careMouse = new Vector2(float.NaN);
        if (MathF.Abs(at.X - c.At.X) > 4)
            face = MathF.Sign(c.At.X - at.X);
        c.Face = -face;

        // Se pone a un lado, sin taparlo.
        var room = RanchPainter.BeastHalf(c.Data.Kind) + 50;
        at = BarnMap.Nearest(c.At + new Vector2(c.Face * room, 12), Stalls);
        if (MathF.Abs(at.X - c.At.X) < room - 6)
        {
            c.Face = -c.Face;
            face = -face;
            at = BarnMap.Nearest(c.At + new Vector2(c.Face * room, 12), Stalls);
        }

        careTool = CareTool.Hand;
        if (Farm.BrushedToday(c.Data))
            return;
        var (half, high) = (RanchPainter.BeastHalf(c.Data.Kind), RanchPainter.BeastHeight(c.Data.Kind));
        for (var i = 0; i < Straws; i++)
        {
            // Repartidas por el lomo y el costado.
            var a = (i + (rng.NextSingle() * 0.7f)) * MathF.Tau / Straws;
            var r = 0.35f + (rng.NextSingle() * 0.5f);
            tufts.Add(new Tuft { At = new Vector2(MathF.Cos(a) * half * 0.72f * r, (-high * 0.44f) + (MathF.Sin(a) * high * 0.25f * r)), Turn = rng.NextSingle() * 3 });
        }
    }

    private void EndCare()
    {
        if (care is { } c)
            c.Wait = 2;
        care = null;
        target = null;
    }

    /// <summary>El sitio donde más le gusta hoy, en su propio dibujo (mirando a la derecha).</summary>
    private Vector2 Sweet(Critter c)
    {
        var seed = c.Data.Id * 7;
        foreach (var ch in Farm.Data.Day ?? string.Empty)
            seed = unchecked((seed * 31) + ch);
        var (half, high) = (RanchPainter.BeastHalf(c.Data.Kind), RanchPainter.BeastHeight(c.Data.Kind));
        return ((seed & 0x7FFFFFFF) % 3) switch
        {
            0 => new Vector2(half * 0.55f, -high * 0.8f),
            1 => new Vector2(-half * 0.35f, -high * 0.62f),
            _ => new Vector2(0, -high * 0.36f),
        };
    }

    private void Care(float dt, Vector2 world, bool pressed, bool held)
    {
        hearts.RemoveAll(h => t - h.Start > 1.2f);
        tufts.RemoveAll(f => f.Off is { } off && t - off > 1);
        if (care is not { } c)
            return;
        if (!critters.Contains(c))
        {
            care = null;
            return;
        }

        var (half, high) = (RanchPainter.BeastHalf(c.Data.Kind), RanchPainter.BeastHeight(c.Data.Kind));
        var p = (world - c.At) * new Vector2(c.Face, 1);
        var dx = p.X / (half + 9);
        var dy = (p.Y + (high * 0.5f)) / (high * 0.62f);
        var touching = (dx * dx) + (dy * dy) < 1;
        var moved = float.IsNaN(careMouse.X) ? 0 : Vector2.Distance(p, careMouse);
        careMouse = p;
        purr = MathF.Max(0, purr - dt);
        strokeIn -= dt;
        if (touching && held && moved > 0.2f && careTool == CareTool.Hand)
        {
            var sweet = Vector2.Distance(p, Sweet(c)) < 15;
            purr = 0.35f;

            // Mientras se le acaricia, se le oye a gusto; en su sitio preferido, más.
            if (strokeIn <= 0)
            {
                strokeIn = sweet ? 1 : 1.5f;
                plugin.Service.Sounds.PlayFarm("pet_" + c.Data.Kind, level: sweet ? 0.8f : 0.5f);
            }

            if (t - heartAt > (sweet ? 0.09f : 0.24f))
            {
                heartAt = t;
                hearts.Add(new Spark(world, t, sweet ? 7 : 4, (rng.NextSingle() - 0.5f) * 26));
            }

            if (!Farm.PettedToday(c.Data))
            {
                rub += MathF.Min(moved, 12) * (sweet ? 0.0062f : 0.0025f);
                if (rub >= 1 && Farm.Pet(c.Data))
                    Cheer(c);
            }
        }
        else if (touching && held && careTool == CareTool.Brush)
        {
            purr = 0.35f;
            if (moved > 0.2f && strokeIn <= 0)
            {
                strokeIn = 0.6f;
                plugin.Service.Sounds.PlayFarm("brush_" + c.Data.Kind, level: 0.7f);
            }

            foreach (var f in tufts.Where(f => f.Off == null && Vector2.Distance(f.At, p) < 9))
            {
                f.Off = t;
                f.Fly = new Vector2((rng.NextSingle() - 0.5f) * 60, -40 - (rng.NextSingle() * 24));
                strokeIn = 0.6f;
                plugin.Service.Sounds.PlayFarm("brush_" + c.Data.Kind, now: true);
            }

            if (!Farm.BrushedToday(c.Data) && tufts.All(f => f.Off != null) && Farm.Brush(c.Data))
                Cheer(c);
        }

        if (pressed && touching && careTool == CareTool.Apple && t - bite > 1.6f)
        {
            if (Farm.Treat(c.Data))
            {
                bite = t;
                plugin.Service.Sounds.Play(SoundCue.Eat);
                Say(c.Data.Kind, 0.9f);
                hearts.Add(new Spark(c.At - new Vector2(0, high + 6), t + 0.9f, 9, 0));
            }
            else
            {
                Toast(Loc.T("farm.no_apples"), Vg.Col(250, 170, 130), FontAwesomeIcon.AppleAlt);
            }
        }
    }

    private void Cheer(Critter c)
    {
        c.Joy = t;
        strokeIn = 1.6f;
        plugin.Service.Sounds.PlayFarm(c.Data.Kind, now: true);
        for (var i = 0; i < 12; i++)
            hearts.Add(new Spark(c.At + new Vector2((rng.NextSingle() - 0.5f) * 60, -20 - (rng.NextSingle() * 40)), t + (i * 0.04f), 4 + (rng.NextSingle() * 5), (rng.NextSingle() - 0.5f) * 40));
        if (Farm.PettedToday(c.Data) && Farm.BrushedToday(c.Data))
            Toast(Loc.T("farm.cared", c.Data.Name), Vg.Col(255, 170, 190), FontAwesomeIcon.Heart);
        else
            careTool = Farm.PettedToday(c.Data) ? CareTool.Brush : CareTool.Hand;
    }

    /// <summary>Se acerca al animal durante el rato de mimos.</summary>
    private TownCam CareCam(TownCam from, float width)
    {
        if (careZoom <= 0.001f)
            return from;
        if (care is { } c)
            careEye = ((c.At * 3) + at) / 4;
        var k = careZoom * careZoom * (3 - (2 * careZoom));
        var near = MathF.Max(from.Scale * 1.05f, from.Size.Y / 178);
        var scale = from.Scale * MathF.Pow(near / from.Scale, k);
        var view = from.Size / scale;
        var a = careEye - new Vector2(view.X / 2, view.Y * 0.69f);
        a = new Vector2(Math.Clamp(a.X, 0, MathF.Max(0, width - view.X)), Math.Clamp(a.Y, 0, BarnMap.Height - view.Y));

        // Entre las dos cámaras el centro viaja recto en pantalla.
        var w = near <= from.Scale ? 1 : (1 - MathF.Pow(from.Scale / near, k)) / (1 - (from.Scale / near));
        return new TownCam(from.Min, from.Size, Vector2.Lerp(from.At, a, Math.Clamp(w, 0, 1)), scale);
    }

    private void DrawCare(ImDrawListPtr dl, TownCam cam, Vector2 min, Vector2 size, Vector2 mouse, bool overHud, bool held)
    {
        foreach (var h in hearts)
        {
            var k = (t - h.Start) / 1.2f;
            if (k < 0)
                continue;
            var q = cam.ToScreen(h.At + new Vector2(h.Drift * k, -34 * k));
            var v = new Vg(dl, q, cam.Scale * (k < 0.2f ? k * 5 : 1));
            v.Heart(0, 0, h.Size * 1.2f, Vg.Col(120, 40, 60, (int)(220 * (1 - k))));
            v.Heart(0, 0, h.Size, Vg.Col(255, 104, 130, (int)(255 * (1 - k))));
        }

        if (care is not { } c || careZoom < 0.5f)
            return;
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();

        // Arriba: nombre, cariño y lo que falta por hacer, cada barra con su nombre encima.
        var name = c.Data.Name;
        var pet = Farm.PettedToday(c.Data) ? 1 : Math.Clamp(rub, 0, 1);
        var left = tufts.Count(f => f.Off == null);
        var brush = Farm.BrushedToday(c.Data) ? 1 : 1 - (left / (float)Straws);
        var love = Loc.T("bar.love", (int)c.Data.Love);
        var jobs = new (float K, uint Col, FontAwesomeIcon Icon, string Text)[]
        {
            (pet, Vg.Col(246, 110, 140), FontAwesomeIcon.HandPaper, pet >= 1 ? Loc.T("bar.petted") : Loc.T("bar.pet", (int)(pet * 100))),
            (brush, Vg.Col(120, 196, 236), FontAwesomeIcon.Broom, brush >= 1 ? Loc.T("bar.brushed") : Loc.T("bar.brush", Straws - left, Straws)),
        };
        var most = size.X - (16 * s);
        var word = jobs.Max(j => ImGui.CalcTextSize(j.Text).X) + (line * 1.2f);
        var hearts5 = ImGui.CalcTextSize(love).X + (102 * s);
        var wide = MathF.Min(most, MathF.Max(MathF.Max(250 * s, ImGui.CalcTextSize(name).X + hearts5 + (34 * s)), (word * 2) + (34 * s)));
        var side = (word * 2) + (34 * s) <= wide;
        var oneRow = ImGui.CalcTextSize(name).X + hearts5 + (30 * s) <= wide;
        var barH = line * 0.7f;
        var row = line + barH + (5 * s);
        var x = min.X + ((size.X - wide) / 2);
        var y = min.Y + (10 * s) + line + (10 * s);
        var head = (oneRow ? 1 : 2) * (line + (2 * s));
        var high = head + (row * (side ? 1 : 2)) + (16 * s);
        UiKit.Plate(dl, new Vector2(x, y), new Vector2(x + wide, y + high), UiKit.BeamColor, 47, Vg.Col(255, 210, 80, 210), 1.5f, 8, 0.6f);
        dl.AddText(new Vector2(x + (11 * s), y + (5 * s)), Vg.Col(255, 246, 224), name);
        var ly = y + (5 * s) + (oneRow ? 0 : line + (2 * s));
        var lx = oneRow ? x + wide - (4 * s) - hearts5 : x + (11 * s);
        dl.AddText(new Vector2(lx, ly), Vg.Col(255, 190, 204), love);
        var hv = new Vg(dl, new Vector2(lx + ImGui.CalcTextSize(love).X + (15 * s), ly + (line / 2)), s);
        for (var i = 0; i < 5; i++)
            ScenePainter.LoveHeart(hv, i * 18, 0, 7.4f, Math.Clamp((c.Data.Love / 20) - i, 0, 1));
        var bw = side ? (wide - (34 * s)) / 2 : wide - (22 * s);
        for (var i = 0; i < jobs.Length; i++)
        {
            var (k, col, icon, text) = jobs[i];
            var a = new Vector2(x + (11 * s) + (side ? i * (bw + (12 * s)) : 0), y + head + (8 * s) + (side ? 0 : i * row));
            UiKit.RichIcon(dl, k >= 1 ? FontAwesomeIcon.Check : icon, a + new Vector2(line * 0.45f, line / 2), line * 0.8f, k >= 1 ? Vg.Col(150, 230, 130) : Vg.Col(255, 224, 150));
            dl.AddText(a + new Vector2(line * 1.2f, 0), k >= 1 ? Vg.Col(190, 240, 170) : Vg.Col(255, 240, 210), text);
            var from = a + new Vector2(0, line + (2 * s));
            NeedPainter.Tube(dl, from, from + new Vector2(bw, barH), col, k, 0, t, 60 + i);
            var over = mouse.X >= a.X && mouse.X <= a.X + bw && mouse.Y >= a.Y && mouse.Y <= from.Y + barH;
            if (over && hoveredNow)
                UiKit.WrapTip(Loc.T(i == 0 ? "bar.pet_tip" : "bar.brush_tip", name));
        }

        var tip = Loc.T(careTool switch { CareTool.Hand => "farm.care_hand", CareTool.Brush => left == 0 ? "farm.care_clean" : "farm.care_brush", _ => "farm.care_apple" }, name);
        var lines = UiKit.WrapToWidth(tip, size.X - (36 * s));
        var ty = barTop - (6 * s) - (lines.Count * line);
        var tw = lines.Max(l => ImGui.CalcTextSize(l).X);
        dl.AddRectFilled(new Vector2(min.X + ((size.X - tw) / 2) - (9 * s), ty - (3 * s)), new Vector2(min.X + ((size.X + tw) / 2) + (9 * s), ty + (lines.Count * line) + (3 * s)), Vg.Col(40, 32, 56, 215), 8 * s);
        for (var i = 0; i < lines.Count; i++)
            dl.AddText(new Vector2(min.X + ((size.X - ImGui.CalcTextSize(lines[i]).X) / 2), ty + (i * line)), Vg.Col(255, 246, 220), lines[i]);

        // Lo que se lleva en la mano, en el sitio del puntero.
        if (overHud || !hoveredNow)
            return;
        ImGui.SetMouseCursor(ImGuiMouseCursor.None);
        var hand = new Vg(dl, mouse, Math.Clamp(cam.Scale * 0.72f, 0.9f, 2.6f));
        switch (careTool)
        {
            case CareTool.Hand:
                Paw(hand.At(Vector2.Zero, (held ? MathF.Sin(t * 14) * 0.16f : 0) - 0.2f, held ? 0.94f : 1));
                break;
            case CareTool.Brush:
                Brush(hand.At(Vector2.Zero, held ? MathF.Sin(t * 16) * 0.2f : 0, 0.9f));
                break;
            default:
                if (t - bite > 1.6f)
                    RanchPainter.Apple(hand.At(Vector2.Zero, MathF.Sin(t * 2) * 0.1f, 0.72f), false);
                break;
        }
    }

    /// <summary>La manita del moogle, con sus almohadillas.</summary>
    private void Paw(Vg v)
    {
        var fur = MogPainter.FurColors(Look().Fur, t).Fur;
        foreach (var (x, y) in new[] { (-9f, -8f), (0f, -12.4f), (9f, -8f) })
            v.Circle(x, y, 6, fur, MogPainter.Line, 1.7f);
        v.Ellipse(0, 2, 13, 12, fur, MogPainter.Line, 1.8f);
        foreach (var (x, y) in new[] { (-8f, -7f), (0f, -10.6f), (8f, -7f) })
            v.Circle(x, y, 4.2f, fur);
        v.Ellipse(0, 4, 6.4f, 5, Vg.Col(255, 172, 186));
        foreach (var (x, y) in new[] { (-8.4f, -8f), (0f, -12f), (8.4f, -8f) })
            v.Circle(x, y, 2.3f, Vg.Col(255, 172, 186));
    }

    /// <summary>Pajas enganchadas en el pelo, y la manzana que se come.</summary>
    private void DrawCareOn(Vg v, Critter c)
    {
        foreach (var f in tufts)
        {
            var (p, fade1) = (f.At, 1f);
            if (f.Off is { } off)
            {
                var k = t - off;
                p += (f.Fly * k) + new Vector2(0, 90 * k * k);
                fade1 = 1 - k;
            }

            var o = v.At(p, f.Turn + ((1 - fade1) * 4), 0.68f);
            // Un manojito de pajas casi paralelas.
            foreach (var ink in new[] { true, false })
            {
                foreach (var (y, a, r) in new[] { (-1.6f, 0.12f, 5.6f), (0.2f, -0.16f, 7f), (1.8f, 0.05f, 5f) })
                {
                    var (sn, cs) = MathF.SinCos(a);
                    o.Line(-cs * r, y - (sn * r), cs * r, y + (sn * r), Vg.WithAlpha(ink ? Craft.L : y > 1 ? Vg.Col(226, 172, 82) : Vg.Col(252, 214, 122), fade1), ink ? 2.7f : 1.5f);
                }
            }
        }

        var eat = t - bite;
        if (eat is < 0 or > 1.5f)
            return;
        var size = 0.44f * (1 - (MathF.Floor(eat / 0.4f) * 0.26f));
        if (size > 0.1f)
            RanchPainter.Apple(v.At(new Vector2(RanchPainter.BeastHalf(c.Data.Kind) + 3, -7 - (MathF.Abs(MathF.Sin(eat * 12)) * 1.6f)), eat, size), false);
    }
}
