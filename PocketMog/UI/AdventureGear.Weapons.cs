using System;
using System.Numerics;
using PocketMog.Pet;
using M = PocketMog.UI.MogPainter;

namespace PocketMog.UI;

/// <summary>
/// Armas de aventura. Cada una se dibuja con el origen en la mano que la sujeta y hacia arriba, así sigue al brazo;
/// la mano se vuelve a dibujar encima para que se vea que la agarra.
/// </summary>
public static partial class AdventureGear
{
    private static readonly uint Leather = Vg.Col(110, 72, 48);
    private static readonly uint Edge = Vg.Col(246, 249, 255);

    /// <summary>El arma que se ve: la que lleva puesta o, con una básica, la propia de su especialización o su rol.</summary>
    private static string WeaponId(Role role, string? spec, string? weapon)
    {
        if (weapon is not (null or "sword" or "staff" or "axe" or "bow" or "rod"))
            return weapon;
        return spec switch
        {
            "warrior" => "greataxe",
            "astrologian" => "globe",
            "monk" => "wraps",
            "ninja" => "daggers",
            "machinist" => "gun",
            "blackmage" => "flamerod",
            "summoner" => "tome",
            _ => role switch { Role.Tank => "sword", Role.Healer => "staff", Role.Melee => "axe", Role.Ranged => "bow", _ => "rod" },
        };
    }

    private static string Family(string id) => id.IndexOf('_') is var i and > 0 ? id[..i] : id;

    /// <summary>Lo que lleva en las manos, con el moogle en su postura. swing va de 0 a 1 durante un golpe.</summary>
    public static void Weapon(Vg v, Role role, string? spec, MogPose pose, MogLook look, string? weapon, Rarity rarity, float time, float swing = 0)
    {
        var id = WeaponId(role, spec, weapon);
        var family = Family(id);
        var line = look.Fur == "fur_shadow" ? Vg.Col(40, 32, 48) : M.Line;

        // Mismo salto, balanceo y aplastado que el cuerpo.
        M.Place(ref v, look, pose);
        var (left, right, rad) = M.HandsOf(look, pose);
        var k = rad / 6;
        if (bare)
        {
            // En el icono las dos piezas van juntas: dagas cruzadas, puños a la par y la espada tras el escudo.
            (left, right) = family switch
            {
                "daggers" => (new Vector2(4.6f, 8) * k, new Vector2(-4.6f, 8) * k),
                "wraps" => (new Vector2(-10, 0) * k, new Vector2(10, 0) * k),
                _ => (new Vector2(-7, 3) * k, new Vector2(3, 14) * k),
            };
        }

        var hit = swing is > 0 and < 1 ? MathF.Sin(swing * MathF.Tau) * -0.55f : 0;

        switch (family)
        {
            case "daggers":
                foreach (var (hand, side) in new[] { (left, -1), (right, 1) })
                {
                    var w = v.At(hand, side * (0.62f + (hit * 0.7f)), k);
                    Glow(w, rarity, 0, -12, 7, 13);
                    Dagger(w, id, side, Trim(rarity, Vg.Col(214, 84, 78)), line, time);
                    Hold(v, look, hand, rad, time);
                    Sparkle(w, rarity, 0, -12, 8, 11, time + side);
                }

                return;

            case "wraps":
                foreach (var (hand, side) in new[] { (left, -1), (right, 1) })
                {
                    var w = v.At(hand, 0, k);
                    Glow(w, rarity, 0, 0, 11, 11);
                    Hold(v, look, hand - new Vector2(0, 1.6f * k), rad * 1.06f, time);
                    Wraps(w, id, side, Trim(rarity, Vg.Col(226, 92, 72)), line, time);
                    Sparkle(w, rarity, 0, -1, 10, 9, time + side);
                }

                return;

            case "globe":
            {
                var w = v.At(right + new Vector2(5 * k, (-17 + (MathF.Sin(time * 2) * 1.4f)) * k), hit * 0.4f, k);
                Glow(w, rarity, 0, 0, 15, 15);
                Globe(w, id, Trim(rarity, Gold), line, time);
                Sparkle(w, rarity, 0, 0, 14, 12, time);
                return;
            }

            case "gun":
            {
                var w = v.At(right, -0.12f + (MathF.Abs(hit) * -0.35f), k);
                Glow(w, rarity, 9, -5, 16, 10);
                Gun(w, id, Trim(rarity, Vg.Col(250, 190, 80)), line, time);
                Hold(v, look, right, rad, time);
                Sparkle(w, rarity, 10, -5, 14, 9, time);
                return;
            }

            case "tome":
            {
                var w = v.At(right + new Vector2(3 * k, -8 * k), 0.1f + (hit * 0.3f), k);
                Glow(w, rarity, 0, -2, 16, 13);
                Tome(w, id, Trim(rarity, Gold), line, time);
                Hold(v, look, right + new Vector2(0, 1), rad * 0.94f, time);
                Sparkle(w, rarity, 0, -4, 14, 11, time);
                return;
            }

            case "bow":
            {
                var w = v.At(right + new Vector2(2 * k, -1), 0.12f + (hit * 0.3f), k);
                Glow(w, rarity, 2, 0, 10, 24);
                Bow(w, id, Trim(rarity, Vg.Col(226, 92, 78)), line, time);
                Hold(v, look, right, rad, time);
                Sparkle(w, rarity, 2, 0, 9, 20, time);
                return;
            }

            default:
            {
                if (family == "sword")
                {
                    var sh = v.At(left + new Vector2(-2 * k, 0), -0.06f, k);
                    Glow(sh, rarity, 0, 0, 14, 15);
                    Shield(sh, id, Trim(rarity, Gold), line, time);
                }

                var heavy = family == "greataxe";
                var w = v.At(right, (heavy ? 0.5f : 0.42f) + (hit * 1.3f), k * (heavy ? 1.12f : 1));
                Glow(w, rarity, 0, -26, 12, 16);
                switch (family)
                {
                    case "sword": Sword(w, id, Trim(rarity, Gold), line, time); break;
                    case "staff": Staff(w, id, Trim(rarity, Vg.Col(120, 230, 170)), line, time); break;
                    case "axe": Axe(w, id, Trim(rarity, Vg.Col(222, 84, 70)), line); break;
                    case "greataxe": GreatAxe(w, id, Trim(rarity, Vg.Col(222, 84, 70)), line, time); break;
                    case "flamerod": FlameRod(w, id, Trim(rarity, Gold), line, time); break;
                    default: Rod(w, id, Trim(rarity, Vg.Col(196, 150, 250)), line, time); break;
                }

                Hold(v, look, right, rad, time);
                Sparkle(w, rarity, 0, -24, 12, 14, time);
                return;
            }
        }
    }

    private static void Glow(Vg w, Rarity r, float x, float y, float rx, float ry)
    {
        if (r == Rarity.Common)
            return;
        var col = Trim(r, 0);
        w.Ellipse(x, y, rx * 1.25f, ry * 1.2f, Vg.WithAlpha(col, r == Rarity.Epic ? 0.15f : 0.1f));
        w.Ellipse(x, y, rx * 0.9f, ry * 0.9f, Vg.WithAlpha(col, r == Rarity.Epic ? 0.2f : 0.13f));
    }

    // ---------------- Piezas comunes ----------------

    /// <summary>Mango o vara, con su brillo a un lado.</summary>
    private static void Shaft(Vg w, float y0, float y1, float thick, uint col, uint line)
    {
        w.Line(0, y0, 0, y1, line, thick + 2.2f);
        w.Line(0, y0 - 0.8f, 0, y1 + 0.8f, Vg.Darken(col, 0.16f), thick);
        w.Line(-thick * 0.2f, y0 - 1, -thick * 0.2f, y1 + 1, Vg.Lighten(col, 0.22f), thick * 0.4f);
    }

    private static void Bend(Vg w, Vector2 a, Vector2 c, Vector2 b, float thick, uint col, uint line)
    {
        w.Curve(a.X, a.Y, c.X, c.Y, b.X, b.Y, line, thick + 2.2f);
        w.Curve(a.X, a.Y, c.X, c.Y, b.X, b.Y, Vg.Darken(col, 0.14f), thick);
        w.Curve(a.X - (thick * 0.2f), a.Y, c.X - (thick * 0.2f), c.Y, b.X - (thick * 0.2f), b.Y, Vg.Lighten(col, 0.24f), thick * 0.36f);
    }

    /// <summary>Vueltas de cuero en el mango.</summary>
    private static void Grip(Vg w, float y0, float y1, float half, uint col, uint line)
    {
        w.Rect(-half, y1, half, y0, col, line, 1);
        for (var y = y0 - 1.6f; y > y1 + 1; y -= 2.6f)
            w.Line(-half + 0.4f, y, half - 0.4f, y - 1.4f, Vg.Darken(col, 0.36f), 1);
    }

    private static void Ferrule(Vg w, float y, float half, uint col, uint line)
    {
        w.Rect(-half, y - 1.5f, half, y + 1.5f, col, line, 1);
        w.Line(-half + 0.8f, y - 0.5f, half * 0.3f, y - 0.5f, Vg.Lighten(col, 0.6f), 0.9f);
    }

