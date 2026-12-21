using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

public enum Eyes
{
    Open,
    Closed,
    Happy,
    Sad,
    Dizzy,
    Half,
    Wide,
}

public enum Mouth
{
    Smile,
    Chew,
    Frown,
    Flat,
    Open,
    None,
}

/// <summary>Cómo es el moogle: etapa, evolución y skins.</summary>
public sealed record MogLook(Stage Stage, Form Form, string Fur, string Pom, string Wings, string Hat, string Accessory)
{
    /// <summary>Cuánto le falta al pompón para eclosionar (0-1), para dibujar las grietas.</summary>
    public float HatchProgress { get; init; }

    public bool Sick { get; init; }

    public BodyType Body { get; init; }

    public EarType Ears { get; init; }

    public PomShape PomShape { get; init; }

    public string Outfit { get; init; } = "outfit_none";

    /// <summary>Tamaño de las alas elegido (1 = normal).</summary>
    public float WingSize { get; init; } = 1f;

    public FaceData? Face { get; init; }

    /// <summary>Segunda evolución: un aura dorada y destellos alrededor.</summary>
    public bool Ascended { get; init; }

    /// <summary>Pieza de cabeza de aventura que lleva puesta (solo de aventura; tapa el sombrero).</summary>
    public (string Base, Rarity Rarity)? AdvHead { get; init; }

    /// <summary>Pieza de cuerpo de aventura que lleva puesta (solo de aventura; tapa la ropa).</summary>
    public (string Base, Rarity Rarity)? AdvBody { get; init; }

    /// <summary>Heridas de aventura (0-3): tiritas y vendas.</summary>
    public int Injury { get; init; }

    public static MogLook Default => new(Stage.Adult, Form.Classic, "fur_white", "pom_red", "wing_purple", "hat_none", "acc_none");
}

/// <summary>Postura de un fotograma (la calcula <see cref="MogAnimator"/>).</summary>
public struct MogPose
{
    public float Bob;
    public float Squash;
    public float Wing;
    public float WingSpeedFlap;
    public float Sway;
    public float Jump;
    public float Tilt;
    public float ArmL;
    public float ArmR;
    public float LookX;
    public float Chew;
    public float Blush;
    public Eyes Eyes;
    public Mouth Mouth;

    public static MogPose Neutral => new() { Blush = 0.6f };
}

/// <summary>Dibuja el moogle con formas vectoriales. Origen = entre los pies, en el suelo; y crece hacia abajo.</summary>
public static class MogPainter
{
    public static readonly uint Line = Vg.Col(78, 58, 46);
    private static readonly uint Nose = Vg.Col(222, 84, 78);
    private static readonly uint BlushCol = Vg.Col(244, 160, 165, 150);
    private static readonly uint EarIn = Vg.Col(242, 184, 192);
    private static readonly uint Gold = Vg.Col(246, 200, 70);
    private static readonly uint GoldDark = Vg.Col(190, 140, 40);

    private readonly record struct Geo(float BodyY, float BodyRx, float BodyRy, float HeadY, float HeadRx, float HeadRy, float Antenna, float WingScale, float Size);

    private static Geo GeoFor(Stage stage) => stage switch
    {
        Stage.Baby => new(-13, 15, 12, -36, 29, 25, 13, 0.75f, 0.62f),
        Stage.Child => new(-17, 18, 15, -45, 30, 26, 17, 0.95f, 0.76f),
        Stage.Teen => new(-21, 20, 17, -53, 31, 27, 20, 1.1f, 0.88f),
        _ => new(-23, 21, 19, -58, 31, 27, 22, 1.25f, 1f),
    };

    /// <summary>Centro vertical y radios de la cabeza a escala 1 (ya multiplicados por el tamaño de la etapa).</summary>
    public static (float Y, float Rx, float Ry) HeadOf(MogLook look)
    {
        var g = ShapeFor(GeoFor(look.Stage == Stage.Egg ? Stage.Child : look.Stage), look.Body);
        return (g.HeadY * g.Size, g.HeadRx * g.Size, g.HeadRy * g.Size);
    }

    /// <summary>Dónde quedan las manos (centro de cada brazo) a escala 1, con el salto de la postura; radio de la mano.</summary>
    public static (Vector2 Left, Vector2 Right, float R) HandsOf(MogLook look, MogPose pose)
    {
        var g = ShapeFor(GeoFor(look.Stage == Stage.Egg ? Stage.Child : look.Stage), look.Body);
        var lift = pose.Bob - pose.Jump;
        Vector2 At(float side, float arm) => new(side * (g.BodyRx + 1) * g.Size, ((g.BodyY - 2 - arm) * g.Size) + lift);
        return (At(-1, pose.ArmL), At(1, pose.ArmR), 6 * g.Size);
    }

    /// <summary>Altura aproximada del moogle (sin pompón) a escala 1, para colocar bocadillos.</summary>
    public static float HeightOf(Stage stage)
    {
        if (stage == Stage.Egg)
            return 60;
        var g = GeoFor(stage);
        return (-g.HeadY + g.HeadRy) * g.Size;
    }

    public static (uint Fur, uint Shade) FurColors(string id, float time = 0)
    {
        if (FindCatalog.Parse(id) is { } found)
        {
            var c = Vg.Hsv(found.Hue, 0.28f, 0.97f);
            return (c, Vg.Darken(c, 0.2f));
        }

        if (id == "fur_galaxy")
        {
            var c = Vg.Hsv(0.72f + (MathF.Sin(time * 0.4f) * 0.08f), 0.55f, 0.55f);
            return (c, Vg.Darken(c, 0.25f));
        }

        return FurColorsFixed(id);
    }

    private static (uint Fur, uint Shade) FurColorsFixed(string id) => id switch
    {
        "fur_eorzea" => (Vg.Col(248, 223, 214), Vg.Col(200, 162, 174)),
        "fur_snow" => (Vg.Col(236, 244, 255), Vg.Col(196, 212, 236)),
        "fur_sand" => (Vg.Col(232, 210, 160), Vg.Col(196, 170, 120)),
        "fur_cherry" => (Vg.Col(248, 190, 200), Vg.Col(220, 140, 156)),
        "fur_lemon" => (Vg.Col(252, 240, 160), Vg.Col(220, 200, 110)),
        "fur_ash" => (Vg.Col(150, 146, 150), Vg.Col(112, 108, 114)),
        "fur_ocean" => (Vg.Col(150, 200, 230), Vg.Col(100, 156, 196)),
        "fur_moss" => (Vg.Col(176, 204, 150), Vg.Col(134, 166, 108)),
        "fur_ruby" => (Vg.Col(230, 120, 130), Vg.Col(186, 76, 92)),
        "fur_cream" => (Vg.Col(245, 228, 196), Vg.Col(214, 192, 152)),
        "fur_gray" => (Vg.Col(206, 206, 214), Vg.Col(160, 160, 172)),
        "fur_peach" => (Vg.Col(252, 214, 186), Vg.Col(226, 172, 140)),
        "fur_sky" => (Vg.Col(200, 226, 250), Vg.Col(150, 186, 226)),
        "fur_cocoa" => (Vg.Col(190, 145, 108), Vg.Col(150, 108, 76)),
        "fur_pink" => (Vg.Col(250, 212, 224), Vg.Col(222, 168, 188)),
        "fur_mint" => (Vg.Col(212, 242, 226), Vg.Col(160, 210, 186)),
        "fur_lavender" => (Vg.Col(228, 216, 246), Vg.Col(188, 170, 222)),
        "fur_shadow" => (Vg.Col(92, 86, 108), Vg.Col(64, 58, 80)),
        "fur_gold" => (Vg.Col(250, 220, 120), Vg.Col(214, 172, 70)),
        _ => (Vg.Col(248, 243, 234), Vg.Col(218, 208, 192)),
    };

    public static uint PomColor(string id, float time)
    {
        if (FindCatalog.Parse(id) is { } found)
            return Vg.Hsv(found.Hue, 0.75f, 0.95f);
        return id switch
        {
        "pom_orange" => Vg.Col(245, 150, 50),
        "pom_yellow" => Vg.Col(250, 220, 60),
        "pom_cyan" => Vg.Col(70, 210, 230),
        "pom_black" => Vg.Col(50, 45, 60),
        "pom_crystal" => Vg.Hsv(0.5f + (MathF.Sin(time * 0.8f) * 0.12f), 0.35f, 1f, 230),
        "pom_fire" => Vg.Mix(Vg.Col(255, 90, 30), Vg.Col(255, 210, 60), 0.5f + (0.5f * MathF.Sin(time * 9))),
        "pom_blue" => Vg.Col(70, 140, 230),
        "pom_pink" => Vg.Col(245, 120, 170),
        "pom_purple" => Vg.Col(150, 90, 210),
        "pom_white" => Vg.Col(250, 250, 250),
        "pom_green" => Vg.Col(90, 190, 90),
        "pom_gold" => Vg.Col(250, 200, 50),
        "pom_rainbow" => Vg.Hsv(time * 0.25f, 0.7f, 1f),
        _ => Vg.Col(230, 68, 60),
        };
    }

