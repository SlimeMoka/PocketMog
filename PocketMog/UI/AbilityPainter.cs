using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los dibujos de las habilidades de combate y de los estados: iconos con su marco y las piezas que vuelan en los efectos.</summary>
internal static class AbilityPainter
{
    private static uint C(int r, int g, int b, int a = 255) => Vg.Col(r, g, b, a);

    private static readonly uint Ink = MogPainter.Line;
    private static readonly uint White = C(255, 255, 255);
    private static readonly uint Steel = C(206, 216, 234);
    private static readonly uint Gold = C(250, 206, 96);

    /// <summary>Color de cada elemento.</summary>
    public static uint Of(Element e) => e switch
    {
        Element.Fire => C(246, 118, 58),
        Element.Ice => C(110, 196, 246),
        Element.Bolt => C(250, 206, 70),
        Element.Wind => C(112, 206, 140),
        Element.Holy => C(255, 226, 140),
        _ => C(214, 208, 226),
    };

    /// <summary>Color con el que se pinta una habilidad: el de su elemento o el de lo que hace.</summary>
    public static uint Tint(CombatSkill s)
    {
        if (s.Element != Element.None)
            return Of(s.Element);
        if (s.Hurts)
            return s.Magic ? C(176, 128, 246) : C(236, 104, 96);
        if (s.Heal > 0 || Array.Exists(s.Affixes, a => a.Kind == Ailment.Regen))
            return C(126, 208, 112);
        return Array.Exists(s.Affixes, a => a.Kind is Ailment.Might or Ailment.Keen) ? C(248, 160, 74) : C(104, 164, 236);
    }

    public static uint Tint(Ailment a) => a switch
    {
        Ailment.Poison => C(166, 100, 214),
        Ailment.Burn => C(246, 118, 58),
        Ailment.Stun => C(246, 206, 80),
        Ailment.Blind => C(112, 104, 140),
        Ailment.Weak => C(120, 140, 196),
        Ailment.Frail => C(206, 100, 122),
        Ailment.Might => C(238, 96, 84),
        Ailment.Guard => C(98, 156, 236),
        Ailment.Regen => C(110, 200, 112),
        Ailment.Barrier => C(120, 214, 236),
        Ailment.Keen => C(248, 170, 66),
        Ailment.Evade => C(130, 214, 180),
        Ailment.Counter => C(226, 130, 90),
        Ailment.Ally => C(196, 150, 104),
        _ => C(250, 176, 90),
    };

    // ---------------- Marcos ----------------

    /// <summary>Icono de una habilidad con su marco. Sin aprender, en gris y con un candado.</summary>
    public static void Icon(ImDrawListPtr dl, Vector2 min, float size, CombatSkill s, float t, bool known = true)
    {
        var tint = Tint(s);
        Tile(dl, min, size, known ? tint : C(128, 124, 136), s.Limit ? Gold : s.Spec != null ? C(214, 172, 92) : C(176, 184, 204), known);
        var v = new Vg(dl, min + new Vector2(size / 2), size / 44);
        dl.PushClipRect(min + new Vector2(size * 0.07f), min + new Vector2(size * 0.93f), true);
        if (s.Limit)
            Rays(v, t, known ? Vg.WithAlpha(White, 0.3f) : Vg.WithAlpha(White, 0.14f));
        Glyph(v, s.Art, tint, t);
        if (s.SureCrit)
            Reticle(v.At(new Vector2(9, -9), 0, 0.42f), C(255, 90, 80));
        else if (s.Finisher)
            Skull(v.At(new Vector2(11, 10), 0, 0.5f));
        else if (Array.Exists(s.Affixes, a => a.Kind == Ailment.Poison))
            Drop(v.At(new Vector2(11, 9), 0, 0.6f), C(166, 100, 214));
        else if (s.Mana > 0)
            Drop(v.At(new Vector2(12, 10), 0, 0.62f), C(94, 150, 246));
        else if (s.Art == SkillArt.Heal && s.Cleanse)
            Star(v.At(new Vector2(12, 10)), 5.4f, C(255, 246, 190));
        if (!known)
            dl.AddRectFilled(min, min + new Vector2(size), C(62, 56, 70, 150));
        dl.PopClipRect();
        if (!known)
            Lock(new Vg(dl, min + new Vector2(size / 2), size / 44));
    }

    /// <summary>Placa de fondo de los iconos: marco de metal y cristal de color.</summary>
    public static void Tile(ImDrawListPtr dl, Vector2 min, float size, uint tint, uint rim, bool lit = true)
    {
        var v = new Vg(dl, min, size / 44);
        Craft.Round(v, 0.8f, 1.6f, 43.2f, 44, 9, C(20, 12, 26, 70));
        Craft.Round(v, 0.8f, 0.8f, 43.2f, 43.2f, 9, Vg.Darken(rim, 0.12f), Ink, 1.6f);
        Craft.Round(v, 2, 1.8f, 42, 20, 8, Vg.WithAlpha(Vg.Lighten(rim, 0.5f), 0.6f));
        Craft.Round(v, 3.8f, 3.8f, 40.2f, 40.2f, 6.4f, Vg.Darken(tint, 0.52f), Vg.Darken(rim, 0.5f), 1.2f);
        if (lit)
            TowerScenes.Glow(new Vg(dl, min, size / 44), 22, 22, 24, Vg.Lighten(tint, 0.1f), 1.7f);
        Craft.Round(v, 6, 5.4f, 38, 14, 5, Vg.WithAlpha(White, 0.13f));
        foreach (var (x, y) in new[] { (4.4f, 4.4f), (39.6f, 4.4f), (4.4f, 39.6f), (39.6f, 39.6f) })
            v.Circle(x, y, 1.5f, Vg.Lighten(rim, 0.35f), Vg.Darken(rim, 0.45f), 0.7f);
    }

    /// <summary>Velo y candado de lo que aún no se tiene.</summary>
    public static void Locked(ImDrawListPtr dl, Vector2 min, float size)
    {
        dl.AddRectFilled(min, min + new Vector2(size), C(62, 56, 70, 150), size * 0.2f);
        Lock(new Vg(dl, min + new Vector2(size / 2), size / 44));
    }