    /// <summary>Orbe brillante con su halo.</summary>
    private static void Orb(Vg w, float x, float y, float r, uint col, uint line, float time)
    {
        w.Circle(x, y, r * (1.55f + (0.12f * MathF.Sin(time * 3))), Vg.WithAlpha(col, 0.25f));
        w.Circle(x, y, r, Vg.Darken(col, 0.2f), line, 1.2f);
        w.Circle(x - (r * 0.1f), y - (r * 0.1f), r * 0.8f, col);
        w.Arc(x, y, r * 0.62f, r * 0.62f, 0.5f, 2.2f, Vg.Lighten(col, 0.4f), 1.1f);
        w.Ellipse(x - (r * 0.34f), y - (r * 0.4f), r * 0.3f, r * 0.22f, Shine);
    }

    /// <summary>Cristal alargado con sus caras.</summary>
    private static void Crystal(Vg w, float x, float y, float wide, float tall, uint col, uint line)
    {
        w.Poly(new Vector2[] { new(x, y - tall), new(x + wide, y - (tall * 0.4f)), new(x + (wide * 0.8f), y + (tall * 0.5f)), new(x, y + tall), new(x - (wide * 0.8f), y + (tall * 0.5f)), new(x - wide, y - (tall * 0.4f)) }, Vg.Darken(col, 0.18f), line, 1.2f);
        w.Poly(new Vector2[] { new(x, y - (tall * 0.88f)), new(x, y + (tall * 0.86f)), new(x - (wide * 0.66f), y + (tall * 0.42f)), new(x - (wide * 0.8f), y - (tall * 0.36f)) }, col);
        w.Poly(new Vector2[] { new(x - (wide * 0.1f), y - (tall * 0.8f)), new(x - (wide * 0.2f), y + (tall * 0.1f)), new(x - (wide * 0.7f), y - (tall * 0.3f)) }, Vg.Lighten(col, 0.6f));
        w.Line(x, y - (tall * 0.86f), x, y + (tall * 0.84f), Vg.Lighten(col, 0.35f), 0.8f);
    }

    /// <summary>Llama de tres lenguas que se mueve.</summary>
    private static void Fire(Vg w, float x, float y, float r, uint outer, uint mid, uint core, float time)
    {
        var f = 0.92f + (0.1f * MathF.Sin(time * 9));
        var s = MathF.Sin(time * 6) * r * 0.16f;
        void Tongue(float k, uint col)
        {
            M.Horn(w, new Vector2(x - (r * k), y), new Vector2(x - (r * 1.3f * k), y - (r * 1.1f * k)), new Vector2(x + s, y - (r * 2.5f * k * f)), new Vector2(x + (r * 1.3f * k), y - (r * 1.1f * k)), new Vector2(x + (r * k), y), col);
            w.Ellipse(x, y, r * k, r * 0.72f * k, col);
        }

        w.Circle(x, y - (r * 0.7f), r * 2 * f, Vg.WithAlpha(outer, 0.2f));
        Tongue(1, outer);
        M.Horn(w, new Vector2(x - r, y), new Vector2(x - (r * 1.6f), y - (r * 0.6f)), new Vector2(x - (r * 1.2f) + s, y - (r * 1.6f * f)), new Vector2(x - (r * 0.7f), y - (r * 0.8f)), new Vector2(x - (r * 0.2f), y - (r * 0.4f)), outer);
        M.Horn(w, new Vector2(x + r, y), new Vector2(x + (r * 1.6f), y - (r * 0.5f)), new Vector2(x + (r * 1.1f) + s, y - (r * 1.4f * f)), new Vector2(x + (r * 0.7f), y - (r * 0.7f)), new Vector2(x + (r * 0.2f), y - (r * 0.4f)), outer);
        Tongue(0.68f, mid);
        Tongue(0.36f, core);
    }

    // ---------------- Espada y escudo ----------------

    private static void Sword(Vg w, string id, uint trim, uint line, float time)
    {
        var (wide, len) = id switch { "sword_kite" => (4.4f, 37f), "sword_moogle" => (3.4f, 38f), _ => (3.2f, 36f) };
        var steel = id == "sword_moogle" ? Vg.Col(206, 232, 255) : Vg.Col(206, 213, 228);
        if (id == "sword_moogle")
            w.Ellipse(0, -22, 7, 18, Vg.Col(170, 220, 255, 70));
        Shaft(w, 9, -4, 2.6f, Leather, line);
        Grip(w, 7, -5, 2, Leather, line);
        w.Circle(0, 9, 2.8f, trim, line, 1.1f);
        w.Circle(-0.7f, 8.3f, 0.9f, Shine);

        var neck = id == "sword_kite" ? wide * 0.8f : wide;
        w.Poly(new Vector2[] { new(-neck, -6), new(-wide, -len + 9), new(0, -len), new(wide, -len + 9), new(neck, -6) }, Vg.Darken(steel, 0.2f), line, 1.5f);
        w.Poly(new Vector2[] { new(-neck + 0.6f, -6), new(-wide + 0.7f, -len + 9.4f), new(0, -len + 1.4f), new(0, -6) }, Edge);
        w.Line(0, -8, 0, -len + 9, Vg.Darken(steel, 0.38f), 1.2f);
        w.Line(wide * 0.6f, -9, wide * 0.6f, -len + 11, Vg.Lighten(steel, 0.3f), 0.8f);
        if (id == "sword_moogle")
        {
            foreach (var y in new[] { -13f, -19f, -25f })
                w.Heart(0, y, 1.5f, Vg.Col(255, 150, 186));
        }

        // Guarda.
        var guard = id == "sword_moogle" ? Vg.Col(170, 124, 214) : trim;
        foreach (var s in new[] { -1, 1 })
            M.Horn(w, new Vector2(0, -8), new Vector2(s * 6, -8), new Vector2(s * (id == "sword_round" ? 8.4f : 9.4f), id == "sword_round" ? -11 : -4), new Vector2(s * 5, -3.4f), new Vector2(0, -3.6f), guard, line, 1.2f);
        Gem(w, 0, -5.8f, 2.5f, id == "sword_moogle" ? Vg.Col(236, 84, 90) : Vg.Col(90, 190, 240), line);
        if (id == "sword_moogle")
            M.Fuzz(w, 0, 10, 2.8f, 2.8f, 10, 1, time * 0.2f, Vg.Col(230, 68, 60), line, 1);
    }