    public static void Draw(Vg vg, MogLook look, MogPose pose, float time)
    {
        if (look.Stage == Stage.Egg)
        {
            DrawEgg(vg, look, pose, time);
            return;
        }

        var g = ShapeFor(GeoFor(look.Stage), look.Body);
        var (fur, shade) = FurColors(look.Fur, time);
        if (look.Form == Form.Grumpy)
            (fur, shade) = (Vg.Darken(fur, 0.12f), Vg.Darken(shade, 0.12f));
        if (look.Sick)
            (fur, shade) = (Vg.Mix(fur, Vg.Col(200, 230, 190), 0.35f), Vg.Mix(shade, Vg.Col(150, 190, 140), 0.35f));
        var line = look.Fur == "fur_shadow" ? Vg.Col(40, 32, 48) : Line;

        // Pies en el suelo; el cuerpo salta, se balancea y se aplasta.
        var baseVg = vg;
        vg.Scale *= g.Size;
        vg.Origin += new Vector2(0, (pose.Bob - pose.Jump) * vg.Scale);
        vg.Rotation = pose.Tilt;
        vg.Stretch = new Vector2(1 + pose.Squash, 1 - pose.Squash);

        // Segunda evolución: un halo dorado detrás que late despacio y destellos que suben (no salta con él).
        if (look.Ascended)
            AscendedAura(baseVg, g, time);

        // Sombra (no salta).
        var shadow = baseVg;
        shadow.Scale *= g.Size;
        var shrink = 1 - Math.Clamp(pose.Jump / 50, 0, 0.6f);
        shadow.Ellipse(0, 1, 26 * shrink, 5 * shrink, Vg.Col(40, 25, 15, 50));

        // Capa (realeza), por detrás de todo.
        if (look.Form == Form.Royal)
        {
            vg.Poly(new Vector2[] { new(-16, g.BodyY - g.BodyRy + 4), new(16, g.BodyY - g.BodyRy + 4), new(27, -3), new(-27, -3) }, Vg.Col(190, 40, 60), line);
            vg.Rect(-27, -7, 27, -2, Vg.Col(250, 248, 240), line, 1.2f);
            for (var i = -22; i <= 22; i += 8)
                vg.Circle(i, -4.5f, 1.1f, Vg.Col(30, 30, 30));
        }

        // Espada a la espalda (aventurero).
        if (look.Form == Form.Adventurer)
        {
            vg.Line(-g.BodyRx - 6, g.BodyY + 10, g.BodyRx + 8, g.BodyY - 26, Vg.Col(200, 205, 215), 3f);
            vg.Line(g.BodyRx - 1, g.BodyY - 15, g.BodyRx + 7, g.BodyY - 21, Vg.Col(140, 90, 40), 3.5f);
        }

        // Alas.
        var wingY = g.BodyY - (g.BodyRy * 0.55f);
        foreach (var side in new[] { -1, 1 })
            DrawWing(vg, look.Wings, side, new Vector2(side * g.BodyRx * 0.7f, wingY), g.WingScale * Math.Clamp(look.WingSize, 0.5f, 1.8f), pose.Wing, line, time);

        // Pies.
        vg.Ellipse(-9, -4, 8, 5, fur, line);
        vg.Ellipse(9, -4, 8, 5, fur, line);

        // Cuerpo.
        if (look.Body == BodyType.Fluffy)
            Tufts(vg, 0, g.BodyY, g.BodyRx, g.BodyRy, fur, line, 10);
        vg.Ellipse(0, g.BodyY, g.BodyRx, g.BodyRy, fur, line, 2);
        vg.Ellipse(0, g.BodyY + (g.BodyRy * 0.35f), g.BodyRx * 0.6f, g.BodyRy * 0.45f, Vg.Mix(fur, Vg.Col(255, 255, 255), 0.4f));

        if (look.AdvBody is { } advBody)
            AdventureGear.Body(vg, advBody.Base, advBody.Rarity, g.BodyY, g.BodyRx, g.BodyRy, line, time, g.HeadY + g.HeadRy - 3);
        else
            DrawOutfit(vg, look.Outfit, g, line, time);

        // Cuello: bufanda, pañuelo, campanilla...
        DrawNeckwear(vg, look, g, line, time, front: false);

        // Brazos.
        vg.Ellipse(-g.BodyRx - 1, g.BodyY - 2 - pose.ArmL, 6, 8, fur, line);
        vg.Ellipse(g.BodyRx + 1, g.BodyY - 2 - pose.ArmR, 6, 8, fur, line);

        // Orejas.
        var hy = g.HeadY;
        foreach (var side in new[] { -1, 1 })
            DrawEar(vg, look.Ears, side, g, fur, line);

        // Cabeza (la peluda lleva mechones por el borde).
        if (look.Body == BodyType.Fluffy)
            Tufts(vg, 0, hy, g.HeadRx, g.HeadRy, fur, line, 14);
        vg.Ellipse(0, hy, g.HeadRx, g.HeadRy, fur, line, 2);
        if (look.Ears == EarType.Floppy)
        {
            foreach (var side in new[] { -1, 1 })
                DrawEar(vg, look.Ears, side, g, fur, line, front: true);
        }
        vg.Ellipse(-8, hy - 10, 10, 6, Vg.WithAlpha(Vg.Col(255, 255, 255), 0.35f));

        // Antena y pompón (por detrás de los sombreros altos).
        var hatId = look.Hat;
        var tall = look.AdvHead == null && (hatId is "hat_party" or "hat_wizard" or "hat_tophat" or "hat_bunny" or "hat_witch" or "hat_chef" or "hat_viking" or "hat_graduation" || (hatId == "hat_none" && look.Form is Form.Chef or Form.Mage));
        if (tall)
            DrawAntenna(vg, look, g, pose, line, time);

        DrawFace(vg, look, g, pose, line, fur, time);
        if (look.AdvHead is { } advHead)
            AdventureGear.Head(vg, advHead.Base, advHead.Rarity, g.HeadY, g.HeadRx, g.HeadRy, line, time);
        else
            DrawHat(vg, look, g, line, time);
        if (look.Accessory == "acc_headphones" && look.AdvHead == null)
            DrawHeadphones(vg, g, line);

        if (!tall)
            DrawAntenna(vg, look, g, pose, line, time);

        DrawNeckwear(vg, look, g, line, time, front: true);

        if (look.Injury > 0)
            DrawBandages(vg, look.Injury, g, hy, line);

        if (look.Accessory == "acc_ribbon")
        {
            var rx = -g.HeadRx * 0.7f;
            var ry = hy - (g.HeadRy * 0.78f);
            vg.Tri(rx, ry, rx - 9, ry - 6, rx - 8, ry + 6, Vg.Col(240, 110, 160), line, 1.2f);
            vg.Tri(rx, ry, rx + 9, ry - 6, rx + 8, ry + 6, Vg.Col(240, 110, 160), line, 1.2f);
            vg.Circle(rx, ry, 2.5f, Vg.Col(220, 80, 130), line, 1f);
        }
    }


    /// <summary>Heridas de aventura: una tirita (leve), dos en cruz (moderada) y una venda en la cabeza (grave).</summary>
    private static void DrawBandages(Vg vg, int level, Geo g, float hy, uint line)
    {
        var tape = Vg.Col(240, 205, 160);
        var pad = Vg.Col(225, 180, 135);
        void Plaster(float x, float y, bool vertical)
        {
            var (w, h) = vertical ? (3.5f, 8f) : (8f, 3.5f);
            vg.Rect(x - w, y - h, x + w, y + h, tape, line, 1f);
            vg.Rect(x - (vertical ? w : 2.5f), y - (vertical ? 2.5f : h), x + (vertical ? w : 2.5f), y + (vertical ? 2.5f : h), pad);
        }

        // Tirita en la mejilla.
        Plaster(g.HeadRx * 0.58f, hy + (g.HeadRy * 0.3f), false);
        if (level >= 2)
        {
            // Dos más en cruz, en la frente.
            Plaster(-g.HeadRx * 0.45f, hy - (g.HeadRy * 0.45f), false);
            Plaster(-g.HeadRx * 0.45f, hy - (g.HeadRy * 0.45f), true);
        }

        if (level >= 3)
        {
            // Venda alrededor de la cabeza, con el nudo a un lado.
            var y = hy - (g.HeadRy * 0.62f);
            vg.Rect(-g.HeadRx * 0.8f, y - 3.5f, g.HeadRx * 0.8f, y + 3.5f, Vg.Col(250, 250, 248), line, 1f);
            var kx = g.HeadRx * 0.8f;
            vg.Tri(kx, y, kx + 9, y - 6, kx + 7, y + 2, Vg.Col(250, 250, 248), line, 1f);
            vg.Tri(kx, y, kx + 8, y + 7, kx + 3, y + 8, Vg.Col(250, 250, 248), line, 1f);
        }
    }
    private static void DrawAntenna(Vg vg, MogLook look, Geo g, MogPose pose, uint line, float time)
    {
        var baseY = g.HeadY - g.HeadRy + 2;
        var droop = look.Form == Form.Grumpy ? 0.9f : 0f;
        var len = g.Antenna;
        if (look.AdvHead != null)
            len += 3;
        else if (look.Hat is "hat_wizard" or "hat_witch" || (look.Hat == "hat_none" && look.Form == Form.Mage))
            len += 14;
        else if (look.Hat is "hat_party" or "hat_tophat" or "hat_bunny" or "hat_chef" or "hat_graduation" or "hat_viking" || (look.Hat == "hat_none" && look.Form == Form.Chef))
            len += 8;
        var ang = pose.Sway + droop;
        var tip = new Vector2(MathF.Sin(ang) * len, baseY - (MathF.Cos(ang) * len));
        var eorzean = look.Body == BodyType.Eorzean;
        vg.Curve(0, baseY, 0, baseY - (len * 0.6f), tip.X, tip.Y, line, eorzean ? 1.5f : 2.2f);
        var r = (look.Form == Form.Playful ? 10.5f : 8.5f) * (eorzean ? 1.15f : 1f);
        DrawPom(vg, look.PomShape, PomColor(look.Pom, time), new Vector2(tip.X, tip.Y - r + 2), r, line, time);
    }

    /// <summary>El pompón en sí (también lo usa la pantalla de creación).</summary>
    public static void DrawPom(Vg vg, PomShape shape, uint pom, Vector2 c, float r, uint line, float time)
    {
        var shine = Vg.WithAlpha(Vg.Col(255, 255, 255), 0.6f);
        switch (shape)
        {
            case PomShape.Star:
                vg.Star(c.X, c.Y, r * 1.35f, line, MathF.Sin(time) * 0.2f);
                vg.Star(c.X, c.Y, r * 1.15f, pom, MathF.Sin(time) * 0.2f);
                vg.Circle(c.X - (r * 0.25f), c.Y - (r * 0.3f), r * 0.22f, shine);
                break;
            case PomShape.Heart:
                vg.Heart(c.X, c.Y - (r * 0.1f), r * 1.15f, line);
                vg.Heart(c.X, c.Y - (r * 0.15f), r * 0.95f, pom);
                vg.Circle(c.X - (r * 0.4f), c.Y - (r * 0.45f), r * 0.2f, shine);
                break;
            case PomShape.Double:
                vg.Circle(c.X - (r * 0.55f), c.Y + (r * 0.1f), r * 0.7f, pom, line, 1.6f);
                vg.Circle(c.X + (r * 0.55f), c.Y - (r * 0.2f), r * 0.7f, pom, line, 1.6f);
                vg.Circle(c.X + (r * 0.35f), c.Y - (r * 0.5f), r * 0.2f, shine);
                break;
            default:
                vg.Circle(c.X, c.Y, r, pom, line, 1.8f);
                vg.Circle(c.X - (r * 0.35f), c.Y - (r * 0.35f), r * 0.3f, shine);
                break;
        }
    }

