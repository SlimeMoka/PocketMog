using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Las casas, los negocios y el museo por dentro.</summary>
public static partial class ScenePainter
{
    private const float FloorLine = TownRoom.Floor;
    private const float WallTop = -40;

    /// <summary>Todo lo que queda detrás del moogle y del dueño.</summary>
    public static void TownInterior(ImDrawListPtr dl, TownCam cam, TownRoom room, TownSim town, float t, bool raining)
    {
        Lights.Clear();
        Lanterns.Clear();
        wideHouse = false;
        if (room.Id == "bazaar")
        {
            BazaarSquare(dl, cam, room, town, t, raining);
            return;
        }

        var c = Ground(dl, cam, t);
        if (TownRooms.WingOf(room.Id) is { } wing)
        {
            WingInside(c, cam, room, wing, town);
            return;
        }

        switch (room.Id)
        {
            case "kitchen": KitchenInside(c, room); break;
            case "post": PostInside(c, room, town); break;
            case "theatre": TheatreInside(c, room); break;
            case "hall": HallInside(c, room, town); break;
            case "forge": ForgeInside(c, room, town); break;
            case "museum": MuseumInside(c, room, town); break;
            case "treehouse": TreehouseInside(c, room, town); break;
            case "cabin": CabinInside(c, room); break;
            case "conch": ConchInside(c, room); break;
            default: HouseInside(c, room); break;
        }

        SealLights(dl);
    }