    private static void Shield(Vg w, string id, uint trim, uint line, float time)
    {
        switch (id)
        {
            case "sword_kite":
            {
                var red = Vg.Col(212, 70, 68);
                var pts = new Vector2[] { new(-10, -11), new(-5, -12.6f), new(0, -14.6f), new(5, -12.6f), new(10, -11), new(10.6f, -3), new(7.4f, 6), new(0, 15), new(-7.4f, 6), new(-10.6f, -3) };
                M.Solid(w, new Vector2(0, -1), pts, trim, Vg.Darken(trim, 0.26f), line, 1.6f, 0.94f);
                var inner = new Vector2[pts.Length];
                for (var i = 0; i < pts.Length; i++)
                    inner[i] = (pts[i] * 0.8f) + new Vector2(0, -0.2f);
                M.Solid(w, new Vector2(0, -1), inner, red, Vg.Darken(red, 0.2f), line, 1, 0.9f);
                w.Line(0, -10.6f, 0, 10.6f, Snow, 3);
                w.Line(-7.8f, -3.4f, 7.8f, -3.4f, Snow, 3);
                w.Circle(0, -3.4f, 3.2f, trim, line, 1);
                Gem(w, 0, -3.4f, 1.9f, Vg.Col(90, 190, 240), line);
                w.Curve(-7, -8, -7.6f, -2, -5.4f, 3.4f, Vg.WithAlpha(Shine, 0.5f), 1.4f);
                break;
            }

            case "sword_round":
            {
                w.Circle(0, 0, 12.6f, Vg.Darken(Steel, 0.2f), line, 1.6f);
                w.Circle(-0.4f, -0.5f, 11.4f, Steel);
                w.Circle(0, 0, 9.8f, Vg.Darken(Wood, 0.1f), line, 1);
                foreach (var x in new[] { -6.4f, -2.2f, 2.2f, 6.4f })
                {
                    var h = MathF.Sqrt((9.4f * 9.4f) - (x * x));
                    w.Line(x, -h, x, h, Vg.Darken(Wood, 0.36f), 1);
                    w.Curve(x + 1.6f, -h * 0.6f, x + 2.6f, 0, x + 1.4f, h * 0.5f, Vg.Lighten(Wood, 0.24f), 0.9f);
                }

                for (var i = 0; i < 8; i++)
                {
                    var (sin, cos) = MathF.SinCos((i * MathF.Tau / 8) + 0.39f);
                    w.Circle(cos * 11.1f, sin * 11.1f, 1, Edge, line, 0.7f);
                }

                w.Circle(0, 0, 4.4f, Vg.Darken(trim, 0.2f), line, 1.2f);
                w.Circle(-0.4f, -0.5f, 3.3f, trim);
                w.Circle(-1.4f, -1.6f, 1, Shine);
                break;
            }

            case "sword_moogle":
            {
                // Escudo con cara de moogle: orejitas, nariz roja y su pompón.
                foreach (var s in new[] { -1, 1 })
                {
                    M.Horn(w, new Vector2(s * 9, 0), new Vector2(s * 14, -6), new Vector2(s * 18, -3), new Vector2(s * 14, 2), new Vector2(s * 9, 6), Vg.Col(160, 116, 204), line, 1.2f);
                    M.Horn(w, new Vector2(s * 3, -8.6f), new Vector2(s * 5, -14), new Vector2(s * 9.6f, -16), new Vector2(s * 10.4f, -10), new Vector2(s * 9.6f, -5), Snow, line, 1.3f);
                    M.Horn(w, new Vector2(s * 5, -9), new Vector2(s * 6.2f, -12), new Vector2(s * 8.8f, -13.8f), new Vector2(s * 9, -9.6f), new Vector2(s * 8.4f, -7), Vg.Col(250, 180, 194));
                }

                w.Line(0, -10, 0, -16, line, 1.6f);
                M.Fuzz(w, 0, -17.4f, 2.9f, 2.9f, 10, 1, time * 0.2f, Vg.Col(230, 68, 60), line, 1);
                w.Ellipse(0, 1, 11.6f, 12, Vg.Darken(trim, 0.2f), line, 1.6f);
                w.Ellipse(-0.3f, 0.6f, 10.6f, 11, trim);
                w.Ellipse(0, 1, 9, 9.4f, Vg.Col(226, 222, 226), line, 1);
                w.Ellipse(-0.4f, 0.4f, 8, 8.4f, Snow);
                foreach (var s in new[] { -1, 1 })
                {
                    w.Ellipse(s * 3.4f, -0.6f, 1.2f, 1.7f, line);
                    w.Circle((s * 3.4f) - 0.4f, -1.2f, 0.5f, Shine);
                    w.Ellipse(s * 5.6f, 3.2f, 1.6f, 1, Vg.Col(250, 170, 180, 170));
                    w.Arc(s * 1.3f, 5, 1.3f, 1.2f, 0, MathF.PI, line, 1);
                }

                w.Ellipse(0, 2.6f, 2.2f, 1.8f, Vg.Col(222, 84, 78), line, 0.9f);
                w.Circle(-0.7f, 2, 0.6f, Shine);
                break;
            }

            default:
            {
                var blue = Vg.Col(92, 128, 206);
                var pts = new Vector2[] { new(-10.6f, -10), new(-5, -11), new(0, -13), new(5, -11), new(10.6f, -10), new(11, -1), new(7.6f, 7.4f), new(0, 13), new(-7.6f, 7.4f), new(-11, -1) };
                M.Solid(w, new Vector2(0, -0.5f), pts, trim, Vg.Darken(trim, 0.26f), line, 1.6f, 0.94f);
                var inner = new Vector2[pts.Length];
                for (var i = 0; i < pts.Length; i++)
                    inner[i] = pts[i] * 0.8f;
                M.Solid(w, new Vector2(0, -0.5f), inner, blue, Vg.Darken(blue, 0.22f), line, 1, 0.9f);
                w.Star(0, -0.6f, 6.6f, line);
                w.Star(0, -0.6f, 5.4f, trim);
                w.Star(-0.3f, -1, 3, Vg.Lighten(trim, 0.55f));
                w.Curve(-7.2f, -7, -7.6f, -1, -5, 4, Vg.WithAlpha(Shine, 0.5f), 1.4f);
                break;
            }
        }
    }

    // ---------------- Bastones y varas ----------------

    private static void Staff(Vg w, string id, uint trim, uint line, float time)
    {
        var pale = Vg.Col(240, 232, 214);
        Shaft(w, 15, -28, 2.8f, id is "staff" or "staff_flower" ? Wood : pale, line);
        Ferrule(w, 13.6f, 2.4f, Gold, line);
        Ferrule(w, -7, 2.6f, id == "staff_flower" ? Vg.Col(120, 186, 96) : Gold, line);
        switch (id)
        {
            case "staff_flower":
            {
                // Enredadera con hojas que sube hasta una flor abierta.
                for (var i = 0; i < 4; i++)
                {
                    var (y, s) = (-10f - (i * 4.4f), i % 2 == 0 ? 1 : -1);
                    w.Curve(-s * 2.2f, y + 2.6f, 0, y + 1.6f, s * 2.2f, y - 1, Vg.Col(94, 160, 82), 1.5f);
                    M.Feather(w, new Vector2(s * 2, y - 1), new Vector2(s * 8.4f, y - 4.4f), 2.3f, i % 2 == 0 ? Vg.Col(126, 192, 98) : Vg.Col(104, 172, 86), line, 0.9f, Vg.Col(70, 132, 66));
                }

                foreach (var s in new[] { -1, 1 })
                    M.Feather(w, new Vector2(s * 1, -28), new Vector2(s * 10, -26), 3, Vg.Col(114, 182, 90), line, 1, Vg.Col(70, 132, 66));
                M.Blossom(w, 0, -33, 9.4f, Vg.Col(255, 168, 204), Vg.Col(255, 214, 96), line, MathF.Sin(time) * 0.1f);
                w.Circle(0, -33, 1.3f, trim);
                break;
            }

            case "staff_ring":
            {
                w.Arc(0, -36, 9, 9, 0, MathF.Tau, line, 5);
                w.Arc(0, -36, 9, 9, 0, MathF.Tau, Vg.Darken(Gold, 0.18f), 3);
                w.Arc(-0.4f, -36.5f, 9, 9, 2.6f, 5.4f, Vg.Col(255, 244, 200), 1.2f);
                foreach (var a in new[] { 0f, MathF.PI, -MathF.PI / 2 })
                {
                    var (sin, cos) = MathF.SinCos(a);
                    w.Circle(cos * 9, -36 + (sin * 9), 2, Edge, line, 0.9f);
                }

                var y = -36 + (MathF.Sin(time * 2.4f) * 1);
                w.Circle(0, y, 6.6f, Vg.WithAlpha(trim, 0.24f));
                Gem(w, 0, y, 4.6f, trim, line);
                var f = MathF.Sin(time * 2) * 1.6f;
                M.Horn(w, new Vector2(-1.6f, -26), new Vector2(-9, -22), new Vector2(-8 + f, -10), new Vector2(-5, -18), new Vector2(-1, -23), Vg.Col(120, 184, 244), line, 1);
                M.Horn(w, new Vector2(1.6f, -26), new Vector2(8, -22), new Vector2(7 + f, -13), new Vector2(4.6f, -18), new Vector2(1, -23), Vg.Col(148, 204, 250), line, 1);
                w.Circle(0, -25.4f, 2.4f, Gold, line, 1);
                break;
            }

            case "staff_moon":
            {
                w.Arc(0, -36, 7.4f, 7.4f, 0.75f, 5.1f, line, 6.6f);
                w.Arc(0, -36, 7.4f, 7.4f, 0.75f, 5.1f, Vg.Darken(Gold, 0.12f), 4.6f);
                w.Arc(-0.6f, -36.4f, 7.6f, 7.6f, 2.2f, 4.6f, Vg.Col(255, 244, 200), 1.4f);
                w.Star(3.4f, -36.6f, 4.8f, line, time * 0.5f);
                w.Star(3.4f, -36.6f, 3.8f, trim, time * 0.5f);
                var s = MathF.Sin(time * 2.6f) * 1.4f;
                w.Line(6.6f, -30.4f, 7.6f + s, -23, Vg.Darken(Gold, 0.3f), 1.1f);
                M.Jingle(w, 7.6f + s, -20.8f, 2.8f, line);
                w.Circle(0, -27.6f, 2.4f, Edge, line, 1);
                break;
            }

            default:
            {
                // Bastón de sanador: dos brotes que abrazan un orbe verde.
                foreach (var s in new[] { -1, 1 })
                    Bend(w, new Vector2(0, -25), new Vector2(s * 11, -29), new Vector2(s * 6, -42), 2.4f, Wood, line);
                Orb(w, 0, -35.4f, 5.8f, trim, line, time);
                M.Feather(w, new Vector2(1, -24), new Vector2(9, -21), 2.3f, Vg.Col(126, 192, 98), line, 0.9f, Vg.Col(70, 132, 66));
                M.Feather(w, new Vector2(-1, -22), new Vector2(-8, -18), 2.1f, Vg.Col(104, 172, 86), line, 0.9f, Vg.Col(70, 132, 66));
                break;
            }
        }
    }