    /// <summary>Ropa: se pinta sobre el cuerpo, ajustada a su elipse.</summary>
    private static void DrawOutfit(Vg vg, string outfit, Geo g, uint line, float time)
    {
        if (outfit == "outfit_none")
            return;
        var rx = g.BodyRx;

        // Los adornos van en la parte del cuerpo que se ve (la cabeza tapa la de arriba): y y ry son el centro y la
        // media altura de esa parte, no del cuerpo entero.
        var bottom = g.BodyY + g.BodyRy;
        var shown = Math.Max(g.BodyY - g.BodyRy, g.HeadY + g.HeadRy - 3);
        var y = (shown + bottom) / 2;
        var ry = (bottom - shown) / 2;

        // Parte de abajo del cuerpo (desde el cuello hacia abajo) en el color de la prenda.
        void Body(uint col, float from)
        {
            var pts = new Vector2[18];
            for (var i = 0; i < pts.Length; i++)
            {
                var a = ((from - 0.5f) * MathF.PI) + (i * (MathF.PI * (2 - (2 * from))) / (pts.Length - 1));
                pts[i] = new Vector2(MathF.Cos(a) * rx, g.BodyY + (MathF.Sin(a) * g.BodyRy));
            }

            vg.Poly(pts, col, line, 1.6f);
        }

        switch (outfit)
        {
            case "outfit_sweater":
                Body(Vg.Col(90, 150, 210), 0.15f);
                for (var i = -1; i <= 1; i++)
                    vg.Line(-rx * 0.7f, y + (i * 5), rx * 0.7f, y + (i * 5), Vg.Col(240, 240, 250), 1.6f);
                break;
            case "outfit_overalls":
                Body(Vg.Col(80, 110, 170), 0.5f);
                vg.Line(-rx * 0.5f, y - ry * 0.75f, -rx * 0.45f, y, Vg.Col(80, 110, 170), 3);
                vg.Line(rx * 0.5f, y - ry * 0.75f, rx * 0.45f, y, Vg.Col(80, 110, 170), 3);
                vg.Circle(-rx * 0.45f, y, 1.6f, Vg.Col(250, 210, 90));
                vg.Circle(rx * 0.45f, y, 1.6f, Vg.Col(250, 210, 90));
                vg.Rect(-5, y + 3, 5, y + 9, Vg.Col(70, 95, 150), line, 1);
                break;
            case "outfit_pajamas":
                Body(Vg.Col(170, 200, 250), 0.15f);
                for (var i = 0; i < 5; i++)
                    vg.Star(-rx * 0.6f + (i * rx * 0.3f), y + ((i % 2) * 7) - 2, 2.2f, Vg.Col(255, 240, 150));
                break;
            case "outfit_raincoat":
                Body(Vg.Col(250, 210, 60), 0.1f);
                vg.Line(0, y - ry * 0.8f, 0, y + ry, line, 1.2f);
                vg.Circle(-3, y - 4, 1.3f, line);
                vg.Circle(-3, y + 4, 1.3f, line);
                break;
            case "outfit_mage":
                Body(Vg.Col(90, 60, 150), 0.15f);
                vg.Line(0, y - ry * 0.8f, 0, y + ry, Vg.Col(240, 200, 80), 2);
                vg.Star(rx * 0.45f, y + 2, 3, Vg.Col(240, 200, 80), time);
                break;
            case "outfit_knight":
                Body(Vg.Col(190, 195, 210), 0.15f);
                vg.Line(-rx * 0.8f, y - 2, rx * 0.8f, y - 2, Vg.Col(130, 135, 150), 1.4f);
                vg.Poly(new Vector2[] { new(-5, y - 6), new(5, y - 6), new(5, y + 4), new(0, y + 9), new(-5, y + 4) }, Vg.Col(60, 90, 170), line, 1.2f);
                vg.Line(0, y - 4, 0, y + 6, Vg.Col(240, 210, 90), 1.4f);
                break;
            case "outfit_tuxedo":
                Body(Vg.Col(40, 40, 50), 0.15f);
                vg.Tri(-6, y - ry * 0.85f, 6, y - ry * 0.85f, 0, y + ry * 0.7f, Vg.Col(250, 250, 250));
                vg.Tri(0, y - ry * 0.6f, -5, y - ry * 0.85f, -5, y - ry * 0.4f, Vg.Col(200, 40, 50));
                vg.Tri(0, y - ry * 0.6f, 5, y - ry * 0.85f, 5, y - ry * 0.4f, Vg.Col(200, 40, 50));
                break;
            case "outfit_hoodie":
                Body(Vg.Col(240, 140, 160), 0.12f);
                vg.Rect(-6, y + 2, 6, y + 8, Vg.Col(220, 110, 135), line, 1);
                vg.Line(-3, y - ry * 0.8f, -3, y - 3, Vg.Col(250, 250, 250), 1.2f);
                vg.Line(3, y - ry * 0.8f, 3, y - 3, Vg.Col(250, 250, 250), 1.2f);
                break;
            case "outfit_sailor":
                Body(Vg.Col(250, 250, 252), 0.15f);
                vg.Tri(-rx * 0.8f, y - ry * 0.7f, rx * 0.8f, y - ry * 0.7f, 0, y + 2, Vg.Col(50, 80, 160), line, 1.2f);
                vg.Tri(-3, y, 3, y, 0, y + 7, Vg.Col(220, 50, 60));
                break;
            case "outfit_dress":
                Body(Vg.Col(170, 120, 220), 0.3f);
                for (var i = -2; i <= 2; i++)
                    vg.Circle(i * rx * 0.33f, y + ry * 0.75f, 2.6f, Vg.Col(240, 220, 255));
                vg.Circle(0, y - ry * 0.25f, 2.4f, Vg.Col(255, 200, 230), line, 1);
                break;
            case "outfit_kimono":
                Body(Vg.Col(200, 60, 80), 0.15f);
                vg.Line(-rx * 0.5f, y - ry * 0.8f, rx * 0.15f, y, Vg.Col(250, 240, 230), 2.4f);
                vg.Rect(-rx * 0.9f, y + 1, rx * 0.9f, y + 6, Vg.Col(250, 200, 80), line, 1);
                vg.Circle(rx * 0.45f, y + ry * 0.55f, 2.2f, Vg.Col(255, 190, 210));
                break;
            case "outfit_courier":
                Body(Vg.Col(200, 50, 50), 0.4f);
                vg.Line(-rx * 0.7f, y - ry * 0.6f, rx * 0.7f, y + ry * 0.5f, Vg.Col(140, 90, 50), 2.6f);
                vg.Circle(-4, y + 4, 1.4f, Vg.Col(250, 210, 90));
                break;
            case "outfit_bard":
                Body(Vg.Col(80, 150, 80), 0.15f);
                vg.Line(-rx * 0.85f, y + 2, rx * 0.85f, y + 2, Vg.Col(140, 90, 50), 2.4f);
                vg.Circle(0, y + 2, 2, Vg.Col(240, 200, 80), line, 1);
                break;
            case "outfit_blackrobe":
                Body(Vg.Col(40, 40, 70), 0.12f);
                vg.Tri(-5, y - ry * 0.8f, 5, y - ry * 0.8f, 0, y + ry * 0.3f, Vg.Col(240, 200, 80));
                break;
            case "outfit_chef":
                Body(Vg.Col(250, 250, 250), 0.12f);
                for (var i = 0; i < 3; i++)
                {
                    vg.Circle(-3, y - 5 + (i * 6), 1.3f, Vg.Col(160, 160, 170));
                    vg.Circle(3, y - 5 + (i * 6), 1.3f, Vg.Col(160, 160, 170));
                }

                break;
            case "outfit_witch":
                Body(Vg.Col(70, 40, 100), 0.12f);
                vg.Rect(-rx * 0.85f, y + 1, rx * 0.85f, y + 5, Vg.Col(240, 150, 50), line, 1);
                vg.Rect(rx * 0.2f, y + ry * 0.35f, rx * 0.55f, y + ry * 0.7f, Vg.Col(120, 160, 80), line, 0.9f);
                break;
            case "outfit_gardener":
                Body(Vg.Col(240, 230, 210), 0.15f);
                vg.Poly(new Vector2[] { new(-rx * 0.55f, y - ry * 0.5f), new(rx * 0.55f, y - ry * 0.5f), new(rx * 0.65f, y + ry * 0.85f), new(-rx * 0.65f, y + ry * 0.85f) }, Vg.Col(90, 150, 90), line, 1.2f);
                vg.Rect(-5, y + 2, 5, y + 8, Vg.Col(70, 125, 70), line, 1);
                vg.Ellipse(-rx * 0.3f, y - 3, 3, 1.6f, Vg.Col(150, 210, 110));
                break;
            case "outfit_coat":
                Body(Vg.Col(150, 95, 60), 0.12f);
                vg.Ellipse(0, y - ry * 0.75f, rx * 0.75f, 3.5f, Vg.Col(250, 248, 240), line, 1);
                vg.Line(0, y - ry * 0.7f, 0, y + ry, Vg.Col(250, 248, 240), 3);
                for (var i = 0; i < 3; i++)
                    vg.Circle(3.5f, y - 4 + (i * 6), 1.4f, Vg.Col(90, 55, 30));
                break;
            case "outfit_samurai":
                Body(Vg.Col(60, 80, 140), 0.12f);
                vg.Line(-rx * 0.6f, y - ry * 0.8f, rx * 0.2f, y + 1, Vg.Col(245, 245, 250), 2.6f);
                vg.Line(rx * 0.6f, y - ry * 0.8f, -rx * 0.2f, y + 1, Vg.Col(245, 245, 250), 2.6f);
                vg.Rect(-rx * 0.9f, y + 1, rx * 0.9f, y + 6, Vg.Col(190, 50, 50), line, 1);
                break;
            case "outfit_pirate":
                Body(Vg.Col(250, 248, 240), 0.12f);
                vg.Line(-rx * 0.55f, y - ry * 0.8f, -rx * 0.55f, y + ry * 0.8f, Vg.Col(40, 36, 44), 4);
                vg.Line(rx * 0.55f, y - ry * 0.8f, rx * 0.55f, y + ry * 0.8f, Vg.Col(40, 36, 44), 4);
                vg.Rect(-rx * 0.9f, y + 2, rx * 0.9f, y + 7, Vg.Col(200, 40, 50), line, 1);
                vg.Tri(rx * 0.5f, y + 5, rx * 0.8f, y + 15, rx * 0.35f, y + 14, Vg.Col(200, 40, 50));
                break;
            case "outfit_chocobo":
                Body(Vg.Col(250, 215, 80), 0.1f);
                for (var i = -1; i <= 1; i++)
                    vg.Tri(i * 6 - 3, y - ry * 0.6f, i * 6 + 3, y - ry * 0.6f, i * 6, y - ry * 0.6f + 6, Vg.Col(255, 235, 150));
                vg.Ellipse(0, y + ry * 0.4f, rx * 0.5f, ry * 0.35f, Vg.Col(255, 240, 180));
                break;
            case "outfit_ninja":
                Body(Vg.Col(55, 55, 65), 0.1f);
                vg.Rect(-rx * 0.9f, y, rx * 0.9f, y + 4, Vg.Col(150, 40, 50), line, 1);
                vg.Star(rx * 0.45f, y + ry * 0.5f, 3.2f, Vg.Col(190, 195, 205), time * 2);
                break;
            case "outfit_royal":
                Body(Vg.Col(180, 30, 50), 0.1f);
                vg.Ellipse(0, y - ry * 0.75f, rx * 0.85f, 4, Vg.Col(250, 250, 245), line, 1);
                for (var i = -2; i <= 2; i++)
                    vg.Circle(i * rx * 0.3f, y - ry * 0.75f, 0.9f, Vg.Col(30, 30, 30));
                vg.Circle(0, y - ry * 0.55f, 2.6f, Gold, GoldDark, 1);
                vg.Line(0, y - ry * 0.5f, 0, y + ry, Vg.Col(250, 250, 245), 2.4f);
                break;
            case "outfit_angler":
                Body(Vg.Col(200, 185, 130), 0.2f);
                vg.Rect(-rx * 0.65f, y - 2, -rx * 0.2f, y + 5, Vg.Col(170, 155, 105), line, 1);
                vg.Rect(rx * 0.2f, y - 2, rx * 0.65f, y + 5, Vg.Col(170, 155, 105), line, 1);
                vg.Line(0, y - ry * 0.7f, 0, y + ry, Vg.Col(150, 135, 90), 1.2f);
                vg.Curve(rx * 0.35f, y - 6, rx * 0.5f, y - 10, rx * 0.6f, y - 6, Vg.Col(240, 110, 60), 1.4f);
                break;
            case "outfit_raider":
                Body(Vg.Col(45, 35, 60), 0.12f);
                vg.Poly(new Vector2[] { new(-rx * 0.95f, y - ry * 0.7f), new(rx * 0.95f, y - ry * 0.7f), new(rx * 1.05f, y + ry * 1.1f), new(0, y + ry * 0.8f), new(-rx * 1.05f, y + ry * 1.1f) }, Vg.Col(140, 25, 45, 200));
                vg.Rect(-rx * 0.9f, y - ry * 0.75f, rx * 0.9f, y - ry * 0.55f, Gold, GoldDark, 1);
                vg.Circle(0, y - ry * 0.65f, 3, Vg.Col(200, 40, 60), GoldDark, 1);
                vg.Star(0, y + ry * 0.2f, 3.2f, Gold, 0);
                break;
            case "outfit_explorer":
                Body(Vg.Col(170, 135, 85), 0.15f);
                vg.Line(-rx * 0.7f, y - ry * 0.8f, rx * 0.5f, y + ry * 0.6f, Vg.Col(110, 80, 50), 3);
                vg.Rect(rx * 0.25f, y + ry * 0.3f, rx * 0.75f, y + ry * 0.75f, Vg.Col(120, 90, 55), line, 1);
                vg.Rect(-rx * 0.9f, y + 2, rx * 0.9f, y + 6, Vg.Col(90, 65, 40), line, 1);
                vg.Rect(-2.5f, y + 2.5f, 2.5f, y + 5.5f, Gold);
                break;
            case "outfit_starrobe":
                Body(Vg.Col(30, 40, 90), 0.15f);
                for (var i = 0; i < 4; i++)
                    vg.Star(-rx * 0.5f + (i * rx * 0.33f), y + ((i % 2) * 6) - 3, 2 + (0.5f * MathF.Sin((time * 3) + i)), Vg.Col(255, 240, 160), time * 0.5f);
                break;
        }
    }

    private static Geo ShapeFor(Geo g, BodyType body) => body switch
    {
        BodyType.Chubby => g with { BodyRx = g.BodyRx * 1.25f, BodyRy = g.BodyRy * 1.05f, HeadRx = g.HeadRx * 1.06f },
        BodyType.Slim => g with { BodyRx = g.BodyRx * 0.82f, BodyRy = g.BodyRy * 1.2f, BodyY = g.BodyY - 3, HeadY = g.HeadY - 6, HeadRx = g.HeadRx * 0.94f },
        BodyType.Eorzean => g with { BodyRx = g.BodyRx * 0.82f, BodyRy = g.BodyRy * 0.85f, BodyY = g.BodyY + 2, HeadRx = g.HeadRx * 1.14f, HeadRy = g.HeadRy * 1.1f, HeadY = g.HeadY + 1, Antenna = g.Antenna * 1.45f, WingScale = g.WingScale * 1.1f },
        _ => g,
    };

    /// <summary>Mechones de pelo alrededor de una elipse (cuerpo peludo).</summary>
    private static void Tufts(Vg vg, float cx, float cy, float rx, float ry, uint fur, uint line, int n)
    {
        for (var i = 0; i < n; i++)
        {
            var a = i * MathF.Tau / n;
            vg.Circle(cx + (MathF.Cos(a) * rx * 0.97f), cy + (MathF.Sin(a) * ry * 0.97f), 4.5f, fur, line, 1.4f);
        }
    }