    /// <summary>Lo que va entre el dueño y el moogle: el mostrador.</summary>
    public static void TownCounter(ImDrawListPtr dl, TownCam cam, TownRoom room, TownSim town, float t)
    {
        var c = Ground(dl, cam, t);
        var (x, y) = (room.Host.X, room.Host.Y + 26);
        switch (room.Id)
        {
            case "bazaar":
                BazaarCounter(c, room.Host.X, StallLine + 28);
                SealLights(dl);
                break;
            case "conch":
                ConchCounter(c, x, y);
                break;
            case "kitchen":
            {
                var v = Counter(c, x, y, 88, Vg.Col(196, 116, 78), Vg.Col(250, 236, 208));
                Plate(v, -46, -44, "item", town.PlateOfDay.Dish, t);
                Bell(v, 54, -44);
                Craft.Pot(v, 26, -44, 7, 5.4f, 9, Vg.Col(110, 160, 190));
                for (var i = -1; i <= 1; i++)
                    v.Line(26 + (i * 2), -52, 26 + (i * 4), -68, Craft.Oak, 2.2f);
                break;
            }

            case "post":
            {
                var v = Counter(c, x, y, 94, Vg.Col(70, 148, 148), Vg.Col(250, 246, 234));

                // La balanza, el tampón y una pila de cartas.
                v.Line(-54, -44, -54, -66, Craft.L, 3.4f);
                v.Line(-70, -64, -38, -64, Craft.Gold, 3);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Line(-54 + (s * 15), -64, -54 + (s * 15), -56, Craft.L, 1.2f);
                    v.Ellipse(-54 + (s * 15), -54, 8, 2.6f, Craft.Gold, Craft.L, 1.2f);
                }

                Craft.Block(v, -60, -47, -48, -43, 1.6f, Vg.Col(120, 88, 70), 1.3f);
                for (var i = 0; i < 4; i++)
                    Craft.Round(v, 38 + (i % 2 * 2), -48 - (i * 4), 62 + (i % 2 * 2), -44 - (i * 4), 1, i % 2 == 0 ? Craft.White : Craft.Linen, Craft.L, 1.1f);
                Craft.Block(v, 70, -52, 80, -44, 1.6f, Vg.Col(206, 72, 78), 1.3f);
                Craft.Knob(v, 75, -56, 4, Craft.Walnut);
                Bell(v, 8, -44);
                break;
            }

            case "hall":
            {
                var v = Counter(c, x, y, 88, Vg.Col(130, 90, 164), Vg.Col(240, 204, 116));
                Craft.Round(v, -30, -47, -4, -43, 1, Craft.White, Craft.L, 1.1f);
                Craft.Round(v, -27, -50, -1, -46, 1, Craft.Linen, Craft.L, 1.1f);
                v.Line(4, -46, 18, -60, Craft.L, 2.6f);
                v.Curve(18, -60, 25, -70, 22, -78, Vg.Col(240, 244, 255), 6);
                Craft.Pot(v, 3, -44, 6, 5, 8, Vg.Col(70, 80, 130));

                // Las tijeras de inaugurar, en su cojín.
                Craft.Pillow(v, 54, -46, 34, 10, Vg.Col(206, 70, 100), Craft.Gold);
                v.Line(44, -50, 66, -57, Craft.Gold, 3);
                v.Line(44, -57, 66, -50, Craft.Gold, 3);
                v.Circle(42, -49, 4, 0, Craft.Gold, 2.4f);
                v.Circle(42, -58, 4, 0, Craft.Gold, 2.4f);
                Bell(v, -60, -44);
                break;
            }

            case "forge":
            {
                // El yunque en su tocón, con una pieza al rojo, delante de Mogferro.
                var v = Stand(c, 366, 294);
                Craft.Shadow(v, 0, 0, 40, 7);
                Craft.Wood(v, -23, -22, 23, 0, Craft.Walnut, 5, true, 1.8f);
                v.Ellipse(0, -22, 23, 5.4f, Craft.Oak, Craft.L, 1.6f);
                Anvil(v, 3, -22, 1.45f);
                var heat = 0.6f + (0.4f * MathF.Sin(t * 3));
                v.Line(-26, -53, 8, -53, Craft.L, 7);
                v.Line(-26, -53, 8, -53, Vg.Mix(Vg.Col(222, 80, 50), Vg.Col(255, 200, 90), heat), 4.4f);
                break;
            }

            case "museum":
            {
                var v = Counter(c, x, y, 76, Vg.Col(120, 88, 78), Vg.Col(232, 224, 210));
                Craft.Block(v, -52, -58, -24, -44, 1.4f, Vg.Col(120, 60, 70), 1.4f);
                v.Poly(new Vector2[] { new(-49, -56), new(-38, -53), new(-38, -46), new(-49, -48) }, Craft.White);
                v.Poly(new Vector2[] { new(-27, -56), new(-38, -53), new(-38, -46), new(-27, -48) }, Craft.Linen);
                v.Circle(28, -53, 9, Vg.Col(190, 226, 244, 160), Craft.Gold, 2.4f);
                v.Line(35, -47, 42, -43, Craft.Walnut, 4);
                Bell(v, 58, -44);
                break;
            }
        }
    }

    /// <summary>Lo de delante del todo: el felpudo de la salida y lo que asoma en las esquinas.</summary>
    public static void TownInteriorFront(ImDrawListPtr dl, TownCam cam, TownRoom room, float t)
    {
        var c = Ground(dl, cam, t);
        var v = c.Vg;
        var w = room.Width;
        if (room.Back != null)
            return;
        if (room.Id == "bazaar")
        {
            Crate(c, 26, 408, 44);
            FruitHeap(Stand(c, 26, 366), 19);
            Barrel(new Ctx(c, c.P(w - 26, 410), 1.5f), 0, 0);
        }
        else if (room.Id == "theatre")
        {
            // Las butacas de la primera fila.
            for (var i = 0; i < 7; i++)
            {
                var x = 60 + (i * 97);
                if (MathF.Abs(x - (w / 2)) < 60)
                    continue;
                var red = Vg.Col(170, 48, 74);
                Craft.Round(v, x - 27, 378, x + 27, 412, 9, red, Ink(red), 2);
                v.Curve(x - 21, 386, x, 380, x + 21, 386, Vg.Lighten(red, 0.3f), 2.4f);
            }
        }
        else
        {
            foreach (var (x, k) in new[] { (22f, 0), (w - 22, 1) })
                PottedPlant(c, x, 404, k);
        }
    }

    // ---------------- Piezas ----------------

    /// <summary>Un mueble de la tienda, puesto ahí.</summary>
    private static void Furn(Ctx c, float x, float y, string id, float k = 1) => ItemPainter.Furniture(Stand(c, x, y, k), id, c.T);

    private static Vg Counter(Ctx c, float x, float y, float half, uint col, uint top)
    {
        var v = Stand(c, x, y);
        var line = Ink(col);
        v.Ellipse(0, 1, half + 8, 6, Vg.Col(30, 20, 40, 80));
        Craft.Round(v, -half, -40, half, 0, 3, col, line, 1.8f);
        for (var i = 0; i < 5; i++)
        {
            var w = half * 2 / 5;
            var x0 = -half + (i * w) + 5;
            Craft.Round(v, x0, -32, x0 + w - 10, -7, 3, Vg.Darken(col, 0.14f), Vg.Darken(col, 0.3f), 1.2f);
            v.Heart(x0 + ((w - 10) / 2), -23, 5, Vg.WithAlpha(top, 0.8f));
        }

        Craft.Round(v, -half - 6, -46, half + 6, -38, 3, top, Ink(top), 1.7f);
        v.Line(-half, -44, half, -44, Vg.WithAlpha(Craft.White, 0.7f), 1.6f);
        return v;
    }

    /// <summary>Timbre de mostrador: peana torneada, cúpula dorada y un botón con forma de pompón.</summary>
    private static void Bell(Vg v, float x, float y)
    {
        v.Ellipse(x + 1, y + 0.6f, 12, 2.6f, Vg.Col(40, 20, 40, 60));
        Craft.Round(v, x - 10.4f, y - 3.4f, x + 10.4f, y + 0.6f, 2, Craft.Walnut, Craft.L, 1.3f);
        v.Line(x - 8, y - 2.4f, x + 4, y - 2.4f, Vg.Lighten(Craft.Walnut, 0.35f), 0.9f);
        v.Fan(new Vector2(x, y - 7), Craft.Soft(new(x - 9, y - 3.4f), new(x - 7.4f, y - 9), new(x, y - 12.4f), new(x + 7.4f, y - 9), new(x + 9, y - 3.4f)), Craft.Gold, Craft.L, 1.5f);
        v.Fan(new Vector2(x + 5, y - 7), new Vector2[] { new(x + 3, y - 11), new(x + 6.6f, y - 8.8f), new(x + 7.8f, y - 4.6f), new(x + 3.6f, y - 4.6f) }, Vg.Col(196, 116, 44, 110));
        v.Curve(x - 6.4f, y - 6, x - 5.4f, y - 9.4f, x - 2, y - 10.6f, Vg.Lighten(Craft.Gold, 0.8f), 1.7f);
        v.Line(x - 8.4f, y - 4.4f, x + 8.4f, y - 4.4f, Vg.Darken(Craft.Gold, 0.24f), 1.1f);
        v.Line(x, y - 12, x, y - 15, Craft.L, 2.4f);
        Craft.Knob(v, x, y - 15.6f, 2.8f, Vg.Col(232, 84, 96));
    }

    private static void Plate(Vg v, float x, float y, string kind, string dish, float t)
    {
        v.Ellipse(x, y - 1, 21, 5, Craft.White, Craft.L, 1.4f);
        v.Ellipse(x, y - 2, 15, 3, Vg.Col(232, 232, 240));
        ItemPainter.Food(v.At(new Vector2(x, y - 16), 0, 0.95f), dish, t);
        for (var i = -1; i <= 1; i++)
        {
            var s = MathF.Sin((t * 2) + i) * 3;
            v.Curve(x + (i * 8), y - 32, x + (i * 8) + s, y - 40, x + (i * 8) - s, y - 48, Vg.Col(255, 255, 255, 120), 2);
        }
    }

    private enum Wallpaper
    {
        Plain,
        Stripes,
        Planks,
        Stone,
        Dots,
        Stars,
    }

    /// <summary>Paredes, zócalo, techo con vigas y suelo de una habitación.</summary>
    private static void Shell(Ctx c, float w, uint wall, Wallpaper paper, uint dado, uint floor, int tiles, uint beam)
    {
        var v = c.Vg;
        v.Rect(-10, WallTop, w + 10, FloorLine, wall);
        switch (paper)
        {
            case Wallpaper.Stripes:
                for (var x = 0f; x < w; x += 34)
                {
                    v.Rect(x, WallTop, x + 17, FloorLine, Vg.WithAlpha(Vg.Lighten(wall, 0.35f), 0.6f));
                    v.Line(x + 25, WallTop, x + 25, FloorLine, Vg.WithAlpha(Vg.Darken(wall, 0.14f), 0.6f), 1.4f);
                }

                break;
            case Wallpaper.Planks:
                for (var x = 0f; x < w; x += 24)
                {
                    v.Rect(x, WallTop, x + 24, FloorLine, Vg.WithAlpha(Vg.Darken(wall, 0.12f), Rnd((int)x, 4) * 0.5f));
                    v.Line(x, WallTop, x, FloorLine, Vg.Darken(wall, 0.26f), 1.5f);
                    v.Line(x + 1.6f, WallTop, x + 1.6f, FloorLine, Vg.WithAlpha(Vg.Lighten(wall, 0.4f), 0.5f), 1);
                    if (Rnd((int)x, 6) > 0.6f)
                        v.Ellipse(x + 12, 30 + (Rnd((int)x, 7) * 130), 2.4f, 4, Vg.Darken(wall, 0.2f), Vg.Darken(wall, 0.36f), 1);
                }

                break;
            case Wallpaper.Stone:
                for (var j = 0; j < 15; j++)
                {
                    for (var i = 0; i * 38 < w + 38; i++)
                    {
                        var (x, y) = ((i * 38) - (j % 2 * 19), WallTop + (j * 19));
                        if (y > FloorLine)
                            continue;
                        var tone = Rnd((i * 7) + j, 3);
                        Craft.Round(v, x + 1.2f, y + 1.2f, x + 36.8f, MathF.Min(FloorLine, y + 17.8f), 4, Vg.Mix(Vg.Darken(wall, 0.15f), Vg.Lighten(wall, 0.18f), tone));
                    }
                }

                break;
            case Wallpaper.Dots:
                for (var j = 0; j < 9; j++)
                {
                    for (var i = 0; i * 40 < w; i++)
                    {
                        var (x, y) = ((i * 40) + (j % 2 * 20) + 10, 4 + (j * 22f));
                        v.Circle(x, y, 3.2f, Vg.WithAlpha(Vg.Lighten(wall, 0.5f), 0.7f));
                        v.Line(x, y - 3, x + 2, y - 8, Vg.WithAlpha(Vg.Darken(wall, 0.2f), 0.5f), 1);
                        v.Circle(x + 2, y - 9, 1.6f, Vg.WithAlpha(Vg.Darken(wall, 0.16f), 0.7f));
                    }
                }

                break;
            case Wallpaper.Stars:
                for (var i = 0; i < w / 13; i++)
                    v.Star(Rnd(i, 11) * w, WallTop + (Rnd(i, 12) * 220), 2 + (Rnd(i, 13) * 3), Vg.Col(255, 236, 160, 90 + (int)(90 * MathF.Abs(MathF.Sin((c.T * 0.8f) + i)))));
                break;
        }

        // Zócalo de cuarterones.
        if (dado != 0)
        {
            v.Rect(-10, FloorLine - 46, w + 10, FloorLine, dado);
            for (var x = 4f; x < w; x += 46)
                Craft.Round(v, x + 4, FloorLine - 37, x + 42, FloorLine - 12, 2, Vg.Lighten(dado, 0.1f), Vg.Darken(dado, 0.24f), 1.3f);
            v.Rect(-10, FloorLine - 50, w + 10, FloorLine - 44, Vg.Lighten(dado, 0.2f), Vg.Darken(dado, 0.3f), 1.1f);
        }

        v.Rect(-10, FloorLine - 8, w + 10, FloorLine, Vg.Darken(dado != 0 ? dado : wall, 0.2f), Vg.Darken(dado != 0 ? dado : wall, 0.42f), 1.1f);

        // Techo.
        v.Rect(-10, WallTop - 100, w + 10, -14, Vg.Darken(beam, 0.24f));
        Craft.Wood(v, -10, -18, w + 10, 2, beam, 1, false, 1.8f);
        for (var x = 46f; x < w; x += 118)
            Craft.Wood(v, x - 8, -24, x + 8, 12, Vg.Darken(beam, 0.08f), 2, true, 1.6f);
        c.Dl.AddRectFilledMultiColor(c.P(-10, 2), c.P(w + 10, 40), Vg.Col(30, 16, 30, 70), Vg.Col(30, 16, 30, 70), Vg.Col(30, 16, 30, 0), Vg.Col(30, 16, 30, 0));

        // Suelo.
        v.Rect(-10, FloorLine, w + 10, 420, floor);
        float Slant(float x, float y) => (w / 2) + ((x - (w / 2)) * (1 + ((y - FloorLine) / 560)));
        if (tiles == 0)
        {
            for (var i = 0; i < 8; i++)
            {
                var y = FloorLine + (i * i * 2.1f) + (i * 7);
                var y2 = FloorLine + ((i + 1) * (i + 1) * 2.1f) + ((i + 1) * 7);
                for (var j = 0; j * 92 < w + 200; j++)
                {
                    var x = (j * 92) - 100 + (Rnd(i, 21) * 80);
                    v.Poly(new Vector2[] { new(Slant(x, y), y), new(Slant(x + 92, y), y), new(Slant(x + 92, y2), y2), new(Slant(x, y2), y2) }, Vg.Mix(Vg.Darken(floor, 0.12f), Vg.Lighten(floor, 0.12f), Rnd((i * 31) + j, 22)));
                    v.Line(Slant(x, y), y, Slant(x, y2), y2, Vg.Darken(floor, 0.3f), 1.3f);
                    v.Curve(Slant(x + 10, y), y + ((y2 - y) * 0.5f), Slant(x + 40, y), y + ((y2 - y) * 0.35f), Slant(x + 78, y), y + ((y2 - y) * 0.55f), Vg.WithAlpha(Vg.Darken(floor, 0.2f), 0.5f), 1);
                }

                v.Line(-10, y, w + 10, y, Vg.Darken(floor, 0.3f), 1.4f);
            }
        }
        else
        {
            var other = tiles == 1 ? Vg.Lighten(floor, 0.42f) : Vg.Darken(floor, 0.1f);
            for (var i = 0; i < 7; i++)
            {
                var y = FloorLine + (i * i * 2.3f) + (i * 11);
                var y2 = FloorLine + ((i + 1) * (i + 1) * 2.3f) + ((i + 1) * 11);
                for (var j = -2; j * 44 < w + 90; j++)
                {
                    var x = j * 44f;
                    v.Poly(new Vector2[] { new(Slant(x, y), y), new(Slant(x + 44, y), y), new(Slant(x + 44, y2), y2), new(Slant(x, y2), y2) }, Vg.Mix((i + j) % 2 == 0 ? floor : other, Vg.Darken(floor, 0.16f), Rnd((i * 17) + j, 23) * 0.4f), Vg.WithAlpha(Vg.Darken(floor, 0.36f), 0.7f), 1);
                }
            }
        }

        c.Dl.AddRectFilledMultiColor(c.P(-10, FloorLine), c.P(w + 10, FloorLine + 30), Vg.Col(30, 16, 30, 90), Vg.Col(30, 16, 30, 90), Vg.Col(30, 16, 30, 0), Vg.Col(30, 16, 30, 0));

        // El felpudo de la salida.
        var mat = v.At(new Vector2(w / 2, 394));
        Craft.Round(mat, -44, -9, 44, 14, 4, Vg.Col(196, 122, 86), Vg.Col(120, 70, 56), 1.8f);
        Craft.Round(mat, -38, -5, 38, 10, 3, 0, Vg.Col(240, 206, 150), 1.4f);
        mat.Tri(-7, -2, 7, -2, 0, 6, Vg.Col(255, 240, 200));
    }

    private static void Carpet(Ctx c, float x, float y, float rx, float ry, uint col, uint trim) => Craft.Rug(Stand(c, x, y), rx, ry, col, trim);

    /// <summary>Lámpara colgada del techo.</summary>
    private static void Hanging(Ctx c, float x, float drop, uint shade)
    {
        var v = Stand(c, x, 0).At(Vector2.Zero, MathF.Sin((c.T * 0.7f) + x) * 0.02f);
        v.Line(0, 0, 0, drop, Craft.L, 2.6f);
        v.Fan(new Vector2(0, drop + 8), new Vector2[] { new(-8, drop), new(8, drop), new(22, drop + 18), new(-22, drop + 18) }, shade, Ink(shade), 1.7f);
        v.Ellipse(0, drop + 18, 22, 4, Vg.Col(255, 236, 170), Ink(shade), 1.4f);
        v.Fan(new Vector2(0, drop + 60), new Vector2[] { new(-20, drop + 19), new(20, drop + 19), new(64, drop + 150), new(-64, drop + 150) }, Vg.Col(255, 230, 150, 26));
        v.Circle(0, drop + 22, 6, Vg.Col(255, 248, 214));
    }

    private static void Picture(Ctx c, float x, float y, float w, float h, uint frame, uint inside, Action<Vg> art)
    {
        var v = Stand(c, x, y);
        Craft.Frame(v, -w / 2, -h / 2, w / 2, h / 2, 5, frame, inside);
        art(v);
    }

    /// <summary>Balda de madera con sus palomillas.</summary>
    private static Vg Shelf(Ctx c, float x, float y, float half, uint wood)
    {
        var v = Stand(c, x, y);
        foreach (var s in new[] { -1, 1 })
            v.Curve(s * (half - 9), 12, s * (half - 9), 4, s * (half - 20), 2, Craft.L, 3);
        Craft.Wood(v, -half, -1, half, 6, wood, 1.6f, false, 1.5f);
        v.Rect(-half + 2, 6, half - 2, 10, Vg.Col(30, 16, 30, 50));
        return v;
    }

    private static void Jar(Vg v, float x, uint fill, float h = 20)
    {
        Craft.Round(v, x - 7.4f, -h - 1, x + 7.4f, -1, 3, Vg.Col(226, 240, 246, 220), Craft.L, 1.3f);
        Craft.Round(v, x - 5.8f, -h * 0.72f, x + 5.8f, -2.4f, 2, fill);
        Craft.Round(v, x - 6.4f, -h - 6, x + 6.4f, -h, 1.4f, Craft.Oak, Craft.L, 1.2f);
        v.Line(x - 4.4f, -h + 2, x - 4.4f, -5, Vg.Col(255, 255, 255, 150), 1.4f);
    }

    // ---------------- La Marmita Feliz ----------------

    private static void KitchenInside(Ctx c, TownRoom r)
    {
        var v = c.Vg;
        Shell(c, r.Width, Vg.Col(255, 232, 190), Wallpaper.Plain, Vg.Col(236, 150, 100), Vg.Col(206, 118, 84), 1, Vg.Col(150, 98, 68));

        // Cenefa de azulejos.
        for (var x = 0; x * 22 < r.Width; x++)
        {
            Craft.Round(v, (x * 22) + 1, 164, (x * 22) + 21, 184, 2, x % 2 == 0 ? Vg.Col(255, 250, 238) : Vg.Col(150, 200, 206), Vg.Col(196, 150, 120), 1);
            if (x % 2 == 0)
                v.Heart((x * 22) + 11, 172, 4, Vg.Col(232, 100, 92));
        }

        // El fogón de la gran marmita.
        var h = Stand(c, 98, 262);
        Craft.Block(h, -78, -230, 78, -128, 4, Vg.Col(226, 196, 170), 2);
        h.Poly(new Vector2[] { new(-84, -128), new(84, -128), new(74, -142), new(-74, -142) }, Craft.Walnut, Craft.L, 1.6f);
        Craft.Round(h, -78, -128, 78, 0, 4, Vg.Col(176, 108, 92), Craft.L, 2);
        for (var j = 0; j < 9; j++)
        {
            for (var i = 0; i < 6; i++)
                Craft.Round(h, -75 + (i * 25) + (j % 2 * 4), -125 + (j * 14), -53 + (i * 25) + (j % 2 * 2), -113 + (j * 14), 1.6f, Vg.Mix(Vg.Col(196, 126, 104), Vg.Col(160, 92, 82), Rnd((i * 5) + j, 31)));
        }

        h.Ellipse(0, -66, 60, 48, Vg.Col(52, 32, 40));
        h.Rect(-60, -66, 60, -2, Vg.Col(52, 32, 40));
        for (var i = 0; i < 3; i++)
            Craft.Flame(h, -26 + (i * 26), -6, 18, 34, c.T, i);
        Craft.Wood(h, -42, -11, 42, -2, Craft.Walnut, 3);
        var pot = Vg.Col(84, 94, 126);
        h.Line(0, -114, 0, -78, Craft.L, 3);
        h.Fan(new Vector2(0, -46), Craft.Soft(new(-40, -72), new(40, -72), new(44, -50), new(28, -28), new(0, -23), new(-28, -28), new(-44, -50)), pot, Craft.L, 2.2f);
        h.Curve(-33, -64, -36, -48, -22, -34, Vg.Lighten(pot, 0.5f), 3.4f);
        h.Ellipse(0, -72, 42, 9, Vg.Lighten(pot, 0.2f), Craft.L, 2);
        h.Ellipse(0, -72, 35, 6.4f, Vg.Col(250, 170, 90));
        for (var i = 0; i < 5; i++)
            h.Circle(-24 + (i * 12), -72 + (MathF.Sin((c.T * 4) + (i * 1.7f)) * 1.8f), 3, i % 2 == 0 ? Vg.Col(255, 214, 140) : Vg.Col(120, 180, 96));
        for (var i = 0; i < 6; i++)
        {
            var f = ((c.T * 0.25f) + (i / 6f)) % 1;
            h.Circle(MathF.Sin((f * 7) + (i * 2)) * 16, -84 - (f * 60), 6 + (f * 9), Vg.Col(255, 255, 255, (int)(110 * MathF.Sin(f * MathF.PI))));
        }

        // Sartenes, ristras y la pizarra del plato del día.
        Craft.Wood(v, 210, 34, 450, 41, Craft.Walnut, 2);
        for (var i = 0; i < 7; i++)
        {
            var x = 226 + (i * 34);
            var p = Stand(c, x, 41).At(Vector2.Zero, MathF.Sin((c.T * 0.9f) + i) * 0.04f);
            p.Line(0, 0, 0, 8, Craft.L, 2);
            if (i % 3 == 0)
            {
                p.Line(0, 8, 0, 32, Craft.L, 4.4f);
                p.Circle(0, 42, 13, Vg.Col(74, 78, 98), Craft.L, 1.8f);
                p.Circle(0, 42, 8.6f, Vg.Col(98, 104, 128));
            }
            else if (i % 3 == 1)
            {
                for (var k = 0; k < 5; k++)
                    Orb(p, k % 2 == 0 ? -4 : 4, 13 + (k * 8), 6, 5.4f, i == 1 ? Vg.Col(252, 244, 230) : Vg.Col(224, 80, 70), 1.2f);
            }
            else
            {
                p.Line(0, 8, 0, 30, Craft.Oak, 3.4f);
                p.Ellipse(0, 38, 7, 9, Craft.Gold, Craft.L, 1.5f);
            }
        }

        var b = Stand(c, 330, 128);
        Craft.Frame(b, -52, -28, 52, 30, 5, Craft.Oak, Vg.Col(56, 74, 70));
        b.Heart(0, -17, 6, Vg.Col(250, 200, 200));
        for (var i = 0; i < 4; i++)
            b.Line(-38, -3 + (i * 8), 30 - (i % 2 * 16), -3 + (i * 8), Vg.Col(240, 244, 236, 200), 1.8f);

        // La despensa.
        var cab = Stand(c, 566, 262);
        Craft.Block(cab, -62, -196, 62, 0, 4, Vg.Col(176, 118, 80), 2);
        cab.Rect(-54, -188, 54, -8, Vg.Col(110, 70, 54));
        for (var j = 0; j < 4; j++)
        {
            var s = cab.At(new Vector2(0, -146 + (j * 46)));
            Craft.Wood(s, -56, -1, 56, 5, Craft.Oak, 1, false, 1.4f);
            for (var i = 0; i < 4; i++)
            {
                var x = -39 + (i * 26);
                if ((i + j) % 3 == 0)
                    Jar(s, x, Vg.Hsv(((i * 3) + j) * 0.13f, 0.5f, 0.92f), 21);
                else if ((i + j) % 3 == 1)
                    GardenPainter.Produce(s.At(new Vector2(x, -13), 0, 0.72f), new[] { "ruby_tomato", "coerthas_carrot", "thavnairian_onion", "popoto", "noscean_lettuce" }[((i * 2) + j) % 5], c.T);
                else
                    Craft.Pot(s, x, -1, 9, 7, 16, i % 2 == 0 ? Vg.Col(120, 170, 190) : Vg.Col(222, 150, 96));
            }
        }

        Carpet(c, 330, 342, 150, 26, Vg.Col(246, 206, 130), Vg.Col(222, 96, 84));
        Hanging(c, 214, 62, Vg.Col(222, 96, 84));
        Hanging(c, 446, 62, Vg.Col(222, 96, 84));
    }

    // ---------------- Correos ----------------

    private static void PostInside(Ctx c, TownRoom r, TownSim town)
    {
        var v = c.Vg;
        Shell(c, r.Width, Vg.Col(176, 224, 214), Wallpaper.Planks, Vg.Col(92, 164, 162), Vg.Col(206, 154, 106), 0, Vg.Col(236, 146, 82));

        // El casillero, con una carta en cada hueco.
        var p = Stand(c, 104, 262);
        Craft.Block(p, -82, -204, 82, 0, 4, Vg.Col(196, 134, 88), 2);
        for (var j = 0; j < 5; j++)
        {
            for (var i = 0; i < 5; i++)
            {
                var (x, y) = (-74 + (i * 30.4f), -196 + (j * 32));
                p.Rect(x, y, x + 26, y + 27, Vg.Col(112, 72, 56), Craft.L, 1.2f);
                var n = (int)(Rnd((i * 7) + j, 41) * 4);
                for (var k = 0; k < n; k++)
                    Craft.Round(p, x + 3 + (k * 5), y + 7 - (k % 2 * 2), x + 8 + (k * 5), y + 26, 1, new[] { Craft.White, Vg.Col(255, 214, 206), Vg.Col(206, 226, 250) }[(i + k) % 3], Craft.L, 0.9f);
            }
        }

        for (var i = 0; i < 3; i++)
        {
            Craft.Round(p, -74 + (i * 51), -33, -28 + (i * 51), -6, 2, Vg.Col(216, 156, 106), Craft.L, 1.4f);
            Craft.Knob(p, -51 + (i * 51), -19, 3);
        }

        // Mapa de rutas con chinchetas e hilo.
        Picture(c, 330, 108, 170, 108, Craft.Walnut, Vg.Col(250, 238, 206), m =>
        {
            m.Fan(new Vector2(-10, 0), Craft.Soft(new(-70, -20), new(-30, -40), new(30, -34), new(68, -10), new(60, 28), new(10, 36), new(-50, 30)), Vg.Col(176, 214, 150), Vg.Col(120, 160, 110), 1.4f);
            m.Curve(20, -36, 34, 0, 26, 36, Vg.Col(120, 190, 226), 6);
            var pts = new Vector2[] { new(-54, -8), new(-24, -22), new(-6, 12), new(14, -14), new(48, 6), new(34, 22) };
            for (var i = 1; i < pts.Length; i++)
                m.Line(pts[i - 1].X, pts[i - 1].Y, pts[i].X, pts[i].Y, Vg.Col(222, 90, 90), 1.6f);
            foreach (var q in pts)
                Craft.Knob(m, q.X, q.Y, 3.4f, Vg.Col(232, 82, 88));
        });
        var clock = Stand(c, 330, 28);
        clock.Circle(0, 0, 15, Craft.Gold, Craft.L, 1.8f);
        clock.Circle(0, 0, 11, Craft.White, Craft.L, 1);
        clock.Line(0, 0, MathF.Sin(Hour % 12 / 12 * MathF.Tau) * 6, -MathF.Cos(Hour % 12 / 12 * MathF.Tau) * 6, Craft.L, 2.6f);
        clock.Line(0, 0, MathF.Sin(Hour % 1 * MathF.Tau) * 9, -MathF.Cos(Hour % 1 * MathF.Tau) * 9, Vg.Col(222, 80, 84), 1.8f);

        // Los paquetes que quedan por repartir, bien a la vista, y la saca.
        var left = town.ParcelsLeft;
        var s = Stand(c, 566, 270);
        Craft.Shadow(s, 0, 0, 74, 8);
        Craft.Wood(s, -70, -12, 70, 0, Craft.Oak, 2);
        Parcel(s, -40, -12, 44, 34, Vg.Col(214, 164, 110), Vg.Col(232, 92, 92));
        Parcel(s, 8, -12, 40, 28, Vg.Col(196, 146, 98), Vg.Col(92, 142, 206));
        if (left > 0)
            Parcel(s, -20, -46, 38, 28, Vg.Col(230, 190, 140), Vg.Col(120, 176, 110));
        if (left > 1)
            Parcel(s, 16, -40, 30, 24, Vg.Col(220, 172, 118), Vg.Col(240, 180, 80));
        if (left > 2)
            Parcel(s, -6, -74, 28, 20, Vg.Col(206, 156, 106), Vg.Col(206, 120, 206));
        var sack = s.At(new Vector2(52, 0));
        sack.Fan(new Vector2(0, -24), Craft.Soft(new(-22, 0), new(-25, -26), new(-13, -46), new(13, -46), new(25, -26), new(22, 0)), Vg.Col(222, 202, 162), Craft.L, 1.8f);
        Craft.Round(sack, -9, -58, 5, -42, 1, Craft.White, Craft.L, 1.1f);
        Craft.Round(sack, 0, -56, 13, -42, 1, Vg.Col(255, 220, 206), Craft.L, 1.1f);
        sack.Ellipse(0, -44, 15, 4.6f, Vg.Col(196, 172, 130), Craft.L, 1.4f);
        MogPainter.DrawPom(sack, PomShape.Round, Vg.Col(232, 92, 92), new Vector2(0, -22), 7, Craft.L, c.T);
        Pane(c, Stand(c, 566, 150), 0, 0, 62, 88, Craft.Linen, true);
        Carpet(c, 330, 344, 150, 25, Vg.Col(250, 226, 170), Vg.Col(236, 134, 76));
        Hanging(c, 220, 48, Vg.Col(92, 164, 162));
        Hanging(c, 448, 48, Vg.Col(92, 164, 162));
    }

    private static void Parcel(Vg v, float x, float y, float w, float h, uint col, uint ribbon)
    {
        Craft.Block(v, x - (w / 2), y - h, x + (w / 2), y, 2, col, 1.6f);
        v.Line(x, y - h, x, y, ribbon, 3.4f);
        v.Line(x - (w / 2), y - (h * 0.55f), x + (w / 2), y - (h * 0.55f), ribbon, 3.4f);
        foreach (var s in new[] { -1, 1 })
            v.Ellipse(x + (s * 5), y - h - 3, 5, 3, ribbon, Craft.L, 1.1f);
        Craft.Round(v, x + (w * 0.14f), y - (h * 0.4f), x + (w * 0.42f), y - (h * 0.14f), 1, Craft.White, Craft.L, 0.8f);
    }

    // ---------------- Teatro ----------------

    private static void TheatreInside(Ctx c, TownRoom r)
    {
        var v = c.Vg;
        Shell(c, r.Width, Vg.Col(112, 70, 128), Wallpaper.Stripes, Vg.Col(86, 50, 96), Vg.Col(150, 60, 82), 2, Vg.Col(214, 168, 90));
        var red = Vg.Col(196, 52, 80);

        // Embocadura dorada, fondo pintado y tarima.
        v.Rect(116, 16, 544, 250, Craft.Gold, Craft.L, 2.2f);
        v.Rect(130, 30, 530, 250, Vg.Col(56, 62, 118));
        for (var i = 0; i < 40; i++)
            v.Star(136 + (Rnd(i, 51) * 388), 34 + (Rnd(i, 52) * 110), 1.6f + (Rnd(i, 53) * 2.6f), Vg.Col(255, 240, 180, 120 + (int)(130 * MathF.Abs(MathF.Sin(c.T + i)))));
        v.Circle(206, 82, 24, Vg.Col(255, 240, 180));
        v.Circle(216, 76, 20, Vg.Col(56, 62, 118));
        v.Curve(130, 200, 240, 130, 330, 190, Vg.Col(76, 90, 150), 40);
        v.Curve(330, 196, 440, 140, 530, 196, Vg.Col(90, 104, 164), 44);
        v.Rect(130, 176, 530, 250, Vg.Col(90, 104, 164));
        Craft.Wood(v, 110, 218, 550, 262, Vg.Col(206, 148, 98), 2);
        v.Poly(new Vector2[] { new(130, 196), new(530, 196), new(550, 220), new(110, 220) }, Vg.Col(222, 166, 112), Craft.L, 1.6f);
        for (var i = 1; i < 12; i++)
            v.Line(130 + (i * 33.3f), 196, 110 + (i * 36.6f), 220, Vg.Col(166, 114, 76), 1.4f);

        // El piano en escena y el foco.
        Furn(c, 420, 214, "furn_piano", 0.9f);
        var beam = 300 + (MathF.Sin(c.T * 0.5f) * 26);
        v.Fan(new Vector2(beam, 120), new Vector2[] { new(322, 30), new(338, 30), new(beam + 66, 210), new(beam - 66, 210) }, Vg.Col(255, 246, 196, 44));
        v.Ellipse(beam, 208, 64, 11, Vg.Col(255, 246, 196, 90));
        for (var i = 0; i < 11; i++)
        {
            var x = 126 + (i * 40.8f);
            v.Ellipse(x, 222, 8, 6, Vg.Col(250, 214, 120), Craft.L, 1.3f);
            v.Circle(x, 219, 3.4f, Vg.Col(255, 250, 220));
        }

        // Telón recogido.
        foreach (var s in new[] { -1, 1 })
        {
            float X(float d) => 330 + (s * (200 - d));
            for (var i = 0; i < 4; i++)
            {
                var d = i * 15f;
                var sway = MathF.Sin((c.T * 0.8f) + i) * 2;
                v.Fan(new Vector2(X(d + 8), 120), new Vector2[] { new(X(d), 26), new(X(d + 19), 26), new(X(d + 13) + sway, 130), new(X((d * 0.5f) + 11), 150), new(X((d * 0.7f) + 13) + sway, 214), new(X(d * 0.6f), 216), new(X(d * 0.4f), 150) }, Vg.Darken(red, i * 0.07f), Ink(red), 1.4f);
            }

            v.Line(X(-2), 152, X(40), 142, Craft.Gold, 5);
            MogPainter.DrawPom(v, PomShape.Round, Craft.Gold, new Vector2(X(40), 146), 6, Ink(Craft.Gold), c.T);
        }

        for (var i = 0; i < 10; i++)
        {
            var x = 128 + (i * 40.4f);
            v.Ellipse(x + 20, 32, 22, 21, i % 2 == 0 ? red : Vg.Darken(red, 0.1f), Ink(red), 1.5f);
            v.Curve(x, 40, x + 20, 58, x + 40, 40, Craft.Gold, 2.6f);
        }

        Craft.Block(v, 108, 8, 552, 26, 3, Craft.Gold, 2);
        for (var i = 0; i < 21; i++)
            v.Circle(120 + (i * 21), 17, 4, ((int)(c.T * 3) + i) % 3 != 0 ? Vg.Col(255, 246, 190) : Vg.Col(206, 150, 70), Craft.L, 1);

        // Carteles a los lados y la taquilla.
        Picture(c, 58, 96, 74, 98, Craft.Gold, Vg.Col(246, 206, 214), p =>
        {
            NoteBig(p, 0, 2, 1.4f, Vg.Col(196, 52, 80));
            for (var i = 0; i < 3; i++)
                p.Line(-22, 28 + (i * 5), 22 - (i * 7), 28 + (i * 5), Vg.Col(120, 70, 90), 1.8f);
        });
        Picture(c, 624, 90, 74, 92, Craft.Gold, Vg.Col(70, 74, 130), p =>
        {
            p.Star(0, -8, 20, Vg.Col(255, 226, 130));
            p.Heart(0, -11, 7, Vg.Col(232, 84, 112));
            p.Line(-20, 26, 20, 26, Craft.Linen, 2);
        });
        var k2 = Stand(c, 624, 258);
        Craft.Block(k2, -36, -70, 36, 0, 3, Vg.Col(130, 84, 150), 2);
        k2.Rect(-26, -62, 26, -30, Vg.Col(56, 36, 66), Craft.Gold, 2);
        Craft.Round(k2, -30, -30, 30, -24, 2, Craft.Gold, Craft.L, 1.4f);
        for (var i = 0; i < 3; i++)
            Craft.Round(k2, -16 + (i * 9), -48 + (i % 2 * 3), -2 + (i * 9), -40 + (i % 2 * 3), 1, i % 2 == 0 ? Vg.Col(250, 220, 130) : Vg.Col(250, 170, 180), Craft.L, 1);
        v.Rect(292, 262, 368, 420, Vg.Col(206, 62, 90));
        v.Line(292, 262, 292, 420, Craft.Gold, 3);
        v.Line(368, 262, 368, 420, Craft.Gold, 3);
        var mat = Stand(c, r.Width / 2, 394);
        mat.Tri(-9, -4, 9, -4, 0, 7, Craft.Gold);
    }

    private static void NoteBig(Vg v, float x, float y, float k, uint col)
    {
        var n = v.At(new Vector2(x, y), 0, k);
        n.Ellipse(-7, 5, 6.4f, 5, col, Craft.L, 1.4f);
        n.Ellipse(11, 1, 6.4f, 5, col, Craft.L, 1.4f);
        n.Line(-2, 4, -2, -20, Craft.L, 3);
        n.Line(16, 0, 16, -24, Craft.L, 3);
        n.Line(-2, -19, 16, -23, Craft.L, 5);
    }

    // ---------------- Ayuntamiento ----------------

    private static void HallInside(Ctx c, TownRoom r, TownSim town)
    {
        var v = c.Vg;
        Shell(c, r.Width, Vg.Col(222, 206, 240), Wallpaper.Dots, Vg.Col(150, 112, 186), Vg.Col(224, 214, 226), 2, Vg.Col(226, 184, 104));
        v.Poly(new Vector2[] { new(296, FloorLine), new(384, FloorLine), new(420, 420), new(260, 420) }, Vg.Col(206, 66, 98));
        v.Line(296, FloorLine, 260, 420, Craft.Gold, 3.4f);
        v.Line(384, FloorLine, 420, 420, Craft.Gold, 3.4f);

        // El retrato oficial (con más corona que cabeza).
        Picture(c, 340, 88, 104, 124, Craft.Gold, Vg.Col(110, 150, 200), p =>
        {
            var m = p.At(new Vector2(0, 58), 0, 0.92f);
            m.Dl.PushClipRect(p.P(-47, -57), p.P(47, 57), true);
            var nb = OrderCatalog.Neighbors.First(n => n.Id == "moppo");
            var pose = MogPose.Neutral;
            pose.Mouth = Mouth.Smile;
            pose.Brow = 0.3f;
            MogPainter.Draw(m, TownView.LookOf(nb), pose, 1);
            m.Dl.PopClipRect();
        });
        foreach (var s in new[] { -1, 1 })
        {
            var b = Stand(c, 340 + (s * 104), 22);
            Craft.Rod(b, 26, 0, Craft.Gold);
            Craft.Pennant(b, 21, 2, 122, 16, s < 0 ? Vg.Col(206, 66, 98) : Vg.Col(98, 90, 180), Craft.Gold, MathF.Sin((c.T * 1.1f) + s) * 2);
            var k = b.At(new Vector2(0, 62), 0, 0.62f);
            k.Fan(new Vector2(0, -6), new Vector2[] { new(-22, 0), new(-26, -21), new(-12, -11), new(0, -28), new(12, -11), new(26, -21), new(22, 0) }, Craft.Gold, Craft.L, 2);
        }

        // Buzón de sugerencias y las medallas.
        var box = Stand(c, 92, 262);
        Craft.Shadow(box, 0, 0, 46, 6);
        Craft.Block(box, -40, -92, 40, 0, 4, Vg.Col(176, 120, 82), 2);
        Craft.Round(box, -30, -80, 30, -46, 3, Craft.Linen, Craft.L, 1.6f);
        Craft.Round(box, -18, -66, 18, -60, 2, Vg.Col(60, 40, 60));
        for (var i = 0; i < 3; i++)
            Craft.Round(box, -14 + (i * 9), -98 - (i % 2 * 4), 4 + (i * 9), -88, 1, i == 1 ? Vg.Col(255, 230, 170) : Craft.White, Craft.L, 1);
        MogPainter.DrawPom(box, PomShape.Round, Vg.Col(206, 66, 98), new Vector2(0, -24), 10, Craft.L, c.T);
        Pane(c, Stand(c, 92, 142), 0, 0, 58, 84, Craft.Gold, true);

        // La maqueta del pueblo: las obras hechas, en su sitio; las que faltan, en gris.
        var t = Stand(c, 590, 264);
        Craft.Shadow(t, 0, 0, 76, 8);
        foreach (var s in new[] { -1, 1 })
            Craft.Wood(t, (s * 58) - 5, -36, (s * 58) + 5, 0, Craft.Walnut, 2, true, 1.6f);
        t.Poly(new Vector2[] { new(-64, -66), new(64, -66), new(76, -38), new(-76, -38) }, Vg.Col(150, 200, 120), Craft.L, 2);
        Craft.Wood(t, -76, -38, 76, -30, Craft.Oak, 2);
        t.Curve(24, -66, 34, -52, 30, -38, Vg.Col(110, 184, 226), 8);
        for (var i = 0; i < 5; i++)
        {
            var (x, y) = (-52 + (i * 17), i % 2 == 0 ? -58f : -47);
            t.Rect(x - 5, y - 8, x + 5, y, new[] { Vg.Col(255, 230, 190), Vg.Col(255, 206, 222), Vg.Col(200, 226, 240) }[i % 3], Craft.L, 1);
            t.Tri(x - 7, y - 8, x + 7, y - 8, x, y - 16, new[] { Vg.Col(222, 110, 80), Vg.Col(150, 108, 196), Vg.Col(80, 110, 170) }[i % 3], Craft.L, 1);
        }

        var plan = Stand(c, 590, 108);
        Craft.Frame(plan, -68, -54, 68, 54, 5, Craft.Walnut, Vg.Col(246, 240, 226));
        for (var i = 0; i < TownCatalog.Works.Length; i++)
        {
            var w = TownCatalog.Works[i];
            var at = new Vector2(-51 + (i % 6 * 20.4f), -22 + (i / 6 * 44));
            if (town.Has(w.Id))
                plan.Circle(at.X, at.Y, 11, Vg.Col(255, 230, 150));
            WorkGlyph(plan.At(at, 0, 0.35f), w.Id);
            if (!town.Has(w.Id))
                plan.Circle(at.X, at.Y, 11, Vg.Col(246, 240, 226, 170));
        }

        Hanging(c, 196, 40, Vg.Col(226, 184, 104));
        Hanging(c, 484, 40, Vg.Col(226, 184, 104));
    }

    // ---------------- La Fragua ----------------

    private static void ForgeInside(Ctx c, TownRoom r, TownSim town)
    {
        var v = c.Vg;
        Shell(c, r.Width, Vg.Col(128, 116, 126), Wallpaper.Stone, 0, Vg.Col(140, 126, 130), 2, Vg.Col(116, 78, 62));

        // El horno, con campana y fuelle.
        var h = Stand(c, 104, 264);
        h.Fan(new Vector2(0, -190), new Vector2[] { new(-30, -290), new(30, -290), new(86, -128), new(-86, -128) }, Vg.Col(96, 88, 104), Craft.L, 2.2f);
        for (var i = 0; i < 6; i++)
            Craft.Knob(h, -70 + (i * 28), -133, 3.4f, Vg.Col(160, 156, 176));
        Craft.Round(h, -84, -126, 84, 0, 4, Vg.Col(112, 92, 98), Craft.L, 2.2f);
        for (var j = 0; j < 8; j++)
        {
            for (var i = 0; i < 6; i++)
                Craft.Round(h, -81 + (i * 27), -123 + (j * 15), -57 + (i * 27) + (j % 2 * 3), -110 + (j * 15), 2, Vg.Mix(Vg.Col(130, 108, 112), Vg.Col(98, 80, 90), Rnd((i * 3) + j, 61)));
        }

        var glow = 0.7f + (0.18f * MathF.Sin(c.T * 7)) + (0.1f * MathF.Sin(c.T * 13));
        h.Ellipse(0, -64, 62, 44, Vg.Col(50, 28, 34));
        h.Rect(-62, -64, 62, -14, Vg.Col(50, 28, 34));
        h.Ellipse(0, -32, 54, 34, Vg.Col(255, 120, 40, (int)(110 * glow)));
        for (var i = 0; i < 8; i++)
            h.Ellipse(-46 + (i * 13), -20, 9, 6, i % 2 == 0 ? Vg.Col(255, 150, 60) : Vg.Col(206, 72, 48), Vg.Col(120, 40, 36), 1);
        for (var i = 0; i < 4; i++)
            Craft.Flame(h, -34 + (i * 23), -20, 17, 38 + (i % 2 * 8), c.T, i);
        Craft.Block(h, -70, -16, 70, -6, 2, Vg.Col(150, 140, 156), 1.7f);
        for (var i = 0; i < 8; i++)
        {
            var f = ((c.T * 0.6f) + (i / 8f)) % 1;
            h.Circle(-30 + (i * 9) + (MathF.Sin((f * 8) + i) * 8), -46 - (f * 90), 2 * (1 - f), Vg.Col(255, 210, 110, (int)(255 * (1 - f))));
        }

        for (var i = 1; i <= 6; i++)
            v.Ellipse(104, 284, 24 * i, 6.5f * i, Vg.Col(255, 140, 60, (int)(11 * glow)));

        // Herramientas colgadas y herraduras.
        Craft.Wood(v, 214, 60, 484, 68, Craft.Walnut, 2);
        for (var i = 0; i < 8; i++)
        {
            var g = Stand(c, 232 + (i * 34), 68);
            g.Line(0, 0, 0, 6, Craft.L, 2);
            switch (i % 4)
            {
                case 0:
                    Hammer(g.At(new Vector2(0, 26)), 1.1f);
                    break;
                case 1:
                    g.Line(-3, 6, -6, 44, Vg.Col(130, 134, 156), 3.4f);
                    g.Line(3, 6, 6, 44, Vg.Col(130, 134, 156), 3.4f);
                    g.Circle(0, 16, 3.4f, Vg.Col(170, 174, 196), Craft.L, 1.2f);
                    break;
                case 2:
                    g.Arc(0, 18, 11, 12, 2.2f, 7.2f, Vg.Col(206, 180, 120), 5);
                    break;
                default:
                    Craft.Round(g, -8, 7, 8, 13, 2, Craft.Oak, Craft.L, 1.2f);
                    g.Poly(new Vector2[] { new(-7, 13), new(7, 13), new(6, 38), new(-6, 38) }, Vg.Col(196, 204, 222), Craft.L, 1.4f);
                    break;
            }
        }

        // Las armaduras del escaparate: aquí se cambian los aspectos.
        var rack = Stand(c, 590, 262);
        Craft.Block(rack, -72, -200, 72, 0, 4, Vg.Col(122, 82, 64), 2);
        rack.Rect(-64, -192, 64, -10, Vg.Col(74, 52, 56));
        foreach (var (x, y, col) in new[] { (-34f, -100f, Vg.Col(196, 206, 226)), (34f, -100f, Vg.Col(236, 190, 96)) })
        {
            // Un yelmo en su percha, con visera, remaches, carrillera y penacho de plumas.
            var y2 = rack.At(new Vector2(x, y));
            y2.Soft(0, -34, 32, 40, Vg.Lighten(col, 0.3f), 0.2f);
            Craft.Wood(y2, -24, 0, 24, 6, Craft.Oak, 1, false, 1.4f);
            y2.Line(0, 0, 0, -16, Craft.L, 6);
            y2.Line(0, 0, 0, -16, Craft.Walnut, 3.6f);
            var feather = x < 0 ? Vg.Col(222, 80, 90) : Vg.Col(96, 150, 220);
            for (var i = 0; i < 4; i++)
            {
                var sway = MathF.Sin((c.T * 1.2f) + i) * 1.4f;
                y2.Curve(1, -57, 4 + (i * 4), -80 + (i * 3), 15 + (i * 4) + sway, -72 + (i * 7), Craft.L, 7.6f);
                y2.Curve(1, -57, 4 + (i * 4), -80 + (i * 3), 15 + (i * 4) + sway, -72 + (i * 7), i % 2 == 0 ? feather : Vg.Lighten(feather, 0.24f), 5);
            }

            y2.Fan(new Vector2(0, -34), Craft.Soft(new(-20, -12), new(-21, -40), new(0, -60), new(21, -40), new(20, -12), new(8, -8), new(-8, -8)), col, Craft.L, 1.8f);
            y2.Curve(-15, -40, -13, -52, -3, -56, Vg.Col(255, 255, 255, 190), 2.6f);
            y2.Fan(new Vector2(0, -29), Craft.Soft(new(-19, -36), new(0, -32), new(19, -36), new(18, -25), new(0, -20), new(-18, -25)), Vg.Darken(col, 0.1f), Craft.L, 1.4f);
            y2.Fan(new Vector2(0, -29), Craft.Soft(new(-15, -33), new(0, -29.6f), new(15, -33), new(14, -28), new(0, -24.6f), new(-14, -28)), Vg.Col(46, 36, 56));
            y2.Line(0, -57, 0, -33, Vg.Darken(col, 0.24f), 2.4f);
            y2.Line(-1.4f, -56, -1.4f, -34, Vg.Lighten(col, 0.5f), 0.9f);
            for (var i = -2; i <= 2; i++)
                y2.Line(i * 4.4f, -18.6f + MathF.Abs(i), i * 4, -11.4f, Vg.Darken(col, 0.42f), 1.6f);
            foreach (var s in new[] { -1, 1 })
                Craft.Knob(y2, s * 18, -31, 2.6f, x < 0 ? Craft.Gold : Vg.Col(214, 222, 238));
            y2.Curve(-19, -12.6f, 0, -5, 19, -12.6f, x < 0 ? Craft.Gold : Vg.Col(214, 222, 238), 2.2f);
        }

        // Cuatro espadas distintas, en su balda con muescas.
        Craft.Wood(rack, -62, -34, 62, -28, Craft.Oak, 1, false, 1.4f);
        foreach (var (x, a, kind) in new[] { (-44f, -0.12f, 0), (-16f, 0.06f, 1), (14f, -0.05f, 2), (44f, 0.12f, 3) })
        {
            var s = rack.At(new Vector2(x, -16), a);
            var blade = kind switch { 1 => Vg.Col(246, 214, 150), 3 => Vg.Col(168, 214, 240), _ => Vg.Col(214, 222, 238) };
            var half = kind == 2 ? 2.4f : 3.8f;
            if (kind == 1)
                s.Fan(new Vector2(2, -36), Craft.Soft(new(-3, -12), new(3.4f, -12), new(8, -38), new(3, -62), new(1, -40)), blade, Craft.L, 1.4f);
            else
                s.Poly(new Vector2[] { new(-half, -12), new(half, -12), new(half * 0.86f, -54), new(0, -63), new(-half * 0.86f, -54) }, blade, Craft.L, 1.4f);
            s.Line(kind == 1 ? 3 : 0, -16, kind == 1 ? 4.4f : 0, kind == 1 ? -42 : -53, Vg.Darken(blade, 0.22f), 1.2f);
            s.Line(-half * 0.55f, -16, -half * 0.5f, -50, Vg.Col(255, 255, 255, kind == 1 ? 0 : 190), 1);
            s.Line(0, 1, 0, -11, Craft.L, 5.6f);
            s.Line(0, 1, 0, -11, kind % 2 == 0 ? Craft.Walnut : Vg.Col(164, 62, 74), 3.6f);
            for (var i = 0; i < 3; i++)
                s.Line(-1.8f, -1 - (i * 3), 1.8f, -2.4f - (i * 3), Vg.Col(255, 236, 190, 150), 0.8f);
            s.Curve(-9, -12 - (kind % 2 * 3), 0, -14 + (kind % 2 * 2), 9, -12 - (kind % 2 * 3), Craft.L, 5);
            s.Curve(-9, -12 - (kind % 2 * 3), 0, -14 + (kind % 2 * 2), 9, -12 - (kind % 2 * 3), Craft.Gold, 3);
            Craft.Knob(s, 0, 3, 2.8f, kind switch { 0 => Vg.Col(222, 80, 90), 1 => Vg.Col(110, 200, 150), 2 => Craft.Gold, _ => Vg.Col(110, 180, 236) });
            s.Circle(0, -12.6f, 1.7f, kind switch { 0 => Vg.Col(222, 80, 90), 1 => Vg.Col(110, 200, 150), 2 => Vg.Col(190, 130, 230), _ => Vg.Col(110, 180, 236) }, Craft.L, 0.8f);
        }

        // El barril de templar.
        Barrel(new Ctx(c, c.P(470, 272), 2), 0, 0);
        var water = Stand(c, 470, 272);
        water.Ellipse(0, -49, 15, 4, Vg.Col(120, 184, 220));
        Hanging(c, 300, 14, Vg.Col(96, 88, 104));
        SmithShelf(c, 786, 262, town);
    }

    // ---------------- Museo ----------------

    private static void MuseumInside(Ctx c, TownRoom r, TownSim town)
    {
        var v = c.Vg;
        Shell(c, r.Width, Vg.Col(226, 218, 204), Wallpaper.Plain, Vg.Col(126, 94, 84), Vg.Col(222, 214, 204), 1, Vg.Col(150, 116, 88));

        // Vidriera del centro: un pompón de colores.
        var g = Stand(c, 380, 90);
        g.Circle(0, 0, 66, Vg.Col(150, 116, 88), Craft.L, 2.2f);
        for (var ring = 0; ring < 2; ring++)
        {
            for (var i = 0; i < 12; i++)
            {
                var (a, b) = ((i + (ring * 0.5f)) * MathF.Tau / 12, (i + 1 + (ring * 0.5f)) * MathF.Tau / 12);
                var (r0, r1) = ring == 0 ? (58f, 34f) : (32f, 13f);
                var glass = Vg.Hsv((i / 12f) + (ring * 0.12f), 0.42f, 0.8f + (0.2f * c.Day));
                g.Poly(new Vector2[] { new(MathF.Cos(a) * r0, MathF.Sin(a) * r0), new(MathF.Cos(b) * r0, MathF.Sin(b) * r0), new(MathF.Cos(b) * r1, MathF.Sin(b) * r1), new(MathF.Cos(a) * r1, MathF.Sin(a) * r1) }, glass, Vg.Col(90, 66, 60), 1.8f);
            }
        }

        g.Circle(0, 0, 12, Vg.Col(255, 226, 130), Vg.Col(90, 66, 60), 2);
        v.Fan(new Vector2(380, 200), new Vector2[] { new(330, 90), new(430, 90), new(520, 360), new(240, 360) }, Vg.Col(255, 240, 190, 24));

        // Cuatro arcos, uno por sala, con su letrero y lo que lleva donado.
        foreach (var spot in r.Spots)
        {
            if (!spot.Id.StartsWith("wing_", StringComparison.Ordinal))
                continue;
            var wing = TownRooms.WingOf("museum_" + spot.Id[5..])!.Value;
            var d = Stand(c, spot.X, 250);
            var tint = WingColor(wing);
            d.Ellipse(0, -104, 52, 50, Vg.Lighten(Vg.Col(226, 218, 204), 0.4f), Craft.L, 2);
            d.Rect(-52, -104, 52, 0, Vg.Lighten(Vg.Col(226, 218, 204), 0.4f), Craft.L, 2);
            d.Ellipse(0, -102, 41, 40, Vg.Darken(tint, 0.35f));
            d.Rect(-41, -102, 41, 0, Vg.Darken(tint, 0.35f));
            d.Rect(-41, -46, 41, 0, Vg.Darken(tint, 0.5f));
            c.Dl.AddRectFilledMultiColor(d.P(-41, -46), d.P(41, 0), Vg.WithAlpha(tint, 0), Vg.WithAlpha(tint, 0), Vg.WithAlpha(tint, 0.4f), Vg.WithAlpha(tint, 0.4f));
            var icon = d.At(new Vector2(0, -78 + (MathF.Sin((c.T * 1.3f) + spot.X) * 2)), 0, 1.25f);
            switch (wing)
            {
                case MuseumWing.Fish: FishPainter.Draw(icon, LakeCatalog.Fish[4], c.T); break;
                case MuseumWing.Bugs: BugPainter.Draw(icon, WoodsCatalog.Bugs[2], c.T, 0.6f); break;
                case MuseumWing.Treasures: TreasurePainter.Draw(icon, "tr_crown", c.T); break;
                default: GardenPainter.Produce(icon, "ruby_tomato", c.T); break;
            }

            // La barra de lo que lleva: se llena de dorado.
            var sets = MuseumCatalog.InWing(wing).Sum(s => s.Pieces.Length);
            var k = town.DonatedIn(wing) / (float)Math.Max(1, sets);
            Craft.Round(d, -36, -34, 36, -24, 4, Vg.Col(60, 44, 54), Craft.Gold, 1.6f);
            if (k > 0)
                Craft.Round(d, -34, -32, -34 + (68 * k), -26, 2.6f, Craft.Gold);
            var hanging = Stand(c, spot.X, 78);
            Craft.Pennant(hanging, 0.01f, 0, 1, 0, tint, tint, 0);
            Craft.Round(hanging, -46, -30, 46, -8, 4, tint, Craft.L, 1.7f);
            hanging.Line(-38, -25, 38, -25, Vg.WithAlpha(Craft.White, 0.5f), 1.6f);
            for (var i = -1; i <= 1; i++)
                hanging.Star(i * 22, -17, 5, Craft.Linen);
        }

        foreach (var x in new[] { 148f, 268f, 492f, 612f })
        {
            var p = Stand(c, x, 252);
            Craft.Block(p, -8, -238, 8, 0, 2, Vg.Lighten(Vg.Col(226, 218, 204), 0.45f), 1.7f);
            for (var i = -1; i <= 1; i++)
                p.Line(i * 4, -226, i * 4, -12, Vg.Col(196, 184, 172), 1.3f);
            Craft.Block(p, -13, -10, 13, 2, 2, Vg.Col(210, 200, 188), 1.5f);
            Craft.Block(p, -13, -246, 13, -232, 2, Craft.Gold, 1.5f);
        }

        Carpet(c, 380, 346, 170, 26, Vg.Col(120, 60, 74), Craft.Gold);
    }

    public static uint WingColor(MuseumWing wing) => wing switch
    {
        MuseumWing.Fish => Vg.Col(82, 156, 206),
        MuseumWing.Bugs => Vg.Col(112, 172, 96),
        MuseumWing.Treasures => Vg.Col(206, 142, 74),
        _ => Vg.Col(214, 112, 104),
    };

    /// <summary>El esqueleto que encuentran Relikupo y tu moogle. Origen en el centro; ocupa unas 120 × 60 unidades.</summary>
    internal static void BabyDragon(Vg v)
    {
        var bone = Vg.Col(244, 234, 210);
        var line = Vg.Col(140, 116, 96);
        for (var i = 0; i < 9; i++)
        {
            var x = -48 + (i * 9);
            v.Ellipse(x, 4 - (MathF.Sin(i * 0.4f) * 12), 5, 4, bone, line, 1.4f);
            if (i is > 2 and < 8)
                v.Curve(x, 4 - (MathF.Sin(i * 0.4f) * 12), x - 5, 14, x + 2, 22 - (MathF.Abs(i - 5) * 3), bone, 3);
        }

        v.Fan(new Vector2(44, -14), Craft.Soft(new(26, -14), new(34, -26), new(48, -26), new(64, -12), new(60, -5), new(38, -4)), bone, line, 1.7f);
        v.Ellipse(44, -16, 5, 5, Vg.Col(70, 54, 60));
        v.Tri(34, -25, 40, -26, 32, -38, bone, line, 1.4f);
        for (var i = 0; i < 4; i++)
            v.Tri(46 + (i * 4), -5, 50 + (i * 4), -5, 48 + (i * 4), 0, Craft.White, line, 0.8f);
        foreach (var x in new[] { -12f, 16f })
        {
            v.Line(x, 8, x - 4, 20, line, 5.4f);
            v.Line(x, 8, x - 4, 20, bone, 3.6f);
            v.Line(x - 4, 20, x + 2, 31, line, 5);
            v.Line(x - 4, 20, x + 2, 31, bone, 3.2f);
            v.Ellipse(x + 4, 31, 6, 2.6f, bone, line, 1.3f);
        }

        // Alitas.
        v.Line(4, -8, -10, -38, line, 5);
        v.Line(4, -8, -10, -38, bone, 3.2f);
        foreach (var (x, y) in new[] { (-34f, -28f), (-30f, -14f), (-20f, -6f) })
            v.Line(-10, -38, x, y, bone, 2.4f);
    }

    /// <summary>Una sala: una vitrina por colección. Lo donado, a todo color; lo que falta, en sombra.</summary>
    private static void WingInside(Ctx c, TownCam cam, TownRoom room, MuseumWing wing, TownSim town)
    {
        var v = c.Vg;
        var tint = WingColor(wing);
        var wall = Vg.Mix(tint, Vg.Col(56, 50, 76), wing == MuseumWing.Fish ? 0.62f : 0.5f);
        var (x0, x1) = (cam.Left - 20, cam.Right + 20);
        v.Rect(x0, WallTop, x1, FloorLine, wall);
        for (var x = MathF.Floor(x0 / 40) * 40; x < x1; x += 40)
        {
            v.Rect(x, WallTop, x + 20, FloorLine, Vg.WithAlpha(Vg.Lighten(wall, 0.14f), 0.5f));
            v.Heart(x + 30, 30, 4, Vg.WithAlpha(Vg.Lighten(wall, 0.3f), 0.5f));
        }

        Craft.Wood(v, x0, -20, x1, 2, Vg.Col(120, 86, 70), 1, false, 1.8f);
        v.Rect(x0, FloorLine - 26, x1, FloorLine, Vg.Darken(wall, 0.24f));
        v.Rect(x0, FloorLine - 30, x1, FloorLine - 24, Craft.Gold);
        var floor = Vg.Col(196, 176, 166);
        v.Rect(x0, FloorLine, x1, 420, floor);
        for (var j = 0; j < 6; j++)
        {
            var y = FloorLine + (j * j * 3f) + (j * 12);
            var y2 = FloorLine + ((j + 1) * (j + 1) * 3f) + ((j + 1) * 12);
            for (var x = MathF.Floor(x0 / 60) * 60; x < x1; x += 60)
                v.Rect(x, y, x + 60, y2, ((int)(x / 60) + j) % 2 == 0 ? floor : Vg.Lighten(floor, 0.34f), Vg.WithAlpha(Vg.Darken(floor, 0.3f), 0.6f), 1);
        }

        v.Rect(x0, 306, x1, 366, Vg.Mix(tint, Vg.Col(130, 44, 70), 0.45f));
        v.Line(x0, 306, x1, 306, Craft.Gold, 3);
        v.Line(x0, 366, x1, 366, Craft.Gold, 3);
        c.Dl.AddRectFilledMultiColor(c.P(x0, FloorLine), c.P(x1, FloorLine + 30), Vg.Col(20, 10, 30, 110), Vg.Col(20, 10, 30, 110), Vg.Col(20, 10, 30, 0), Vg.Col(20, 10, 30, 0));

        // La puerta de vuelta.
        if (cam.Left < 130)
        {
            var d = Stand(c, 50, 250);
            d.Ellipse(0, -104, 46, 44, Vg.Col(236, 228, 214), Craft.L, 2);
            d.Rect(-46, -104, 46, 0, Vg.Col(236, 228, 214), Craft.L, 2);
            d.Ellipse(0, -102, 36, 34, Vg.Col(250, 226, 170));
            d.Rect(-36, -102, 36, 0, Vg.Col(250, 226, 170));
            d.Line(-15, -62, 15, -62, Vg.Col(150, 96, 70), 6);
            d.Tri(-25, -62, -10, -73, -10, -51, Vg.Col(150, 96, 70));
        }

        var i2 = 0;
        foreach (var set in MuseumCatalog.InWing(wing))
        {
            var x = TownRooms.SetX(i2);
            if (cam.Sees(x, 250, TownRooms.SetWidth / 2, 260, 60))
                Display(c, x, set, i2, town);
            i2++;
        }
    }

    private static void Display(Ctx c, float x, MuseumSet set, int index, TownSim town)
    {
        var v = Stand(c, x, 262);
        var n = set.Pieces.Length;
        var got = town.DonatedIn(set);
        var full = got == n;
        const float half = 108;
        v.Ellipse(0, 2, half + 12, 9, Vg.Col(20, 10, 30, 110));
        var wood = full ? Vg.Col(226, 178, 84) : Vg.Col(140, 98, 78);

        // La peana.
        Craft.Block(v, -half - 6, -44, half + 6, 0, 3, wood, 2);
        Craft.Round(v, -44, -34, 44, -9, 3, full ? Vg.Col(255, 240, 190) : Vg.Col(226, 212, 190), Craft.L, 1.6f);
        for (var i = 0; i < n; i++)
        {
            var px = -36 + (i % 8 * 10.4f);
            var py = -26 + (i / 8 * 9);
            v.Circle(px, py, 3, town.Donated(set.Pieces[i]) ? town.Honored(set.Pieces[i]) ? Vg.Col(206, 240, 255) : Craft.Gold : Vg.Col(120, 100, 96), Craft.L, 0.9f);
        }

        var tint = WingColor(set.Wing);
        const float top = -214, low = -46;
        switch (set.Wing)
        {
            case MuseumWing.Fish:
            {
                var water = Vg.Hsv(0.52f + (index % 4 * 0.03f), 0.55f, 0.72f);
                Craft.Round(v, -half, top, half, low, 6, water, Craft.L, 2.4f);
                c.Dl.AddRectFilledMultiColor(v.P(-half + 3, top + 4), v.P(half - 3, -110), Vg.Col(220, 250, 255, 130), Vg.Col(220, 250, 255, 130), Vg.Col(220, 250, 255, 0), Vg.Col(220, 250, 255, 0));
                v.Fan(new Vector2(0, -54), new Vector2[] { new(-half + 3, low - 2), new(-half + 3, -60), new(-50, -66), new(0, -59), new(54, -67), new(half - 3, -58), new(half - 3, low - 2) }, Vg.Col(238, 214, 160));
                for (var i = 0; i < 6; i++)
                {
                    var px = MathF.Min(half - 26, -92 + (i * 37) + (Rnd(index + i, 71) * 12));
                    var weed = i % 2 == 0 ? Vg.Col(86, 170, 110) : Vg.Col(226, 110, 130);
                    for (var k = -1; k <= 1; k++)
                        v.Curve(px + (k * 3), -58, px + (k * 6) + (MathF.Sin(c.T + i + k) * 4), -78, px + (k * 5), -96 - (Rnd(i, index + 3) * 26), weed, 3.4f);
                }

                for (var i = 0; i < 9; i++)
                {
                    var f = ((c.T * 0.16f) + Rnd(i, index)) % 1;
                    v.Circle(-84 + ((i % 3) * 84) + (MathF.Sin((f * 12) + i) * 3), -62 - (f * 140), 2 + (i % 3), Vg.Col(255, 255, 255, 60), Vg.Col(255, 255, 255, 150), 1);
                }

                for (var i = 0; i < n; i++)
                {
                    // Cada uno nada a su altura, de lado a lado.
                    var speed = 0.06f + (Rnd(i, index + 9) * 0.05f);
                    var ph = (c.T * speed) + Rnd(i, index + 5);
                    var tri = MathF.Abs((ph % 1 * 2) - 1);
                    var right = ph % 1 > 0.5f;
                    var fx = -72 + (tri * 144);
                    var fy = -196 + (i * (118f / Math.Max(1, n - 1))) + (MathF.Sin((c.T * 0.8f) + i) * 4);
                    var m = v.At(new Vector2(fx, fy), 0, 0.74f);
                    if (!right)
                        m.Stretch = new Vector2(-1, 1);
                    var here = town.Donated(set.Pieces[i]);
                    if (here)
                        FishPainter.Draw(m, LakeCatalog.Get(set.Pieces[i].Id)!, c.T + i, 1);
                }

                Glass(v, half, top, low);
                break;
            }

            case MuseumWing.Bugs:
            {
                Craft.Round(v, -half, top, half, low, 6, Vg.Col(196, 226, 190), Craft.L, 2.4f);
                c.Dl.AddRectFilledMultiColor(v.P(-half + 3, top + 4), v.P(half - 3, low - 20), Vg.Col(150, 210, 226, 150), Vg.Col(150, 210, 226, 150), Vg.Col(150, 210, 226, 0), Vg.Col(150, 210, 226, 0));
                v.Fan(new Vector2(0, -54), new Vector2[] { new(-half + 3, low - 2), new(-half + 3, -66), new(-40, -60), new(30, -68), new(half - 3, -61), new(half - 3, low - 2) }, Vg.Col(126, 176, 94));
                v.Curve(-96, -56, -70, -130, -16, -170, Craft.L, 11);
                v.Curve(-96, -56, -70, -130, -16, -170, Vg.Col(150, 108, 80), 8);
                v.Curve(-70, -124, -40, -118, -20, -126, Vg.Col(150, 108, 80), 5);
                for (var i = 0; i < 7; i++)
                    v.Ellipse(-92 + (i * 12), -128 - (i * 8) + (i % 2 * 13), 8, 5, i % 2 == 0 ? Vg.Col(96, 164, 88) : Vg.Col(130, 190, 100), Vg.Col(60, 110, 60), 1);
                for (var i = 0; i < 5; i++)
                    MogPainter.Blossom(v, -20 + (i * 27), -64 - (i % 2 * 9), 6, Vg.Hsv((index * 0.17f) + (i * 0.12f), 0.36f, 1), Craft.Gold, Vg.Col(120, 90, 90, 160));
                for (var i = 0; i < n; i++)
                {
                    if (!town.Donated(set.Pieces[i]))
                        continue;
                    var bx = -84 + (i % 4 * 56) + (i / 4 * 14) + (MathF.Sin((c.T * 0.7f) + (i * 2)) * 5);
                    var by = -188 + (i / 4 * 46) + (MathF.Sin((c.T * 1.1f) + i) * 4);
                    BugPainter.Draw(v.At(new Vector2(bx, by), 0, 0.86f), WoodsCatalog.Bugs.First(b => b.Id == set.Pieces[i].Id), c.T + i, 0.5f);
                }

                Glass(v, half, top, low);
                break;
            }

            default:
            {
                // Vitrina de baldas: tesoros sobre cojines, cosechas en cestitas.
                var treasure = set.Wing == MuseumWing.Treasures;
                Craft.Round(v, -half, top, half, low, 5, treasure ? Vg.Col(96, 56, 74) : Vg.Col(250, 240, 214), Craft.L, 2.4f);
                var cols = n > 12 ? 6 : n > 8 ? 5 : 4;
                var rows = (n + cols - 1) / cols;
                var step = (half * 2) / cols;
                var tall = (low - top - 6) / rows;
                for (var i = 0; i < n; i++)
                {
                    var (cx, cy) = (-half + ((i % cols) + 0.5f) * step, top + ((i / cols) + 1) * tall);
                    if (i % cols == 0)
                        Craft.Wood(v, -half + 3, cy - 1, half - 3, cy + 5, wood, 1, false, 1.4f);
                    var k = MathF.Min(step / 46f, (tall - 8) / 46f);
                    if (treasure)
                        Craft.Pillow(v, cx, cy - 4, step * 0.66f, 8, tint, Craft.Gold);
                    else
                        v.Ellipse(cx, cy - 3, step * 0.36f, 4, Vg.Col(196, 146, 96), Craft.L, 1.2f);
                    if (!town.Donated(set.Pieces[i]))
                    {
                        // Hueco por llenar.
                        v.Circle(cx, cy - 8 - (k * 14), k * 9, Vg.Col(255, 255, 255, 34), Vg.Col(255, 255, 255, 80), 1.2f);
                        continue;
                    }

                    var at = v.At(new Vector2(cx, cy - 7 - (k * 17)), 0, k);
                    if (treasure)
                        TreasurePainter.Draw(at, set.Pieces[i].Id, c.T);
                    else
                        GardenPainter.Produce(at, set.Pieces[i].Id, c.T);
                }

                Glass(v, half, top, low);
                break;
            }
        }

        Craft.Block(v, -half - 8, top - 12, half + 8, top + 4, 3, wood, 2);
        if (!full)
            return;

        // Completa: corona de laurel y destellos.
        v.Circle(0, top - 6, 13, Craft.Gold, Craft.L, 1.8f);
        v.Star(0, top - 6, 9, Vg.Col(255, 250, 220));
        for (var i = 0; i < 5; i++)
        {
            var a = MathF.Max(0, MathF.Sin((c.T * 1.8f) + (i * 1.9f)));
            v.Star(-90 + (i * 45), top + 14 + (i % 2 * 60), 6 * a, Vg.Col(255, 244, 190, 230), c.T);
        }
    }

    private static void Glass(Vg v, float half, float top, float low)
    {
        v.Poly(new Vector2[] { new(-half + 14, low - 6), new(-half + 52, top + 8), new(-half + 74, top + 8), new(-half + 36, low - 6) }, Vg.Col(255, 255, 255, 34));
        v.Poly(new Vector2[] { new(half - 50, low - 6), new(half - 18, top + 8), new(half - 10, top + 8), new(half - 42, low - 6) }, Vg.Col(255, 255, 255, 26));
        Craft.Round(v, -half, top, half, low, 6, 0, Craft.L, 2.4f);
    }

    // ---------------- Casas ----------------

    private static void HouseInside(Ctx c, TownRoom r)
    {
        var id = r.Id["house_".Length..];
        var w = r.Width;
        switch (id)
        {
            case "pukla":
                Shell(c, w, Vg.Col(255, 226, 180), Wallpaper.Dots, Vg.Col(222, 150, 100), Vg.Col(206, 142, 92), 0, Vg.Col(164, 108, 74));
                Pane(c, Stand(c, 312, 150), 0, 0, 86, 96, Craft.Linen, false);
                Carpet(c, 312, 338, 140, 26, Vg.Col(250, 214, 140), Vg.Col(222, 110, 80));
                Furn(c, 108, 130, "furn_plantshelf", 1.35f);
                Furn(c, 312, 274, "furn_teatable", 1.35f);
                Furn(c, 522, 190, "furn_clock", 1.4f);
                HangShelf(c, 420, 90, 44, 1);
                HangShelf(c, 204, 90, 44, 2);
                Hanging(c, 312, 14, Vg.Col(222, 110, 80));
                break;
            case "mogtaro":
                Shell(c, w, Vg.Col(196, 164, 122), Wallpaper.Planks, 0, Vg.Col(170, 124, 84), 0, Vg.Col(120, 84, 62));
                Pane(c, Stand(c, 312, 140), 0, 0, 74, 84, Vg.Col(220, 180, 130), true);
                Picture(c, 108, 116, 134, 100, Craft.Walnut, Vg.Col(246, 226, 176), m =>
                {
                    m.Fan(new Vector2(0, 0), Craft.Soft(new(-52, -14), new(-20, -34), new(28, -28), new(52, -4), new(36, 26), new(-12, 32), new(-46, 20)), Vg.Col(196, 212, 140), Vg.Col(130, 150, 100), 1.6f);
                    m.Curve(-40, 14, -14, -10, 6, 8, Vg.Col(206, 80, 70), 2.4f);
                    m.Curve(6, 8, 20, 20, 30, 0, Vg.Col(206, 80, 70), 2.4f);
                    m.Line(24, -10, 38, 6, Vg.Col(196, 50, 50), 4);
                    m.Line(38, -10, 24, 6, Vg.Col(196, 50, 50), 4);
                    m.Circle(-26, -12, 9, 0, Vg.Col(206, 60, 60), 1.8f);
                });
                Carpet(c, 312, 338, 130, 26, Vg.Col(150, 110, 78), Vg.Col(232, 200, 140));
                Furn(c, 312, 268, "furn_chest", 1.5f);
                Furn(c, 512, 266, "furn_bed_hammock", 1.25f);
                HangShelf(c, 212, 78, 40, 3);
                HangShelf(c, 414, 78, 40, 4);
                break;
            case "kupalo":
                Shell(c, w, Vg.Col(98, 122, 172), Wallpaper.Stars, Vg.Col(108, 80, 78), Vg.Col(160, 116, 90), 0, Vg.Col(120, 86, 72));
                Carpet(c, 312, 338, 146, 27, Vg.Col(70, 90, 150), Vg.Col(240, 206, 120));
                Furn(c, 108, 264, "furn_bookshelf", 1.45f);
                Furn(c, 312, 268, "furn_globe", 1.4f);
                Furn(c, 512, 128, "furn_starwindow", 1.5f);
                Books(c, 208, 264, 4);
                Books(c, 412, 266, 6);
                HangShelf(c, 312, 90, 60, 5);
                Hanging(c, 212, 24, Vg.Col(240, 206, 120));
                break;
            case "momimo":
                Shell(c, w, Vg.Col(255, 206, 224), Wallpaper.Stripes, Vg.Col(196, 146, 220), Vg.Col(222, 172, 140), 0, Vg.Col(206, 130, 170));
                Pane(c, Stand(c, 312, 142), 0, 0, 78, 92, Craft.White, true);
                Carpet(c, 312, 340, 146, 27, Vg.Col(214, 170, 240), Craft.White);
                Furn(c, 108, 266, "furn_piano", 1.3f);
                Furn(c, 312, 268, "furn_musicbox", 1.4f);
                Furn(c, 512, 206, "furn_mirror", 1.35f);
                NoteBig(Stand(c, 214, 74), 0, 0, 1.3f, Vg.Col(196, 130, 240));
                NoteBig(Stand(c, 414, 92), 0, 0, 1, Vg.Col(240, 110, 160));
                Garland(c, c.Vg, 0, w, 20, 16);
                break;
            case "pomkin":
                Shell(c, w, Vg.Col(194, 236, 216), Wallpaper.Planks, Vg.Col(244, 170, 104), Vg.Col(214, 162, 110), 0, Vg.Col(240, 246, 236));
                Pane(c, Stand(c, 206, 142), 0, 0, 62, 84, Craft.White, false);
                Carpet(c, 312, 340, 140, 26, Vg.Col(255, 216, 150), Vg.Col(70, 160, 156));
                Furn(c, 108, 126, "furn_calendar", 1.5f);
                Furn(c, 340, 266, "furn_bed_bunk", 1.2f);
                Furn(c, 512, 268, "furn_toybox", 1.4f);
                Bicycle(Stand(c, 96, 268, 1.5f));
                HangShelf(c, 512, 92, 50, 6);
                break;
            case "moppo":
                Shell(c, w, Vg.Col(232, 206, 236), Wallpaper.Stripes, Vg.Col(176, 76, 112), Vg.Col(214, 200, 218), 1, Vg.Col(232, 190, 100));
                Carpet(c, 312, 342, 156, 28, Vg.Col(196, 66, 102), Craft.Gold);
                Furn(c, 112, 266, "furn_bed_royal", 1.2f);
                Furn(c, 312, 118, "furn_painting", 1.6f);
                Furn(c, 506, 268, "furn_sofa_chaise", 1.3f);
                foreach (var x in new[] { 218f, 404f })
                {
                    var p = Stand(c, x, 262);
                    Craft.Block(p, -13, -58, 13, 0, 2, Craft.White, 1.7f);
                    Craft.Block(p, -17, -64, 17, -56, 2, Craft.Gold, 1.6f);
                    GoldMog(p.At(new Vector2(0, -64), 0, 0.52f), c.T + x);
                }

                Hanging(c, 312, 0, Craft.Gold);
                break;
            case "mogferro":
                Shell(c, w, Vg.Col(168, 152, 148), Wallpaper.Stone, 0, Vg.Col(150, 108, 82), 0, Vg.Col(104, 74, 62));
                Pane(c, Stand(c, 312, 128), 0, 0, 58, 70, Vg.Col(150, 110, 84), true);
                Carpet(c, 312, 338, 134, 26, Vg.Col(176, 78, 70), Vg.Col(236, 200, 140));
                Furn(c, 108, 264, "furn_fireplace", 1.4f);
                Furn(c, 312, 270, "furn_plush", 1.9f);
                Furn(c, 512, 266, "furn_bed_straw", 1.25f);
                HangShelf(c, 420, 84, 44, 7);
                HangShelf(c, 212, 84, 44, 8);
                break;
            default:
                Shell(c, w, Vg.Col(214, 208, 186), Wallpaper.Dots, Vg.Col(100, 146, 142), Vg.Col(176, 130, 98), 0, Vg.Col(120, 88, 74));
                Pane(c, Stand(c, 312, 140), 0, 0, 70, 90, Craft.Gold, true);
                Carpet(c, 312, 340, 144, 27, Vg.Col(76, 130, 130), Vg.Col(236, 206, 130));
                Furn(c, 108, 266, "furn_adv_statue", 1.4f);
                Furn(c, 312, 268, "furn_adv_geode", 1.5f);
                Furn(c, 512, 268, "furn_sofa_armchair", 1.4f);
                HangShelf(c, 212, 88, 42, 9);
                HangShelf(c, 414, 88, 42, 10);
                Books(c, 420, 266, 5);
                break;
        }
    }

    private static void Books(Ctx c, float x, float y, int n)
    {
        var v = Stand(c, x, y);
        Craft.Shadow(v, 0, 0, 24, 4);
        for (var i = 0; i < n; i++)
        {
            var d = MathF.Sin((i * 2.4f) + x) * 4;
            Craft.Block(v, -19 + d, -(i + 1) * 8, 19 + d, -i * 8, 1.6f, Vg.Hsv((i * 0.21f) + (x * 0.01f), 0.45f, 0.78f), 1.4f);
            v.Line(14 + d, -(i * 8) - 6, 14 + d, -(i * 8) - 2, Craft.Linen, 2.4f);
        }
    }

    /// <summary>Balda con las cosas de cada casa.</summary>
    private static void HangShelf(Ctx c, float x, float y, float half, int kind)
    {
        var v = Shelf(c, x, y, half, kind is 5 or 9 or 10 ? Craft.Walnut : Craft.Oak);
        switch (kind)
        {
            case 1 or 2:
                for (var i = 0; i < 4; i++)
                    Jar(v, -half + 13 + (i * ((half * 2) - 26) / 3), Vg.Hsv((i + kind) * 0.15f, 0.5f, 0.92f), 18 + (i % 2 * 5));
                break;
            case 3:
                v.Circle(-16, -11, 11, Craft.Gold, Craft.L, 1.6f);
                v.Circle(-16, -11, 7.6f, Craft.White);
                v.Line(-16, -11, -12, -16, Vg.Col(222, 70, 70), 2.4f);
                v.Curve(8, -2, 14, -16, 30, -4, Vg.Col(222, 196, 140), 5);
                break;
            case 4:
                foreach (var (dx, id) in new[] { (-20f, "tr_treasuremap"), (18f, "tr_sandglass") })
                    TreasurePainter.Draw(v.At(new Vector2(dx, -16), 0, 0.8f), id, c.T);
                break;
            case 5:
                for (var i = 0; i < 11; i++)
                {
                    var lean = i == 7 ? 4 : 0;
                    Craft.Round(v, -52 + (i * 9.4f) + lean, -22 - (Rnd(i, 81) * 10), -44 + (i * 9.4f) + lean, -1, 1, Vg.Hsv(i * 0.19f, 0.42f, 0.8f), Craft.L, 1.2f);
                }

                break;
            case 6:
                Parcel(v, -26, -1, 24, 20, Vg.Col(222, 176, 120), Vg.Col(232, 92, 92));
                Parcel(v, 6, -1, 28, 16, Vg.Col(206, 156, 104), Vg.Col(92, 150, 206));
                Craft.Round(v, 26, -19, 44, -1, 1, Craft.White, Craft.L, 1.2f);
                break;
            case 7:
                // Ovillos y agujas de tejer, que dirá que no son suyos.
                foreach (var (dx, col) in new[] { (-24f, Vg.Col(222, 90, 90)), (-4f, Vg.Col(98, 150, 210)), (18f, Vg.Col(246, 200, 100)) })
                {
                    Orb(v, dx, -9, 9, 8.6f, col, 1.4f);
                    v.Curve(dx - 7, -11, dx, -5, dx + 7, -12, Vg.Darken(col, 0.24f), 1.3f);
                    v.Curve(dx - 6, -6, dx, -13, dx + 6, -5, Vg.Lighten(col, 0.4f), 1.3f);
                }

                v.Line(-10, -14, 12, -28, Craft.Oak, 2.2f);
                v.Line(12, -14, -8, -28, Craft.Oak, 2.2f);
                break;
            case 8:
                Craft.Pot(v, -20, -1, 11, 8, 18, Vg.Col(120, 124, 146));
                Hammer(v.At(new Vector2(16, -15)), 0.9f);
                break;
            default:
                var things = kind == 9 ? new[] { "tr_bottle", "tr_amber" } : new[] { "tr_geode", "tr_pearl" };
                for (var i = 0; i < 2; i++)
                    TreasurePainter.Draw(v.At(new Vector2(-19 + (i * 38), -17), 0, 0.82f), things[i], c.T);
                break;
        }
    }
}
