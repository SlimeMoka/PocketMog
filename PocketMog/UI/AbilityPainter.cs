using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los dibujos de las habilidades de combate y de los estados: iconos con su marco y las piezas que vuelan en los efectos.</summary>
internal static partial class AbilityPainter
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
                    Ray(v.At(new Vector2(-5, 10), -1.5f + (i * 0.5f)), 3, -5, -14 - (i % 2 * 5), i % 2 == 0 ? Gold : C(255, 232, 150));
                v.Soft(-5, 9, 12, 8, White, 0.8f);
                var ham = v.At(new Vector2(2, 2), 0.7f + (MathF.Sin(t * 2.4f) * 0.05f));
                Craft.Round(ham, -2.4f, -4, 2.4f, 17, 1.4f, C(166, 104, 70), Ink, 1.7f);
                ham.Line(-1, -2, -1, 15, C(222, 164, 116), 1);
                for (var i = 0; i < 3; i++)
                    ham.Line(-2, 11.6f + (i * 2), 2, 10 + (i * 2), C(112, 62, 48), 1.1f);
                Craft.Block(ham, -9.4f, -15, 9.4f, -4, 2, C(150, 158, 186), 1.7f);
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    Craft.Block(ham, MathF.Min(s * 8, s * 13), -16.6f, MathF.Max(s * 8, s * 13), -2.4f, 1.8f, C(176, 184, 210), 1.7f);
                    ham.Line(s * 7.2f, -14, s * 7.2f, -5, C(104, 110, 140), 1);
                }

                Craft.Round(ham, -3.4f, -15.8f, 3.4f, -3.2f, 1, Gold, Ink, 1.4f);
                ham.Circle(0, -9.5f, 2.3f, C(236, 88, 96), Ink, 1);
                ham.Circle(-0.7f, -10.2f, 0.7f, White);
                ham.Line(-12, -14.6f, -9, -14.6f, White, 1.2f);
                ham.Line(-6.6f, -13.4f, -4.4f, -13.4f, White, 1.2f);
                ham.Line(9, -14.6f, 11.4f, -14.6f, White, 1.2f);
                break;
            case SkillArt.Bash:
                Shield(v.At(new Vector2(-4, 1), -0.2f, 0.94f), tint);
                for (var i = 0; i < 3; i++)
                    Ray(v.At(new Vector2(12, -2), 0.7f + (i * 0.85f)), 2.6f, -3, -12.6f, C(255, 226, 120));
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
                v.Soft(0, 0, 23, 23, C(255, 180, 70), 0.6f);
                for (var i = 0; i < 12; i++)
                    Ray(v.At(Vector2.Zero, (i * MathF.Tau / 12) + (t * 0.5f)), 3.4f, -8, -19.6f + (i % 2 * 5), i % 2 == 0 ? C(246, 110, 54) : Gold);
                v.Circle(0, 0, 10.6f, C(255, 150, 60), Ink, 1.6f);
                v.Soft(0, 0, 9.6f, 9.6f, C(255, 240, 150), 1, 0.2f);
                v.Soft(-1, -1.4f, 5.4f, 5, White, 1, 0.3f);
                Sweep(v, 0, 0, 8.4f, 8.4f, 0.4f, 2.2f, 1.6f, C(255, 206, 110), false);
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
                for (var i = 0; i < 2; i++)
                {
                    var a = (i * MathF.PI) - (t * 0.8f);
                    var c = Vg.Lighten(tint, i * 0.24f);
                    Sweep(v, 0, 0, 14.6f, 14.6f, a, a + 2.6f, 6, c, true, 0.8f);
                    var (s, co) = MathF.SinCos(a + 2.6f);
                    var tip = v.At(new Vector2(co, s) * 14.6f, a + 2.6f + MathF.PI);
                    tip.Fan(new Vector2(0, -1), P(-5.4f, 2, 0, 0.6f, 5.4f, 2, 0, -7), c, Ink, 1.4f);
                    tip.Tri(-4, 1, 0, 0, 0, -5.4f, Vg.Lighten(c, 0.5f));
                }

                HeartIn(v, 0, 1, 8 + (MathF.Sin(t * 4) * 0.5f), C(240, 76, 100));
                break;
            case SkillArt.Smoke:
                Smoke(v, C(150, 140, 176), t);
                break;
            case SkillArt.Shadow:
                v.Circle(1, 0, 15.4f, C(70, 48, 108), Ink, 1.8f);
                v.Soft(6, -5, 11, 10, C(150, 104, 214), 0.75f);
                for (var i = 0; i < 4; i++)
                    Sweep(v, 1, 0, 13 - (i * 2.6f), 13 - (i * 2.6f), (i * 1.7f) + (t * 0.6f), (i * 1.7f) + (t * 0.6f) + 2, 2.4f, C(116, 78, 176, 220), false);
                foreach (var (x, y) in stackalloc[] { (10f, -8f), (-9f, -8f), (11f, 6f) })
                    Star(v.At(new Vector2(x, y), 0.2f), 1.8f, C(226, 196, 255));
                Sword(v.At(new Vector2(-1, 2), 0.76f, 0.84f), C(176, 140, 236));
                break;
            case SkillArt.Song:
                foreach (var (x, y, k) in new[] { (-3f, 2f, 1f), (11f, -8f, 0.56f) })
                {
                    var n = v.At(new Vector2(x, y + (MathF.Sin((t * 2.4f) + x) * 1.2f)), 0.08f, k);
                    var note = C(255, 214, 112);
                    foreach (var (sx, top, foot) in stackalloc[] { (-5.4f, -10f, 10f), (8.6f, -13f, 7f) })
                    {
                        Craft.Round(n, sx - 1.5f, top, sx + 1.5f, foot, 0.8f, note, Ink, 1.6f);
                        n.Line(sx - 0.6f, top + 4, sx - 0.6f, foot - 1, C(255, 250, 220), 0.8f);
                    }

                    n.Poly(P(-7, -13, 10.2f, -17.4f, 10.2f, -10.4f, -7, -6), note, Ink, 1.7f);
                    n.Poly(P(-6.2f, -12.2f, 9.4f, -16.2f, 9.4f, -14.4f, -6.2f, -10.4f), C(255, 250, 220));
                    n.Line(-6, -7.2f, 9.4f, -11.2f, C(206, 140, 60), 0.9f);
                    foreach (var (hx, hy) in stackalloc[] { (-9f, 10.4f), (5f, 7.4f) })
                    {
                        var e = n.At(new Vector2(hx, hy), -0.36f);
                        e.Ellipse(0, 0, 5.8f, 4.4f, C(255, 196, 92), Ink, 1.7f);
                        e.Soft(-1.8f, -1.6f, 2.6f, 1.5f, White, 0.95f);
                        e.Stroke(-3.6f, 2, 0, 3.8f, 3.8f, 1.6f, C(255, 236, 170), 0.8f);
                    }
                }

                break;
            case SkillArt.Card:
                Card(v.At(new Vector2(-8, 2), -0.4f, 0.9f), C(98, 120, 214), 2);
                Card(v.At(new Vector2(8, 2), 0.4f, 0.9f), C(214, 98, 130), 1);
                Card(v.At(new Vector2(0, -1), 0, 1.04f), C(92, 74, 160), 0);
                break;
            case SkillArt.Heal:
                v.Soft(0, 1, 22, 21, C(255, 170, 190), 0.4f);
                HeartIn(v, 0, 2, 15 + (MathF.Sin(t * 3) * 0.5f), C(250, 110, 140));
                Plus(v.At(new Vector2(0, 1)), 6.6f, White);
                break;
            case SkillArt.Regen:
                v.Fan(new Vector2(0, 16), S(-11, 17.6f, -7, 13.4f, 0, 12, 7, 13.4f, 11, 17.6f, 0, 19), C(150, 100, 70), Ink, 1.5f);
                foreach (var (x, y) in stackalloc[] { (-5f, 15.6f), (2f, 14.6f), (6f, 16.4f) })
                    v.Circle(x, y, 0.9f, C(196, 146, 104));
                v.Stroke(0, 14, -2, 6, 0, -4, Ink, 4.6f, 0.8f);
                v.Stroke(0, 14, -2, 6, 0, -4, C(98, 170, 88), 2.6f, 0.8f);
                v.Stroke(-0.7f, 13, -2.4f, 6, -0.6f, -3, C(190, 232, 150), 0.8f);
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    var c = s < 0 ? C(112, 196, 96) : C(146, 220, 112);
                    var sway = MathF.Sin(t * 2) * 0.8f;
                    v.Fan(new Vector2(s * 9, -1), S(s * 0.4f, 4, s * 5, -4, s * 12, -7.4f + sway, s * 18, -6.4f + sway, s * 16, 0.6f + sway, s * 9, 5), c, Ink, 1.5f);
                    v.Stroke(s * 1.4f, 3.6f, s * 8, -0.4f, s * 16, -4.8f + sway, C(70, 142, 72), 1.1f, 0.3f);
                    for (var i = 0; i < 3; i++)
                    {
                        v.Stroke(s * (5 + (i * 3.4f)), 1.4f - (i * 1.7f), s * (6.4f + (i * 3.4f)), -1.4f - (i * 1.4f), s * (8 + (i * 3.2f)), -3.8f - (i * 0.8f), C(70, 142, 72, 170), 0.7f);
                        v.Stroke(s * (5 + (i * 3.4f)), 1.4f - (i * 1.7f), s * (7.4f + (i * 3.2f)), 1.8f - (i * 1.4f), s * (9.4f + (i * 2.8f)), 2.8f - (i * 1.4f), C(70, 142, 72, 170), 0.7f);
                    }

                    v.Stroke(s * 5, -2.4f, s * 9, -5.6f, s * 15, -6 + sway, C(222, 250, 190), 1.1f);
                }

                v.Circle(9, -1.6f, 1.5f, C(206, 240, 255), C(90, 160, 200), 0.6f);
                v.Circle(8.6f, -2.1f, 0.5f, White);
                Star(v.At(new Vector2(0, -13)), 5, C(255, 246, 170));
                break;
            case SkillArt.Bless:
                v.Soft(0, -1, 23, 23, C(255, 240, 170), 0.6f);
                for (var i = 0; i < 16; i++)
                    Ray(v.At(new Vector2(0, -1), i * MathF.PI / 8), i % 2 == 0 ? 2.6f : 1.5f, -8, i % 4 == 0 ? -20 : i % 2 == 0 ? -16 : -13, C(255, 226, 130));
                v.Circle(0, -1, 10.6f, C(255, 250, 226), Ink, 1.7f);
                v.Arc(0, -1, 9.2f, 9.2f, 0, MathF.Tau, C(232, 176, 88), 0.9f);
                for (var i = 0; i < 12; i++)
                    v.Circle(MathF.Cos(i * MathF.PI / 6) * 9.2f, -1 + (MathF.Sin(i * MathF.PI / 6) * 9.2f), 0.7f, C(214, 146, 66));
                v.Circle(0, -1, 7.6f, Gold, C(176, 116, 48), 1.1f);
                v.Soft(-2, -4, 5, 3.6f, C(255, 252, 220), 0.9f);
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
                {
                    var a = (t * (1.2f - (i * 0.3f))) + (i * 1.4f);
                    var c = Vg.WithAlpha(Vg.Lighten(tint, 0.24f + (i * 0.1f)), 1 - (i * 0.16f));
                    Sweep(v, 0, 0, 9.4f + (i * 3.8f), 9.4f + (i * 3.8f), a, a + 3.9f, 3 - (i * 0.4f), c, false, 0.7f);
                    var (s, co) = MathF.SinCos(a + 3.7f);
                    v.Soft(co * (9.4f + (i * 3.8f)), s * (9.4f + (i * 3.8f)), 2.8f, 2.8f, White, 0.95f, 0.2f);
                }

                v.Soft(0, 0, 13, 13, tint, 0.55f);
                v.Circle(0, 0, 6.4f, Vg.Lighten(tint, 0.2f), Ink, 1.6f);
                v.Soft(1, 1.6f, 4.6f, 4, C(255, 255, 230), 0.8f);
                v.Soft(-1.8f, -2.4f, 2.8f, 2.2f, White, 1, 0.2f);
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
                        c.Fan(Vector2.Zero, S(0.6f, -20, 3.4f, -9, 4.4f, 0, 2.4f, 10, -0.6f, 20, -3, 9, -3.8f, 0, -1.8f, -10), i == 0 ? C(255, 190, 164) : C(250, 130, 110), Ink, 1.7f);
                        c.Soft(1.6f, 3, 2.4f, 10, C(206, 60, 70), 0.5f);
                        c.Stroke(0, -16, -2.4f, -2, -0.6f, 13, White, 1.8f);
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