    private static void DrawEar(Vg vg, EarType ears, int side, Geo g, uint fur, uint line, bool front = false)
    {
        var hy = g.HeadY;
        var top = hy - g.HeadRy;
        switch (ears)
        {
            case EarType.Round:
                vg.Circle(side * 21, top + 4, 8, fur, line, 1.8f);
                vg.Circle(side * 21, top + 5, 4.5f, EarIn);
                break;
            case EarType.Long:
                vg.Tri(side * 10, top + 7, side * 24, top - 18, side * 25, hy - 9, fur, line, 1.8f);
                vg.Tri(side * 14, top + 7, side * 22, top - 11, side * 22, hy - 11, EarIn);
                break;
            case EarType.Tiny:
                vg.Tri(side * 17, top + 9, side * 29, top + 2, side * 27, top + 15, fur, line, 1.6f);
                vg.Tri(side * 19, top + 9, side * 26, top + 5, side * 25, top + 12, EarIn);
                break;
            case EarType.Floppy:
                // Caídas a los lados: se dibujan delante de la cabeza.
                if (!front)
                    return;
                var e = vg;
                e.Origin = vg.P(side * 22, top + 8);
                e.Rotation = side * 0.9f;
                e.Ellipse(0, 7, 6, 12, fur, line, 1.8f);
                e.Ellipse(0, 8, 3, 8, EarIn);
                break;
            default:
                vg.Tri(side * 12, top + 6, side * 26, top - 8, side * 28, hy - 8, fur, line, 1.8f);
                vg.Tri(side * 15, top + 7, side * 24, top - 3, side * 25, hy - 10, EarIn);
                break;
        }
    }

    private static readonly FaceData DefaultFace = new();

    private static readonly uint[] EyeCols = { 0, Vg.Col(110, 70, 40), Vg.Col(60, 110, 200), Vg.Col(60, 150, 80), Vg.Col(130, 70, 180), Vg.Col(190, 50, 60) };
    private static readonly uint[] NoseCols = { Vg.Col(222, 84, 78), Vg.Col(245, 150, 170), Vg.Col(160, 90, 200), Vg.Col(70, 56, 66), Vg.Col(240, 190, 60), Vg.Col(90, 150, 230) };
    private static readonly uint[] BlushCols = { Vg.Col(244, 160, 165, 150), Vg.Col(240, 110, 110, 150), Vg.Col(250, 170, 110, 150), Vg.Col(210, 150, 230, 150), 0 };

    /// <summary>Muestra del color de ojos, nariz o mofletes para la pantalla de creación.</summary>
    public static uint FaceSwatch(int kind, int index) => kind switch
    {
        0 => index == 0 ? Line : EyeCols[index % EyeCols.Length],
        1 => NoseCols[index % NoseCols.Length],
        _ => BlushCols[index % BlushCols.Length] | 0xFF000000,
    };

    /// <summary>Mechón de pelo en lo alto de la cabeza.</summary>
    private static void DrawTuft(Vg vg, Tuft tuft, Geo g, uint fur, uint line)
    {
        var top = g.HeadY - g.HeadRy;
        switch (tuft)
        {
            case Tuft.Curl:
                vg.Circle(-9, top + 1, 5, fur, line, 1.4f);
                vg.Arc(-9, top + 1, 2.5f, 2.5f, 0, MathF.PI * 1.5f, line, 1.2f);
                break;
            case Tuft.Spikes:
                for (var i = -1; i <= 1; i++)
                    vg.Tri((i * 7) - 5, top + 3, (i * 7) + 5, top + 3, (i * 8) + 1, top - 7, fur, line, 1.3f);
                break;
            case Tuft.Fringe:
                for (var i = -2; i <= 2; i++)
                    vg.Circle(i * 6, top + 6, 5, fur, line, 1.2f);
                vg.Rect(-14, top + 6, 14, top + 11, fur);
                break;
            case Tuft.Bow:
                var c = Vg.Col(240, 110, 160);
                vg.Tri(14, top + 4, 6, top - 3, 7, top + 9, c, line, 1.2f);
                vg.Tri(14, top + 4, 22, top - 3, 21, top + 9, c, line, 1.2f);
                vg.Circle(14, top + 4, 2.4f, Vg.Darken(c, 0.2f), line, 1f);
                break;
            case Tuft.Ahoge:
                vg.Curve(-4, top + 3, -10, top - 12, 2, top - 16, line, 1.8f);
                vg.Curve(2, top - 16, 6, top - 16, 4, top - 11, line, 1.4f);
                break;
            case Tuft.Bun:
                vg.Circle(-14, top + 2, 6, fur, line, 1.3f);
                vg.Circle(14, top + 2, 6, fur, line, 1.3f);
                vg.Arc(-14, top + 2, 3, 3, 0.4f, MathF.PI, Vg.Darken(fur, 0.2f), 1);
                vg.Arc(14, top + 2, 3, 3, 0.4f, MathF.PI, Vg.Darken(fur, 0.2f), 1);
                break;
            case Tuft.Leaf:
                vg.Line(-10, top + 3, -12, top - 3, Vg.Col(90, 150, 70), 1.4f);
                vg.Ellipse(-15, top - 5, 6, 3, Vg.Col(110, 185, 90), line, 1);
                break;
        }
    }

    private static void DrawFace(Vg vg, MogLook look, Geo g, MogPose pose, uint line, uint fur, float time)
    {
        var face = look.Face ?? DefaultFace;
        var hy = g.HeadY;
        var lx = pose.LookX * 2.5f;
        var style = face.Eyes;
        var eorzean = style == EyeStyle.Eorzean;
        var eyeCol = face.EyeColor == 0 ? line : EyeCols[face.EyeColor % EyeCols.Length];
        var eyeY = hy + (eorzean ? 0 : 1);
        var white = Vg.Col(255, 255, 255);

        DrawTuft(vg, face.Tuft, g, fur, line);

        // Marca alrededor del ojo: va debajo del ojo.
        if (face.Mark == FaceMark.Patch)
            vg.Ellipse(12 + lx, eyeY, 8, 7.5f, Vg.Darken(fur, 0.25f));

        foreach (var side in new[] { -1, 1 })
        {
            var ex = (side * (eorzean ? 13 : 11)) + lx;
            switch (pose.Eyes)
            {
                case Eyes.Open:
                case Eyes.Wide:
                    var big = pose.Eyes == Eyes.Wide ? 1.3f : 1f;
                    switch (style)
                    {
                        case EyeStyle.Eorzean:
                            vg.Ellipse(ex, eyeY, 2.3f * big, 3.1f * big, eyeCol);
                            vg.Arc(ex, eyeY - 2.5f, 3.6f, 1.8f, MathF.PI + 0.4f, MathF.Tau - 0.4f, line, 1.3f);
                            break;
                        case EyeStyle.Big:
                        case EyeStyle.Sparkly:
                            vg.Ellipse(ex, eyeY, 4.3f * big, 5.8f * big, eyeCol);
                            vg.Circle(ex - 1.4f, eyeY - 2.4f, 1.8f, white);
                            if (style == EyeStyle.Sparkly)
                                vg.Star(ex + 1.5f, eyeY + 1.8f, 1.6f + (0.4f * MathF.Sin((time * 4) + side)), white, time);
                            else
                                vg.Circle(ex + 1.6f, eyeY + 1.8f, 0.9f, white);
                            break;
                        case EyeStyle.Small:
                            vg.Ellipse(ex, eyeY + 1, 2.2f * big, 2.8f * big, eyeCol);
                            vg.Circle(ex - 0.7f, eyeY, 0.7f, white);
                            break;
                        case EyeStyle.Sleepy:
                            vg.Ellipse(ex, eyeY + 1.5f, 3.2f * big, 3f * big, eyeCol);
                            vg.Line(ex - 4, eyeY, ex + 4, eyeY - (side * 0.6f), line, 2f);
                            break;
                        case EyeStyle.Dot:
                            vg.Circle(ex, eyeY + 1, 2.4f * big, eyeCol);
                            break;
                        case EyeStyle.Heart:
                            vg.Heart(ex, eyeY + 1, 4.2f * big, Vg.Mix(eyeCol, Vg.Col(230, 80, 120), face.EyeColor == 0 ? 0.8f : 0.3f));
                            vg.Circle(ex - 1.5f, eyeY - 1.5f, 0.9f, white);
                            break;
                        case EyeStyle.Wink when side > 0:
                            vg.Line(ex - 4, eyeY + 1, ex, eyeY - 2, line, 2.2f);
                            vg.Line(ex, eyeY - 2, ex + 4, eyeY + 1, line, 2.2f);
                            break;
                        case EyeStyle.Anime:
                            vg.Ellipse(ex, eyeY, 3.8f * big, 6.2f * big, eyeCol);
                            vg.Ellipse(ex, eyeY + 2.5f, 2.6f * big, 2.6f * big, Vg.Lighten(eyeCol, 0.25f));
                            vg.Ellipse(ex - 1.3f, eyeY - 2.8f, 1.6f, 2.2f, white);
                            vg.Circle(ex + 1.5f, eyeY + 2.6f, 0.9f, white);
                            vg.Arc(ex, eyeY - 1, 4.6f, 6.6f, MathF.PI + 0.5f, MathF.Tau - 0.5f, line, 1.6f);
                            break;
                        default:
                            vg.Ellipse(ex, eyeY, 3.2f * big, 4.6f * big, eyeCol);
                            vg.Circle(ex - 1, eyeY - 2, 1.3f, white);
                            if (style == EyeStyle.Lashes)
                            {
                                vg.Line(ex + (side * 2.5f), eyeY - 3.5f, ex + (side * 5.5f), eyeY - 5.5f, line, 1.3f);
                                vg.Line(ex + (side * 3.2f), eyeY - 1.5f, ex + (side * 6.2f), eyeY - 2.5f, line, 1.3f);
                            }

                            break;
                    }

                    break;
                case Eyes.Happy:
                    vg.Line(ex - 4, eyeY + 2, ex, eyeY - 3, line, 2.2f);
                    vg.Line(ex, eyeY - 3, ex + 4, eyeY + 2, line, 2.2f);
                    break;
                case Eyes.Sad:
                    vg.Ellipse(ex, eyeY + 1, 3, 3.6f, eyeCol);
                    vg.Line(ex - (side * 5), eyeY - 6, ex + (side * 3), eyeY - 4, line, 1.8f);
                    break;
                case Eyes.Dizzy:
                    vg.Line(ex - 3, eyeY - 3, ex + 3, eyeY + 3, line, 2);
                    vg.Line(ex - 3, eyeY + 3, ex + 3, eyeY - 3, line, 2);
                    break;
                case Eyes.Half:
                    vg.Ellipse(ex, eyeY + 1.5f, 3.2f, 2f, eyeCol);
                    vg.Line(ex - 4, eyeY, ex + 4, eyeY, line, 1.8f);
                    break;
                default:
                    vg.Arc(ex, eyeY - 1, 4, 3, 0.2f, MathF.PI - 0.2f, line, 2.2f);
                    break;
            }

            // Cejas: las de gruñón mandan; si no, las elegidas.
            var by = eyeY - (style is EyeStyle.Big or EyeStyle.Sparkly ? 10 : 8);
            if (look.Form is Form.Grumpy or Form.TeenGrumpy && pose.Eyes != Eyes.Happy)
                vg.Line(ex - (side * 5), by - 1, ex + (side * 4), by + 2, line, 2.2f);
            else
            {
                switch (face.Brows)
                {
                    case BrowStyle.Thin:
                        vg.Arc(ex, by + 2, 4, 2, MathF.PI + 0.3f, MathF.Tau - 0.3f, line, 1.2f);
                        break;
                    case BrowStyle.Thick:
                        vg.Line(ex - 4, by, ex + 4, by, line, 2.6f);
                        break;
                    case BrowStyle.Worried:
                        vg.Line(ex - (side * 4), by + 1, ex + (side * 4), by - 2, line, 1.8f);
                        break;
                    case BrowStyle.Bold:
                        vg.Ellipse(ex, by, 3.5f, 1.6f, line);
                        break;
                    case BrowStyle.Angry:
                        vg.Line(ex - (side * 5), by - 2, ex + (side * 4), by + 1.5f, line, 2.2f);
                        break;
                    case BrowStyle.Dots:
                        vg.Ellipse(ex + (side * 1.5f), by, 1.8f, 1.3f, line);
                        break;
                }
            }
        }

        // Gafas.
        if (look.Form == Form.Scholar || look.Accessory == "acc_glasses")
        {
            var frame = Vg.Col(60, 50, 70);
            vg.Circle(-11 + lx, eyeY, 6.5f, Vg.WithAlpha(Vg.Col(220, 240, 255), 0.35f), frame, 1.6f);
            vg.Circle(11 + lx, eyeY, 6.5f, Vg.WithAlpha(Vg.Col(220, 240, 255), 0.35f), frame, 1.6f);
            vg.Line(-4.5f + lx, eyeY - 1, 4.5f + lx, eyeY - 1, frame, 1.6f);
        }

        if (look.Accessory == "acc_monocle")
        {
            vg.Circle(11 + lx, eyeY, 6.5f, Vg.WithAlpha(Vg.Col(220, 240, 255), 0.3f), Vg.Col(200, 160, 60), 1.6f);
            vg.Curve(17 + lx, eyeY + 3, 20, hy + 14, 16, hy + 22, Vg.Col(200, 160, 60), 1f);
        }

        // Mofletes.
        var blushBase = BlushCols[face.BlushColor % BlushCols.Length];
        if (blushBase != 0)
        {
            var blush = Vg.WithAlpha(blushBase, Math.Clamp(pose.Blush, 0, 1.6f) / 1.6f);
            vg.Ellipse(-19, hy + 9, 6, 3.5f, blush);
            vg.Ellipse(19, hy + 9, 6, 3.5f, blush);
        }

        if (look.Form == Form.Playful)
            vg.Star(-21, hy + 8, 3.5f, Vg.Col(255, 200, 60));

        // Marcas.
        var markCol = Vg.Darken(fur, 0.45f);
        switch (face.Mark)
        {
            case FaceMark.Freckles:
                foreach (var side in new[] { -1, 1 })
                {
                    vg.Circle(side * 17, hy + 6, 0.9f, markCol);
                    vg.Circle(side * 20, hy + 8, 0.9f, markCol);
                    vg.Circle(side * 17.5f, hy + 10, 0.9f, markCol);
                }

                break;
            case FaceMark.Mole:
                vg.Circle(9, hy + 17, 1.2f, markCol);
                break;
            case FaceMark.Stripes:
                foreach (var side in new[] { -1, 1 })
                {
                    vg.Line(side * 16, hy + 6, side * 24, hy + 5, markCol, 1.1f);
                    vg.Line(side * 16, hy + 9, side * 24, hy + 10, markCol, 1.1f);
                }

                break;
            case FaceMark.Star:
                vg.Star(20, hy + 8, 3.2f, Vg.Col(255, 210, 70), MathF.Sin(time) * 0.2f);
                break;
            case FaceMark.Heart:
                vg.Heart(20, hy + 8, 3.2f, Vg.Col(240, 90, 130));
                break;
            case FaceMark.Bandage:
                vg.Rect(-24, hy + 3, -14, hy + 8, Vg.Col(245, 225, 190), line, 0.9f);
                vg.Line(-21, hy + 4.5f, -21, hy + 6.5f, Vg.Col(200, 170, 140), 0.8f);
                vg.Line(-17, hy + 4.5f, -17, hy + 6.5f, Vg.Col(200, 170, 140), 0.8f);
                break;
            case FaceMark.Sparkles:
                vg.Star(-21, hy + 6, 2.4f + (0.5f * MathF.Sin(time * 3)), Vg.Col(255, 235, 140), time);
                vg.Star(21, hy + 2, 1.8f + (0.5f * MathF.Sin((time * 3) + 1)), Vg.Col(255, 235, 140), -time);
                vg.Star(18, hy + 12, 1.4f, Vg.Col(255, 235, 140), time);
                break;
            case FaceMark.Whiskers:
                foreach (var side in new[] { -1, 1 })
                {
                    vg.Line(side * 8, hy + 9, side * 20, hy + 6, markCol, 1);
                    vg.Line(side * 8, hy + 11, side * 20, hy + 11, markCol, 1);
                    vg.Line(side * 8, hy + 13, side * 20, hy + 16, markCol, 1);
                }

                break;
        }

        // Nariz.
        var noseR = look.Body == BodyType.Eorzean ? 1.25f : 1f;
        vg.Ellipse(lx * 0.6f, hy + 8, 6 * noseR, 4.6f * noseR, NoseCols[face.NoseColor % NoseCols.Length], line, 1.4f);
        vg.Circle((lx * 0.6f) - (2 * noseR), hy + 6.5f, 1.5f * noseR, Vg.WithAlpha(white, 0.6f));

        // Boca.
        var my = hy + 16;
        switch (pose.Mouth)
        {
            case Mouth.Smile:
                switch (face.Mouth)
                {
                    case MouthStyle.Cat:
                        vg.Arc(-2.5f, my - 1, 2.5f, 2.5f, 0, MathF.PI, line, 1.6f);
                        vg.Arc(2.5f, my - 1, 2.5f, 2.5f, 0, MathF.PI, line, 1.6f);
                        vg.Line(-5, my - 1, -6.5f, my - 3, line, 1.4f);
                        vg.Line(5, my - 1, 6.5f, my - 3, line, 1.4f);
                        break;
                    case MouthStyle.Grin:
                        vg.Poly(new Vector2[] { new(-5, my - 2), new(5, my - 2), new(3.5f, my + 2.5f), new(0, my + 3.5f), new(-3.5f, my + 2.5f) }, line);
                        vg.Ellipse(0, my + 2, 2.2f, 1.2f, Vg.Col(230, 110, 110));
                        break;
                    case MouthStyle.Small:
                        vg.Ellipse(0, my, 1.6f, 1.2f, line);
                        break;
                    case MouthStyle.Ooh:
                        vg.Ellipse(0, my, 2.2f, 2.8f, line);
                        vg.Ellipse(0, my + 0.8f, 1.2f, 1.2f, Vg.Col(230, 110, 110));
                        break;
                    case MouthStyle.Smirk:
                        vg.Curve(-4, my, 1, my + 2, 5, my - 2, line, 1.6f);
                        break;
                    case MouthStyle.Teeth:
                        vg.Arc(0, my - 1, 5, 4, 0.1f, MathF.PI - 0.1f, line, 1.6f);
                        vg.Rect(-3, my - 0.5f, 3, my + 2, white, line, 0.7f);
                        vg.Line(0, my - 0.5f, 0, my + 2, line, 0.6f);
                        break;
                    default:
                        vg.Arc(-2.5f, my - 1, 2.5f, 2.5f, 0, MathF.PI, line, 1.6f);
                        vg.Arc(2.5f, my - 1, 2.5f, 2.5f, 0, MathF.PI, line, 1.6f);
                        if (face.Mouth == MouthStyle.Fang)
                            vg.Tri(2.5f, my + 1, 5, my + 1, 3.8f, my + 4, white, line, 0.8f);
                        else if (face.Mouth == MouthStyle.Tongue)
                            vg.Ellipse(2.5f, my + 2.5f, 1.8f, 2, Vg.Col(235, 110, 120), line, 0.8f);
                        break;
                }

                break;
            case Mouth.Chew:
                vg.Ellipse(0, my, 3.2f, 0.8f + (pose.Chew * 3.2f), line);
                break;
            case Mouth.Open:
                vg.Ellipse(0, my + 1, 4f, 4.5f, line);
                vg.Ellipse(0, my + 3, 2.4f, 1.6f, Vg.Col(230, 110, 110));
                break;
            case Mouth.Frown:
                vg.Arc(0, my + 3, 4, 3, MathF.PI + 0.3f, MathF.Tau - 0.3f, line, 1.6f);
                break;
            case Mouth.Flat:
                vg.Line(-3, my, 3, my, line, 1.6f);
                break;
        }

        if (look.Sick)
        {
            // Gotita de sudor.
            vg.Ellipse(24, hy - 6 + (MathF.Sin(time * 3) * 1.5f), 2.6f, 3.6f, Vg.Col(140, 200, 255), line, 1f);
        }
    }

