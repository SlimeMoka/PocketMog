using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Los fondos de fuera: los de siempre y dos por cada ciudad o barrio (a = lejos, b = de cerca). En la casa ancha llevan algo más a los lados.</summary>
public static partial class ScenePainter
{
    private static void DrawClassic(Ctx c, string id)
    {
        var vg = c.Vg;
        var w = c.W;
        switch (id)
        {
            case "bg_meadow":
                Sky(c, Vg.Col(120, 190, 246), Vg.Col(214, 238, 252));
                Clouds(c, 42, Vg.Col(255, 255, 255, 240));
                Hills(c, F + 4, Vg.Col(150, 210, 120), Vg.Col(128, 194, 104), 96);
                Tree(c, w * 0.06f, F + 5, 92, Vg.Col(98, 176, 92), Vg.Col(140, 98, 68));
                Tree(c, w * 0.95f, F + 5, 80, Vg.Col(116, 190, 96), Vg.Col(140, 98, 68));
                Meadow(c, F, Vg.Col(126, 196, 100), 30);
                Path(c, w * 0.5f, Vg.Col(232, 208, 164));
                Fence(c, c.Wide ? 62 : 44, c.Wide ? 158 : 112, F + 7);
                Fence(c, w - (c.Wide ? 158 : 112), w - (c.Wide ? 62 : 44), F + 7);
                Butterfly(c, w * 0.2f, F - 30, Vg.Col(255, 200, 90), 0);
                Butterfly(c, w * 0.76f, F - 44, Vg.Col(240, 150, 210), 2);
                break;

            case "bg_snow":
                Sky(c, Vg.Col(148, 180, 226), Vg.Col(226, 236, 250));
                Peaks(c, F, 104, Vg.Col(176, 194, 226));
                for (var i = 0; i < 9; i++)
                    FirTree(c, (i * w / 8) + (i % 2 * 8), F + 1, 48 + (Rnd(i, 3) * 20), Vg.Col(126, 164, 172), true);
                for (var i = 0; i < 4; i++)
                    Pine(c, w * (0.1f + (i * 0.27f)), F - 4 + (i % 2 * 5), 72 + (i % 2 * 20), Vg.Col(66 - (i % 2 * 8), 128, 104), true);
                SnowField(c, F);
                Prints(c, w * 0.62f, F + 74, w * 0.84f, F + 14, 9, Vg.Col(188, 206, 236, 210));
                if (c.Wide)
                {
                    Pine(c, 566, F + 4, 96, Vg.Col(54, 112, 90), true);
                    Snowman(c, 100, F + 18);
                }

                Snow(c);
                break;

            case "bg_beach":
                Sky(c, Vg.Col(84, 176, 242), Vg.Col(204, 238, 250));
                Clouds(c, 40, Vg.Col(255, 255, 255, 225), 0.6f);
                Isles(c, F - 34, Vg.Col(112, 170, 170));
                Sea(c, F - 34, F + 4, Vg.Col(66, 176, 214));
                Sailboat(c, (w * 0.55f) + (MathF.Sin(c.T * 0.15f) * 60), F - 20, 0.42f);
                SandField(c, F, Vg.Col(248, 222, 168));
                Surf(c, F + 1, Vg.Col(222, 190, 140));
                Palm(c, w - 48, F + 30, 124);
                if (c.Wide)
                {
                    Palm(c, 40, F + 28, 108);
                    Umbrella(c, 118, F + 26);
                    Starfish(c, 432, F + 44, Vg.Col(240, 116, 136));
                }

                Starfish(c, w * 0.34f, F + 64, Vg.Col(246, 142, 98));
                Shell(c, w * 0.8f, F + 68);
                Shell(c, w * 0.16f, F + 56);
                break;

            case "bg_night":
            {
                Sky(c, Vg.Col(22, 26, 70), Vg.Col(72, 70, 138), always: true);

                // Vía láctea.
                for (var i = 0; i < 44; i++)
                {
                    var k = i / 43f;
                    vg.Circle(w * k, 150 - (k * 130) + ((Rnd(i, 6) - 0.5f) * 46), 6 + (Rnd(i, 7) * 12), Vg.Col(170, 160, 240, 13));
                    vg.Circle(w * k, 150 - (k * 130) + ((Rnd(i, 8) - 0.5f) * 36), 0.8f, Vg.Col(255, 255, 240, 200));
                }

                Peaks(c, F, 84, Vg.Col(50, 56, 108));
                Hills(c, F + 2, Vg.Col(48, 76, 92), Vg.Col(38, 62, 78), 72);
                FirTree(c, w * 0.06f, F + 6, 112, Vg.Col(34, 66, 74), true, false);
                FirTree(c, w * 0.15f, F + 8, 82, Vg.Col(40, 76, 80), true, false);
                FirTree(c, w * 0.94f, F + 6, 120, Vg.Col(34, 66, 74), true, false);
                FirTree(c, w * 0.85f, F + 8, 78, Vg.Col(40, 76, 80), true, false);
                Meadow(c, F, Vg.Col(50, 90, 80), 0, 34);
                for (var i = 0; i < 9; i++)
                    Bloom(c, Rnd(i, 45) * w, F + 12 + (Rnd(i, 46) * 60), 2, Vg.Col(170, 170, 240));

                // Hoguera con dos troncos para sentarse, a un lado.
                Campfire(c, w * 0.76f, F + 16);
                Fireflies(c, c.Wide ? 14 : 8, F - 60, F + 40, Vg.Col(220, 255, 120));
                ShootingStar(c, 0);
                break;
            }

            case "bg_crystal":
                c.Grad(0, F, Vg.Col(52, 36, 104), Vg.Col(140, 98, 190));
                CaveWall(c, Vg.Col(76, 56, 136));
                for (var i = 0; i < 7; i++)
                    Stalactite(c, w * (0.04f + (i * 0.155f)), 24 + (i * 17 % 34), Vg.Col(92, 68, 152));
                for (var i = 0; i < 12; i++)
                    Crystal(c, (i * w / 11) + (i % 2 * 9), F + 2, 40 + (i * 31 % 66), 0.55f + (i * 0.035f), i);
                CaveFloor(c, Vg.Col(98, 76, 154));
                Crystal(c, w * 0.09f, F + 36, 30, 0.52f, 9);
                Crystal(c, w * 0.9f, F + 42, 34, 0.8f, 12);
                Sparkles(c, 14, 20, F + 20, Vg.Col(235, 225, 255));
                break;

            case "bg_saucer":
                DrawSaucer(c);
                break;

            default:
                DrawHouse(c);
                break;
        }
    }