    private static void Rod(Vg w, string id, uint trim, uint line, float time)
    {
        var dark = Vg.Col(112, 82, 138);
        if (id == "rod_twisted")
        {
            for (var i = 0; i < 2; i++)
            {
                var s = i == 0 ? 1 : -1;
                Bend(w, new Vector2(0, 14), new Vector2(s * 5, 4), new Vector2(0, -6), 2.2f, i == 0 ? Wood : Vg.Darken(Wood, 0.14f), line);
                Bend(w, new Vector2(0, -6), new Vector2(-s * 5, -15), new Vector2(s * 1.4f, -24), 2.2f, i == 0 ? Wood : Vg.Darken(Wood, 0.14f), line);
            }

            foreach (var s in new[] { -1, 1 })
                Bend(w, new Vector2(0, -23), new Vector2(s * 9.6f, -25), new Vector2(s * 5.6f, -37), 2.1f, Wood, line);
            Fire(w, 0, -30, 4.6f, Vg.Col(240, 100, 50), Vg.Col(255, 176, 66), Vg.Col(255, 240, 170), time);
            w.Circle(0, -22.6f, 2, trim, line, 1);
            return;
        }

        Shaft(w, 14, -26, 2.6f, dark, line);
        Ferrule(w, 12.6f, 2.4f, Gold, line);
        Ferrule(w, -8, 2.5f, Gold, line);
        switch (id)
        {
            case "rod_crystal":
            {
                foreach (var s in new[] { -1, 1 })
                    M.Horn(w, new Vector2(s * 1, -23), new Vector2(s * 9, -25), new Vector2(s * 6.6f, -33), new Vector2(s * 5, -28), new Vector2(0, -26.6f), Gold, line, 1.1f);
                var y = -37 + (MathF.Sin(time * 2.2f) * 1.4f);
                w.Circle(0, y, 10, Vg.WithAlpha(trim, 0.22f));
                Crystal(w, 0, y, 4.8f, 8.6f, trim, line);
                foreach (var s in new[] { -1, 1 })
                    Crystal(w, s * 8.4f, y + 2 + (MathF.Sin((time * 2.6f) + s) * 1.2f), 1.7f, 3.4f, Vg.Lighten(trim, 0.25f), line);
                break;
            }

            case "rod_moon":
            {
                w.Arc(0, -34.6f, 7.4f, 7.4f, -0.2f, MathF.PI + 0.2f, line, 6.4f);
                w.Arc(0, -34.6f, 7.4f, 7.4f, -0.2f, MathF.PI + 0.2f, Vg.Col(244, 226, 150), 4.4f);
                w.Arc(-0.4f, -35, 7.6f, 7.6f, 1.6f, 3.1f, Vg.Col(255, 252, 226), 1.4f);
                var y = -38.4f + (MathF.Sin(time * 2.4f) * 1);
                w.Circle(0, y, 7, Vg.WithAlpha(trim, 0.22f));
                w.Star(0, y, 6.4f, line, time * 0.4f);
                w.Star(0, y, 5.2f, trim, time * 0.4f);
                w.Star(-0.3f, y - 0.4f, 2.6f, Shine, time * 0.4f);
                break;
            }

            default:
            {
                foreach (var s in new[] { -1, 1 })
                    M.Horn(w, new Vector2(0, -23), new Vector2(s * 8, -23), new Vector2(s * 10, -31), new Vector2(s * 5, -27), new Vector2(0, -27.4f), Gold, line, 1.1f);
                w.Circle(0, -33.6f, 9.4f, Vg.WithAlpha(trim, 0.2f));
                w.Star(0, -33.6f, 9, line, MathF.Sin(time) * 0.12f);
                w.Star(0, -33.6f, 7.5f, trim, MathF.Sin(time) * 0.12f);
                w.Star(-0.4f, -34.2f, 4.2f, Vg.Lighten(trim, 0.6f), MathF.Sin(time) * 0.12f);
                for (var i = 0; i < 3; i++)
                    w.Star(MathF.Cos((time * 1.4f) + (i * 2.1f)) * 11, -33.6f + (MathF.Sin((time * 1.4f) + (i * 2.1f)) * 8), 1.8f, Vg.Col(255, 240, 160), time);
                break;
            }
        }
    }

    private static void FlameRod(Vg w, string id, uint trim, uint line, float time)
    {
        var col = id switch { "flamerod_ice" => Vg.Col(126, 160, 200), "flamerod_thunder" => Vg.Col(120, 92, 66), _ => Vg.Col(84, 64, 98) };
        Shaft(w, 14, -25, 2.8f, col, line);
        Ferrule(w, 12.6f, 2.5f, trim, line);
        Ferrule(w, -8, 2.6f, trim, line);
        switch (id)
        {
            case "flamerod_ice":
            {
                var ice = Vg.Col(150, 220, 255);
                w.Circle(0, -34, 12, Vg.WithAlpha(ice, 0.22f));
                foreach (var s in new[] { -1, 1 })
                    M.Horn(w, new Vector2(0, -25), new Vector2(s * 6, -27), new Vector2(s * 9.4f, -37), new Vector2(s * 3, -33), new Vector2(0, -30), Vg.Darken(ice, 0.08f), line, 1.1f);
                Crystal(w, 0, -35, 4.6f, 10, ice, line);
                for (var i = 0; i < 4; i++)
                {
                    var (sin, cos) = MathF.SinCos((time * 1.2f) + (i * MathF.Tau / 4));
                    w.Poly(new Vector2[] { new((cos * 11) - 1.2f, -34 + (sin * 8)), new(cos * 11, -36.2f + (sin * 8)), new((cos * 11) + 1.2f, -34 + (sin * 8)), new(cos * 11, -31.8f + (sin * 8)) }, Vg.Col(232, 248, 255), Vg.Col(110, 170, 220), 0.7f);
                }

                break;
            }

            case "flamerod_thunder":
            {
                var bolt = Vg.Col(255, 222, 84);
                var flick = 0.18f + (0.12f * MathF.Abs(MathF.Sin(time * 7)));
                w.Circle(0, -34, 12, Vg.WithAlpha(bolt, flick));
                foreach (var s in new[] { -1, 1 })
                    M.Horn(w, new Vector2(0, -23), new Vector2(s * 9, -24), new Vector2(s * 9.4f, -36), new Vector2(s * 6, -28), new Vector2(0, -26.6f), trim, line, 1.1f);
                // Rayo en dos piezas, para que cada una sea convexa.
                w.Poly(new Vector2[] { new(3.6f, -46), new(-5, -34), new(0.6f, -33.4f) }, bolt, line, 1.6f);
                w.Poly(new Vector2[] { new(-0.8f, -36.6f), new(5.4f, -36), new(-3, -24.4f) }, bolt, line, 1.6f);
                w.Poly(new Vector2[] { new(3, -44.6f), new(-4, -34.6f), new(0.4f, -34.2f) }, bolt);
                w.Poly(new Vector2[] { new(-0.6f, -35.9f), new(4.4f, -35.4f), new(-2.2f, -26.2f) }, bolt);
                w.Line(2, -43, -2, -36.4f, Vg.Col(255, 250, 214), 1.2f);
                for (var i = 0; i < 3; i++)
                {
                    var a = (MathF.Floor(time * 5) * 1.7f) + (i * 2.1f);
                    var (sin, cos) = MathF.SinCos(a);
                    w.Line(cos * 8, -34 + (sin * 8), cos * 10, -36 + (sin * 11), Vg.Col(255, 244, 180), 1.1f);
                    w.Line(cos * 10, -36 + (sin * 11), cos * 13, -34 + (sin * 12), Vg.Col(255, 244, 180), 1.1f);
                }

                break;
            }

            case "flamerod_dark":
                foreach (var s in new[] { -1, 1 })
                    M.Horn(w, new Vector2(0, -23), new Vector2(s * 11, -23), new Vector2(s * 8, -37), new Vector2(s * 6, -28), new Vector2(0, -27), Vg.Col(70, 56, 84), line, 1.2f);
                Fire(w, 0, -31, 5.4f, Vg.Col(124, 62, 178), Vg.Col(186, 110, 240), Vg.Col(244, 206, 255), time);
                w.Circle(0, -32, 2.6f, Vg.Col(40, 22, 56));
                w.Circle(-0.7f, -32.7f, 0.8f, Vg.Col(255, 220, 255));
                break;

            default:
                foreach (var s in new[] { -1, 1 })
                    M.Horn(w, new Vector2(0, -23), new Vector2(s * 9, -23), new Vector2(s * 7.6f, -33), new Vector2(s * 5, -28), new Vector2(0, -27), trim, line, 1.1f);
                Fire(w, 0, -30.6f, 5.4f, Vg.Col(240, 100, 50), Vg.Col(255, 172, 62), Vg.Col(255, 240, 170), time);
                for (var i = 0; i < 3; i++)
                {
                    var k = ((time * 0.8f) + (i * 0.33f)) % 1;
                    w.Circle(MathF.Sin((i * 2.4f) + (time * 2)) * 5, -40 - (k * 9), 1.1f * (1 - k), Vg.Col(255, 190, 90, (int)(255 * (1 - k))));
                }

                break;
        }
    }

    // ---------------- Hachas ----------------

