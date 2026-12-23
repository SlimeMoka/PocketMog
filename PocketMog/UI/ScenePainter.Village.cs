using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Lo que se ve del pueblo: esquina de la pantalla, tamaño, punto del plano que queda arriba a la izquierda y escala.</summary>
public readonly record struct TownCam(Vector2 Min, Vector2 Size, Vector2 At, float Scale)
{
    public Vector2 Max => Min + Size;

    public Vector2 ToScreen(Vector2 p) => Min + ((p - At) * Scale);

    public Vector2 ToTown(Vector2 screen) => At + ((screen - Min) / Scale);

    public float Left => At.X;

    public float Right => At.X + (Size.X / Scale);

    public float Up => At.Y;

    public float Down => At.Y + (Size.Y / Scale);

    /// <summary>¿Se ve algo de esa caja?</summary>
    public bool Sees(float x, float y, float half, float height, float below = 24) => x + half > Left && x - half < Right && y - height < Down && y + below > Up;
}

/// <summary>El pueblo por fuera: cielo, montes, hierba, calles, río, colina y playa.</summary>
public static partial class ScenePainter
{
    /// <summary>Hasta dónde llega el cielo por encima del plano.</summary>
    public const float VillageTop = -84;

    /// <summary>Donde empieza la hierba, por detrás de los negocios.</summary>
    private const float VillageHorizon = 128;

    private readonly record struct Look(uint Grass, uint Leaf, uint Leaf2, uint Pine, bool Snow);

    private static Look Seasonal() => Seasons.Now switch
    {
        Season.Spring => new(Vg.Col(146, 208, 112), Vg.Col(134, 200, 104), Vg.Col(168, 216, 116), Vg.Col(84, 156, 112), false),
        Season.Summer => new(Vg.Col(128, 196, 100), Vg.Col(92, 170, 92), Vg.Col(120, 188, 96), Vg.Col(72, 140, 100), false),
        Season.Autumn => new(Vg.Col(186, 188, 100), Vg.Col(236, 152, 72), Vg.Col(226, 110, 76), Vg.Col(96, 140, 92), false),
        _ => new(Vg.Col(214, 228, 232), Vg.Col(218, 232, 238), Vg.Col(200, 218, 228), Vg.Col(96, 150, 138), true),
    };

    /// <summary>El lienzo con las medidas del plano: c.P(x, y) da el punto de la pantalla.</summary>
    private static Ctx Ground(ImDrawListPtr dl, TownCam cam, float t)
    {
        var b = new Ctx(dl, cam.Min, cam.Max, t, Hour);
        return new Ctx(b, cam.Min - (cam.At * cam.Scale), cam.Scale / b.S);
    }

    /// <summary>Suelo del pueblo, con todo lo que nunca tapa a nadie. Empieza la cuenta de luces.</summary>
    public static void Village(ImDrawListPtr dl, TownCam cam, ICollection<string> works, float time, bool raining)
    {
        Lights.Clear();
        Lanterns.Clear();
        wideHouse = false;
        var c = Ground(dl, cam, time);
        var look = Seasonal();

        if (cam.Up < VillageHorizon + 30)
            VillageSky(dl, cam, time, raining, look);

        Lawn(c, cam, look);
        Shore(c, cam, look, works);
        Streets(c, cam, look);
        River(c, cam, look, works);
        Cliff(c, cam, look, works);
        if (works.Contains("flowers"))
        {
            foreach (var p in TownMap.Beds)
            {
                if (cam.Sees(p.X, p.Y, 40, 30))
                    FlowerBed(c, p.X, p.Y, look.Snow);
            }
        }
    }

    private static void VillageSky(ImDrawListPtr dl, TownCam cam, float t, bool raining, Look look)
    {
        // El cielo va por su cuenta: se mueve mucho menos que el pueblo.
        var u = cam.Scale;
        var top = cam.ToScreen(new Vector2(0, VillageTop)).Y;
        var low = cam.ToScreen(new Vector2(0, VillageHorizon + 26)).Y;
        var height = (low - top) * (330f / 268f);
        var spare = cam.Size.X * 0.16f;
        var off = spare * Math.Clamp(cam.At.X / (TownMap.Width - (cam.Size.X / u)), 0, 1);
        var c = new Ctx(dl, new Vector2(cam.Min.X - off, top), new Vector2(cam.Min.X - off + cam.Size.X + spare, top + height), t, Hour);
        const float hz = 262;
        Sky(c, raining ? Vg.Col(140, 150, 165) : Vg.Col(104, 172, 238), raining ? Vg.Col(188, 194, 204) : Vg.Col(216, 240, 252), hz, raining ? 1 : 0);
        Clouds(c, 40, raining ? Vg.Col(116, 122, 138, 235) : Vg.Col(255, 255, 255, 230), raining ? 2.2f : 0.9f);
        if (raining)
            Clouds(c, 84, Vg.Col(130, 136, 152, 220), 1.6f);
        var hill = Vg.Mix(look.Grass, Vg.Col(150, 190, 210), 0.3f);
        Hills(c, 236, hill, Vg.Darken(hill, 0.08f), 84);
    }

    // ---------------- Hierba ----------------