    private static void DrawWing(Vg vg, string style, int side, Vector2 at, float size, float flap, uint line, float time)
    {
        var w = vg;
        w.Origin = vg.P(at);
        w.Rotation = side * (-0.35f + flap);
        w.Stretch = new Vector2(side, 1);
        w.Scale = vg.Scale * size;

        // Ala de murciélago con su forma y colores (la de siempre, la de Eorzea, la de dragón...).
        void Bat(ReadOnlySpan<Vector2> pts, uint fill, uint vein)
        {
            w.Fan(new Vector2(12, -6), pts, fill, line, 1.5f);
            w.Line(2, -1, pts[2].X - 2, pts[2].Y + 3, vein, 1f);
            w.Line(2, -1, pts[4].X - 3, pts[4].Y + 1, vein, 0.9f);
        }

        if (FindCatalog.Parse(style) is { } found)
        {
            var fill = Vg.Hsv(found.Hue, 0.55f, 0.8f);
            Bat(new Vector2[] { new(0, 0), new(9, -18), new(30, -24), new(25, -12), new(33, -7), new(21, -2), new(25, 6), new(8, 4) }, fill, Vg.Darken(fill, 0.35f));
            w.Circle(20, -12, 1.6f, Vg.Col(255, 255, 255, 160 + (int)(80 * MathF.Sin(time * 4))));
            return;
        }

        switch (style)
        {
            case "wing_eorzea":
            {
                // Alas de murciélago moradas, grandes y con tres puntas, como las de Eorzea.
                var fill = Vg.Col(116, 62, 150);
                Bat(new Vector2[] { new(0, 2), new(6, -16), new(18, -27), new(36, -30), new(30, -18), new(39, -12), new(28, -6), new(33, 3), new(18, 2), new(10, 7) }, fill, Vg.Col(80, 40, 108));
                w.Ellipse(16, -12, 7, 4, Vg.Col(170, 120, 200, 90));
                break;
            }

            case "wing_fairy":
                var fairy = Vg.Col(150, 230, 255, 170);
                w.Ellipse(16, -14, 16, 9, fairy, Vg.Col(80, 160, 210), 1.2f);
                w.Ellipse(12, 2, 10, 6, fairy, Vg.Col(80, 160, 210), 1.2f);
                w.Circle(18, -15, 2, Vg.Col(255, 255, 255, 180 + (int)(60 * MathF.Sin(time * 5))));
                break;
            case "wing_butterfly":
            {
                var a = Vg.Col(250, 150, 60, 230);
                var b = Vg.Col(240, 90, 150, 230);
                w.Ellipse(15, -13, 15, 11, a, line, 1.2f);
                w.Ellipse(12, 4, 10, 7, b, line, 1.2f);
                w.Circle(18, -14, 4, Vg.Col(255, 240, 200));
                w.Circle(12, 4, 2.5f, Vg.Col(255, 240, 200));
                break;
            }

            case "wing_angel":
            case "wing_chocobo":
            {
                var angel = style == "wing_angel";
                var col = angel ? Vg.Col(255, 255, 255) : Vg.Col(250, 214, 80);
                var edge = angel ? Vg.Col(190, 200, 220) : Vg.Col(200, 150, 40);
                w.Ellipse(14, -10, 15, 9, col, edge, 1.2f);
                w.Ellipse(20, -4, 11, 6, col, edge, 1.2f);
                w.Ellipse(10, 1, 9, 5, col, edge, 1.2f);
                if (!angel)
                    w.Ellipse(26, -9, 6, 3, Vg.Col(240, 190, 50), edge, 1f);
                break;
            }

            case "wing_ice":
            case "wing_crystal":
            {
                var ice = style == "wing_ice";
                var fill = ice ? Vg.Col(190, 230, 255, 200) : Vg.Hsv(0.55f + (MathF.Sin(time) * 0.1f), 0.4f, 1f, 170);
                var edge = ice ? Vg.Col(110, 170, 220) : Vg.Col(255, 255, 255, 200);
                w.Poly(new Vector2[] { new(0, 0), new(14, -26), new(22, -10) }, fill, edge, 1.2f);
                w.Poly(new Vector2[] { new(2, 0), new(28, -18), new(26, -4) }, fill, edge, 1.2f);
                w.Poly(new Vector2[] { new(2, 2), new(24, 6), new(12, 9) }, fill, edge, 1.2f);
                w.Circle(16, -14, 1.5f, Vg.Col(255, 255, 255, 120 + (int)(120 * MathF.Abs(MathF.Sin(time * 3)))));
                break;
            }

            case "wing_fire":
            {
                for (var i = 0; i < 4; i++)
                {
                    var flick = MathF.Sin((time * 10) + (i * 1.7f)) * 2;
                    var col = Vg.Mix(Vg.Col(255, 80, 30, 220), Vg.Col(255, 220, 80, 220), i / 3f);
                    var s = 1 - (i * 0.2f);
                    w.Fan(new Vector2(10 * s, -6 * s), new Vector2[] { new(0, 0), new(10 * s, (-20 * s) + flick), new(26 * s, (-24 * s) - flick), new(22 * s, -10 * s), new(28 * s, (-2 * s) + flick), new(8 * s, 4 * s) }, col);
                }

                break;
            }

            case "wing_dragon":
            {
                var fill = Vg.Col(60, 150, 120);
                Bat(new Vector2[] { new(0, 0), new(8, -20), new(34, -28), new(26, -15), new(36, -10), new(24, -4), new(30, 6), new(8, 4) }, fill, Vg.Col(30, 90, 70));
                w.Tri(8, -20, 11, -25, 12, -19, Vg.Col(230, 220, 190));
                w.Tri(34, -28, 39, -31, 36, -25, Vg.Col(230, 220, 190));
                break;
            }

            default:
            {
                var bat = style == "wing_bat";
                var fill = style switch
                {
                    "wing_bat" => Vg.Col(60, 50, 70),
                    "wing_teal" => Vg.Col(60, 170, 170),
                    "wing_pink" => Vg.Col(235, 130, 175),
                    "wing_orange" => Vg.Col(240, 150, 60),
                    _ => Vg.Col(140, 100, 190),
                };
                var pts = bat
                    ? new Vector2[] { new(0, 0), new(8, -18), new(30, -24), new(24, -12), new(33, -8), new(22, -3), new(26, 6), new(8, 4) }
                    : new Vector2[] { new(0, 0), new(10, -16), new(26, -20), new(22, -12), new(28, -6), new(19, -3), new(22, 4), new(8, 4) };
                w.Fan(new Vector2(12, -6), pts, fill, line, 1.5f);
                w.Line(2, -1, 24, -17, Vg.Darken(fill, 0.3f), 1f);
                break;
            }
        }
    }