    /// <summary>Hoja de hacha hacia un lado: cuerpo de metal, filo claro y su sombra.</summary>
    private static void Blade(Vg w, int side, float y, float reach, float half, uint steel, uint line, float droop = 0)
    {
        var pts = new Vector2[15];
        pts[0] = new Vector2(side * 1, y - 3.4f);
        pts[1] = new Vector2(side * reach * 0.4f, y - 3.8f);
        for (var i = 0; i < 11; i++)
            pts[2 + i] = M.Quad(new Vector2(side * reach * 0.72f, y - half), new Vector2(side * reach * 1.3f, y + (droop * 0.4f)), new Vector2(side * reach * 0.66f, y + half + droop), i / 10f);
        pts[13] = new Vector2(side * reach * 0.4f, y + 3.6f);
        pts[14] = new Vector2(side * 1, y + 3.4f);
        w.Fan(new Vector2(side * reach * 0.5f, y), pts, steel, line, 1.6f);
        Span<Vector2> edge = stackalloc Vector2[9];
        for (var i = 0; i < 9; i++)
            edge[i] = pts[3 + i] - new Vector2(side * 1.3f, 0);
        w.Outline(edge, Edge, 2.2f, false);
        for (var i = 0; i < 9; i++)
            edge[i] -= new Vector2(side * 2, 0);
        w.Outline(edge, Vg.Darken(steel, 0.26f), 0.9f, false);
    }

    private static void Axe(Vg w, string id, uint trim, uint line)
    {
        Shaft(w, 12, -33, 3, id == "axe_wood" ? Vg.Lighten(Wood, 0.14f) : Wood, line);
        Grip(w, 9, -5, 2.3f, id == "axe_wood" ? Snow : Leather, line);
        Ferrule(w, 11.4f, 2.5f, Steel, line);
        switch (id)
        {
            case "axe_double":
                Blade(w, -1, -26, 11.6f, 9, Steel, line);
                Blade(w, 1, -26, 11.6f, 9, Steel, line);
                M.Horn(w, new Vector2(-2, -32), new Vector2(-2, -36), new Vector2(0, -41), new Vector2(2, -36), new Vector2(2, -32), Edge, line, 1.2f);
                w.Rect(-2.8f, -30.6f, 2.8f, -21.4f, Vg.Darken(Steel, 0.2f), line, 1.1f);
                Gem(w, 0, -26, 2.7f, trim, line);
                break;
            case "axe_wood":
                Blade(w, 1, -27, 12, 7.6f, Vg.Col(214, 96, 82), line);
                w.Poly(new Vector2[] { new(-6, -30.4f), new(1, -31), new(1, -23.4f), new(-6, -24) }, Vg.Darken(Steel, 0.12f), line, 1.2f);
                w.Line(-5, -29, -5, -25.4f, Edge, 1);
                w.Line(2.4f, -27, 6, -27, trim, 1.6f);
                M.Feather(w, new Vector2(1, -20), new Vector2(7, -14), 2, Vg.Col(126, 192, 98), line, 0.9f, Vg.Col(70, 132, 66));
                w.Line(-2, -19.6f, 2, -20.6f, Vg.Col(226, 190, 130), 2);
                break;
            case "axe_bearded":
                Blade(w, 1, -28, 12.6f, 6.6f, Vg.Col(176, 186, 206), line, 8);
                M.Horn(w, new Vector2(-1.4f, -31), new Vector2(-6, -31), new Vector2(-9, -27), new Vector2(-5, -27), new Vector2(-1.4f, -25), Vg.Darken(Steel, 0.14f), line, 1.2f);
                w.Rect(-2.8f, -31.6f, 2.8f, -24.4f, trim, line, 1.1f);
                w.Arc(6.4f, -26.6f, 2, 2, 0.6f, 5.4f, Vg.Darken(Steel, 0.42f), 1);
                w.Arc(6, -22, 1.4f, 1.4f, 2.4f, 7.4f, Vg.Darken(Steel, 0.42f), 1);
                break;
            default:
                Blade(w, 1, -27, 12, 8.4f, Steel, line);
                M.Horn(w, new Vector2(-1.4f, -30), new Vector2(-5, -29), new Vector2(-8.6f, -26), new Vector2(-5, -25.4f), new Vector2(-1.4f, -24), Vg.Darken(Steel, 0.16f), line, 1.2f);
                w.Rect(-2.6f, -31.4f, 2.6f, -22.8f, Vg.Darken(Steel, 0.2f), line, 1.1f);
                w.Circle(0, -27, 1.8f, trim, line, 0.9f);
                break;
        }
    }

    private static void GreatAxe(Vg w, string id, uint trim, uint line, float time)
    {
        var dark = id == "greataxe_rune";
        Shaft(w, 15, -34, 3.4f, dark ? Vg.Col(84, 78, 104) : Vg.Darken(Wood, 0.12f), line);
        Grip(w, 11, -6, 2.6f, dark ? Vg.Col(60, 50, 78) : Leather, line);
        M.Horn(w, new Vector2(-2.4f, 13), new Vector2(-2, 17), new Vector2(0, 20), new Vector2(2, 17), new Vector2(2.4f, 13), Steel, line, 1.1f);
        switch (id)
        {
            case "greataxe_double":
                Blade(w, -1, -27, 14.4f, 11.4f, Steel, line);
                Blade(w, 1, -27, 14.4f, 11.4f, Steel, line);
                foreach (var s in new[] { -1, 1 })
                {
                    w.Arc(s * 6.4f, -27, 2.4f, 3.4f, 0, MathF.Tau, Vg.Darken(Steel, 0.4f), 1);
                    w.Circle(s * 6.4f, -27, 1, Vg.Darken(Steel, 0.4f));
                }

                M.Horn(w, new Vector2(-2.4f, -34), new Vector2(-2.4f, -38), new Vector2(0, -43), new Vector2(2.4f, -38), new Vector2(2.4f, -34), Edge, line, 1.2f);
                w.Rect(-3.2f, -33, 3.2f, -21, trim, line, 1.2f);
                Gem(w, 0, -27, 2.8f, Gold, line);
                break;
            case "greataxe_crescent":
            {
                // Hoja de media luna.
                w.Arc(3, -28, 12, 12, -1.9f, 1.75f, line, 8.6f);
                w.Arc(3, -28, 12, 12, -1.86f, 1.71f, Vg.Darken(Steel, 0.06f), 6.4f);
                w.Arc(3, -28, 14, 14, -1.6f, 1.45f, Edge, 1.8f);
                w.Arc(3, -28, 10.4f, 10.4f, -1.6f, 1.45f, Vg.Darken(Steel, 0.3f), 1);
                foreach (var y in new[] { -33.4f, -22.6f })
                {
                    w.Line(0, y, 12, y + (y < -28 ? -1.6f : 1.6f), line, 4.4f);
                    w.Line(0, y, 12, y + (y < -28 ? -1.6f : 1.6f), Vg.Darken(Steel, 0.2f), 2.4f);
                }

                w.Rect(-3, -36, 3, -20, trim, line, 1.2f);
                w.Line(-1.6f, -34, -1.6f, -22, Vg.Lighten(trim, 0.5f), 1);
                w.Circle(0, -28, 2.2f, Gold, line, 1);
                break;
            }

            case "greataxe_rune":
            {
                var steel = Vg.Col(98, 94, 126);
                Blade(w, 1, -27, 16, 12, steel, line, 3);
                Blade(w, -1, -28, 9, 6, steel, line);
                var rune = Trim(Rarity.Common, trim);
                var a = 0.55f + (0.45f * MathF.Sin(time * 2.6f));
                foreach (var (x, y) in new[] { (5f, -30f), (8.4f, -25f), (5f, -21f) })
                {
                    w.Circle(x, y, 3.2f, Vg.WithAlpha(rune, 0.2f * a));
                    w.Line(x, y - 2.2f, x, y + 2.2f, Vg.WithAlpha(Vg.Lighten(rune, 0.4f), 0.4f + (0.6f * a)), 1.2f);
                    w.Line(x - 1.6f, y - 0.4f, x, y - 2.2f, Vg.WithAlpha(Vg.Lighten(rune, 0.4f), 0.4f + (0.6f * a)), 1.2f);
                    w.Line(x + 1.6f, y + 0.4f, x, y + 2.2f, Vg.WithAlpha(Vg.Lighten(rune, 0.4f), 0.4f + (0.6f * a)), 1.2f);
                }

                w.Rect(-3, -34, 3, -21, Vg.Col(70, 62, 92), line, 1.2f);
                Gem(w, 0, -27.6f, 2.9f, rune, line);
                break;
            }

            default:
                Blade(w, 1, -27, 15.4f, 11.6f, Steel, line, 1);
                M.Horn(w, new Vector2(-1.6f, -31), new Vector2(-7, -31), new Vector2(-12, -27), new Vector2(-7, -26), new Vector2(-1.6f, -23), Vg.Darken(Steel, 0.16f), line, 1.3f);
                w.Rect(-3.2f, -33, 3.2f, -21, Vg.Darken(Steel, 0.24f), line, 1.2f);
                foreach (var y in new[] { -30.6f, -23.4f })
                    w.Circle(0, y, 1.1f, Edge, line, 0.7f);
                Gem(w, 0, -27, 2.6f, trim, line);
                break;
        }
    }

    // ---------------- Arcos ----------------