    private static void Lawn(Ctx c, TownCam cam, Look look)
    {
        var v = c.Vg;
        var top = VillageHorizon;
        var col = look.Grass;
        c.Dl.AddRectFilled(c.P(cam.Left, MathF.Max(top, cam.Up)), c.P(cam.Right, cam.Down), col);
        if (cam.Up < 300)
            c.Dl.AddRectFilledMultiColor(c.P(cam.Left, top), c.P(cam.Right, 300), Vg.Darken(col, 0.16f), Vg.Darken(col, 0.16f), col, col);

        // Rodales más claros y más oscuros, matas y florecillas: siempre en el mismo sitio.
        const float cw = 96, ch = 58;
        var (i0, i1) = ((int)MathF.Floor(cam.Left / cw) - 1, (int)MathF.Ceiling(cam.Right / cw) + 1);
        var (j0, j1) = (Math.Max((int)(top / ch), (int)MathF.Floor(cam.Up / ch) - 1), (int)MathF.Ceiling(cam.Down / ch) + 1);
        for (var j = j0; j <= j1; j++)
        {
            for (var i = i0; i <= i1; i++)
            {
                var seed = (i * 57) + (j * 131);
                var (x, y) = ((i + Rnd(seed, 1)) * cw, (j + Rnd(seed, 2)) * ch);
                if (y < top + 14)
                    continue;
                v.Ellipse(x, y, 44 + (Rnd(seed, 3) * 34), 11 + (Rnd(seed, 4) * 10), (i + j) % 2 == 0 ? Vg.WithAlpha(Vg.Lighten(col, 0.24f), 0.34f) : Vg.WithAlpha(Vg.Darken(col, 0.2f), 0.2f));
            }
        }

        for (var j = j0; j <= j1; j++)
        {
            for (var i = i0; i <= i1; i++)
            {
                for (var k = 0; k < 3; k++)
                {
                    var seed = (i * 57) + (j * 131) + (k * 911);
                    var (x, y) = ((i + Rnd(seed, 5)) * cw, (j + Rnd(seed, 6)) * ch);
                    if (y < top + 10)
                        continue;
                    var kind = Rnd(seed, 7);
                    if (look.Snow)
                    {
                        v.Curve(x - 9, y, x, y - 4, x + 10, y, Vg.WithAlpha(kind > 0.5f ? Craft.White : Vg.Col(160, 184, 206), 0.8f), 1.6f);
                        if (kind > 0.8f)
                            v.Star(x + 4, y - 8, 1.6f + MathF.Sin((c.T * 2) + seed), Craft.White);
                        continue;
                    }

                    if (kind < 0.62f)
                    {
                        var g = kind < 0.3f ? Vg.Lighten(col, 0.3f) : Vg.Darken(col, 0.24f);
                        var sway = MathF.Sin((c.T * 1.3f) + (x * 0.02f)) * 0.8f;
                        v.Tri(x - 4.4f, y, x - 1.6f, y, x - 5.4f + sway, y - 7, g);
                        v.Tri(x - 1.8f, y, x + 1.8f, y, x + sway, y - 10, g);
                        v.Tri(x + 1.6f, y, x + 4.4f, y, x + 5.6f + sway, y - 7, g);
                    }
                    else if (kind < 0.86f)
                    {
                        Span<uint> petals = [Vg.Col(255, 240, 140), Vg.Col(255, 172, 200), Craft.White, Vg.Col(204, 172, 250)];
                        var petal = petals[(int)(Rnd(seed, 8) * 3.99f)];
                        v.Line(x, y, x, y - 5, Vg.Darken(col, 0.34f), 1);
                        for (var p = 0; p < 5; p++)
                            v.Circle(x + (MathF.Cos(p * MathF.Tau / 5) * 2), y - 6 + (MathF.Sin(p * MathF.Tau / 5) * 1.8f), 1.5f, petal);
                        v.Circle(x, y - 6, 1.2f, Vg.Col(250, 200, 80));
                    }
                    else if (Seasons.Now == Season.Autumn)
                    {
                        v.Ellipse(x, y, 3.4f, 1.8f, k == 0 ? Vg.Col(226, 120, 70) : Vg.Col(240, 178, 84), Vg.Col(170, 90, 56), 0.7f);
                    }
                }
            }
        }

        // Arboleda del fondo, detrás de los negocios.
        if (cam.Up < top + 60)
        {
            const float step = 47;
            for (var i = (int)MathF.Floor((cam.Left - 60) / step); i <= (int)((cam.Right + 60) / step); i++)
            {
                var x = (i + (Rnd(i, 61) * 0.5f)) * step;
                if (MathF.Abs(x - 1868) < 40 || (x > TownMap.RiverX - 40 && x < TownMap.RiverX + TownMap.RiverW + 40))
                    continue;
                if (x > TownMap.RiverX)
                {
                    v.Ellipse(x, top + 6, 40, 14, Vg.Mix(look.Leaf, Vg.Col(226, 214, 150), 0.5f));
                    continue;
                }

                var y = top + 12 + (Rnd(i, 62) * 10);
                if (i % 3 == 0)
                    Pine(c, x, y, 66 + (Rnd(i, 63) * 20), Vg.Mix(look.Pine, look.Grass, 0.14f), look.Snow);
                else
                    Tree(c, x, y, 46 + (Rnd(i, 63) * 16), Vg.Mix(i % 2 == 0 ? look.Leaf : look.Leaf2, look.Grass, 0.16f), Vg.Col(136, 98, 78));
            }
        }
    }