    private static void DrawPlace(Ctx c, string place, bool b)
    {
        var vg = c.Vg;
        var w = c.W;
        var wide = c.Wide;
        switch (place)
        {
            // ---------- Zona moogle: nubes, islas flotantes y casitas con pompón ----------
            case "moghome":
                Sky(c, Vg.Col(160, 196, 252), Vg.Col(254, 226, 242));
                Clouds(c, 30, Vg.Col(255, 255, 255, 245), 0.5f);
                if (!b)
                {
                    for (var i = 0; i < 2 && w > 300; i++)
                    {
                        var x = w * (0.3f + (i * 0.42f));
                        var y = 50 + (i * 16) + (MathF.Sin((c.T * 0.5f) + (i * 2)) * 4);
                        Isle(c, x, y, 17);
                        Tree(c, x, y, 17, Vg.Col(134, 200, 124), Vg.Col(150, 110, 84));
                    }

                    for (var i = 0; i < 3; i++)
                    {
                        var x = 60 + (i * (w - 120) / 2);
                        var y = 116 + (i % 2 * 26) + (MathF.Sin((c.T * 0.6f) + i) * 4);
                        Isle(c, x, y, 46);
                        if (i == 1)
                            Waterfall(c, x + 30, y, y + 74, 8);
                        MogHut(c, x - 6, y - 2, 0.68f);
                        PomFlower(c, x + 24, y - 1, 0.7f);
                    }

                    CloudBank(c, F + 4);
                }
                else
                {
                    CloudBank(c, F - 6);
                    PomTree(c, w * 0.5f, F + 4);
                    MogHut(c, w * 0.13f, F + 4, 0.95f);
                    MogHut(c, w * 0.87f, F + 4, 0.86f);
                    if (wide)
                    {
                        Bunting(c, 86, 250, F - 76, 18);
                        Bunting(c, 350, w - 84, F - 76, 18);
                    }
                }

                Meadow(c, F, Vg.Col(152, 214, 138), 18);
                if (b)
                    Path(c, w * 0.5f, Vg.Col(246, 226, 196));
                PomBush(c, w * (b ? 0.29f : 0.1f), F + 14);
                PomBush(c, w * (b ? 0.72f : 0.89f), F + 14);
                PomFlower(c, w * 0.2f, F + 60, 1);
                PomFlower(c, w * 0.83f, F + 66, 1.1f);
                for (var i = 0; i < 6; i++)
                    Puff(c, (i * w / 5) + 6, H + 1 + (i % 2 * 3), 0.9f + (Rnd(i) * 0.4f));
                break;

            // ---------- Barrio residencial junto al mar ----------
            case "mist":
                Sky(c, Vg.Col(98, 178, 244), Vg.Col(208, 236, 252));
                Clouds(c, 35, Vg.Col(255, 255, 255, 235));
                if (!b)
                {
                    Isles(c, F - 60, Vg.Col(128, 172, 186));
                    Sea(c, F - 60, F + 2, Vg.Col(66, 152, 212));
                    if (wide)
                        Sailboat(c, 236 + (MathF.Sin(c.T * 0.12f) * 34), F - 24, 0.5f);

                    // Acantilado con las casas arriba.
                    Cliff(c, w * 0.46f, F + 2, w + 4, 88, Vg.Col(196, 178, 158), Vg.Col(134, 198, 112));
                    for (var i = 0; i < 3; i++)
                        House(c, (w * 0.655f) + (i * w * 0.128f), F - 76 - (i * 5), 44, 34, Vg.Col(252, 246, 234), i == 1 ? Vg.Col(92, 140, 200) : Vg.Col(222, 92, 80), 21);
                    Lighthouse(c, w * 0.17f, F - 34, 0.95f);
                    Meadow(c, F, Vg.Col(130, 196, 108), 16);
                    Fence(c, 0, w * 0.16f, F + 10);
                    Tree(c, w * 0.95f, F + 10, 60, Vg.Col(104, 180, 96), Vg.Col(136, 98, 70));
                }
                else
                {
                    Isles(c, F - 44, Vg.Col(128, 172, 186));
                    Sea(c, F - 44, F, Vg.Col(66, 152, 212));
                    Sailboat(c, (w * 0.22f) + (MathF.Sin(c.T * 0.12f) * 50), F - 30, 0.46f);
                    Meadow(c, F, Vg.Col(130, 196, 108), 20);
                    Path(c, w * 0.7f, Vg.Col(236, 220, 190));
                    Tree(c, w * 0.955f, F + 5, 82, Vg.Col(104, 180, 96), Vg.Col(136, 98, 70));
                    House(c, w * 0.7f, F + 4, 134, 104, Vg.Col(252, 246, 234), Vg.Col(222, 92, 80), 56);
                    LampPost(c, w * 0.54f, F + 9, 74);
                    Fence(c, 0, w * 0.48f, F + 7);
                    Bush(c, w * 0.55f, F + 8, 11, Vg.Col(112, 184, 100), Vg.Col(255, 170, 200));
                }

                Gulls(c);
                break;

            // ---------- Barrio residencial del bosque con lavanda ----------
            case "lavender":
                Sky(c, Vg.Col(142, 200, 240), Vg.Col(226, 240, 246));
                Clouds(c, 30, Vg.Col(255, 255, 255, 215), 0.7f);
                if (!b)
                {
                    Hills(c, F - 26, Vg.Col(140, 186, 140), Vg.Col(118, 170, 122), 90);
                    for (var i = 0; i < 6; i++)
                        Tree(c, (i * w / 5) + 6, F - 26, 74 + (i % 3 * 12), i % 2 == 0 ? Vg.Col(84, 152, 86) : Vg.Col(104, 168, 92), Vg.Col(132, 94, 68));
                    c.Grad(F - 28, F + 2, Vg.Col(158, 124, 208), Vg.Col(126, 92, 184));
                    LavenderRow(c, 0, w, F - 16);
                    LavenderRow(c, 0, w, F - 6);
                    House(c, w * 0.5f, F + 1, 82, 56, Vg.Col(240, 214, 176), Vg.Col(108, 156, 96), 36);
                    Meadow(c, F, Vg.Col(122, 180, 98), 10);
                    LavenderRow(c, 0, w * 0.33f, F + 6);
                    LavenderRow(c, w * 0.66f, w, F + 6);
                    Path(c, w * 0.5f, Vg.Col(222, 202, 164));
                    LampPost(c, w * 0.35f, F + 12, 66);
                    LampPost(c, w * 0.66f, F + 12, 66);
                    LavenderRow(c, 0, w * 0.18f, F + 30);
                    LavenderRow(c, w * 0.82f, w, F + 30);
                }
                else
                {
                    Hills(c, F, Vg.Col(140, 186, 140), Vg.Col(118, 170, 122), 80);
                    Meadow(c, F, Vg.Col(122, 180, 98), 16);
                    Tree(c, w * 0.15f, F + 4, 118, Vg.Col(94, 162, 90), Vg.Col(132, 94, 68));
                    Swing(c, w * 0.265f, F - 98, 78);
                    LogHouse(c, w * 0.4f, F + 2, w + 14, 118);
                    LavenderRow(c, 0, w * 0.3f, F + 13);
                    Butterfly(c, w * 0.33f, F - 40, Vg.Col(200, 160, 250), 3);
                }

                break;

            // ---------- Barrio residencial del desierto ----------
            case "goblet":
                Sky(c, Vg.Col(112, 182, 240), Vg.Col(254, 228, 184));
                if (!b)
                {
                    Clouds(c, 34, Vg.Col(255, 244, 228, 190), 0.5f);
                    for (var i = 0; i < 4; i++)
                        Mesa(c, (i * w / 3.1f) + 60, F, 40 + (i % 2 * 12), 52 + (i % 2 * 24), Vg.Col(236, 176, 140));
                    for (var i = 0; i < 3; i++)
                        Mesa(c, (i * w / 2.4f) + 30, F + 2, 46, 96 + (i * 14), Vg.Col(222, 132, 92));
                    SandField(c, F, Vg.Col(244, 212, 158));
                    for (var i = 0; i < 3; i++)
                        ClayHouse(c, (w * 0.3f) + (i * w * 0.128f), F + 4 + (i % 2 * 4), 46, 42 + (i % 2 * 8), i);
                    if (wide)
                    {
                        Cactus(c, 34, F + 20);
                        Palm(c, 420, F + 10, 90);
                        Crate(c, 452, F + 12, 20);
                        Crate(c, 474, F + 14, 24);
                    }

                    Cactus(c, w - 36, F + 14);
                }
                else
                {
                    DesertArcade(c, 0, w, F, 118);
                    SandField(c, F, Vg.Col(240, 206, 152));
                    foreach (var x in new[] { w * 0.33f, w * 0.66f })
                        Lantern(c, x, F - 66, Vg.Col(255, 186, 92));
                    Palm(c, w - 30, F + 12, 112);
                    Pot(c, w * 0.05f, F + 10, Vg.Col(218, 130, 88));
                    if (wide)
                    {
                        Palm(c, 160, F + 14, 52);
                        Pot(c, 240, F + 8, Vg.Col(92, 150, 176));
                        Pot(c, 360, F + 8, Vg.Col(218, 130, 88));
                    }
                }

                break;

            // ---------- Barrio residencial de estilo oriental ----------
            case "shirogane":
                Sky(c, Vg.Col(134, 190, 246), Vg.Col(250, 226, 236));
                Clouds(c, 32, Vg.Col(255, 250, 252, 215), 0.6f);
                if (!b)
                {
                    HolyMount(c, w * 0.3f, F - 50, 86, Vg.Col(142, 164, 214));
                    Sea(c, F - 50, F + 2, Vg.Col(80, 164, 210));
                    for (var i = 0; i < 3; i++)
                        Pagoda(c, (w * 0.55f) + (i * w * 0.115f), F - 6 + (i % 2 * 5), 0.58f, Vg.Col(76, 78, 102), Vg.Col(252, 242, 226));
                    GravelGarden(c);
                    RedBridge(c, w * 0.3f, w * 0.5f, F + 4, 30);
                    Sakura(c, w * 0.14f, F + 8, 84);
                    if (wide)
                        Sakura(c, w - 34, F + 10, 74);
                    StoneLantern(c, w * 0.52f, F + 16, 0.74f);
                }
                else
                {
                    HolyMount(c, w * 0.52f, F, 104, Vg.Col(160, 178, 222));
                    if (wide)
                    {
                        Bamboo(c, 24, F + 6, 5);
                        Bamboo(c, w - 96, F + 6, 5);
                        Pagoda(c, 520, F + 4, 0.76f, Vg.Col(76, 78, 102), Vg.Col(252, 242, 226));
                    }

                    GardenWall(c, F);
                    GravelGarden(c);
                    Sakura(c, w * 0.25f, F + 4, 122);
                    StoneLantern(c, w * 0.7f, F + 6, 1.05f);
                    Pond(c, w * 0.55f, F + 36, 66, 16, true);
                }

                Petals(c, Vg.Col(255, 190, 212));
                break;

            // ---------- Barrio residencial nevado y señorial ----------
            case "empyreum":
                Sky(c, Vg.Col(138, 168, 218), Vg.Col(224, 232, 246));
                Peaks(c, F, 112, Vg.Col(170, 184, 218));
                if (!b)
                {
                    for (var i = 0; i < 5; i++)
                        Manor(c, (i * w / 4) + 8, F - 6, 0.52f);
                    for (var i = 0; i < 4; i++)
                        Manor(c, (i * w / 3.5f) + 30, F + 2, 0.86f + (i % 2 * 0.2f));
                    if (wide)
                    {
                        Pine(c, 122, F + 2, 48, Vg.Col(78, 134, 122), true);
                        Pine(c, 456, F + 2, 44, Vg.Col(78, 134, 122), true);
                    }

                    SnowStreet(c);
                    LampPost(c, w * 0.2f, F + 24, 78);
                    LampPost(c, w * 0.75f, F + 24, 78);
                }
                else
                {
                    if (wide)
                        Manor(c, 300, F - 10, 0.8f);
                    Manor(c, w * 0.25f, F, 1.24f);
                    Manor(c, w * 0.78f, F, 1.14f);
                    if (wide)
                    {
                        Pine(c, 30, F + 2, 72, Vg.Col(78, 134, 122), true);
                        Pine(c, w - 24, F + 2, 78, Vg.Col(78, 134, 122), true);
                    }

                    SnowStreet(c);
                    LampPost(c, w * 0.12f, F + 30, 80);
                    LampPost(c, w * 0.88f, F + 30, 80);
                    Fountain(c, w * 0.5f, F + 22, 0.92f, Vg.Col(206, 210, 226));
                }

                Snow(c, 34);
                break;

            // ---------- Ciudad portuaria de piedra blanca ----------
            case "limsa":
                Sky(c, Vg.Col(88, 174, 244), Vg.Col(208, 236, 252));
                Clouds(c, 30, Vg.Col(255, 255, 255, 235));
                if (!b)
                {
                    Sea(c, F - 42, F + 2, Vg.Col(56, 146, 212));
                    SeaTowers(c, F - 34);
                    Sail(c, w * 0.75f, F - 22, 1);
                    if (wide)
                        Sailboat(c, 170 + (MathF.Sin(c.T * 0.13f) * 30), F - 12, 0.52f);
                    Boards(c, Vg.Col(190, 138, 92));
                    Bollard(c, w * 0.1f, F + 16);
                    Bollard(c, w * 0.9f, F + 16);
                    foreach (var (o, col, t) in new[] { (0f, Ink(Vg.Col(220, 192, 140)), 4.2f), (0, Vg.Col(226, 200, 150), 2.6f) })
                        vg.Curve(w * 0.1f, F + 2 + o, w * 0.5f, F + 36 + o, w * 0.9f, F + 2 + o, col, t);
                }
                else
                {
                    // Cubierta de barco.
                    Isles(c, F - 80, Vg.Col(116, 168, 186));
                    Sea(c, F - 80, F, Vg.Col(56, 146, 212));
                    if (wide)
                        Lighthouse(c, w - 70, F - 76, 0.6f);
                    Boards(c, Vg.Col(190, 138, 92));
                    Mast(c, w * 0.36f, F + 12);
                    ShipRail(c, F + 2);
                    Barrel(c, w * 0.8f, F + 30);
                    HelmWheel(c, w * 0.6f, F + 4);
                    if (wide)
                    {
                        Barrel(c, 44, F + 26);
                        Barrel(c, 80, F + 33);
                        Crate(c, w - 40, F + 18, 36);
                    }
                }

                Gulls(c);
                break;

            // ---------- Ciudad del bosque ----------
            case "gridania":
                Sky(c, Vg.Col(146, 206, 230), Vg.Col(228, 244, 226));
                for (var i = 0; i < 12 && Vg.Fine; i++)
                    DistantTree(c, (i + 0.3f + (Rnd(i, 311) * 0.5f)) * w / 11, F + 2, 60 + (Rnd(i, 313) * 34), 24 + (Rnd(i, 315) * 8), Vg.Mix(Vg.Col(204, 230, 212), Vg.Col(130, 180, 142), 0.35f + (Rnd(i, 317) * 0.3f)), i);
                for (var i = 0; i < 7 && Vg.Fine; i++)
                {
                    var far = Vg.Mix(Vg.Col(190, 220, 200), Vg.Col(120, 160, 130), 0.5f + (Rnd(i) * 0.3f));
                    var x = (i + 0.2f + (Rnd(i, 319) * 0.6f)) * w / 6.6f;
                    var r = 6 + (Rnd(i, 321) * 5);
                    vg.Fan(new Vector2(x, F * 0.5f), new Vector2[] { new(x - r, -4), new(x + r, -4), new(x + (r * 0.8f), F * 0.6f), new(x + (r * 1.2f), F - 14), new(x + (r * 2.3f), F + 3), new(x - (r * 2.3f), F + 3), new(x - (r * 1.2f), F - 14), new(x - (r * 0.8f), F * 0.6f) }, far);
                    vg.Stroke(x - (r * 0.4f), 0, x - (r * 0.2f), F * 0.5f, x - (r * 0.6f), F - 8, Vg.WithAlpha(Vg.Lighten(far, 0.4f), 0.6f), r * 0.34f, 0.5f);
                }

                for (var i = 0; i < 9 && !Vg.Fine; i++)
                    vg.Rect((i * w / 8) - 7, 0, (i * w / 8) + 6 + (i % 3 * 3), F, Vg.Mix(Vg.Col(190, 220, 200), Vg.Col(120, 160, 130), 0.4f + (Rnd(i) * 0.25f)));
                if (!b)
                {
                    CragFall(c, w * 0.6f, -8, F + 6, 30, 0);
                    Rocks(c, w * 0.6f, F + 4, 46);
                    for (var i = 0; i < 4; i++)
                        Giant(c, (i * w / 3) + 10, F + 6, 21, i);
                    RopeBridge(c, F - 70, 16);
                    Lantern(c, w * 0.3f, F - 46, Vg.Col(255, 226, 150));
                    if (wide)
                        Lantern(c, 480, F - 46, Vg.Col(255, 226, 150));
                    Meadow(c, F, Vg.Col(112, 174, 94), 12, 34);
                    Pond(c, w * 0.6f, F + 12, 44, 9, false);
                    Mushrooms(c, w * 0.11f, F + 16);
                    Fern(c, w * 0.25f, F + 12);
                    Fern(c, w * 0.91f, F + 14);
                    if (wide)
                        Mushrooms(c, w - 134, F + 22);
                }
                else
                {
                    Giant(c, w * 0.02f, F + 6, 22, 1);
                    Giant(c, w * 0.98f, F + 6, 22, 2);
                    Meadow(c, F, Vg.Col(112, 174, 94), 14, 30);
                    Span<uint> cloth = [Vg.Col(232, 182, 96), Vg.Col(126, 184, 104), Vg.Col(236, 134, 104)];
                    for (var i = 0; i < 3; i++)
                        Stall(c, (i + 0.5f) * w / 3, F + 4, w * 0.155f, Vg.Col(188, 138, 92), cloth[i], i);
                    Fern(c, w * 0.335f, F + 12);
                    Mushrooms(c, w * 0.645f, F + 13);
                }

                Canopy(c, b ? 44 : 34, Vg.Col(94, 162, 88));
                Falling(c, wide ? 12 : 8);
                break;

            // ---------- Ciudad del desierto, dorada ----------
            case "uldah":
                Sky(c, Vg.Col(104, 172, 240), Vg.Col(254, 224, 172));
                if (!b)
                {
                    Clouds(c, 30, Vg.Col(255, 244, 226, 180), 0.5f);
                    for (var i = 0; i < 6; i++)
                        DomeTower(c, (i * w / 5) + 4, F - 40, 11, 58 + (Rnd(i, 8) * 46), Vg.Col(240, 212, 172), Vg.Col(246, 210, 120));
                    for (var i = 0; i < 4; i++)
                        DomeTower(c, (i * w / 3.2f) + 30, F - 40, 21, 96 + (i * 29 % 46), Vg.Col(240, 204, 150), Vg.Col(250, 200, 76));
                    DesertArcade(c, 0, w, F, 70);
                    SandPaving(c);
                    Palm(c, w * 0.13f, F + 12, 96);
                    Palm(c, w * 0.9f, F + 14, 104);
                }
                else
                {
                    for (var i = 0; i < 4; i++)
                        DomeTower(c, (i * w / 3) + (w * 0.02f), F - 4, 17, 74 + (i % 2 * 30), Vg.Col(244, 214, 172), Vg.Col(250, 206, 100));
                    Arches(c, F, 134);
                    SandPaving(c);
                    Bazaar(c, w * 0.5f, F + 6, w * 0.31f);
                    if (wide)
                    {
                        Pot(c, 48, F + 12, Vg.Col(92, 150, 190));
                        Pot(c, w - 48, F + 12, Vg.Col(212, 98, 88));
                    }
                }

                break;

            // ---------- Ciudad nevada de catedrales ----------
            case "ishgard":
                Sky(c, Vg.Col(120, 146, 198), Vg.Col(212, 220, 240));
                Peaks(c, F, 120, Vg.Col(158, 172, 208));
                if (!b)
                {
                    for (var i = 0; i < 6; i++)
                        Manor(c, i * w / 5, F - 2, 0.46f);
                    Cathedral(c, w * 0.5f, F + 2);
                    if (wide)
                    {
                        Manor(c, 170, F + 2, 0.74f);
                        Manor(c, w - 170, F + 2, 0.74f);
                    }

                    Manor(c, w * 0.09f, F + 4, 0.98f);
                    Manor(c, w * 0.91f, F + 4, 0.98f);
                    SnowStreet(c);
                    LampPost(c, w * 0.34f, F + 26, 72);
                    LampPost(c, w * 0.66f, F + 26, 72);
                }
                else
                {
                    for (var i = 0; i < 7; i++)
                        Manor(c, i * w / 6, F + 1, 0.56f + (i % 2 * 0.12f));
                    SnowStreet(c);
                    for (var i = 0; i < 3; i++)
                        SnowArch(c, (i + 0.5f) * w / 3, F + 6, MathF.Min(46, w * 0.1f), 128);
                    LampPost(c, w * 0.333f, F + 26, 70);
                    LampPost(c, w * 0.666f, F + 26, 70);
                }

                Snow(c);
                break;

            // ---------- Ciudad portuaria de estilo oriental ----------
            case "kugane":
                Sky(c, Vg.Col(120, 184, 246), Vg.Col(254, 222, 210));
                Clouds(c, 30, Vg.Col(255, 248, 246, 215), 0.6f);
                if (!b)
                {
                    HolyMount(c, w * 0.78f, F - 30, 96, Vg.Col(152, 170, 218));
                    Sea(c, F - 32, F + 2, Vg.Col(70, 156, 210));
                    if (wide)
                    {
                        Pagoda(c, 190, F - 8, 0.5f, Vg.Col(196, 74, 68), Vg.Col(252, 242, 226));
                        Pagoda(c, w - 190, F - 8, 0.5f, Vg.Col(196, 74, 68), Vg.Col(252, 242, 226));
                        Sailboat(c, 452 + (MathF.Sin(c.T * 0.14f) * 20), F - 2, 0.36f);
                    }

                    Pagoda(c, w * 0.5f, F - 6, 1.36f, Vg.Col(206, 72, 66), Vg.Col(254, 246, 230));
                    Pagoda(c, w * 0.15f, F - 2, 0.68f, Vg.Col(76, 78, 102), Vg.Col(252, 242, 226));
                    Pagoda(c, w * 0.85f, F - 2, 0.68f, Vg.Col(76, 78, 102), Vg.Col(252, 242, 226));
                    Boards(c, Vg.Col(184, 134, 92));
                    if (wide)
                    {
                        Sakura(c, 24, F + 14, 66);
                        Sakura(c, w - 24, F + 14, 66);
                    }
                }
                else
                {
                    for (var i = 0; i < 4; i++)
                        Pagoda(c, i * w / 3, F, 0.8f, Vg.Col(140, 146, 180), Vg.Col(236, 232, 236));
                    Paving(c, Vg.Col(206, 192, 182), 40);
                    for (var i = 0; i < 3; i++)
                        TownShop(c, (i + 0.5f) * w / 3, F + 4, MathF.Min(88, w * 0.19f), i);
                    if (wide)
                    {
                        Sakura(c, 6, F + 12, 62);
                        Sakura(c, w - 6, F + 12, 62);
                    }

                    vg.Curve(0, 34, w * 0.5f, 74, w, 34, Ink(Vg.Col(150, 90, 70)), 1.6f);
                    for (var i = 1; i < 8; i++)
                    {
                        var f = i / 8f;
                        PaperLantern(c, f * w, 52 + (MathF.Sin(f * MathF.PI) * 20), 0.84f, i % 2 == 0 ? Vg.Col(255, 228, 170) : Vg.Col(240, 92, 78));
                    }
                }

                Petals(c, Vg.Col(255, 190, 212), 14);
                break;

            // ---------- Ciudad del cristal ----------
            case "crystarium":
                Sky(c, Vg.Col(130, 146, 236), Vg.Col(240, 218, 248));
                if (!b)
                {
                    Clouds(c, 40, Vg.Col(250, 240, 255, 200), 0.5f);
                    for (var i = 0; i < 8; i++)
                        House(c, (i + 0.5f) * w / 8, F, 40, 40 + (i % 3 * 12), Vg.Col(214, 206, 230), Vg.Col(166, 168, 222), 20);
                    CrystalTower(c, w * 0.5f, F + 4);
                    for (var i = 0; i < 4; i++)
                        House(c, i < 2 ? (w * 0.07f) + (i * w * 0.14f) : w - (w * 0.07f) - ((i - 2) * w * 0.14f), F + 3, 56, 46, Vg.Col(240, 230, 242), Vg.Col(122, 132, 210), 26);
                    Paving(c, Vg.Col(212, 206, 232), 36);
                    Crystal(c, w * 0.345f, F + 10, 34, 0.56f, 2);
                    Crystal(c, w * 0.655f, F + 10, 34, 0.62f, 5);
                }
                else
                {
                    for (var i = 0; i < 7; i++)
                        House(c, (i + 0.5f) * w / 7, F, 46, 38 + (i % 2 * 14), Vg.Col(214, 206, 230), Vg.Col(166, 168, 222), 22);
                    House(c, w * 0.04f, F + 3, 74, 66, Vg.Col(240, 230, 242), Vg.Col(122, 132, 210), 32);
                    House(c, w * 0.96f, F + 3, 74, 66, Vg.Col(240, 230, 242), Vg.Col(122, 132, 210), 32);
                    Paving(c, Vg.Col(212, 206, 232), 36);
                    for (var i = 0; i < 4; i++)
                        CrystalLamp(c, (i + 0.5f) * w / 4, F + 8, 0.55f + (i * 0.045f));
                    Fountain(c, w * 0.5f, F + 26, 0.9f, Vg.Col(214, 208, 236));
                }

                Sparkles(c, 10, 30, F, Vg.Col(255, 250, 255));
                break;

            // ---------- Ciudad de sabios: mármol y biblioteca ----------
            case "sharlayan":
                if (!b)
                {
                    Sky(c, Vg.Col(108, 184, 246), Vg.Col(226, 242, 250));
                    Clouds(c, 30, Vg.Col(255, 255, 255, 225), 0.6f);
                    Isles(c, F - 44, Vg.Col(140, 184, 190));
                    Sea(c, F - 44, F, Vg.Col(72, 168, 206));
                    var marble = Vg.Col(252, 248, 240);
                    var teal = Vg.Col(104, 186, 176);
                    if (wide)
                    {
                        House(c, 124, F - 18, 66, 50, marble, teal, 26);
                        House(c, w - 124, F - 18, 66, 50, marble, teal, 26);
                    }

                    House(c, w * 0.07f, F - 14, 60, 48, marble, teal, 24);
                    House(c, w * 0.93f, F - 14, 60, 48, marble, teal, 24);
                    Forum(c, w * 0.5f, F - 6, marble, teal);
                    Balustrade(c, F + 1, marble);
                    Paving(c, Vg.Col(238, 232, 220), 40);
                    LampPost(c, w * 0.3f, F + 20, 74);
                    LampPost(c, w * 0.7f, F + 20, 74);
                    Gulls(c);
                }
                else
                {
                    DrawAcademy(c);
                }

                break;

            // ---------- Ciudad tropical de torres doradas ----------
            case "tuliyollal":
                Sky(c, Vg.Col(76, 182, 244), Vg.Col(250, 240, 206));
                Clouds(c, 32, Vg.Col(255, 255, 250, 220), 0.6f);
                if (!b)
                {
                    Hills(c, F - 20, Vg.Col(122, 192, 124), Vg.Col(98, 174, 108), 76);
                    if (wide)
                    {
                        Ziggurat(c, 184, F - 24, 0.6f);
                        Ziggurat(c, 416, F - 24, 0.6f);
                    }

                    Ziggurat(c, w * 0.5f, F - 22, 1.1f);
                    CragFall(c, w * 0.19f, F - 104, F - 16, 20, 46);
                    Sea(c, F - 26, F + 2, Vg.Col(70, 190, 200));
                    TilePlaza(c);
                    Palm(c, w * 0.08f, F + 8, 114);
                    Palm(c, w * 0.89f, F + 8, 124);
                    if (wide)
                    {
                        Pot(c, 40, F + 16, Vg.Col(226, 116, 82));
                        Parrot(c, 430, 66, 3);
                    }

                    Parrot(c, w * 0.34f, 86, 0);
                }
                else
                {
                    Hills(c, F - 38, Vg.Col(122, 192, 124), Vg.Col(98, 174, 108), 80);
                    Sea(c, F - 42, F + 2, Vg.Col(66, 180, 204));
                    var bx = (c.T * 12 % (w + 90)) - 45;
                    Canoe(c, bx, F - 24);
                    Span<uint> cloth = [Vg.Col(240, 104, 92), Vg.Col(250, 200, 80), Vg.Col(90, 200, 170), Vg.Col(120, 130, 234)];
                    for (var i = 0; i < 4; i++)
                        Stall(c, (i + 0.5f) * w / 4, F + 3, MathF.Min(72, w * 0.13f), Vg.Col(196, 144, 92), cloth[i], i + 1);
                    TilePlaza(c);
                    if (wide)
                    {
                        Palm(c, 20, F + 18, 126);
                        Palm(c, w - 18, F + 20, 132);
                        Bunting(c, 30, w - 30, 40, 24);
                    }

                    Parrot(c, w * 0.5f, 64, 1);
                }

                break;
        }
    }
}