    private static void Bow(Vg w, string id, uint trim, uint line, float time)
    {
        var tall = id == "bow_long" ? 27f : 22f;
        var wood = id switch { "bow_recurve" => Vg.Col(176, 92, 66), "bow_long" => Vg.Col(206, 164, 108), "bow_leaf" => Vg.Col(140, 104, 66), _ => Wood };

        // Cuerda, flecha y palas.
        w.Line(-5, -tall, -5, tall, Vg.Col(244, 240, 228), 1.1f);
        if (id is "bow_recurve" or "bow")
        {
            w.Line(-10, 0, 20, 0, line, 2.6f);
            w.Line(-10, 0, 20, 0, Vg.Col(226, 190, 130), 1.4f);
            M.Horn(w, new Vector2(18, -3), new Vector2(20, -2), new Vector2(26, 0), new Vector2(20, 2), new Vector2(18, 3), Steel, line, 1.1f);
            foreach (var s in new[] { -1, 1 })
                w.Poly(new Vector2[] { new(-11, 0), new(-14, s * 3.2f), new(-8, s * 3.2f), new(-5, 0) }, trim, line, 0.9f);
        }

        foreach (var s in new[] { -1, 1 })
        {
            if (id == "bow_recurve")
            {
                Bend(w, new Vector2(3, s * 3), new Vector2(9, s * 12), new Vector2(-3, s * 18), 3.2f, wood, line);
                Bend(w, new Vector2(-3, s * 18), new Vector2(-7, s * 20), new Vector2(-2, s * (tall + 2)), 2.4f, wood, line);
            }
            else
            {
                Bend(w, new Vector2(3, s * 2), new Vector2(7.4f, s * tall * 0.6f), new Vector2(-5, s * tall), 3.2f, wood, line);
            }

            w.Circle(id == "bow_recurve" ? -2 : -5, s * (tall + (id == "bow_recurve" ? 2 : 0)), 1.8f, id == "bow_leaf" ? Vg.Col(126, 192, 98) : Gold, line, 0.9f);
            foreach (var t in new[] { 0.42f, 0.56f })
            {
                var p = id == "bow_recurve" ? M.Quad(new Vector2(3, s * 3), new Vector2(9, s * 12), new Vector2(-3, s * 18), t) : M.Quad(new Vector2(3, s * 2), new Vector2(7.4f, s * tall * 0.6f), new Vector2(-5, s * tall), t);
                w.Line(p.X - 2, p.Y - (s * 0.6f), p.X + 2, p.Y + (s * 0.4f), id == "bow_leaf" ? Vg.Col(94, 160, 82) : trim, 1.6f);
            }
        }

        if (id == "bow_long")
        {
            var f = MathF.Sin(time * 2) * 1.4f;
            foreach (var (x, y, dx, dy, c) in new[] { (-5f, -26f, -9f, 11f, Snow), (-5f, -26f, -3f, 14f, trim), (-5f, 26f, -9f, 10f, trim) })
                M.Feather(w, new Vector2(x, y), new Vector2(x + dx + f, y + dy), 2.3f, c, line, 0.9f, Vg.Darken(c, 0.3f));
        }

        if (id == "bow_leaf")
        {
            foreach (var (x, y, dx, dy) in new[] { (4f, -9f, 7f, -4f), (2f, -16f, 7f, -5f), (4f, 9f, 7f, 3f), (1f, 17f, 6f, 5f), (-3f, -21f, -6f, -4f) })
                M.Feather(w, new Vector2(x, y), new Vector2(x + dx, y + dy), 2.3f, y < 0 ? Vg.Col(126, 192, 98) : Vg.Col(104, 172, 86), line, 0.9f, Vg.Col(70, 132, 66));
            M.Blossom(w, 4.6f, -12.4f, 4, Snow, Vg.Col(255, 212, 90), line, 0.3f);
            M.Blossom(w, 4, 13, 3.4f, trim, Vg.Col(255, 212, 90), line);
        }

        w.Rect(1, -5, 5, 5, Leather, line, 1.1f);
    }

    // ---------------- Dagas y puños ----------------

    private static void Dagger(Vg w, string id, int side, uint trim, uint line, float time)
    {
        Shaft(w, 7, -4, 2.4f, Vg.Col(84, 66, 92), line);
        switch (id)
        {
            case "daggers_kunai":
                w.Arc(0, 9.4f, 2.4f, 2.4f, 0, MathF.Tau, line, 2.8f);
                w.Arc(0, 9.4f, 2.4f, 2.4f, 0, MathF.Tau, Steel, 1.3f);
                Grip(w, 6, -5, 1.9f, trim, line);
                w.Poly(new Vector2[] { new(0, -5), new(4.6f, -10.4f), new(0, -24), new(-4.6f, -10.4f) }, Vg.Darken(Steel, 0.32f), line, 1.4f);
                w.Poly(new Vector2[] { new(0, -6), new(0, -22.4f), new(-3.7f, -10.4f) }, Vg.Lighten(Steel, 0.4f));
                break;
            case "daggers_curved":
                M.Horn(w, new Vector2(-2.6f, -6), new Vector2(-3, -17), new Vector2(side * 10, -24), new Vector2(side * 5 + 2, -14), new Vector2(2.6f, -6), Steel, line, 1.4f);
                w.Curve(-side * 1.2f, -8, -side * 0.6f, -16, side * 7.4f, -22, Edge, 1.5f);
                M.Horn(w, new Vector2(-1, -4), new Vector2(-side * 6, -5), new Vector2(-side * 7, -9), new Vector2(-side * 6, -2), new Vector2(1, -3), trim, line, 1.1f);
                w.Ellipse(0, -5, 4, 1.9f, trim, line, 1.1f);
                w.Circle(0, 7.6f, 2, trim, line, 1);
                break;
            case "daggers_crystal":
            {
                var ice = Vg.Col(150, 214, 255);
                w.Ellipse(0, -14, 6, 11, Vg.WithAlpha(ice, 0.24f + (0.1f * MathF.Sin(time * 3))));
                Crystal(w, 0, -14, 3.4f, 9.6f, ice, line);
                foreach (var s in new[] { -1, 1 })
                    M.Horn(w, new Vector2(0, -7), new Vector2(s * 4, -8), new Vector2(s * 6.4f, -12), new Vector2(s * 4.6f, -5), new Vector2(0, -3.4f), trim, line, 1);
                w.Circle(0, 7.6f, 2, ice, line, 1);
                break;
            }

            default:
                w.Poly(new Vector2[] { new(-2.6f, -6), new(-2.9f, -16), new(0, -23), new(2.9f, -16), new(2.6f, -6) }, Vg.Darken(Steel, 0.18f), line, 1.4f);
                w.Poly(new Vector2[] { new(-2, -6), new(-2.2f, -16), new(0, -21.4f), new(0, -6) }, Edge);
                w.Line(0, -7, 0, -15, Vg.Darken(Steel, 0.4f), 1);
                w.Rect(-5, -7, 5, -4.4f, trim, line, 1.1f);
                w.Circle(0, 7.6f, 2.1f, trim, line, 1);
                break;
        }
    }

    private static void Wraps(Vg w, string id, int side, uint trim, uint line, float time)
    {
        var cloth = id switch { "wraps_tiger" => Vg.Col(246, 170, 82), "wraps_spirit" => Vg.Col(196, 220, 250), _ => Vg.Col(246, 236, 214) };
        if (id == "wraps_spirit")
        {
            Fire(w, 0, -1, 7, Vg.WithAlpha(Vg.Col(86, 160, 250), 0.7f), Vg.WithAlpha(Vg.Col(150, 208, 255), 0.8f), Vg.WithAlpha(Vg.Col(232, 246, 255), 0.8f), time + side);
        }

        // Cabo suelto de la venda y la vuelta que cubre media mano.
        var f = MathF.Sin((time * 3) + side) * 1.4f;
        w.Poly(new Vector2[] { new(side * 3, 4), new(side * 6, 3), new((side * 10.4f) + f, 11), new((side * 7.4f) + f, 13) }, Vg.Darken(cloth, 0.1f), line, 1.2f);
        w.Ellipse(0, 1.8f, 7.2f, 5.6f, Vg.Darken(cloth, 0.18f), line, 1.6f);
        w.Ellipse(-0.5f, 1.3f, 6, 4.5f, cloth);
        if (id == "wraps_tiger")
        {
            foreach (var (x, y, dx) in new[] { (-6f, 0f, 4f), (-5.4f, 3.4f, 4f), (6f, 1f, -4f), (5.2f, 4f, -4f) })
                w.Tri(x, y - 1, x, y + 1.2f, x + dx, y + 0.4f, Vg.Col(92, 56, 44));
            foreach (var x in new[] { -3f, 0f, 3f })
                M.Horn(w, new Vector2(x - 1.3f, -5), new Vector2(x - 1, -8), new Vector2(x, -10.4f), new Vector2(x + 1, -8), new Vector2(x + 1.3f, -5), Snow, line, 1);
        }
        else
        {
            foreach (var y in new[] { 0.6f, 3.2f })
                w.Curve(-5.6f, y - 0.6f, 0, y + 1.6f, 5.8f, y - 0.4f, Vg.Darken(cloth, 0.32f), 1);
        }

        switch (id)
        {
            case "wraps_iron":
                foreach (var x in new[] { -4.4f, -1.5f, 1.5f, 4.4f })
                {
                    w.Circle(x, -4.8f + (MathF.Abs(x) * 0.2f), 2.1f, Steel, line, 1);
                    w.Circle(x - 0.5f, -5.4f + (MathF.Abs(x) * 0.2f), 0.7f, Shine);
                }

                w.Curve(-6.2f, 3, 0, 6, 6.2f, 3, trim, 1.8f);
                break;
            case "wraps_tiger":
                w.Curve(-5, 5.4f, 0, 7.6f, 5, 5.4f, trim, 1.6f);
                break;
            case "wraps_spirit":
                w.Circle(0, 2.4f, 2.4f, Vg.Col(86, 160, 250), line, 1);
                w.Circle(-0.7f, 1.7f, 0.9f, Shine);
                break;
            default:
                w.Curve(-6.2f, 2, 0, 5, 6.2f, 2, trim, 2);
                break;
        }
    }