    private static void FlowerBed(Ctx c, float x, float y, bool snow)
    {
        var v = Stand(c, x, y);
        var stone = Vg.Col(206, 198, 190);
        v.Ellipse(1, 3, 36, 13, Vg.Col(40, 40, 40, 50));
        v.Ellipse(0, 0, 34, 12, stone, Ink(stone), 1.4f);
        v.Ellipse(0, -1, 29, 9, Vg.Col(132, 94, 72), Vg.Col(96, 66, 54), 1);
        Span<uint> cols = [Vg.Col(248, 104, 124), Vg.Col(255, 214, 96), Vg.Col(255, 250, 250), Vg.Col(186, 146, 246), Vg.Col(255, 164, 100)];
        for (var i = 0; i < 17; i++)
        {
            var a = i * 2.4f;
            var d = MathF.Sqrt((i + 0.5f) / 17);
            var (px, py) = (MathF.Cos(a) * 26 * d, (MathF.Sin(a) * 7.4f * d) - 1);
            var sway = MathF.Sin((c.T * 1.4f) + i) * 0.7f;
            v.Line(px, py, px + sway, py - 8, Vg.Col(92, 156, 84), 1.4f);
            v.Ellipse(px - 2, py - 3, 2.6f, 1.2f, Vg.Col(112, 180, 92));
            var col = snow ? Vg.Mix(cols[i % 5], Craft.White, 0.5f) : cols[i % 5];
            for (var p = 0; p < 5; p++)
                v.Circle(px + sway + (MathF.Cos(p * MathF.Tau / 5) * 2.4f), py - 9 + (MathF.Sin(p * MathF.Tau / 5) * 2.1f), 1.8f, col);
            v.Circle(px + sway, py - 9, 1.4f, Vg.Col(252, 206, 90), Vg.WithAlpha(Ink(col), 0.5f), 0.6f);
        }
    }

    // ---------------- Calles ----------------

    /// <summary>
    /// El caminito que baja de la puerta de tu huerto y se abre al llegar a la calle, como los demás cruces. <paramref name="g"/> es lo
    /// que sobresale el borde.
    /// </summary>
    private static void YardMouth(Vg v, float g, uint col)
    {
        const float half = 18, bend = 15;
        var gate = TownMap.Yard[^1];
        var road = 778f;
        v.Rect(gate.X - half - g, gate.Y - 12, gate.X + half + g, road + 8, col);

        // Las dos esquinas, redondeadas hacia fuera.
        Span<Vector2> pts = stackalloc Vector2[11];
        foreach (var s in stackalloc[] { -1, 1 })
        {
            var x = gate.X + (s * (half + g));
            var y = road - (g * 0.7f);
            for (var i = 0; i < 9; i++)
            {
                var (sn, cs) = MathF.SinCos(i / 8f * MathF.PI / 2);
                pts[i] = new Vector2(x + (s * bend * (1 - cs)), y - (bend * (1 - sn)));
            }

            pts[9] = new Vector2(x + (s * bend), y + 6);
            pts[10] = new Vector2(x - (s * 4), y + 6);
            v.Fan(new Vector2(x, y), pts, col);
        }
    }

    /// <summary>Losa del camino del huerto, igual fuera que dentro.</summary>
    private static void YardSlab(Vg v, float x, float y, bool snow, int k) =>
        Slab(v, x, y, 10.5f + (k % 2), 5, snow ? Vg.Col(206, 208, 220) : Vg.Mix(Vg.Col(196, 184, 172), Vg.Col(226, 212, 194), 0.3f + (k % 2 * 0.4f)));