    /// <summary>Accesorios. Los del cuello van delante (front), a la altura de la barbilla, porque la cabeza tapa el cuello;
    /// los que se cuelgan del cuerpo (bolsa, laúd, mochila...) van detrás de la cabeza.</summary>
    private static void DrawNeckwear(Vg vg, MogLook look, Geo g, uint line, float time, bool front)
    {
        var ny = front ? g.HeadY + g.HeadRy - 3 : g.BodyY - g.BodyRy + 4;
        var form = look.Form;
        uint? scarf = look.Accessory == "acc_scarf" ? Vg.Col(220, 60, 60)
            : form == Form.Scholar ? Vg.Col(70, 110, 190)
            : form == Form.Chef ? Vg.Col(225, 70, 60)
            : form == Form.Adventurer ? Vg.Col(90, 140, 70)
            : null;
        if (front && scarf is { } sc)
        {
            vg.Ellipse(0, ny, g.BodyRx * 0.85f, 4.5f, sc, line, 1.4f);
            vg.Poly(new Vector2[] { new(6, ny), new(13, ny), new(15, ny + 13), new(9, ny + 12) }, sc, line, 1.2f);
        }

        if (front && look.Accessory == "acc_bowtie")
        {
            var c = Vg.Col(60, 80, 160);
            vg.Tri(0, ny + 1, -9, ny - 4, -9, ny + 6, c, line, 1.2f);
            vg.Tri(0, ny + 1, 9, ny - 4, 9, ny + 6, c, line, 1.2f);
            vg.Circle(0, ny + 1, 2.2f, Vg.Darken(c, 0.2f), line, 1f);
        }

        if (front && look.Accessory == "acc_bell")
        {
            vg.Ellipse(0, ny, g.BodyRx * 0.8f, 3, Vg.Col(200, 50, 60), line, 1.2f);
            var swing = MathF.Sin(time * 4) * 1.2f;
            vg.Circle(swing, ny + 5, 4.2f, Gold, GoldDark, 1.2f);
            vg.Line(swing - 2.5f, ny + 6, swing + 2.5f, ny + 6, GoldDark, 1f);
        }

        var acc = look.Accessory;
        if (acc == "acc_none")
            acc = form == Form.Courier ? "acc_satchel" : form == Form.Bard ? "acc_lute" : acc;

        if (front && acc == "acc_pearls")
        {
            for (var i = -4; i <= 4; i++)
                vg.Circle(i * g.BodyRx * 0.17f, ny + 2 + (MathF.Abs(i) * -0.4f) + 1.6f, 2, Vg.Col(250, 248, 240), Vg.Col(200, 190, 180), 0.8f);
        }

        if (!front && acc == "acc_satchel")
        {
            vg.Line(-g.BodyRx * 0.7f, ny, g.BodyRx * 0.8f, g.BodyY + 6, Vg.Col(120, 80, 45), 2.4f);
            vg.Rect(g.BodyRx * 0.35f, g.BodyY + 2, g.BodyRx * 1.15f, g.BodyY + 13, Vg.Col(170, 115, 65), line, 1.2f);
            vg.Rect(g.BodyRx * 0.35f, g.BodyY + 2, g.BodyRx * 1.15f, g.BodyY + 6, Vg.Col(150, 100, 55), line, 1f);
            vg.Heart(g.BodyRx * 0.75f, g.BodyY + 9, 2.2f, Vg.Col(220, 60, 70));
        }

        if (!front && acc == "acc_lute")
        {
            var lx = -g.BodyRx - 4;
            vg.Line(lx + 2, g.BodyY - 4, lx + 12, g.BodyY - 22, Vg.Col(120, 75, 40), 2.6f);
            vg.Ellipse(lx, g.BodyY + 2, 7, 8.5f, Vg.Col(200, 140, 70), line, 1.3f);
            vg.Circle(lx, g.BodyY + 1, 2.2f, Vg.Col(90, 55, 30));
        }

        if (front && acc == "acc_flower")
        {
            var fx = -g.HeadRx * 0.62f;
            var fy = g.HeadY - (g.HeadRy * 0.62f);
            for (var p = 0; p < 5; p++)
            {
                var a = p * MathF.Tau / 5;
                vg.Circle(fx + (MathF.Cos(a) * 3.4f), fy + (MathF.Sin(a) * 3.4f), 2.8f, Vg.Col(255, 255, 255), line, 0.8f);
            }

            vg.Circle(fx, fy, 2.2f, Vg.Col(250, 200, 60));
        }

        if (front && acc == "acc_crystal")
        {
            vg.Arc(0, ny - 2, g.BodyRx * 0.55f, 7, 0.2f, MathF.PI - 0.2f, Vg.Col(220, 200, 120), 1);
            var pulse = 0.7f + (0.3f * MathF.Sin(time * 2.5f));
            vg.Poly(new Vector2[] { new(0, ny + 2), new(3.5f, ny + 6), new(0, ny + 12), new(-3.5f, ny + 6) }, Vg.Col(120, 200, 255, (int)(255 * pulse)), Vg.Col(60, 120, 200), 1);
        }

        if (front && acc == "acc_bandana")
        {
            var c = Vg.Col(230, 110, 50);
            vg.Ellipse(0, ny, g.BodyRx * 0.8f, 3.5f, c, line, 1.2f);
            vg.Tri(-8, ny + 1, 8, ny + 1, 0, ny + 12, c, line, 1.2f);
            vg.Circle(-2, ny + 4, 1, Vg.Col(255, 240, 220));
            vg.Circle(2, ny + 7, 1, Vg.Col(255, 240, 220));
        }

        if (!front && acc == "acc_backpack")
        {
            var c = Vg.Col(90, 140, 110);
            vg.Rect(-g.BodyRx - 7, g.BodyY - 10, -g.BodyRx + 3, g.BodyY + 10, c, line, 1.2f);
            vg.Rect(g.BodyRx - 3, g.BodyY - 10, g.BodyRx + 7, g.BodyY + 10, c, line, 1.2f);
            vg.Line(-g.BodyRx * 0.55f, ny, -g.BodyRx * 0.5f, g.BodyY + 8, Vg.Darken(c, 0.25f), 2.4f);
            vg.Line(g.BodyRx * 0.55f, ny, g.BodyRx * 0.5f, g.BodyY + 8, Vg.Darken(c, 0.25f), 2.4f);
        }

        if (!front && acc == "acc_umbrella")
        {
            var hx = g.BodyRx + 3;
            var sway = MathF.Sin(time * 1.5f) * 0.6f;
            vg.Line(hx, g.BodyY + 2, hx + 4 + sway, g.HeadY - g.HeadRy - 12, Vg.Col(110, 80, 60), 1.8f);
            vg.Arc(hx, g.BodyY + 4, 3, 3, 0, MathF.PI, Vg.Col(110, 80, 60), 1.6f);
            var top = new Vector2(hx + 4 + sway, g.HeadY - g.HeadRy - 12);
            vg.Poly(new Vector2[] { top + new Vector2(-22, 10), top + new Vector2(-12, 0), top + new Vector2(0, -4), top + new Vector2(12, 0), top + new Vector2(22, 10) }, Vg.Col(120, 180, 240), line, 1.3f);
            vg.Line(top.X, top.Y - 4, top.X, top.Y - 8, line, 1.4f);
        }

        if (front && acc == "acc_leafscarf")
        {
            var c = Vg.Col(80, 160, 90);
            vg.Ellipse(0, ny, g.BodyRx * 0.85f, 4.5f, c, line, 1.4f);
            vg.Poly(new Vector2[] { new(-6, ny), new(-13, ny), new(-15, ny + 13), new(-9, ny + 12) }, c, line, 1.2f);
            for (var i = -2; i <= 2; i++)
                vg.Ellipse(i * g.BodyRx * 0.3f, ny, 2.2f, 1.2f, Vg.Col(170, 220, 120));
        }

        if (!front && acc == "acc_wateringcan")
        {
            var can = vg;
            can.Origin = vg.P(-g.BodyRx - 6, g.BodyY + 6);
            can.Scale *= 0.55f;
            can.Stretch = new Vector2(-1, 1);
            GardenPainter.WateringCan(can, 0.2f);
        }

        if (front && acc == "acc_medal")
        {
            vg.Line(-5, ny - 2, 0, ny + 6, Vg.Col(60, 90, 200), 2.4f);
            vg.Line(5, ny - 2, 0, ny + 6, Vg.Col(200, 50, 60), 2.4f);
            vg.Circle(0, ny + 10, 5, Gold, GoldDark, 1.2f);
            vg.Star(0, ny + 10, 2.6f, Vg.Col(255, 245, 190), MathF.Sin(time) * 0.2f);
        }

        if (front && acc == "acc_dice")
        {
            vg.Arc(0, ny - 2, g.BodyRx * 0.55f, 7, 0.2f, MathF.PI - 0.2f, Vg.Col(200, 200, 210), 1);
            var spin = MathF.Sin(time * 1.5f) * 0.25f;
            var d = vg;
            d.Origin = vg.P(0, ny + 9);
            d.Rotation = spin;
            d.Rect(-4.5f, -4.5f, 4.5f, 4.5f, Vg.Col(250, 250, 245), line, 1.1f);
            d.Circle(-2, -2, 0.9f, Vg.Col(200, 40, 60));
            d.Circle(0, 0, 0.9f, Vg.Col(200, 40, 60));
            d.Circle(2, 2, 0.9f, Vg.Col(200, 40, 60));
        }
    }

    /// <summary>Cascos de música: van sobre la cabeza, por encima del sombrero.</summary>
    private static void DrawHeadphones(Vg vg, Geo g, uint line)
    {
        var c = Vg.Col(70, 70, 90);
        vg.Arc(0, g.HeadY - 2, g.HeadRx + 1, g.HeadRy + 1, MathF.PI + 0.25f, MathF.Tau - 0.25f, c, 3);
        foreach (var side in new[] { -1, 1 })
        {
            vg.Ellipse(side * (g.HeadRx - 1), g.HeadY - 2, 5, 7.5f, Vg.Col(240, 110, 140), line, 1.3f);
            vg.Ellipse(side * (g.HeadRx - 1), g.HeadY - 2, 2.5f, 4.5f, c);
        }
    }

    /// <summary>Media elipse rellenable (la parte de arriba), para gorros y cascos.</summary>
    private static Vector2[] HalfDome(float cx, float cy, float rx, float ry)
    {
        var pts = new Vector2[15];
        for (var i = 0; i < pts.Length; i++)
        {
            var a = MathF.PI + (i * MathF.PI / (pts.Length - 1));
            pts[i] = new Vector2(cx + (MathF.Cos(a) * rx), cy + (MathF.Sin(a) * ry));
        }

        return pts;
    }