    // ---------------- Globos, armas de fuego y libros ----------------

    private static void Globe(Vg w, string id, uint trim, uint line, float time)
    {
        switch (id)
        {
            case "globe_cards":
                for (var i = -1; i <= 1; i++)
                {
                    var c = w.At(new Vector2(i * 7.4f, (MathF.Abs(i) * 2) + (MathF.Sin((time * 2) + i) * 1)), i * 0.3f);
                    c.Rect(-5, -8, 5, 8, Snow, line, 1.4f);
                    c.Rect(-3.8f, -6.8f, 3.8f, 6.8f, i switch { -1 => Vg.Col(96, 128, 210), 0 => Vg.Col(136, 88, 186), _ => Vg.Col(216, 96, 104) }, trim, 1);
                    if (i == 0)
                    {
                        c.Star(0, 0, 3.6f, Vg.Col(255, 240, 160), time * 0.5f);
                    }
                    else if (i < 0)
                    {
                        c.Circle(0, 0, 2.8f, Vg.Col(255, 244, 200));
                        c.Circle(1.2f, -0.6f, 2.3f, Vg.Col(96, 128, 210));
                    }
                    else
                    {
                        c.Circle(0, 0, 2.2f, Vg.Col(255, 220, 110));
                        for (var j = 0; j < 8; j++)
                        {
                            var (sin, cos) = MathF.SinCos(j * MathF.Tau / 8);
                            c.Line(cos * 2.8f, sin * 2.8f, cos * 3.9f, sin * 3.9f, Vg.Col(255, 220, 110), 1);
                        }
                    }

                    foreach (var y in new[] { -5.4f, 5.4f })
                        c.Circle(0, y, 0.7f, trim);
                }

                break;

            case "globe_planet":
            {
                var body = Vg.Col(236, 158, 108);
                w.Arc(0, 0, 14, 4.6f, MathF.PI, MathF.Tau, line, 4);
                w.Arc(0, 0, 14, 4.6f, MathF.PI, MathF.Tau, Vg.Darken(trim, 0.2f), 2.4f);
                w.Circle(0, 0, 8.4f, Vg.Darken(body, 0.22f), line, 1.5f);
                w.Circle(-0.7f, -0.8f, 7, body);
                w.Curve(-7, -3, 0, -1.4f, 7, -3.4f, Vg.Lighten(body, 0.36f), 1.9f);
                w.Curve(-6.4f, 3.6f, 0, 5.6f, 6.4f, 3.4f, Vg.Darken(body, 0.24f), 1.7f);
                w.Ellipse(-3, -4.4f, 2.4f, 1.4f, Vg.WithAlpha(Shine, 0.8f));
                w.Arc(0, 0, 14, 4.6f, 0, MathF.PI, line, 4);
                w.Arc(0, 0, 14, 4.6f, 0, MathF.PI, trim, 2.4f);
                for (var i = 0; i < 2; i++)
                {
                    var (sin, cos) = MathF.SinCos((time * 1.3f) + (i * MathF.PI));
                    w.Circle(cos * 13, (sin * 8) - 4, 2, i == 0 ? Vg.Col(226, 232, 246) : Vg.Col(166, 200, 250), line, 0.9f);
                }

                break;
            }

            case "globe_sun":
            {
                w.Circle(0, 0, 15, Vg.Col(255, 220, 110, 60));
                for (var i = 0; i < 12; i++)
                {
                    var (sin, cos) = MathF.SinCos((time * 0.5f) + (i * MathF.Tau / 12));
                    var (sl, cl) = MathF.SinCos((time * 0.5f) + (i * MathF.Tau / 12) - 0.2f);
                    var (sr, cr) = MathF.SinCos((time * 0.5f) + (i * MathF.Tau / 12) + 0.2f);
                    var r = i % 2 == 0 ? 14f : 11.4f;
                    w.Tri(cl * 7.6f, sl * 7.6f, cos * r, sin * r, cr * 7.6f, sr * 7.6f, i % 2 == 0 ? Vg.Col(255, 196, 70) : Vg.Col(250, 150, 60), line, 1);
                }

                w.Circle(0, 0, 8.4f, Vg.Darken(Gold, 0.14f), line, 1.4f);
                w.Circle(-0.6f, -0.7f, 7.2f, Vg.Col(255, 220, 112));
                foreach (var s in new[] { -1, 1 })
                {
                    w.Arc(s * 3, -0.6f, 1.6f, 1.4f, MathF.PI, MathF.Tau, line, 1.2f);
                    w.Ellipse(s * 4.6f, 1.8f, 1.5f, 0.9f, Vg.Col(250, 140, 90, 170));
                }

                w.Arc(0, 1.6f, 1.9f, 1.7f, 0.2f, MathF.PI - 0.2f, line, 1.1f);
                w.Circle(0, -5.4f, 1.3f, trim, line, 0.8f);
                break;
            }

            default:
            {
                // Globo celeste con constelaciones, aro inclinado y pie.
                var sky = Vg.Col(70, 98, 190);
                w.Line(0, 9, 0, 14, line, 4);
                w.Line(0, 9, 0, 14, trim, 2.2f);
                w.Circle(0, 0, 9.4f, Vg.Darken(sky, 0.24f), line, 1.5f);
                w.Circle(-0.7f, -0.8f, 8, sky);
                var stars = new Vector2[] { new(-4, -3), new(-0.6f, -5), new(2.6f, -1.6f), new(5, 2), new(0, 3.6f) };
                for (var i = 0; i + 1 < stars.Length; i++)
                    w.Line(stars[i].X, stars[i].Y, stars[i + 1].X, stars[i + 1].Y, Vg.Col(190, 210, 255, 170), 0.8f);
                for (var i = 0; i < stars.Length; i++)
                    w.Star(stars[i].X, stars[i].Y, 1.6f + (0.4f * MathF.Sin((time * 3) + i)), Vg.Col(255, 244, 180));
                w.Ellipse(-3.6f, -5.2f, 2.4f, 1.3f, Vg.WithAlpha(Shine, 0.6f));
                var r = w.At(Vector2.Zero, -0.4f);
                r.Arc(0, 0, 12.4f, 3.8f, 0, MathF.PI, line, 3.6f);
                r.Arc(0, 0, 12.4f, 3.8f, 0, MathF.PI, trim, 2);
                foreach (var s in new[] { -1, 1 })
                    r.Circle(s * 12, 0, 1.7f, trim, line, 0.9f);
                break;
            }
        }
    }