    private static void Streets(Ctx c, TownCam cam, Look look)
    {
        var v = c.Vg;
        var flat = v;
        flat.Flat = true;
        var earth = look.Snow ? Vg.Col(216, 206, 200) : Vg.Col(228, 206, 168);
        var edge = Vg.Darken(earth, 0.2f);
        var plaza = TownMap.Plaza;
        const float prx = 232, pry = 126;
        var seesPlaza = cam.Sees(plaza.X, plaza.Y + pry, prx + 14, pry * 2);

        var seesYard = cam.Sees(TownMap.Yard[0].X, TownMap.Yard[0].Y + 20, 60, 90);

        // Primero los bordes de todas, luego los rellenos: así los cruces quedan limpios.
        for (var pass = 0; pass < 2; pass++)
        {
            foreach (var (x0, x1, y0, y1) in TownMap.Roads)
            {
                if (x1 + 10 < cam.Left || x0 - 10 > cam.Right || y1 + 10 < cam.Up || y0 - 10 > cam.Down)
                    continue;
                var g = pass == 0 ? 5f : 0;
                Craft.Round(flat, MathF.Max(x0, cam.Left - 60) - g, y0 - (g * 0.7f), MathF.Min(x1, cam.Right + 60) + g, y1 + (g * 0.9f), 14, pass == 0 ? edge : earth);
            }

            if (seesYard)
                YardMouth(flat, pass == 0 ? 4 : 0, pass == 0 ? edge : earth);
            if (seesPlaza)
                flat.Ellipse(plaza.X, plaza.Y, prx + (pass == 0 ? 6 : 0), pry + (pass == 0 ? 4 : 0), pass == 0 ? edge : earth);
        }

        // Dos losas en el caminito del huerto; las demás van dentro, entre los bancales.
        if (seesYard)
        {
            var gate = TownMap.Yard[^1];
            for (var k = 0; k < 2; k++)
                YardSlab(v, gate.X + (k == 0 ? -2.5f : 2.5f), gate.Y + 5 + (k * 17), look.Snow, k);
        }

        // Losas irregulares.
        var stone = look.Snow ? Vg.Col(196, 198, 210) : Vg.Col(206, 192, 176);
        foreach (var (x0, x1, y0, y1) in TownMap.Roads)
        {
            if (x1 < cam.Left || x0 > cam.Right || y1 < cam.Up || y0 > cam.Down)
                continue;
            const float w = 31, h = 17.4f;
            for (var j = 0; j * h < y1 - y0 - 8; j++)
            {
                var y = y0 + 4 + ((j + 0.5f) * h);
                if (y < cam.Up - 12 || y > cam.Down + 12)
                    continue;
                var i0 = Math.Max(0, (int)((cam.Left - x0) / w) - 1);
                for (var i = i0; x0 + (i * w) < MathF.Min(x1 - 6, cam.Right + w); i++)
                {
                    var seed = (i * 17) + (j * 53) + (int)x0;
                    var x = x0 + 5 + ((i + 0.5f + (j % 2 * 0.42f)) * w);
                    if (x > x1 - 12 || Rnd(seed, 3) > 0.86f || (seesPlaza && InPlaza(x, y, prx, pry)))
                        continue;
                    Slab(v, x, y, 11.5f + (Rnd(seed, 4) * 3), 6 + (Rnd(seed, 5) * 1.6f), Vg.Mix(stone, Rnd(seed, 6) > 0.5f ? Vg.Lighten(stone, 0.3f) : Vg.Darken(stone, 0.12f), Rnd(seed, 7)));
                }
            }
        }

        if (!seesPlaza)
            return;

        // La plaza, en anillos, con una estrella alrededor de la fuente.
        for (var ring = 0; ring < 6; ring++)
        {
            var k = 1 - (ring * 0.135f);
            var n = Math.Max(8, (int)(44 * k));
            for (var i = 0; i < n; i++)
            {
                var a = (i + (ring % 2 * 0.5f)) * MathF.Tau / n;
                var (sn, cs) = MathF.SinCos(a);
                var (x, y) = (plaza.X + (cs * (prx - 14) * k), plaza.Y + (sn * (pry - 9) * k));
                if (y < cam.Up - 10 || y > cam.Down + 10 || x < cam.Left - 16 || x > cam.Right + 16)
                    continue;
                var tint = ring % 2 == 0 ? Vg.Col(226, 178, 150) : stone;
                Slab(v, x, y, 12.4f - (MathF.Abs(sn) * 1.5f), 5.8f + (MathF.Abs(sn) * 1.6f), Vg.Mix(tint, Vg.Lighten(tint, 0.3f), Rnd(i, ring)));
            }
        }

        v.Ellipse(plaza.X, plaza.Y, 74, 38, Vg.Col(236, 218, 186), edge, 1.6f);
        for (var i = 0; i < 16; i++)
        {
            var (sn, cs) = MathF.SinCos(i * MathF.Tau / 16);
            var (s2, c2) = MathF.SinCos((i + 0.5f) * MathF.Tau / 16);
            var (s0, c0) = MathF.SinCos((i - 0.5f) * MathF.Tau / 16);
            v.Tri(plaza.X + (c0 * 30), plaza.Y + (s0 * 15), plaza.X + (c2 * 30), plaza.Y + (s2 * 15), plaza.X + (cs * 70), plaza.Y + (sn * 35), i % 2 == 0 ? Vg.Col(222, 116, 108) : Vg.Col(250, 206, 120));
        }

        v.Ellipse(plaza.X, plaza.Y, 28, 14, Vg.Col(250, 240, 222), edge, 1.2f);
        v.Circle(plaza.X, plaza.Y - 1, 6, Vg.Col(232, 82, 88), Ink(Vg.Col(232, 82, 88)), 1.2f);
    }

    private static bool InPlaza(float x, float y, float rx, float ry)
    {
        var (dx, dy) = ((x - TownMap.Plaza.X) / rx, (y - TownMap.Plaza.Y) / ry);
        return (dx * dx) + (dy * dy) < 1;
    }

    private static void Slab(Vg v, float x, float y, float rx, float ry, uint col)
    {
        Craft.Round(v, x - rx, y - ry + 1.2f, x + rx, y + ry + 1.2f, 4.4f, Vg.Darken(col, 0.26f));
        Craft.Round(v, x - rx, y - ry, x + rx, y + ry, 4.4f, col);
        v.Line(x - (rx * 0.6f), y - (ry * 0.6f), x + (rx * 0.3f), y - (ry * 0.6f), Vg.WithAlpha(Craft.White, 0.4f), 1.1f);
    }

    // ---------------- Río y puente ----------------