    /// <summary>Chapa redonda de un estado.</summary>
    public static void Status(ImDrawListPtr dl, Vector2 center, float size, Ailment a, float t)
    {
        var v = new Vg(dl, center, size / 24);
        var tint = Tint(a);
        v.Circle(0, 0.8f, 11.6f, C(20, 12, 26, 80));
        v.Circle(0, 0, 11.4f, a <= Ailment.Frail ? C(112, 72, 104) : C(236, 206, 132), Ink, 1.4f);
        v.Circle(0, 0, 9.2f, Vg.Darken(tint, 0.42f), Vg.Darken(tint, 0.65f), 0.9f);
        v.Arc(0, 0, 7.6f, 7.6f, 3.5f, 5, Vg.WithAlpha(White, 0.4f), 1.4f);
        Ail(v.At(Vector2.Zero, 0, 0.42f), a, t);
    }

    private static void Ail(Vg v, Ailment a, float t)
    {
        switch (a)
        {
            case Ailment.Poison:
                Drop(v.At(new Vector2(0, 1), 0, 1.5f), Tint(a));
                break;
            case Ailment.Burn:
                Craft.Flame(v, 0, 15, 12, 30, t);
                break;
            case Ailment.Stun:
                for (var i = 0; i < 3; i++)
                {
                    var (s, c) = MathF.SinCos((t * 3) + (i * MathF.Tau / 3));
                    Star(v.At(new Vector2(c * 10, s * 7)), 7, C(255, 232, 120));
                }

                break;
            case Ailment.Blind:
                Eye(v, C(150, 140, 180));
                v.Line(-14, 12, 14, -12, Ink, 7);
                v.Line(-14, 12, 14, -12, C(236, 96, 96), 4);
                break;
            case Ailment.Weak:
                Sword(v.At(new Vector2(0, -2), MathF.PI, 0.9f), Vg.Darken(Steel, 0.2f));
                Arrowhead(v.At(new Vector2(11, 8), MathF.PI), C(120, 170, 255));
                break;
            case Ailment.Frail:
                Shield(v, C(214, 120, 136));
                v.Outline(new Vector2[] { new(1, -13), new(-4, -4), new(4, 2), new(-2, 12) }, Ink, 3, false);
                break;
            case Ailment.Might:
                Sword(v.At(new Vector2(-2, 2), 0.3f, 0.9f), Steel);
                Arrowhead(v.At(new Vector2(11, -6)), C(255, 130, 96));
                break;
            case Ailment.Guard:
                Shield(v, C(108, 164, 240));
                break;
            case Ailment.Regen:
                HeartIn(v, 0, 1, 13, C(120, 214, 120));
                Plus(v.At(new Vector2(0, -1)), 6, White);
                break;
            case Ailment.Barrier:
                Hex(v, 14, C(130, 220, 240), 0.75f);
                break;
            case Ailment.Keen:
                Reticle(v, C(255, 190, 80));
                break;
            case Ailment.Evade:
                Wing(v, C(200, 246, 226));
                break;
            case Ailment.Counter:
                for (var i = 0; i < 2; i++)
                {
                    var r = v.At(Vector2.Zero, i * MathF.PI);
                    r.Arc(0, 0, 11, 11, -2.6f, 2.2f, Ink, 6.4f);
                    r.Arc(0, 0, 11, 11, -2.6f, 2.2f, C(255, 180, 120), 4);
                    Arrowhead(r.At(new Vector2(10.6f, -3), 2.8f, 0.8f), C(255, 180, 120));
                }

                break;
            case Ailment.Ally:
                Paw(v, C(236, 190, 140));
                break;
            default:
                HeartIn(v, 0, 1, 13, C(246, 96, 96));
                v.Outline(new Vector2[] { new(-9, 0), new(-4, 0), new(-1, -6), new(2, 6), new(5, 0), new(9, 0) }, White, 2.4f, false);
                break;
        }
    }

    // ---------------- Piezas (caben en -18..18) ----------------

    public static void Star(Vg v, float r, uint col)
    {
        v.Star(0, 0, r * 1.24f, Ink);
        v.Star(0, 0, r, col);
        v.Star(-r * 0.12f, -r * 0.14f, r * 0.5f, Vg.Lighten(col, 0.55f));
    }

    private static void HeartIn(Vg v, float x, float y, float r, uint col)
    {
        v.Heart(x, y, r + 2, Ink);
        v.Heart(x, y, r, col);
    }

    private static void Plus(Vg v, float r, uint col)
    {
        v.Rect(-r * 0.36f, -r, r * 0.36f, r, col);
        v.Rect(-r, -r * 0.36f, r, r * 0.36f, col);
    }

    private static void Arrowhead(Vg v, uint col)
    {
        v.Poly(new Vector2[] { new(-7, 1), new(0, -8), new(7, 1) }, col, Ink, 2);
        v.Rect(-2.6f, 0, 2.6f, 8, col, Ink, 2);
        v.Rect(-2, -1, 2, 4, col);
    }

    public static void Drop(Vg v, uint col)
    {
        v.Fan(new Vector2(0, 3), new Vector2[] { new(0, -11), new(5, -3), new(7.4f, 3), new(5, 8.6f), new(0, 10.4f), new(-5, 8.6f), new(-7.4f, 3), new(-5, -3) }, col, Ink, 2);
        v.Ellipse(-2.6f, 2, 1.7f, 3, Vg.WithAlpha(White, 0.7f));
    }

    public static void Eye(Vg v, uint iris)
    {
        v.Fan(Vector2.Zero, new Vector2[] { new(-15, 0), new(-8, -7), new(0, -9), new(8, -7), new(15, 0), new(8, 7), new(0, 9), new(-8, 7) }, White, Ink, 2);
        v.Circle(0, 0, 6.4f, iris, Ink, 1.4f);
        v.Circle(0, 0, 3, Ink);
        v.Circle(-2, -2.4f, 1.6f, White);
    }

    public static void Reticle(Vg v, uint col)
    {
        v.Circle(0, 0, 12, 0, Ink, 6);
        v.Circle(0, 0, 12, 0, col, 3.4f);
        for (var i = 0; i < 4; i++)
        {
            var r = v.At(Vector2.Zero, i * MathF.PI / 2);
            r.Line(0, -17, 0, -8, Ink, 5.4f);
            r.Line(0, -16.4f, 0, -8, col, 3);
        }

        v.Circle(0, 0, 2.8f, col, Ink, 1.3f);
    }

    private static void Skull(Vg v)
    {
        v.Fan(Vector2.Zero, new Vector2[] { new(-10, -2), new(-8, -10), new(0, -13), new(8, -10), new(10, -2), new(6, 4), new(6, 10), new(-6, 10), new(-6, 4) }, C(250, 244, 232), Ink, 2);
        v.Circle(-4, -3, 2.8f, Ink);
        v.Circle(4, -3, 2.8f, Ink);
        v.Line(-2, 6, -2, 10, Ink, 1.6f);
        v.Line(2, 6, 2, 10, Ink, 1.6f);
    }