    /// <summary>Aura de la segunda evolución: dos halos dorados suaves y cuatro destellos que suben y se apagan.</summary>
    private static void AscendedAura(Vg vg, Geo g, float time)
    {
        var s = vg;
        s.Scale *= g.Size;
        var pulse = 0.5f + (MathF.Sin(time * 1.6f) * 0.5f);
        var cy = (g.HeadY + g.BodyY) * 0.5f;
        s.Ellipse(0, cy, g.HeadRx + 18, (g.HeadRy * 2) + 18, Vg.Col(255, 220, 120, (int)(30 + (pulse * 25))));
        s.Ellipse(0, cy, g.HeadRx + 9, (g.HeadRy * 2) + 8, Vg.Col(255, 235, 160, (int)(35 + (pulse * 30))));
        for (var i = 0; i < 4; i++)
        {
            var k = ((time * 0.35f) + (i * 0.25f)) % 1;
            var x = MathF.Sin((i * 2.1f) + (time * 0.5f)) * (g.HeadRx + 10);
            var y = cy + 20 - (k * 70);
            s.Star(x, y, 2.6f * (1 - k) + 0.6f, Vg.Col(255, 240, 170, (int)(230 * (1 - k))), time + i);
        }
    }

    private static void DrawHat(Vg vg, MogLook look, Geo g, uint line, float time)
    {
        var top = g.HeadY - g.HeadRy + 3;
        var hat = look.Hat;
        if (hat == "hat_none")
        {
            hat = look.Form switch
            {
                Form.Chef => "form_chef",
                Form.Royal => "form_crown",
                Form.Playful => "form_band",
                Form.Adventurer => "form_bandana",
                Form.Courier => "form_courier",
                Form.Bard => "form_bard",
                Form.Dreamer => "hat_nightcap",
                Form.Mage => "form_mage",
                Form.Gardener => "form_gardener",
                Form.Sweetheart => "form_heart",
                _ => "hat_none",
            };
        }

        // Los sombreros dibujados a tamaño fijo se agrandan con la cabeza (las cabezas anchas los dejaban diminutos).
        // Los que ya siguen el contorno de la cabeza se quedan como están.
        if (hat is not ("hat_cat" or "hat_headband" or "hat_chocobo" or "form_band" or "form_bandana"))
        {
            var k = 1.25f * g.HeadRx / 31f;
            var anchor = vg.P(0, top + 2);
            vg.Origin += (anchor - vg.Origin) * (1 - k);
            vg.Scale *= k;
        }

        switch (hat)
        {
            case "hat_party":
            {
                var c1 = Vg.Col(90, 170, 240);
                vg.Tri(-11, top + 3, 11, top + 3, 3, top - 24, c1, line, 1.4f);
                vg.Line(-6, top - 4, 7, top - 1, Vg.Col(255, 220, 80), 2.2f);
                vg.Line(-2, top - 13, 5, top - 11, Vg.Col(255, 220, 80), 2.2f);
                vg.Circle(3, top - 25, 3, Vg.Col(255, 220, 80), line, 1f);
                break;
            }

            case "hat_santa":
            {
                var red = Vg.Col(210, 40, 50);
                vg.Poly(new Vector2[] { new(-17, top + 3), new(17, top + 3), new(8, top - 12), new(-2, top - 16) }, red, line, 1.4f);
                vg.Tri(-2, top - 16, 8, top - 12, 22, top - 4, red, line, 1.4f);
                vg.Ellipse(0, top + 3, 19, 4.5f, Vg.Col(250, 250, 250), line, 1.4f);
                vg.Circle(23, top - 3, 4, Vg.Col(250, 250, 250), line, 1.2f);
                break;
            }

            case "hat_beret":
            {
                var c = Vg.Col(150, 40, 70);
                vg.Ellipse(-3, top - 2, 19, 7, c, line, 1.4f);
                vg.Line(-3, top - 9, -2, top - 12, line, 2f);
                break;
            }

            case "hat_flower":
            {
                for (var i = 0; i < 5; i++)
                {
                    var x = -20 + (i * 10);
                    var y = top + 4 - (MathF.Sin((i / 4f) * MathF.PI) * 6);
                    var petal = i % 2 == 0 ? Vg.Col(255, 170, 200) : Vg.Col(255, 230, 120);
                    for (var p = 0; p < 5; p++)
                    {
                        var a = (p * MathF.Tau / 5) + (time * 0.3f);
                        vg.Circle(x + (MathF.Cos(a) * 3), y + (MathF.Sin(a) * 3), 2.4f, petal);
                    }

                    vg.Circle(x, y, 1.8f, Vg.Col(240, 150, 40));
                }

                break;
            }

            case "hat_wizard":
            {
                var c = Vg.Col(70, 70, 170);
                vg.Ellipse(0, top + 2, 21, 5, c, line, 1.4f);
                vg.Poly(new Vector2[] { new(-12, top + 1), new(12, top + 1), new(6, top - 22), new(2, top - 34) }, c, line, 1.4f);
                vg.Star(-1, top - 9, 4, Vg.Col(255, 225, 90), time);
                vg.Star(5, top - 20, 2.6f, Vg.Col(255, 225, 90), -time);
                break;
            }

            case "hat_tophat":
            {
                var c = Vg.Col(40, 36, 48);
                vg.Ellipse(0, top + 2, 19, 4.5f, c, line, 1.4f);
                vg.Rect(-11, top - 20, 11, top + 1, c, line, 1.4f);
                vg.Rect(-11, top - 4, 11, top, Vg.Col(200, 50, 60));
                break;
            }

            case "hat_beanie":
            {
                // Gorro de lana con canalé, vuelta y pompón.
                var c = Vg.Col(80, 150, 200);
                vg.Poly(HalfDome(0, top + 5, 19, 17), c, line, 1.4f);
                for (var i = -2; i <= 2; i++)
                    vg.Line(i * 6.5f, top + 2, i * 4.5f, top - 9 + (MathF.Abs(i) * 2.5f), Vg.Darken(c, 0.18f), 1.3f);
                vg.Rect(-20, top, 20, top + 7, Vg.Darken(c, 0.15f), line, 1.2f);
                for (var i = -3; i <= 3; i++)
                    vg.Line(i * 5.5f, top + 1, i * 5.5f, top + 6, Vg.Darken(c, 0.3f), 1);
                vg.Circle(0, top - 13, 4.5f, Vg.Col(250, 250, 250), line, 1.1f);
                break;
            }

            case "hat_cap":
            case "form_courier":
            {
                var c = hat == "form_courier" ? Vg.Col(200, 50, 50) : Vg.Col(60, 110, 200);
                vg.Ellipse(0, top - 1, 17, 9, c, line, 1.4f);
                vg.Ellipse(11, top + 3, 13, 3.5f, Vg.Darken(c, 0.2f), line, 1.2f);
                if (hat == "form_courier")
                    vg.Heart(-2, top - 3, 3, Vg.Col(250, 220, 90));
                break;
            }

            case "form_gardener":
            {
                // Sombrero de paja con cinta verde y una flor.
                var c = Vg.Col(236, 206, 120);
                vg.Ellipse(0, top + 2, 25, 5.5f, c, line, 1.4f);
                vg.Ellipse(0, top - 5, 13, 8.5f, c, line, 1.4f);
                vg.Rect(-13, top - 3, 13, top + 1, Vg.Col(90, 160, 80));
                for (var i = 0; i < 5; i++)
                {
                    var a = (i * MathF.PI * 2 / 5) + (time * 0.3f);
                    vg.Circle(9 + (MathF.Cos(a) * 3.2f), top - 3 + (MathF.Sin(a) * 3.2f), 2.4f, Vg.Col(250, 150, 180));
                }

                vg.Circle(9, top - 3, 1.8f, Vg.Col(255, 225, 110));
                break;
            }

            case "form_heart":
            {
                // Diadema rosa con un corazón que late.
                vg.Arc(0, top + 6, 22, 12, MathF.PI * 1.08f, MathF.PI * 1.92f, Vg.Col(240, 120, 160), 3f);
                var beat = 1 + (MathF.Max(0, MathF.Sin(time * 5)) * 0.15f);
                vg.Heart(0, top - 7, 6.5f * beat, Vg.Col(235, 70, 110));
                vg.Heart(-1.5f, top - 8.5f, 2f * beat, Vg.Col(255, 200, 215));
                break;
            }

            case "hat_straw":
            {
                var c = Vg.Col(236, 206, 120);
                vg.Ellipse(0, top + 2, 27, 6, c, line, 1.4f);
                vg.Ellipse(0, top - 5, 14, 9, c, line, 1.4f);
                vg.Rect(-14, top - 3, 14, top + 1, Vg.Col(210, 60, 60));
                break;
            }

            case "hat_bunny":
            {
                foreach (var side in new[] { -1, 1 })
                {
                    vg.Ellipse(side * 9, top - 16, 5.5f, 15, Vg.Col(250, 250, 252), line, 1.4f);
                    vg.Ellipse(side * 9, top - 15, 2.8f, 11, Vg.Col(250, 190, 205));
                }

                vg.Arc(0, top + 6, 19, 8, MathF.PI + 0.3f, MathF.Tau - 0.3f, Vg.Col(250, 250, 252), 4);
                break;
            }

            case "hat_pirate":
            {
                // Tricornio con ribete dorado y calavera.
                var c = Vg.Col(40, 36, 44);
                vg.Poly(new Vector2[] { new(-26, top + 3), new(-19, top - 8), new(-8, top - 14), new(8, top - 14), new(19, top - 8), new(26, top + 3) }, c, line, 1.4f);
                vg.Line(-24, top + 2, 24, top + 2, Gold, 1.8f);
                vg.Circle(0, top - 6, 3.6f, Vg.Col(250, 250, 250));
                vg.Circle(-1.3f, top - 6.5f, 0.9f, c);
                vg.Circle(1.3f, top - 6.5f, 0.9f, c);
                vg.Line(-4, top - 1, 4, top + 0.5f, Vg.Col(250, 250, 250), 1.3f);
                vg.Line(4, top - 1, -4, top + 0.5f, Vg.Col(250, 250, 250), 1.3f);
                break;
            }

            case "hat_nightcap":
            {
                var c = Vg.Col(110, 130, 210);
                vg.Poly(new Vector2[] { new(-17, top + 3), new(17, top + 3), new(10, top - 10), new(-4, top - 13) }, c, line, 1.4f);
                vg.Tri(-4, top - 13, 10, top - 10, 26, top + 6, c, line, 1.4f);
                vg.Ellipse(0, top + 3, 19, 4, Vg.Col(240, 240, 250), line, 1.2f);
                vg.Circle(27, top + 8, 3.6f, Vg.Col(250, 240, 150), line, 1.1f);
                vg.Star(-6, top - 4, 2.2f, Vg.Col(250, 240, 150));
                break;
            }

            case "hat_halo":
            {
                var glow = 0.6f + (0.4f * MathF.Sin(time * 2));
                vg.Ellipse(0, top - 14, 14, 4, 0, Vg.Col(255, 230, 120, (int)(150 + (100 * glow))), 3.2f);
                break;
            }

            case "hat_witch":
            {
                var c = Vg.Col(90, 50, 130);
                vg.Ellipse(0, top + 2, 26, 6, c, line, 1.4f);
                vg.Poly(new Vector2[] { new(-12, top + 1), new(12, top + 1), new(8, top - 20), new(18, top - 32), new(1, top - 22) }, c, line, 1.4f);
                vg.Rect(-12, top - 4, 12, top + 1, Vg.Col(240, 150, 50));
                vg.Rect(-3, top - 5, 3, top + 2, Vg.Col(250, 220, 90), line, 1);
                break;
            }

            case "hat_cat":
            {
                var c = Vg.Col(60, 55, 70);
                vg.Arc(0, g.HeadY + 4, g.HeadRx - 1, g.HeadRy - 2, MathF.PI + 0.6f, MathF.Tau - 0.6f, c, 3.4f);
                foreach (var side in new[] { -1, 1 })
                {
                    vg.Tri(side * 8, top + 3, side * 20, top + 1, side * 16, top - 13, c, line, 1.3f);
                    vg.Tri(side * 11, top + 1, side * 17, top, side * 15, top - 8, Vg.Col(240, 160, 180));
                }

                break;
            }

            case "hat_sprout":
            {
                var sway = MathF.Sin(time * 2) * 1.5f;
                vg.Curve(4, top + 2, 4, top - 6, 4 + sway, top - 12, Vg.Col(80, 150, 70), 2.2f);
                vg.Ellipse(-2 + sway, top - 14, 7, 3.5f, Vg.Col(110, 190, 90), line, 1.1f);
                vg.Ellipse(10 + sway, top - 15, 7, 3.5f, Vg.Col(100, 180, 85), line, 1.1f);
                break;
            }

            case "hat_mushroom":
            {
                var c = Vg.Col(220, 60, 60);
                vg.Arc(0, top + 6, 22, 18, MathF.PI, MathF.Tau, c, 12);
                vg.Ellipse(0, top + 4, 23, 4, Vg.Col(245, 235, 215), line, 1.2f);
                vg.Circle(-9, top - 6, 3, Vg.Col(255, 255, 255));
                vg.Circle(5, top - 10, 3.6f, Vg.Col(255, 255, 255));
                vg.Circle(13, top - 2, 2.4f, Vg.Col(255, 255, 255));
                break;
            }

            case "hat_viking":
            {
                // Casco vikingo de metal con cuernos.
                var metal = Vg.Col(170, 175, 185);
                foreach (var side in new[] { -1, 1 })
                {
                    vg.Curve(side * 14, top - 2, side * 28, top - 6, side * 26, top - 22, line, 7);
                    vg.Curve(side * 14, top - 2, side * 28, top - 6, side * 26, top - 22, Vg.Col(245, 235, 210), 5);
                }

                vg.Poly(HalfDome(0, top + 5, 18, 16), metal, line, 1.4f);
                vg.Line(0, top - 10, 0, top + 1, Vg.Darken(metal, 0.2f), 2);
                vg.Rect(-19, top + 1, 19, top + 6, Vg.Col(140, 110, 70), line, 1.2f);
                for (var i = -2; i <= 2; i++)
                    vg.Circle(i * 7, top + 3.5f, 1, Vg.Col(230, 220, 190));
                break;
            }

            case "hat_bow":
            {
                var c = Vg.Col(245, 120, 170);
                var bx = 6f;
                vg.Tri(bx, top - 2, bx - 15, top - 12, bx - 13, top + 6, c, line, 1.3f);
                vg.Tri(bx, top - 2, bx + 15, top - 12, bx + 13, top + 6, c, line, 1.3f);
                vg.Circle(bx, top - 2, 3.6f, Vg.Darken(c, 0.15f), line, 1.1f);
                break;
            }

            case "hat_cowboy":
            {
                var c = Vg.Col(150, 100, 60);
                vg.Curve(-28, top - 4, 0, top + 10, 28, top - 4, c, 5);
                vg.Poly(new Vector2[] { new(-12, top + 2), new(12, top + 2), new(10, top - 14), new(3, top - 10), new(-3, top - 14), new(-10, top - 14) }, c, line, 1.4f);
                vg.Rect(-12, top - 3, 12, top + 1, Vg.Col(90, 60, 35));
                break;
            }

            case "hat_miner":
            {
                var c = Vg.Col(240, 190, 50);
                vg.Ellipse(0, top + 1, 24, 5, Vg.Darken(c, 0.15f), line, 1.3f);
                vg.Arc(0, top + 1, 17, 16, MathF.PI, MathF.Tau, c, 0);
                vg.Ellipse(0, top - 6, 17, 10, c, line, 1.4f);
                vg.Rect(-17, top - 2, 17, top + 1, c);
                vg.Line(0, top - 15, 0, top - 4, Vg.Darken(c, 0.2f), 1.2f);
                vg.Circle(0, top - 5, 4.5f, Vg.Col(255, 250, 200), line, 1.1f);
                vg.Circle(0, top - 5, 7 + MathF.Sin(time * 3), Vg.Col(255, 240, 150, 60));
                break;
            }

            case "hat_horns":
            {
                var c = Vg.Col(200, 60, 40);
                var tip = Vg.Col(255, 200, 80);
                foreach (var s in new[] { -1, 1 })
                {
                    vg.Poly(new Vector2[] { new(s * 8, top + 4), new(s * 15, top + 2), new(s * 22, top - 10), new(s * 20, top - 18), new(s * 14, top - 8) }, c, line, 1.3f);
                    vg.Circle(s * 20, top - 17, 2, tip);
                }

                vg.Circle(0, top + 1, 2.4f + MathF.Sin(time * 4) * 0.4f, Vg.Col(255, 150, 60));
                break;
            }

            case "hat_laurel":
            {
                var leaf = Vg.Col(110, 170, 80);
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 5; i++)
                    {
                        var a = MathF.PI + (s > 0 ? MathF.PI : 0) - (s * (0.35f + (i * 0.28f)));
                        var px = MathF.Cos(a) * 19;
                        var py = top + 2 + (MathF.Sin(a) * 6) - (i * 1.2f);
                        vg.Ellipse(px, py, 4.5f, 2.4f, leaf, line, 0.8f);
                    }
                }

                vg.Circle(0, top - 1, 3, Gold, GoldDark, 1);
                break;
            }