    private static void River(Ctx c, TownCam cam, Look look, ICollection<string> works)
    {
        const float x0 = TownMap.RiverX, x1 = TownMap.RiverX + TownMap.RiverW;
        if (x1 + 40 < cam.Left || x0 - 40 > cam.Right)
            return;
        var v = c.Vg;
        var water = Vg.Mix(Vg.Col(56, 84, 150), look.Snow ? Vg.Col(150, 204, 230) : Vg.Col(96, 184, 226), 0.35f + (0.65f * c.Day));
        float L(float y) => x0 + (MathF.Sin(y * 0.021f) * 7);
        float R(float y) => x1 + (MathF.Sin((y * 0.018f) + 2) * 8);
        var top = MathF.Max(VillageHorizon, cam.Up - 10);
        const float d = 14;
        for (var j = MathF.Floor(top / d) * d; j < cam.Down + d; j += d)
        {
            var (a, b) = (MathF.Max(j, VillageHorizon), j + d + 0.6f);
            v.Poly(new Vector2[] { new(L(a) - 9, a), new(R(a) + 9, a), new(R(b) + 9, b), new(L(b) - 9, b) }, look.Snow ? Vg.Col(190, 200, 214) : Vg.Col(196, 168, 122));
        }

        for (var j = MathF.Floor(top / d) * d; j < cam.Down + d; j += d)
        {
            var (a, b) = (MathF.Max(j, VillageHorizon), j + d + 0.6f);
            v.Poly(new Vector2[] { new(L(a), a), new(R(a), a), new(R(b), b), new(L(b), b) }, water);
            v.Poly(new Vector2[] { new(L(a), a), new(L(a) + 12, a), new(L(b) + 12, b), new(L(b), b) }, Vg.WithAlpha(Vg.Darken(water, 0.3f), 0.5f));
        }

        // Corriente, brillos y nenúfares.
        for (var i = 0; i < 46; i++)
        {
            var y = VillageHorizon + ((Rnd(i, 71) * 900) + (c.T * (26 + (Rnd(i, 72) * 18)))) % 880;
            if (y < cam.Up - 20 || y > cam.Down + 20)
                continue;
            var x = x0 + 16 + (Rnd(i, 73) * (TownMap.RiverW - 32)) + (MathF.Sin(y * 0.02f) * 7);
            v.Curve(x, y, x + 3, y + 9, x, y + 18, Vg.WithAlpha(Vg.Lighten(water, 0.6f), 0.55f), 1.7f);
        }

        for (var i = 0; i < 9; i++)
        {
            var y = 190 + (i * 92) + (Rnd(i, 74) * 30);
            if ((y > 420 && y < 580) || y < cam.Up - 20 || y > cam.Down + 20)
                continue;
            var x = i % 2 == 0 ? L(y) + 22 : R(y) - 24;
            var bob = MathF.Sin((c.T * 1.1f) + i) * 1.2f;
            v.Ellipse(x, y + bob, 13, 6, Vg.Col(92, 160, 96), Vg.Col(58, 112, 76), 1.1f);
            v.Tri(x, y + bob, x + 14, y + bob - 3, x + 13, y + bob + 3, water);
            if (i % 3 == 0)
            {
                for (var p = -2; p <= 2; p++)
                    v.Ellipse(x + (p * 2.4f) - 2, y + bob - 5 + MathF.Abs(p), 2, 3.6f, Vg.Col(255, 196, 214), Vg.Col(206, 120, 156), 0.7f);
            }
        }

        // Juncos y piedras de la orilla.
        for (var i = 0; i < 22; i++)
        {
            var y = 160 + (i * 39) + (Rnd(i, 75) * 16);
            if (y < cam.Up - 40 || y > cam.Down + 20 || (y > 440 && y < 570))
                continue;
            var left = i % 2 == 0;
            var x = left ? L(y) - 5 : R(y) + 6;
            if (i % 3 == 0)
            {
                Orb(v, x, y - 2, 8, 5.4f, look.Snow ? Vg.Col(216, 222, 232) : Vg.Col(176, 170, 172), 1.1f);
                continue;
            }

            for (var k = -1; k <= 1; k++)
            {
                var sway = MathF.Sin((c.T * 1.2f) + i + k) * 2;
                v.Curve(x + (k * 3), y, x + (k * 3), y - 14, x + (k * 5) + sway, y - 25 + (MathF.Abs(k) * 5), Vg.Col(112, 160, 88), 1.8f);
                if (k == 0)
                    v.Ellipse(x + sway, y - 26, 2, 5, Vg.Col(146, 94, 60), Vg.Col(96, 60, 42), 0.8f);
            }
        }

        if (works.Contains("bridge"))
            BridgeDeck(c);
        else
            WorkSign(c, x0 - 34, 506, "bridge");
    }

    private static void BridgeDeck(Ctx c)
    {
        var v = c.Vg;
        const float x0 = TownMap.RiverX - 26, x1 = TownMap.RiverX + TownMap.RiverW + 26;
        var (y0, y1) = (TownMap.Bridge.X, TownMap.Bridge.Y);
        v.Rect(x0 + 24, y1 - 2, x1 - 24, y1 + 14, Vg.Col(20, 40, 70, 90));
        const int n = 15;
        var w = (x1 - x0) / n;
        for (var i = 0; i < n; i++)
        {
            var lift = MathF.Sin((i + 0.5f) / n * MathF.PI) * 9;
            Craft.Wood(v, x0 + (i * w) + 0.6f, y0 - lift, x0 + ((i + 1) * w) - 0.6f, y1 - lift, Vg.Mix(Craft.Oak, Craft.Walnut, Rnd(i, 81) * 0.5f), 1.4f, true, 1.2f);
        }

        BridgeRail(c, y0 + 2);
    }

    /// <summary>Barandilla del puente a esa altura (la de delante se dibuja aparte, por encima de quien pasa).</summary>
    private static void BridgeRail(Ctx c, float y)
    {
        var v = c.Vg;
        const float x0 = TownMap.RiverX - 22, x1 = TownMap.RiverX + TownMap.RiverW + 22;
        for (var i = 0; i <= 6; i++)
        {
            var x = x0 + ((x1 - x0) * i / 6);
            var lift = MathF.Sin(i / 6f * MathF.PI) * 9;
            Craft.Wood(v, x - 3, y - 27 - lift, x + 3, y - lift, Craft.Walnut, 1.2f, true, 1.2f);
            Craft.Knob(v, x, y - 30 - lift, 3.6f, Vg.Col(232, 92, 92));
        }

        foreach (var up in new[] { 21f, 11f })
        {
            v.Curve(x0, y - up, (x0 + x1) / 2, y - up - 18, x1, y - up, Craft.L, 5);
            v.Curve(x0, y - up, (x0 + x1) / 2, y - up - 18, x1, y - up, Craft.Oak, 3);
        }
    }

    public static void VillageBridgeFront(ImDrawListPtr dl, TownCam cam, float t) => BridgeRail(Ground(dl, cam, t), TownMap.Bridge.Y + 2);