    public static void Lock(Vg v)
    {
        v.Arc(0, -2, 6, 7.4f, -MathF.PI, 0, Ink, 5.4f);
        v.Arc(0, -2, 6, 7.4f, -MathF.PI, 0, C(214, 220, 232), 3);
        Craft.Block(v, -9, -2, 9, 11, 3, C(236, 190, 96), 1.6f);
        v.Circle(0, 3, 2.2f, Ink);
        v.Line(0, 3, 0, 7.4f, Ink, 2);
    }

    /// <summary>Espada con la punta hacia arriba.</summary>
    public static void Sword(Vg v, uint blade)
    {
        v.Poly(new Vector2[] { new(-3.6f, 6), new(-3.6f, -14), new(0, -20), new(3.6f, -14), new(3.6f, 6) }, blade, Ink, 1.8f);
        v.Poly(new Vector2[] { new(-3, 5), new(-3, -14), new(0, -18.4f), new(0, 5) }, Vg.Lighten(blade, 0.55f));
        Craft.Block(v, -9, 5, 9, 9, 2, Gold, 1.6f);
        v.Line(0, 9, 0, 16, Ink, 5.6f);
        v.Line(0, 9, 0, 16, C(150, 92, 66), 3.2f);
        v.Circle(0, 17, 2.8f, C(236, 92, 96), Ink, 1.4f);
    }

    public static void Shield(Vg v, uint col)
    {
        v.Fan(new Vector2(0, -1), new Vector2[] { new(0, -17), new(13, -12), new(13, 1), new(8, 11), new(0, 17), new(-8, 11), new(-13, 1), new(-13, -12) }, Gold, Ink, 2);
        v.Fan(new Vector2(0, -1), new Vector2[] { new(0, -13), new(9.6f, -9.4f), new(9.6f, 0.6f), new(6, 8.4f), new(0, 12.6f), new(-6, 8.4f), new(-9.6f, 0.6f), new(-9.6f, -9.4f) }, col, Vg.Darken(col, 0.5f), 1.2f);
        v.Poly(new Vector2[] { new(0, -13), new(0, 12.6f), new(-6, 8.4f), new(-9.6f, 0.6f), new(-9.6f, -9.4f) }, Vg.WithAlpha(White, 0.22f));
        v.Circle(0, -1.4f, 4, C(255, 240, 206), Ink, 1.2f);
        v.Circle(0, -7, 2.4f, C(246, 110, 130), Ink, 1);
    }