            case "hat_gardener":
            {
                var c = Vg.Col(240, 215, 140);
                vg.Ellipse(0, top + 2, 29, 7, c, line, 1.4f);
                vg.Ellipse(0, top - 4, 15, 9, c, line, 1.4f);
                vg.Rect(-15, top - 2, 15, top + 2, Vg.Col(90, 160, 90));
                vg.Circle(10, top - 1, 3, Vg.Col(255, 190, 210), line, 0.8f);
                vg.Circle(10, top - 1, 1.2f, Vg.Col(250, 210, 80));
                break;
            }

            case "hat_graduation":
            {
                var c = Vg.Col(40, 40, 55);
                vg.Rect(-12, top - 6, 12, top + 2, c, line, 1.3f);
                vg.Poly(new Vector2[] { new(-22, top - 8), new(0, top - 16), new(22, top - 8), new(0, top) }, c, line, 1.3f);
                var swing = MathF.Sin(time * 2) * 2;
                vg.Line(0, top - 8, 16 + swing, top - 4, Vg.Col(250, 200, 70), 1.4f);
                vg.Line(16 + swing, top - 4, 17 + swing, top + 6, Vg.Col(250, 200, 70), 2.2f);
                break;
            }

            case "hat_headband":
            {
                var c = Vg.Col(70, 140, 230);
                vg.Arc(0, g.HeadY + 4, g.HeadRx - 1, g.HeadRy - 2, MathF.PI + 0.5f, MathF.Tau - 0.5f, c, 5);
                vg.Line(-g.HeadRx + 4, g.HeadY - 8, -g.HeadRx - 4, g.HeadY - 2, c, 2.6f);
                vg.Line(-g.HeadRx + 4, g.HeadY - 8, -g.HeadRx - 2, g.HeadY + 2, c, 2.6f);
                break;
            }

            case "hat_chocobo":
            {
                var yellow = Vg.Col(250, 215, 80);
                vg.Arc(0, g.HeadY + 2, g.HeadRx + 1, g.HeadRy + 1, MathF.PI + 0.15f, MathF.Tau - 0.15f, yellow, 8);
                for (var i = -1; i <= 1; i++)
                    vg.Tri(i * 5 - 3, top + 2, i * 5 + 3, top + 2, (i * 7), top - 12 - ((1 - Math.Abs(i)) * 4), yellow, line, 1.1f);
                vg.Tri(-6, top + 6, 6, top + 6, 0, top + 13, Vg.Col(240, 150, 50), line, 1.1f);
                vg.Circle(-9, top + 3, 1.6f, line);
                vg.Circle(9, top + 3, 1.6f, line);
                break;
            }

            case "form_bard":
            {
                var c = Vg.Col(70, 140, 80);
                vg.Ellipse(-3, top - 2, 19, 7, c, line, 1.4f);
                vg.Curve(6, top - 5, 18, top - 22, 30, top - 18, Vg.Col(220, 70, 60), 3);
                break;
            }

            case "form_mage":
            {
                var c = Vg.Col(50, 50, 90);
                vg.Ellipse(0, top + 2, 22, 5, c, line, 1.4f);
                vg.Poly(new Vector2[] { new(-12, top + 1), new(12, top + 1), new(10, top - 18), new(-2, top - 36) }, c, line, 1.4f);
                vg.Rect(-12, top - 4, 12, top + 1, Vg.Col(220, 180, 70));
                break;
            }

            case "form_chef":
            case "hat_chef":
            {
                var w = Vg.Col(252, 252, 252);
                vg.Rect(-13, top - 7, 13, top + 3, w, line, 1.4f);
                vg.Circle(-9, top - 13, 8, w, line, 1.4f);
                vg.Circle(9, top - 13, 8, w, line, 1.4f);
                vg.Circle(0, top - 18, 9, w, line, 1.4f);
                vg.Rect(-12, top - 8, 12, top - 1, w);
                break;
            }

            case "form_crown":
            case "hat_crown":
            {
                var pts = new Vector2[] { new(-14, top + 2), new(-14, top - 10), new(-7, top - 4), new(0, top - 14), new(7, top - 4), new(14, top - 10), new(14, top + 2) };
                vg.Fan(new Vector2(0, top - 2), pts, Gold, GoldDark, 1.4f);
                vg.Circle(0, top - 3, 2.4f, Vg.Col(220, 50, 80));
                vg.Circle(-8, top - 1, 1.6f, Vg.Col(80, 160, 240));
                vg.Circle(8, top - 1, 1.6f, Vg.Col(80, 200, 120));
                break;
            }

            case "form_band":
            {
                var c = Vg.Col(240, 120, 40);
                vg.Arc(0, g.HeadY + 4, g.HeadRx - 1, g.HeadRy - 2, MathF.PI + 0.5f, MathF.Tau - 0.5f, c, 5);
                break;
            }

            case "form_bandana":
            {
                var c = Vg.Col(200, 60, 50);
                vg.Arc(0, g.HeadY + 2, g.HeadRx - 1, g.HeadRy - 1, MathF.PI + 0.3f, MathF.Tau - 0.3f, c, 6);
                var flutter = MathF.Sin(time * 6) * 2;
                vg.Tri(g.HeadRx - 6, g.HeadY - 12, g.HeadRx + 10, g.HeadY - 16 + flutter, g.HeadRx + 8, g.HeadY - 6 + flutter, c, line, 1f);
                break;
            }
        }
    }

    private static void DrawEgg(Vg vg, MogLook look, MogPose pose, float time)
    {
        var (fur, shade) = FurColors(look.Fur, time);
        vg.Ellipse(0, 1, 22, 5, Vg.Col(40, 25, 15, 50));
        vg.Origin += new Vector2(0, (pose.Bob - pose.Jump) * vg.Scale);
        vg.Rotation = pose.Tilt;

        // Un pompón grande y peludo con alitas y su antena.
        foreach (var side in new[] { -1, 1 })
            DrawWing(vg, look.Wings, side, new Vector2(side * 16, -26), 0.6f * Math.Clamp(look.WingSize, 0.5f, 1.8f), pose.Wing, Line, time);
        vg.Ellipse(0, -26, 23, 26, fur, Line, 2);
        vg.Ellipse(-7, -36, 8, 6, Vg.WithAlpha(Vg.Col(255, 255, 255), 0.5f));
        for (var i = 0; i < 8; i++)
        {
            var a = (i * MathF.Tau / 8) + 0.3f;
            vg.Line(MathF.Cos(a) * 14, -26 + (MathF.Sin(a) * 16), MathF.Cos(a) * 19, -26 + (MathF.Sin(a) * 21), shade, 1.2f);
        }

        if (look.HatchProgress > 0.45f)
        {
            vg.Outline(new Vector2[] { new(-12, -30), new(-6, -26), new(-9, -20), new(-3, -16) }, Line, 1.4f, false);
        }

        if (look.HatchProgress > 0.8f)
        {
            vg.Outline(new Vector2[] { new(14, -36), new(8, -32), new(12, -26), new(6, -22) }, Line, 1.4f, false);
        }

        var sway = pose.Sway;
        var tip = new Vector2(MathF.Sin(sway) * 12, -51 - (MathF.Cos(sway) * 12));
        vg.Curve(0, -51, 0, -58, tip.X, tip.Y, Line, 2);
        DrawPom(vg, look.PomShape, PomColor(look.Pom, time), new Vector2(tip.X, tip.Y - 5), 6.5f, Line, time);

        // Ojitos cerrados: está durmiendo dentro.
        vg.Arc(-7, -27, 3.5f, 2.5f, 0.2f, MathF.PI - 0.2f, Line, 1.8f);
        vg.Arc(7, -27, 3.5f, 2.5f, 0.2f, MathF.PI - 0.2f, Line, 1.8f);
        vg.Ellipse(-13, -21, 4, 2.4f, BlushCol);
        vg.Ellipse(13, -21, 4, 2.4f, BlushCol);
    }
}