    /// <summary>Cartel de «aquí va una obra»: dos postes, tabla con el dibujo y una cinta.</summary>
    private static void WorkSign(Ctx c, float x, float y, string work)
    {
        var v = Stand(c, x, y);
        Craft.Shadow(v, 0, 1, 26);
        foreach (var s in new[] { -1, 1 })
            Craft.Wood(v, (s * 18) - 2.4f, -34, (s * 18) + 2.4f, 0, Craft.Walnut, 1, true, 1.2f);
        Craft.Wood(v, -26, -48, 26, -18, Craft.Oak, 2.4f, false, 1.5f);
        for (var i = 0; i < 6; i++)
            v.Poly(new Vector2[] { new(-26 + (i * 9), -14), new(-20 + (i * 9), -14), new(-23 + (i * 9), -8), new(-29 + (i * 9), -8) }, i % 2 == 0 ? Vg.Col(250, 200, 80) : Vg.Col(70, 60, 76));
        var g = v.At(new Vector2(0, -33), 0, 0.5f);
        WorkGlyph(g, work);
    }

    /// <summary>Dibujito de cada obra (para los carteles y el menú).</summary>
    public static void WorkGlyph(Vg v, string work)
    {
        var ink = Vg.Col(92, 58, 42);
        switch (work)
        {
            case "bridge":
                v.Curve(-26, 10, 0, -18, 26, 10, ink, 5);
                v.Curve(-26, -4, 0, -32, 26, -4, ink, 3);
                foreach (var x in new[] { -18, -6, 6, 18 })
                    v.Line(x, 4 - (MathF.Abs(20 - MathF.Abs(x)) * 0.4f), x, -10 - (MathF.Abs(20 - MathF.Abs(x)) * 0.35f), ink, 2.6f);
                break;
            case "stairs":
                for (var i = 0; i < 4; i++)
                    v.Rect(-24 + (i * 12), 14 - ((i + 1) * 9), 24, 14 - (i * 9), Vg.Lighten(ink, 0.12f * i), ink, 1.4f);
                break;
            case "lamps":
                v.Line(0, 16, 0, -10, ink, 4);
                v.Poly(new Vector2[] { new(-7, -10), new(7, -10), new(10, -24), new(-10, -24) }, Vg.Col(255, 220, 120), ink, 2.4f);
                v.Line(-9, 16, 9, 16, ink, 4);
                break;
            case "flowers":
                foreach (var (x, col) in new[] { (-14f, Vg.Col(248, 110, 130)), (0f, Vg.Col(255, 214, 96)), (14f, Vg.Col(180, 146, 246)) })
                {
                    v.Line(x, 16, x, -4, Vg.Col(84, 146, 78), 3);
                    for (var p = 0; p < 5; p++)
                        v.Circle(x + (MathF.Cos(p * MathF.Tau / 5) * 6), -10 + (MathF.Sin(p * MathF.Tau / 5) * 6), 4.4f, col);
                    v.Circle(x, -10, 3.6f, Vg.Col(255, 240, 180));
                }

                break;
            case "benches":
                v.Rect(-24, -12, 24, -6, ink);
                v.Rect(-24, -2, 24, 4, ink);
                v.Line(-18, 4, -18, 16, ink, 4);
                v.Line(18, 4, 18, 16, ink, 4);
                break;
            case "bunting":
                v.Curve(-28, -14, 0, 4, 28, -14, ink, 2.6f);
                for (var i = 0; i < 4; i++)
                {
                    var x = -20 + (i * 13.4f);
                    v.Tri(x - 5, -8 + (i is 1 or 2 ? 4 : 0), x + 5, -8 + (i is 1 or 2 ? 4 : 0), x, 6 + (i is 1 or 2 ? 4 : 0), Vg.Hsv(i * 0.24f, 0.55f, 0.95f), ink, 1.4f);
                }

                break;
            case "fountain":
                v.Ellipse(0, 10, 25, 8, Vg.Col(140, 200, 236), ink, 2.8f);
                v.Line(0, 8, 0, -10, ink, 5);
                foreach (var s in new[] { -1, 1 })
                    v.Curve(0, -14, s * 12, -26, s * 18, 6, Vg.Col(96, 170, 220), 3);
                break;
            case "stage":
                v.Tri(-26, -8, 26, -8, 0, -26, Vg.Col(232, 104, 104), ink, 2.2f);
                v.Line(-20, -8, -20, 12, ink, 3.6f);
                v.Line(20, -8, 20, 12, ink, 3.6f);
                v.Rect(-26, 10, 26, 16, ink);
                break;
            case "clock":
                v.Rect(-7, -6, 7, 16, ink);
                v.Circle(0, -12, 12, Vg.Col(255, 248, 226), ink, 3);
                v.Line(0, -12, 0, -20, ink, 2.2f);
                v.Line(0, -12, 6, -9, ink, 2.2f);
                break;
            case "statue":
                v.Rect(-14, 8, 14, 16, ink);
                v.Ellipse(0, 0, 9, 9, Vg.Col(200, 200, 206), ink, 2.4f);
                v.Circle(0, -12, 9, Vg.Col(200, 200, 206), ink, 2.4f);
                v.Circle(0, -26, 4.4f, Vg.Col(248, 206, 98), ink, 2);
                break;
            case RestCatalog.Spring:
                v.Ellipse(0, 8, 25, 10, Vg.Col(140, 214, 212), ink, 3);
                foreach (var x in new[] { -22f, -10f, 4f, 17f })
                    v.Ellipse(x, 14 - (MathF.Abs(x) * 0.12f), 7, 5, Vg.Col(196, 190, 190), ink, 2);
                foreach (var x in new[] { -9f, 0f, 9f })
                {
                    v.Curve(x, 3, x + 5, -4, x, -10, ink, 2.8f);
                    v.Curve(x, -10, x - 5, -16, x, -23, ink, 2.8f);
                }

                break;
        }
    }

    // ---------------- La colina ----------------