    public static void Hex(Vg v, float r, uint col, float alpha)
    {
        Span<Vector2> p = stackalloc Vector2[6];
        for (var i = 0; i < 6; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 6) - (MathF.PI / 2));
            p[i] = new Vector2(c * r, s * r);
        }

        v.Poly(p, Vg.WithAlpha(col, alpha), Vg.WithAlpha(Vg.Lighten(col, 0.6f), Math.Min(1, alpha * 2)), 2);
        v.Line(-r * 0.5f, -r * 0.1f, -r * 0.1f, -r * 0.6f, Vg.WithAlpha(White, alpha), r * 0.14f);
    }

    private static void Wing(Vg v, uint col)
    {
        for (var i = 3; i >= 0; i--)
        {
            var f = v.At(new Vector2(-11 + (i * 2.4f), 9 - (i * 2)), 1.35f - (i * 0.36f));
            f.Fan(new Vector2(0, -10), new Vector2[] { new(-3, 0), new(-4.4f, -12), new(0, -25 + (MathF.Abs(i - 1) * 3)), new(4.4f, -12), new(3, 0) }, i % 2 == 0 ? col : White, Ink, 1.7f);
        }
    }

    private static void Paw(Vg v, uint col)
    {
        v.Ellipse(0, 6, 9, 7.4f, col, Ink, 2);
        foreach (var (x, y) in new[] { (-11f, -2f), (-4f, -9f), (4f, -9f), (11f, -2f) })
            v.Ellipse(x, y, 3.6f, 4.6f, col, Ink, 1.8f);
        v.Ellipse(-3, 4, 2.6f, 2, Vg.WithAlpha(White, 0.5f));
    }

    /// <summary>Flecha que apunta a la derecha.</summary>
    public static void Arrow(Vg v, uint fletch)
    {
        v.Line(-15, 0, 12, 0, Ink, 4.6f);
        v.Line(-15, 0, 12, 0, C(196, 140, 92), 2.4f);
        v.Poly(new Vector2[] { new(9, -5), new(19, 0), new(9, 5), new(12, 0) }, Steel, Ink, 1.6f);
        foreach (var s in new[] { -1, 1 })
            v.Poly(new Vector2[] { new(-8, 0), new(-12, s * 5.4f), new(-19, s * 5.4f), new(-15, 0) }, s < 0 ? fletch : Vg.Lighten(fletch, 0.25f), Ink, 1.3f);
    }

    public static void Bolt(Vg v, uint col)
    {
        var p = new Vector2[] { new(4, -19), new(-9, 2), new(-1, 2), new(-5, 19), new(10, -5), new(1.4f, -5) };
        v.Fan(new Vector2(0, -1), p, col, Ink, 2.2f);
        v.Fan(new Vector2(-1, -4), new Vector2[] { new(2, -14), new(-6, 0.4f), new(0, 0), new(1, -5) }, Vg.Lighten(col, 0.6f));
    }

    public static void Crystal(Vg v, float w, float h, uint col)
    {
        v.Poly(new Vector2[] { new(0, -h), new(w, -h * 0.4f), new(w * 0.8f, h * 0.6f), new(0, h), new(-w * 0.8f, h * 0.6f), new(-w, -h * 0.4f) }, col, Ink, 1.8f);
        v.Poly(new Vector2[] { new(0, -h + 1.6f), new(0, h - 1.6f), new(-w * 0.66f, h * 0.54f), new(-w * 0.82f, -h * 0.36f) }, Vg.Lighten(col, 0.5f));
        v.Line(0, -h * 0.4f, w * 0.7f, -h * 0.34f, Vg.WithAlpha(White, 0.6f), 1.2f);
    }

    /// <summary>Remolino de aire.</summary>
    public static void Swirl(Vg v, uint col, float t, float r = 15)
    {
        for (var i = 0; i < 4; i++)
        {
            var y = -r + (i * r * 0.62f);
            var rx = r * (1.05f - (i * 0.24f));
            var a = (t * 7) + (i * 1.3f);
            v.Arc(MathF.Sin((t * 4) + i) * 1.4f, y, rx, rx * 0.36f, a, a + 4.7f, Ink, r * 0.3f);
            v.Arc(MathF.Sin((t * 4) + i) * 1.4f, y, rx, rx * 0.36f, a, a + 4.7f, i % 2 == 0 ? col : Vg.Lighten(col, 0.5f), r * 0.18f);
        }
    }

    public static void Rock(Vg v, uint col, uint crack)
    {
        v.Fan(Vector2.Zero, new Vector2[] { new(-13, 3), new(-11, -8), new(-2, -14), new(9, -11), new(14, 0), new(9, 11), new(-3, 14), new(-11, 10) }, col, Ink, 2);
        v.Fan(new Vector2(-4, -4), new Vector2[] { new(-12, 2), new(-10, -7), new(-2, -12), new(6, -9), new(1, -3), new(-6, 0) }, Vg.Lighten(col, 0.25f));
        v.Outline(new Vector2[] { new(-6, 8), new(0, 3), new(-1, -3), new(6, -6) }, crack, 2, false);
        v.Line(0, 3, 6, 6, crack, 1.6f);
    }

    /// <summary>Meteorito con su cola hacia arriba a la derecha.</summary>
    public static void Comet(Vg v, uint col, float t)
    {
        for (var i = 0; i < 3; i++)
        {
            var w = 9 - (i * 2.6f);
            var l = 26 + (MathF.Sin((t * 9) + i) * 2) - (i * 5);
            v.Tri(-5 - (w * 0.7f), 5 - (w * 0.7f), -5 + (w * 0.7f), 5 + (w * 0.7f), -5 + (l * 0.8f), 5 - (l * 0.8f), i switch { 0 => Vg.Darken(col, 0.1f), 1 => C(255, 178, 90), _ => C(255, 244, 190) }, i == 0 ? Ink : 0, 1.6f);
        }

        Rock(v.At(new Vector2(-5, 5), t * 2, 0.72f), C(134, 104, 122), C(255, 190, 90));
    }

    public static void Fist(Vg v, uint glove)
    {
        Craft.Block(v, -10, 4, 6, 16, 3, Vg.Darken(glove, 0.18f), 1.8f);
        v.Fan(new Vector2(0, -3), new Vector2[] { new(-12, 4), new(-13, -6), new(-8, -13), new(6, -13), new(12, -8), new(12, 2), new(6, 7), new(-8, 7) }, glove, Ink, 2);
        for (var i = 0; i < 3; i++)
            v.Line(-5 + (i * 6), -13, -5 + (i * 6), -5, Ink, 1.5f);
        v.Fan(new Vector2(0, 0), new Vector2[] { new(-9, -2), new(4, -3), new(7, 1), new(3, 4), new(-9, 4) }, Vg.Lighten(glove, 0.24f), Ink, 1.5f);
        v.Line(-9, -10, 5, -10.6f, Vg.WithAlpha(White, 0.4f), 1.8f);
    }

    public static void Card(Vg v, uint back, int seed)
    {
        Craft.Round(v, -8.4f, -12.6f, 8.4f, 12.6f, 2.6f, C(255, 250, 236), Ink, 1.7f);
        Craft.Round(v, -6.4f, -10.6f, 6.4f, 10.6f, 1.6f, back, Vg.Darken(back, 0.4f), 1);
        if (seed % 3 == 0)
            v.Star(0, 0, 5, C(255, 240, 160));
        else if (seed % 3 == 1)
            v.Heart(0, 0, 5, C(255, 170, 190));
        else
        {
            v.Circle(0, 0, 5, C(255, 236, 170));
            v.Circle(2.2f, -1.4f, 4, back);
        }

        v.Circle(-4.4f, -8.4f, 1, C(255, 246, 210));
        v.Circle(4.4f, 8.4f, 1, C(255, 246, 210));
    }

    public static void Smoke(Vg v, uint col, float t)
    {
        foreach (var (x, y, r) in new[] { (-9f, 5f, 8f), (8f, 6f, 9f), (0f, -2f, 10f), (-6f, -8f, 6.4f), (7f, -7f, 7f) })
            v.Circle(x + MathF.Sin((t * 2) + x), y, r + 1.6f, Ink);
        foreach (var (x, y, r) in new[] { (-9f, 5f, 8f), (8f, 6f, 9f), (0f, -2f, 10f), (-6f, -8f, 6.4f), (7f, -7f, 7f) })
        {
            v.Circle(x + MathF.Sin((t * 2) + x), y, r, col);
            v.Circle(x + MathF.Sin((t * 2) + x) - (r * 0.2f), y - (r * 0.25f), r * 0.66f, Vg.Lighten(col, 0.22f));
        }
    }

    public static void Clover(Vg v, float t)
    {
        v.Curve(0, 2, 2, 10, 7, 16, Ink, 4.4f);
        v.Curve(0, 2, 2, 10, 7, 16, C(86, 150, 80), 2.4f);
        for (var i = 0; i < 4; i++)
        {
            var l = v.At(new Vector2(0, -1), (i * MathF.PI / 2) + (MathF.PI / 4) + (MathF.Sin(t * 1.6f) * 0.06f));
            l.Fan(new Vector2(0, -8), new Vector2[] { new(0, 0), new(-7, -6), new(-7, -13), new(-3, -15), new(0, -12), new(3, -15), new(7, -13), new(7, -6) }, C(112, 196, 100), Ink, 1.7f);
            l.Line(0, -1, 0, -9, C(196, 240, 170), 1.4f);
        }
    }

    public static void Coin(Vg v, float t)
    {
        var f = MathF.Max(0.25f, MathF.Abs(MathF.Cos(t * 2)));
        v.Ellipse(1.6f, 1, 12.6f * f, 13, C(186, 130, 58), Ink, 1.8f);
        v.Ellipse(0, 0, 12.6f * f, 13, Gold, Ink, 1.8f);
        v.Ellipse(0, 0, 9 * f, 9.6f, 0, C(206, 150, 66), 1.4f);
        v.Circle(0, 1.6f, 4 * f, C(255, 240, 190), C(206, 150, 66), 1);
        v.Circle(0, -5, 2.2f * f, C(246, 110, 130));
    }

    /// <summary>Bala con su estela, hacia la derecha.</summary>
    public static void Bullet(Vg v, uint col)
    {
        v.Tri(-20, 0, -4, -4.6f, -4, 4.6f, Vg.WithAlpha(col, 0.75f));
        v.Fan(new Vector2(3, 0), new Vector2[] { new(-6, -5.6f), new(5, -5.6f), new(11, -3), new(14, 0), new(11, 3), new(5, 5.6f), new(-6, 5.6f) }, C(236, 190, 108), Ink, 1.7f);
        v.Line(-3, -3, 8, -3, C(255, 246, 210), 1.7f);
        v.Line(4, -5.6f, 4, 5.6f, Ink, 1.3f);
    }

    public static void Drill(Vg v, float t)
    {
        Craft.Block(v, -17, -9, -5, 9, 3, C(214, 120, 92), 1.8f);
        v.Poly(new Vector2[] { new(-5, -10), new(18, 0), new(-5, 10) }, Steel, Ink, 2);
        for (var i = 0; i < 4; i++)
        {
            var x = -5 + (((i * 5.8f) + (t * 24)) % 23);
            var h = 10 * (1 - ((x + 5) / 23));
            v.Line(x, -h, x + 3, h * 0.9f, C(120, 130, 160), 2);
        }

        v.Line(-4, -7, 12, -1.4f, Vg.WithAlpha(White, 0.8f), 1.6f);
    }

    public static void Turret(Vg v, float t)
    {
        foreach (var x in new[] { -11f, 0f, 11f })
        {
            v.Line(0, 3, x, 16, Ink, 5);
            v.Line(0, 3, x, 16, C(130, 134, 156), 2.8f);
        }

        v.Line(4, -5 + MathF.Sin(t * 3), 19, -7 + MathF.Sin(t * 3), Ink, 8);
        v.Line(4, -5 + MathF.Sin(t * 3), 18, -7 + MathF.Sin(t * 3), C(150, 156, 180), 5.4f);
        v.Circle(-2, -3, 10, C(236, 170, 92), Ink, 2);
        v.Circle(-5, -6, 3.4f, C(255, 222, 160));
        v.Circle(1, -3, 4.6f, C(120, 214, 240), Ink, 1.5f);
        v.Circle(2, -4, 1.5f, White);
        v.Line(-6, -12, -8, -18, Ink, 2.4f);
        v.Circle(-8, -18, 2.4f, C(246, 92, 92), Ink, 1.2f);
    }

    /// <summary>Cabeza de carbunclo (la criatura del invocador) o de fiera, según el color.</summary>
    public static void Beast(Vg v, uint fur, float t)
    {
        foreach (var s in new[] { -1, 1 })
        {
            var e = v.At(new Vector2(s * 8, -7), s * (0.4f + (MathF.Sin(t * 2.4f) * 0.05f)));
            e.Fan(new Vector2(0, -7), new Vector2[] { new(-5, 2), new(-5, -8), new(0, -17), new(5, -8), new(5, 2) }, fur, Ink, 1.8f);
            e.Fan(new Vector2(0, -6), new Vector2[] { new(-2, 0), new(-2.4f, -7), new(0, -12), new(2.4f, -7), new(2, 0) }, Vg.Lighten(fur, 0.5f));
        }

        v.Fan(new Vector2(0, 3), new Vector2[] { new(-14, 1), new(-10, -8), new(0, -11), new(10, -8), new(14, 1), new(10, 11), new(0, 15), new(-10, 11) }, fur, Ink, 2);
        v.Ellipse(0, 8, 7, 5, Vg.Lighten(fur, 0.55f));
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(s * 6, 1, 2.8f, 3.6f, Ink);
            v.Circle((s * 6) - 0.9f, -0.4f, 1.1f, White);
        }

        v.Ellipse(0, 6, 1.8f, 1.3f, Ink);
        v.Poly(new Vector2[] { new(0, -10), new(3.4f, -5.4f), new(0, -1), new(-3.4f, -5.4f) }, C(246, 84, 104), Ink, 1.4f);
        v.Line(-1, -7.4f, 0.4f, -5, White, 1.2f);
    }

    /// <summary>Fénix visto de frente, con las alas abiertas.</summary>
    public static void Phoenix(Vg v, float t)
    {
        var f = MathF.Sin(t * 5) * 0.12f;
        for (var i = -1; i <= 1; i++)
        {
            var q = v.At(new Vector2(0, 5), MathF.PI + (i * 0.4f));
            q.Fan(new Vector2(0, -7), new Vector2[] { new(-2, 0), new(-3.6f, -8), new(0, -15), new(3.6f, -8), new(2, 0) }, i == 0 ? C(255, 220, 110) : C(246, 130, 60), Ink, 1.4f);
        }

        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 4; i++)
            {
                var w = v.At(new Vector2(s * 3, 0), s * (0.55f + (i * 0.34f) + f));
                w.Fan(new Vector2(0, -11), new Vector2[] { new(-2.6f, 0), new(-4, -12), new(0, -21 + (i * 2)), new(4, -12), new(2.6f, 0) }, (i % 3) switch { 0 => C(240, 84, 52), 1 => C(250, 150, 62), _ => C(255, 214, 100) }, Ink, 1.4f);
            }
        }

        v.Fan(new Vector2(0, 1), new Vector2[] { new(-5, -2), new(0, -9), new(5, -2), new(4, 7), new(0, 11), new(-4, 7) }, C(255, 196, 86), Ink, 1.7f);
        for (var i = -1; i <= 1; i++)
            v.Line(i, -13, i * 4, -20, i == 0 ? C(255, 226, 120) : C(246, 110, 60), 2.4f);
        v.Circle(0, -9, 5, C(250, 150, 62), Ink, 1.7f);
        v.Circle(-1.9f, -9.4f, 1, Ink);
        v.Circle(1.9f, -9.4f, 1, Ink);
        v.Tri(-1.8f, -7.6f, 1.8f, -7.6f, 0, -4.4f, C(255, 240, 160), Ink, 1);
    }

    /// <summary>Cabeza de dragón de perfil, mirando a la derecha.</summary>
    public static void Dragon(Vg v, uint col, float t, float open = 0.5f)
    {
        foreach (var (x, y, l, a) in new[] { (-6f, -9f, 15f, -1.1f), (-9f, -4f, 13f, -1.5f) })
        {
            var h = v.At(new Vector2(x, y), a);
            h.Fan(new Vector2(0, -l * 0.4f), new Vector2[] { new(-3, 1), new(-2, -l * 0.7f), new(2, -l), new(2.4f, -l * 0.4f), new(3, 1) }, C(250, 232, 190), Ink, 1.5f);
        }

        v.Fan(new Vector2(-10, 9), new Vector2[] { new(-18, 18), new(-17, 4), new(-10, -3), new(0, 6), new(-3, 18) }, col, Ink, 1.8f);
        v.Fan(new Vector2(3, 7), new Vector2[] { new(-5, 5), new(15, 6 + (open * 6)), new(13, 10 + (open * 6)), new(-2, 13 + (open * 3)) }, Vg.Darken(col, 0.14f), Ink, 1.7f);
        v.Fan(new Vector2(5, 5), new Vector2[] { new(-3, 3), new(15, 2), new(13, 6 + (open * 6)), new(0, 7 + open) }, C(146, 40, 66));
        v.Fan(new Vector2(0, -3), new Vector2[] { new(-12, 2), new(-10, -8), new(-2, -12), new(7, -7), new(17, -5), new(19, 1), new(14, 4), new(-4, 5) }, col, Ink, 2);
        v.Fan(new Vector2(0, -6), new Vector2[] { new(-8, -6), new(-2, -10), new(6, -6), new(14, -4), new(2, -3) }, Vg.Lighten(col, 0.3f));
        foreach (var x in new[] { 6f, 10f, 14f })
            v.Tri(x - 1.4f, 3.6f, x + 1.4f, 3.6f, x, 7, White, Ink, 0.8f);
        v.Circle(15.4f, -2.4f, 1, Ink);
        v.Ellipse(1, -4, 3, 2.6f, C(255, 226, 100), Ink, 1.3f);
        v.Ellipse(1.4f, -4, 0.9f, 2, Ink);
        v.Line(-3, -8, 4, -5.8f, Ink, 2);
    }

    /// <summary>Tajo: media luna de luz. <paramref name="k"/>: cuánto se ha abierto.</summary>
    public static void Cut(Vg v, uint col, float r, float k = 1)
    {
        const int n = 12;
        Span<Vector2> p = stackalloc Vector2[(n * 2) + 2];
        for (var i = 0; i <= n; i++)
        {
            var a = -2.5f + (3 * k * i / n);
            var (s, c) = MathF.SinCos(a);
            var w = MathF.Sin(MathF.PI * i / n) * r * 0.36f;
            p[i] = new Vector2(c * r, s * r);
            p[(n * 2) + 1 - i] = new Vector2(c * (r - w), s * (r - w));
        }

        for (var i = 0; i < n; i++)
            v.Poly(new Vector2[] { p[i], p[i + 1], p[(n * 2) - i], p[(n * 2) + 1 - i] }, col);
        v.Outline(p[..(n + 1)], Vg.WithAlpha(White, 0.95f), Math.Max(1.2f, r * 0.09f), false);
    }

    private static void Rays(Vg v, float t, uint col)
    {
        for (var i = 0; i < 10; i++)
        {
            var r = v.At(Vector2.Zero, (i * MathF.Tau / 10) + (t * 0.4f));
            r.Tri(0, 0, -4.4f, -34, 4.4f, -34, col);
        }
    }

    /// <summary>El dibujo del centro del icono.</summary>
    public static void Glyph(Vg v, SkillArt art, uint tint, float t)
    {
        switch (art)
        {
            case SkillArt.Slash:
                Cut(v.At(new Vector2(3, 3), -0.2f), Vg.Lighten(tint, 0.3f), 18);
                Sword(v.At(new Vector2(-1, 2), 0.72f, 0.9f), Steel);
                break;
            case SkillArt.Flurry:
                for (var i = 0; i < 3; i++)
                    Cut(v.At(new Vector2(4 - (i * 5), 10 - (i * 5)), -0.5f + (i * 0.3f), 1 - (i * 0.1f)), i % 2 == 0 ? Vg.Lighten(tint, 0.35f) : tint, 16);
                Star(v.At(new Vector2(11, -11)), 4.4f, C(255, 246, 190));
                break;
            case SkillArt.Smash:
                for (var i = 0; i < 7; i++)
                    v.At(new Vector2(-5, 10), -1.5f + (i * 0.5f)).Tri(-3, -5, 3, -5, 0, -14 - (i % 2 * 5), i % 2 == 0 ? Gold : C(255, 244, 190), Ink, 1.1f);
                var ham = v.At(new Vector2(2, 2), 0.7f + (MathF.Sin(t * 2.4f) * 0.05f));
                ham.Line(0, -4, 0, 16, Ink, 6);
                ham.Line(0, -4, 0, 16, C(166, 108, 78), 3.6f);
                Craft.Block(ham, -12, -16, 12, -3, 3, C(150, 156, 182), 1.8f);
                ham.Line(-9, -13, 9, -13, White, 1.8f);
                break;
            case SkillArt.Bash:
                Shield(v.At(new Vector2(-4, 1), -0.2f, 0.94f), tint);
                for (var i = 0; i < 3; i++)
                    v.At(new Vector2(12, -2), 0.7f + (i * 0.85f)).Tri(-2.4f, -3, 2.4f, -3, 0, -12, C(255, 236, 140), Ink, 1.2f);
                break;
            case SkillArt.Fists:
                Fist(v.At(new Vector2(-6, 6), -0.5f, 0.66f), Vg.Darken(tint, 0.1f));
                Fist(v.At(new Vector2(5, -3), 0.4f, 0.86f), C(236, 120, 92));
                Star(v.At(new Vector2(13, -13)), 4.6f, C(255, 246, 170));
                break;
            case SkillArt.Arrow:
                v.Arc(-6, 6, 18, 18, -1.9f, 0.3f, Vg.WithAlpha(White, 0.35f), 2.4f);
                Arrow(v.At(Vector2.Zero, -0.76f, 1.04f), tint);
                break;
            case SkillArt.Volley:
                for (var i = 0; i < 3; i++)
                    Arrow(v.At(new Vector2(-9 + (i * 9), -4 + (i % 2 * 7)), 1.9f, 0.76f), i == 1 ? Vg.Lighten(tint, 0.3f) : tint);
                break;
            case SkillArt.Bullet:
                Bullet(v.At(new Vector2(3, -5), -0.3f, 0.9f), tint);
                Bullet(v.At(new Vector2(-1, 8), -0.3f, 0.74f), Vg.Lighten(tint, 0.3f));
                break;
            case SkillArt.Drill:
                Drill(v.At(Vector2.Zero, -0.5f), t);
                break;
            case SkillArt.Fire:
                Craft.Flame(v, 0, 16, 14, 34, t);
                foreach (var (x, y) in new[] { (-13f, -6f), (13f, -2f) })
                    Craft.Flame(v, x, y + (MathF.Sin(t * 3 + x) * 2), 3, 8, t, x);
                break;
            case SkillArt.Flare:
                for (var i = 0; i < 12; i++)
                    v.At(Vector2.Zero, (i * MathF.Tau / 12) + (t * 0.5f)).Tri(-3.4f, -8, 3.4f, -8, 0, -19 + (i % 2 * 5), i % 2 == 0 ? C(246, 110, 54) : Gold, Ink, 1.1f);
                v.Circle(0, 0, 10.6f, C(255, 160, 66), Ink, 1.7f);
                v.Circle(0, 0, 7.4f, C(255, 222, 120));
                v.Circle(-1, -1, 4, White);
                break;
            case SkillArt.Ice:
                Crystal(v.At(new Vector2(-9, 5), -0.4f), 5, 11, tint);
                Crystal(v.At(new Vector2(10, 6), 0.4f), 4.6f, 10, Vg.Darken(tint, 0.1f));
                Crystal(v.At(new Vector2(0, -1)), 7.4f, 17, tint);
                break;
            case SkillArt.Bolt:
                Bolt(v.At(Vector2.Zero, 0.1f), tint);
                break;
            case SkillArt.Wind:
                Swirl(v.At(new Vector2(0, 1)), tint, t * 0.5f, 15);
                break;
            case SkillArt.Stone:
                Rock(v.At(new Vector2(-1, 2)), C(196, 176, 150), tint);
                Star(v.At(new Vector2(12, -11)), 5, C(255, 246, 190));
                Star(v.At(new Vector2(-13, -10)), 3.4f, C(255, 246, 190));
                break;
            case SkillArt.Star:
                Star(v.At(new Vector2(-2, 2), MathF.Sin(t * 1.6f) * 0.12f), 13, tint);
                Star(v.At(new Vector2(11, -11)), 4.6f, White);
                Star(v.At(new Vector2(12, 10)), 3.6f, White);
                break;
            case SkillArt.Comet:
                Comet(v.At(new Vector2(-2, 2), 0, 1.08f), tint, t * 0.3f);
                break;
            case SkillArt.Drain:
                v.Arc(0, 0, 15, 15, -2.4f, 1.8f, Ink, 6.4f);
                v.Arc(0, 0, 15, 15, -2.4f, 1.8f, Vg.Lighten(tint, 0.2f), 3.8f);
                v.At(new Vector2(-3.4f, 14.4f), -1.4f).Tri(-6, 3, 6, 3, 0, -6, Vg.Lighten(tint, 0.2f), Ink, 1.7f);
                HeartIn(v, 0, 1, 8 + MathF.Sin(t * 4) * 0.5f, C(240, 76, 100));
                v.Circle(-3, -2, 1.6f, White);
                break;
            case SkillArt.Smoke:
                Smoke(v, C(150, 140, 176), t);
                break;
            case SkillArt.Shadow:
                v.Circle(2, 0, 15, C(70, 48, 108), Ink, 1.8f);
                v.Circle(7, -4, 11.4f, Vg.Darken(tint, 0.52f));
                Sword(v.At(new Vector2(-1, 2), 0.76f, 0.84f), C(176, 140, 236));
                Cut(v.At(new Vector2(3, 2), 2.7f), C(150, 100, 230, 180), 15);
                break;
            case SkillArt.Song:
                foreach (var (x, y, k) in new[] { (-3f, 2f, 1f), (11f, -8f, 0.56f) })
                {
                    var n = v.At(new Vector2(x, y + (MathF.Sin((t * 2.4f) + x) * 1.2f)), 0.08f, k);
                    n.Line(-6, 9, -6, -12, Ink, 5);
                    n.Line(8, 6, 8, -15, Ink, 5);
                    n.Poly(new Vector2[] { new(-7, -13), new(9, -17), new(9, -9), new(-7, -5) }, C(255, 236, 160), Ink, 1.8f);
                    n.Line(-6, 9, -6, -8, C(255, 236, 160), 2.6f);
                    n.Line(8, 6, 8, -12, C(255, 236, 160), 2.6f);
                    n.Ellipse(-9.4f, 10, 5.6f, 4.4f, C(255, 206, 110), Ink, 1.8f);
                    n.Ellipse(4.6f, 7, 5.6f, 4.4f, C(255, 206, 110), Ink, 1.8f);
                }

                break;
            case SkillArt.Card:
                Card(v.At(new Vector2(-8, 2), -0.4f, 0.9f), C(98, 120, 214), 2);
                Card(v.At(new Vector2(8, 2), 0.4f, 0.9f), C(214, 98, 130), 1);
                Card(v.At(new Vector2(0, -1), 0, 1.04f), C(92, 74, 160), 0);
                break;
            case SkillArt.Heal:
                HeartIn(v, 0, 2, 15 + (MathF.Sin(t * 3) * 0.5f), C(250, 120, 146));
                v.Circle(-6, -4, 3.2f, Vg.WithAlpha(White, 0.6f));
                Plus(v.At(new Vector2(0, 1)), 6.6f, White);
                break;
            case SkillArt.Regen:
                v.Curve(0, 17, -2, 6, 0, -2, Ink, 5);
                v.Curve(0, 17, -2, 6, 0, -2, C(92, 160, 84), 2.8f);
                foreach (var s in new[] { -1, 1 })
                    v.At(new Vector2(0, 4), s * (0.95f + (MathF.Sin(t * 2) * 0.05f))).Fan(new Vector2(0, -9), new Vector2[] { new(0, 0), new(-6.4f, -7), new(-4, -15), new(0, -19), new(4, -15), new(6.4f, -7) }, s < 0 ? C(120, 206, 104) : C(156, 226, 126), Ink, 1.8f);
                Star(v.At(new Vector2(0, -13)), 5, C(255, 246, 170));
                break;
            case SkillArt.Bless:
                for (var i = 0; i < 8; i++)
                    v.At(new Vector2(0, -1), i * MathF.PI / 4).Tri(-2.6f, -8, 2.6f, -8, 0, i % 2 == 0 ? -20 : -14, C(255, 238, 160), Vg.Darken(Gold, 0.4f), 1);
                v.Ellipse(0, -1, 10.4f, 10.4f, C(255, 250, 226), Ink, 1.8f);
                v.Ellipse(0, -1, 7, 7, Gold);
                Plus(v.At(new Vector2(0, -1)), 5, White);
                break;
            case SkillArt.Barrier:
                for (var i = 0; i < 6; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 6) + (MathF.PI / 6));
                    Hex(v.At(new Vector2(c * 13, s * 13)), 7, Vg.Lighten(tint, 0.1f), 0.5f + (0.2f * MathF.Sin((t * 3) + i)));
                }

                Hex(v, 7.4f, C(200, 244, 255), 0.95f);
                break;
            case SkillArt.Guard:
                Shield(v.At(new Vector2(0, 0), 0, 1.04f), tint);
                break;
            case SkillArt.Rage:
                for (var i = -1; i <= 1; i++)
                    Craft.Flame(v, i * 9, 16 - (MathF.Abs(i) * 2), 9, 27 - (MathF.Abs(i) * 6), t, i * 2);
                Fist(v.At(new Vector2(0, 5), 0, 0.72f), C(240, 128, 100));
                break;
            case SkillArt.Focus:
                for (var i = 0; i < 3; i++)
                    v.Arc(0, 0, 9 + (i * 4), 9 + (i * 4), (t * (1.2f - (i * 0.3f))) + i, (t * (1.2f - (i * 0.3f))) + i + 4.2f, Vg.WithAlpha(Vg.Lighten(tint, 0.3f + (i * 0.1f)), 1 - (i * 0.22f)), 2.6f - (i * 0.4f));
                v.Circle(0, 0, 6.4f, Vg.Lighten(tint, 0.2f), Ink, 1.7f);
                v.Circle(-1.6f, -2, 2.4f, White);
                break;
            case SkillArt.Grit:
                HeartIn(v, 0, 2, 15, C(240, 84, 84));
                v.Outline(new Vector2[] { new(-13, 1), new(-6, 1), new(-3, -7), new(2, 9), new(5, 1), new(13, 1) }, Ink, 5, false);
                v.Outline(new Vector2[] { new(-13, 1), new(-6, 1), new(-3, -7), new(2, 9), new(5, 1), new(13, 1) }, White, 2.4f, false);
                break;
            case SkillArt.Turret:
                Turret(v, t);
                break;
            case SkillArt.Beast:
                if (tint == C(236, 104, 96))
                {
                    // Tres zarpazos.
                    for (var i = -1; i <= 1; i++)
                    {
                        var c = v.At(new Vector2(i * 9, 0), 0.5f);
                        c.Fan(Vector2.Zero, new Vector2[] { new(0, -19), new(4, -4), new(1, 19), new(-4, 4) }, i == 0 ? C(255, 210, 190) : C(250, 140, 120), Ink, 1.8f);
                        c.Line(0, -13, 0, 10, White, 1.6f);
                    }
                }
                else
                {
                    Beast(v.At(new Vector2(0, 3), 0, 0.95f), C(110, 176, 240), t);
                }

                break;
            case SkillArt.Phoenix:
                Phoenix(v.At(new Vector2(0, 2)), t);
                break;
            case SkillArt.Dragon:
                Dragon(v.At(new Vector2(0, -1), 0, 0.96f), tint == Of(Element.Fire) ? C(214, 76, 66) : C(104, 110, 214), t);
                break;
            case SkillArt.Blink:
                for (var i = 0; i < 3; i++)
                    v.Ellipse(0, 11, 7 + (i * 5), 2.4f + (i * 1.6f), 0, Vg.WithAlpha(Vg.Lighten(tint, 0.3f), 1 - (i * 0.25f)), 2);
                for (var i = 0; i < 3; i++)
                    v.Line(-8 + (i * 8), 7 - (i % 2 * 2), -8 + (i * 8), -14 + (i % 2 * 5), Vg.WithAlpha(White, 0.5f), 2.4f);
                Wing(v.At(new Vector2(1, -2), 0, 0.92f), C(214, 240, 255));
                break;
            case SkillArt.Clover:
                Clover(v, t);
                break;
            default:
                Coin(v.At(new Vector2(-2, 1)), 0);
                Star(v.At(new Vector2(11, -11)), 4.4f, White);
                break;
        }
    }

    // ---------------- Órdenes ----------------

    public static void Potion(Vg v, uint liquid, float t)
    {
        v.Fan(new Vector2(0, 6), new Vector2[] { new(-4, -10), new(4, -10), new(4, -4), new(11, 3), new(12, 10), new(7, 16), new(-7, 16), new(-12, 10), new(-11, 3), new(-4, -4) }, C(226, 240, 250, 220), Ink, 2);
        var w = MathF.Sin(t * 2.4f);
        v.Fan(new Vector2(0, 8), new Vector2[] { new(-10.4f, 4 + w), new(0, 3), new(10.4f, 4 - w), new(10.6f, 10), new(6.4f, 14.4f), new(-6.4f, 14.4f), new(-10.6f, 10) }, liquid);
        v.Ellipse(-5, 7, 2, 4, Vg.WithAlpha(White, 0.65f));
        v.Circle(3, 9, 1.6f, Vg.WithAlpha(White, 0.6f));
        v.Circle(0, 6 + (w * 1.4f), 1.2f, Vg.WithAlpha(White, 0.6f));
        Craft.Block(v, -5, -17, 5, -9, 2, C(196, 140, 96), 1.7f);
    }

    /// <summary>Icono de una orden: atacar, defender, poción o éter.</summary>
    public static void Order(ImDrawListPtr dl, Vector2 min, float size, Command c, float t, bool on = true)
    {
        var tint = c switch { Command.Attack => C(236, 104, 96), Command.Defend => C(98, 156, 236), Command.Potion => C(126, 208, 112), _ => C(120, 130, 240) };
        Tile(dl, min, size, on ? tint : C(128, 124, 136), C(176, 184, 204), on);
        var v = new Vg(dl, min + new Vector2(size / 2), size / 44);
        switch (c)
        {
            case Command.Attack:
                Sword(v.At(new Vector2(-1, 1), 0.72f, 0.92f), Steel);
                break;
            case Command.Defend:
                Shield(v, C(108, 164, 240));
                break;
            case Command.Potion:
                Potion(v.At(Vector2.Zero, 0, 0.92f), C(240, 90, 110), t);
                break;
            default:
                Potion(v.At(Vector2.Zero, 0, 0.92f), C(94, 140, 250), t);
                break;
        }

        if (!on)
            Craft.Round(new Vg(dl, min, size / 44), 1, 1, 43, 43, 9, C(62, 56, 70, 130));
    }

    /// <summary>Emblema pequeño de un elemento, para debilidades y resistencias.</summary>
    public static void Gem(ImDrawListPtr dl, Vector2 center, float size, Element e, float t)
    {
        var v = new Vg(dl, center, size / 40);
        v.Circle(0, 0, 18.6f, Vg.Darken(Of(e), 0.5f), Ink, 2);
        v = v.At(Vector2.Zero, 0, 0.78f);
        switch (e)
        {
            case Element.Fire: Craft.Flame(v, 0, 16, 13, 32, t); break;
            case Element.Ice: Crystal(v, 8, 17, Of(e)); break;
            case Element.Bolt: Bolt(v, Of(e)); break;
            case Element.Wind: Swirl(v, Of(e), t * 0.5f, 14); break;
            case Element.Holy: Star(v, 14, Of(e)); break;
        }
    }
}