    private static void Gun(Vg w, string id, uint trim, uint line, float time)
    {
        var iron = Vg.Col(138, 146, 164);
        void Stock(float x, float len)
        {
            w.Poly(new Vector2[] { new(x - 3, -5), new(x + 4, -5), new(x + 2, len), new(x - 4.6f, len) }, Wood, line, 1.3f);
            w.Line(x - 1.4f, -3, x - 2.8f, len - 1.6f, Vg.Lighten(Wood, 0.3f), 1);
        }

        void Tube(float x0, float x1, float y, float half, uint col)
        {
            w.Rect(x0, y - half, x1, y + half, Vg.Darken(col, 0.2f), line, 1.4f);
            w.Rect(x0 + 0.7f, y - half + 0.6f, x1 - 0.7f, y + (half * 0.2f), col);
            w.Line(x0 + 1.4f, y - (half * 0.5f), x1 - 1.4f, y - (half * 0.5f), Vg.Lighten(col, 0.5f), 1);
        }

        switch (id)
        {
            case "gun_rifle":
                w.Poly(new Vector2[] { new(-15, -4.6f), new(2, -7), new(3, -1.6f), new(-14, 4.6f) }, Wood, line, 1.4f);
                w.Line(-13, -3, 0, -5, Vg.Lighten(Wood, 0.3f), 1.1f);
                w.Rect(-16.4f, -5, -14, 5, iron, line, 1.1f);
                Stock(0, 5);
                Tube(0, 14, -6, 2.6f, Wood);
                Tube(4, 28, -7.4f, 1.6f, iron);
                w.Rect(27, -9.8f, 29.6f, -5, trim, line, 1);
                Tube(1, 11, -12, 1.9f, Vg.Col(86, 92, 112));
                w.Circle(11, -12, 2.5f, Vg.Col(130, 214, 250), line, 1);
                w.Line(3.4f, -10, 3.4f, -8, line, 1.6f);
                w.Line(8.6f, -10, 8.6f, -8, line, 1.6f);
                w.Arc(3.6f, -2, 2.6f, 2.4f, 0, MathF.PI, line, 1.4f);
                break;

            case "gun_blaster":
            {
                var glow = Vg.Col(110, 230, 220);
                var a = 0.6f + (0.4f * MathF.Sin(time * 4));
                Stock(0, 6);
                w.Ellipse(5, -7, 9, 6.4f, Vg.Darken(Vg.Col(232, 104, 92), 0.2f), line, 1.5f);
                w.Ellipse(4.4f, -7.8f, 7.6f, 5, Vg.Col(232, 104, 92));
                w.Ellipse(1.6f, -10, 2.8f, 1.4f, Vg.WithAlpha(Shine, 0.75f));
                foreach (var (x, r) in new[] { (13f, 4.6f), (16.6f, 3.8f), (20f, 3f) })
                    w.Ellipse(x, -7, 1.6f, r, trim, line, 1.1f);
                w.Circle(23.4f, -7, 4.4f, Vg.WithAlpha(glow, 0.3f * a));
                w.Circle(23.4f, -7, 2.4f, glow, line, 1);
                w.Circle(5, -7, 3.2f, Vg.Darken(glow, 0.16f), line, 1.1f);
                w.Circle(5, -7, 2.1f, Vg.Mix(glow, Shine, 0.5f * a));
                M.Horn(w, new Vector2(-3, -10), new Vector2(-5, -13), new Vector2(-4, -17), new Vector2(0, -15), new Vector2(2, -12), trim, line, 1.1f);
                w.Arc(4, 0, 2.6f, 2.2f, 0, MathF.PI, line, 1.4f);
                break;
            }

            case "gun_cannon":
            {
                var brass = Vg.Col(214, 162, 84);
                Stock(0, 6);
                Tube(-6, 17, -8, 5.4f, Vg.Col(104, 110, 132));
                w.Ellipse(-6, -8, 3, 5.6f, brass, line, 1.3f);
                w.Circle(-9.4f, -8, 1.9f, brass, line, 1);
                foreach (var x in new[] { 1f, 9f })
                    w.Rect(x, -14.2f, x + 2.8f, -1.8f, brass, line, 1);
                w.Ellipse(18, -8, 3.4f, 7.4f, brass, line, 1.4f);
                w.Ellipse(18.8f, -8, 2, 5, Vg.Col(44, 36, 50));
                w.Curve(5, -14, 6, -18, 8 + MathF.Sin(time * 4), -18, Vg.Col(226, 200, 150), 1.4f);
                w.Star(8 + MathF.Sin(time * 4), -18, 2.4f + (0.6f * MathF.Sin(time * 11)), trim, time * 3);
                for (var i = 0; i < 3; i++)
                {
                    var k = ((time * 0.5f) + (i / 3f)) % 1;
                    w.Circle(22 + (k * 7), -9 - (k * 9), 1.6f + (k * 2.4f), Vg.Col(236, 236, 240, (int)(120 * (1 - k))));
                }

                break;
            }

            default:
                Stock(0, 7);
                Tube(-3, 18, -7, 2.3f, iron);
                w.Rect(-4, -9.8f, 7, -3.4f, Vg.Darken(Wood, 0.1f), line, 1.3f);
                w.Line(-2.6f, -8.4f, 5.6f, -8.4f, Vg.Lighten(Wood, 0.3f), 1);
                w.Rect(16, -10, 18.8f, -4, trim, line, 1);
                w.Circle(2, -6.4f, 2.1f, trim, line, 1);
                w.Circle(1.5f, -7, 0.7f, Shine);
                M.Horn(w, new Vector2(-4, -9), new Vector2(-6, -11), new Vector2(-7, -14), new Vector2(-3, -13), new Vector2(-1, -9.6f), iron, line, 1.1f);
                w.Arc(5, -1.6f, 2.6f, 2.4f, 0, MathF.PI, line, 1.4f);
                break;
        }
    }

    private static void Tome(Vg w, string id, uint trim, uint line, float time)
    {
        if (id == "tome_scroll")
        {
            // Pergamino abierto con letras que brillan.
            var paper = Vg.Col(250, 236, 200);
            M.Solid(w, new Vector2(0, -1), new Vector2[] { new(-10, -11), new(10, -11), new(9.4f, 0), new(10, 10), new(-10, 10), new(-9.4f, 0) }, paper, Vg.Darken(paper, 0.16f), line, 1.4f, 0.93f);
            var a = 0.6f + (0.4f * MathF.Sin(time * 3));
            for (var i = 0; i < 4; i++)
            {
                var y = -6.4f + (i * 3.6f);
                w.Line(-6.4f, y, i % 2 == 0 ? 6.4f : 3.4f, y, Vg.WithAlpha(Vg.Col(98, 150, 230), a), 1.5f);
            }

            w.Star(0, 6.4f, 2.8f, trim, time);
            foreach (var y in new[] { -12f, 11f })
            {
                w.Line(-13.4f, y, 13.4f, y, line, 5.6f);
                w.Line(-10.4f, y, 10.4f, y, Vg.Darken(paper, 0.08f), 3.6f);
                w.Line(-10, y - 0.8f, 10, y - 0.8f, Vg.Lighten(paper, 0.5f), 1);
                foreach (var s in new[] { -1, 1 })
                    w.Circle(s * 12.6f, y, 2.2f, trim, line, 1);
            }

            return;
        }

        var cover = id switch { "tome_red" => Vg.Col(208, 70, 68), "tome_star" => Vg.Col(62, 62, 128), _ => Vg.Col(70, 144, 106) };

        // Libro cerrado visto de frente, con el canto de las hojas a la derecha.
        w.Rect(-9, -12, 11.6f, 11.6f, Vg.Darken(cover, 0.3f), line, 1.5f);
        w.Rect(-7, -10.6f, 10.6f, 10.4f, Vg.Col(250, 240, 214), line, 0.9f);
        foreach (var y in new[] { -8f, -5f, -2f, 1f, 4f, 7f })
            w.Line(8.6f, y, 10.4f, y, Vg.Col(206, 190, 158), 0.8f);
        w.Rect(-9.6f, -12.4f, 8.6f, 11, Vg.Darken(cover, 0.16f), line, 1.4f);
        w.Rect(-6, -11.6f, 7.8f, 9.8f, cover);
        w.Line(-6.4f, -12, -6.4f, 10.6f, Vg.Darken(cover, 0.36f), 1.2f);
        foreach (var y in new[] { -8f, 6.4f })
            w.Line(-9.2f, y, -6.8f, y, trim, 1.8f);
        w.Rect(-4.4f, -10, 6.4f, 8.4f, 0, trim, 1);
        foreach (var (x, y, dx, dy) in new[] { (8.4f, -12.2f, -1, 1), (8.4f, 10.8f, -1, -1) })
            w.Tri(x, y, x + (dx * 4.4f), y, x, y + (dy * 4.4f), trim, line, 0.9f);

        switch (id)
        {
            case "tome_red":
            {
                w.Circle(1, -0.8f, 4.4f, Vg.Darken(cover, 0.24f), trim, 1.2f);
                w.Heart(1, -0.6f, 2.6f, trim);
                for (var i = 0; i < 2; i++)
                {
                    // Páginas sueltas que revolotean.
                    var p = w.At(new Vector2(-6 + (i * 13), -17 - (MathF.Sin((time * 1.8f) + (i * 2)) * 2)), (i == 0 ? -0.4f : 0.3f) + (MathF.Sin(time + i) * 0.2f));
                    p.Rect(-3, -3.8f, 3, 3.8f, Vg.Col(252, 246, 226), line, 1);
                    p.Line(-1.8f, -1.6f, 1.8f, -1.6f, Vg.Col(150, 130, 120), 0.8f);
                    p.Line(-1.8f, 0.4f, 1, 0.4f, Vg.Col(150, 130, 120), 0.8f);
                }

                break;
            }

            case "tome_star":
                w.Star(1, -0.8f, 5.8f, line, 0);
                w.Star(1, -0.8f, 4.7f, Vg.Col(255, 232, 130));
                foreach (var (x, y) in new[] { (-2.6f, -7f), (4.6f, -6.4f), (-2.4f, 5.6f), (4.4f, 6f) })
                    w.Circle(x, y, 0.8f, Vg.Col(220, 226, 255));
                for (var i = 0; i < 3; i++)
                {
                    var (sin, cos) = MathF.SinCos((time * 1.3f) + (i * MathF.Tau / 3));
                    Gem(w, cos * 14, -4 + (sin * 11), 2, i switch { 0 => Vg.Col(240, 110, 130), 1 => Vg.Col(110, 200, 250), _ => Vg.Col(130, 220, 140) }, line);
                }

                break;

            default:
            {
                w.Circle(1, -0.8f, 4.2f, Vg.Darken(cover, 0.24f), trim, 1.2f);
                w.Star(1, -0.8f, 2.8f, trim);
                var y = -20 + (MathF.Sin(time * 2.2f) * 1.6f);
                w.Circle(1, y, 7, Vg.Col(120, 230, 200, 60));
                Gem(w, 1, y, 4, Vg.Col(110, 226, 192), line);
                break;
            }
        }
    }
}