    private static void Cliff(Ctx c, TownCam cam, Look look, ICollection<string> works)
    {
        const float x0 = TownMap.CliffX, w = TownMap.CliffW;
        if (x0 + w + 30 < cam.Left)
            return;
        var v = c.Vg;

        // La hierba de arriba, un poco más clara.
        var high = Vg.Lighten(look.Grass, 0.12f);
        c.Dl.AddRectFilled(c.P(cam.Left, MathF.Max(VillageHorizon + 30, cam.Up)), c.P(MathF.Min(x0, cam.Right), cam.Down), Vg.WithAlpha(high, 0.5f));
        if (x0 - 30 > cam.Right)
            return;
        var rock = look.Snow ? Vg.Col(176, 180, 200) : Vg.Col(190, 162, 142);
        var line = Ink(rock);
        const float d = 34;
        for (var y = MathF.Floor(MathF.Max(VillageHorizon + 10, cam.Up - 40) / d) * d; y < cam.Down + 20; y += d)
        {
            var i = (int)(y / d);
            var bulge = Rnd(i, 91) * 8;
            v.Fan(new Vector2(x0 + (w * 0.5f), y + (d / 2)), new Vector2[] { new(x0 - 4, y - 2), new(x0 + w - 8 + bulge, y - 2), new(x0 + w + bulge, y + (d * 0.4f)), new(x0 + w - 5 + bulge, y + d + 1), new(x0 - 4, y + d + 1) }, i % 2 == 0 ? rock : Vg.Darken(rock, 0.07f), line, 1.2f);
            v.Poly(new Vector2[] { new(x0 + (w * 0.55f), y), new(x0 + w - 8 + bulge, y), new(x0 + w - 1 + bulge, y + (d * 0.4f)), new(x0 + w - 6 + bulge, y + d), new(x0 + (w * 0.5f), y + d) }, Vg.WithAlpha(Vg.Darken(rock, 0.3f), 0.4f));
            v.Curve(x0 + 8, y + 9, x0 + 18, y + 6, x0 + 27, y + 11, Vg.WithAlpha(Vg.Lighten(rock, 0.5f), 0.8f), 1.5f);
            v.Curve(x0 + 14, y + 24, x0 + 24, y + 21, x0 + 38, y + 26, Vg.WithAlpha(Vg.Darken(rock, 0.4f), 0.7f), 1.3f);
            if (i % 4 == 1)
                v.Ellipse(x0 + 30, y + 17, 7, 3, Vg.WithAlpha(Vg.Col(120, 170, 96), look.Snow ? 0.3f : 0.9f));

            // La hierba que cuelga del borde.
            for (var k = 0; k < 3; k++)
            {
                var gy = y + (k * d / 3);
                v.Tri(x0 - 6, gy, x0 - 6, gy + 13, x0 + 9 + (Rnd((i * 3) + k, 92) * 8), gy + 7, high);
            }
        }

        v.Line(x0 - 5, MathF.Max(VillageHorizon + 20, cam.Up), x0 - 5, cam.Down, Vg.WithAlpha(Vg.Lighten(high, 0.4f), 0.8f), 2.4f);
        c.Dl.AddRectFilledMultiColor(c.P(x0 + w + 2, MathF.Max(VillageHorizon + 20, cam.Up)), c.P(x0 + w + 24, cam.Down), Vg.Col(40, 40, 60, 70), Vg.Col(40, 40, 60, 0), Vg.Col(40, 40, 60, 0), Vg.Col(40, 40, 60, 70));

        if (works.Contains("stairs"))
        {
            var (a, b) = (TownMap.Stairs.X, TownMap.Stairs.Y);
            var stone = Vg.Col(222, 212, 200);
            v.Rect(x0 - 12, a - 4, x0 + w + 22, b + 6, Vg.Darken(stone, 0.3f), Ink(stone), 1.6f);
            for (var i = 0; i < 6; i++)
            {
                var sx = x0 - 10 + (i * (w + 30) / 6);
                Craft.Round(v, sx, a, sx + ((w + 30) / 6) + 2, b, 2.4f, Vg.Mix(Vg.Lighten(stone, 0.2f), Vg.Darken(stone, 0.18f), i / 5f), Ink(stone), 1.2f);
                v.Line(sx + 2.4f, a + 5, sx + 2.4f, b - 5, Vg.WithAlpha(Craft.White, 0.6f), 1.6f);
            }

            foreach (var y in new[] { a - 2, b + 8 })
            {
                Craft.Block(v, x0 - 20, y - 20, x0 - 6, y, 2, stone, 1.4f);
                Craft.Block(v, x0 + w + 12, y - 16, x0 + w + 26, y + 2, 2, stone, 1.4f);
            }
        }
        else
        {
            WorkSign(c, x0 + w + 44, 540, "stairs");
        }
    }

    // ---------------- La playa ----------------

    private static void Shore(Ctx c, TownCam cam, Look look, ICollection<string> works)
    {
        const float x0 = TownMap.RiverX + TownMap.RiverW;
        if (cam.Right < x0)
            return;
        var v = c.Vg;
        var sand = look.Snow ? Vg.Col(240, 230, 214) : Vg.Col(248, 226, 172);
        float Edge(float y) => x0 + 74 + (MathF.Sin(y * 0.014f) * 22) + (MathF.Sin((y * 0.037f) + 1) * 8);
        const float d = 12;
        for (var y = MathF.Max(VillageHorizon, MathF.Floor(cam.Up / d) * d); y < cam.Down + d; y += d)
        {
            v.Poly(new Vector2[] { new(Edge(y) - 7, y), new(TownMap.Width + 200, y), new(TownMap.Width + 200, y + d + 0.6f), new(Edge(y + d) - 7, y + d + 0.6f) }, Vg.Mix(sand, look.Grass, 0.45f));
        }

        for (var y = MathF.Max(VillageHorizon, MathF.Floor(cam.Up / d) * d); y < cam.Down + d; y += d)
            v.Poly(new Vector2[] { new(Edge(y), y), new(TownMap.Width + 200, y), new(TownMap.Width + 200, y + d + 0.6f), new(Edge(y + d), y + d + 0.6f) }, sand);

        // Ondas de la arena y conchitas.
        for (var i = 0; i < 220; i++)
        {
            var (x, y) = (x0 + 110 + (((i * 0.618f) % 1) * 1720), VillageHorizon + 20 + (Rnd(i, 102) * 590));
            if (!cam.Sees(x, y, 30, 10))
                continue;
            if (i % 7 == 0)
                v.Circle(x, y, 1.8f, Vg.Col(255, 250, 240), Vg.Col(206, 170, 130), 0.7f);
            else
                v.Curve(x - 14, y, x, y - 5, x + 15, y, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(sand, 0.14f) : Vg.Lighten(sand, 0.6f), 0.7f), 1.7f);
        }

        // El mar, con olas que van y vienen.
        if (cam.Down < TownMap.SeaY - 40)
            return;
        var sea = Vg.Mix(Vg.Col(40, 66, 130), Vg.Col(78, 190, 214), 0.3f + (0.7f * c.Day));
        var deep = Vg.Mix(sea, Vg.Col(40, 96, 176), 0.55f);
        var tide = MathF.Sin(c.T * 0.7f) * 7;
        float Wave(float x, float k) => TownMap.SeaY + 22 + tide + (k * 16) + (MathF.Sin((x * 0.016f) + (k * 1.7f)) * 9) + (MathF.Sin((x * 0.041f) + (c.T * 0.6f) + k) * 3);
        const float w = 18;
        var from = MathF.Max(x0, MathF.Floor((cam.Left - 20) / w) * w);
        for (var x = from; x < cam.Right + w; x += w)
        {
            var fade = Math.Clamp((x - x0) / 60f, 0, 1);
            var (a, b) = (Wave(x, 0) + ((1 - fade) * 60), Wave(x + w, 0) + ((1 - Math.Clamp((x + w - x0) / 60f, 0, 1)) * 60));
            v.Poly(new Vector2[] { new(x, a - 12), new(x + w + 0.6f, b - 12), new(x + w + 0.6f, 1100), new(x, 1100) }, Vg.Darken(sand, 0.16f));
        }

        for (var x = from; x < cam.Right + w; x += w)
        {
            var (a, b) = (Wave(x, 0), Wave(x + w, 0));
            c.Dl.AddQuadFilled(c.P(x, a), c.P(x + w + 0.6f, b), c.P(x + w + 0.6f, 1100), c.P(x, 1100), sea);
            c.Dl.AddQuadFilled(c.P(x, a + 90), c.P(x + w + 0.6f, b + 90), c.P(x + w + 0.6f, 1100), c.P(x, 1100), Vg.WithAlpha(deep, 0.6f));
            v.Line(x, a, x + w, b, Craft.White, 5);
            v.Line(x, Wave(x, 1.6f), x + w, Wave(x + w, 1.6f), Vg.WithAlpha(Craft.White, 0.5f), 2.4f);
            if (((int)(x / w) % 5) != 0)
                v.Line(x, Wave(x, 4.4f), x + w, Wave(x + w, 4.4f), Vg.WithAlpha(Craft.White, 0.32f), 2);
        }

        for (var i = 0; i < 36; i++)
        {
            var (x, y) = (x0 + 40 + (((i * 0.618f) % 1) * 1800), 850 + (Rnd(i, 104) * 130));
            var a = MathF.Max(0, MathF.Sin((c.T * 1.6f) + (i * 1.3f)));
            if (cam.Sees(x, y, 10, 10))
                v.Star(x, y, 3.4f * a, Vg.WithAlpha(Craft.White, a));
        }

        Pier(c);
        if (works.Contains("bridge"))
            HarborDock(c);
    }

    private static void Pier(Ctx c)
    {
        var v = c.Vg;
        var (x0, x1) = (TownMap.Pier.X, TownMap.Pier.Y);
        for (var y = 760f; y < TownMap.PierEnd; y += 50)
        {
            foreach (var x in new[] { x0 + 3, x1 - 3 })
                Craft.Wood(v, x - 4, y, x + 4, y + 34, Craft.Walnut, 1.4f, true, 1.3f);
        }

        var n = 0;
        for (var y = TownMap.SeaY - 20; y < TownMap.PierEnd; y += 13, n++)
            Craft.Wood(v, x0 - 2 + (Rnd(n, 111) * 3), y, x1 + 2 - (Rnd(n, 112) * 3), y + 12.2f, Vg.Mix(Craft.Oak, Vg.Col(186, 164, 140), Rnd(n, 113) * 0.7f), 1.2f, false, 1.1f);
        foreach (var x in new[] { x0 + 4, x1 - 4 })
        {
            Craft.Wood(v, x - 5, TownMap.PierEnd - 34, x + 5, TownMap.PierEnd + 6, Craft.Walnut, 2, true, 1.3f);
            v.Ellipse(x, TownMap.PierEnd - 34, 5, 2.2f, Vg.Lighten(Craft.Walnut, 0.2f), Craft.L, 1);
            v.Curve(x - 5, TownMap.PierEnd - 20, x, TownMap.PierEnd - 16, x + 5, TownMap.PierEnd - 20, Vg.Col(236, 214, 170), 2.6f);
        }

        Buoy(c, x1 + 62, 880);
    }

}
