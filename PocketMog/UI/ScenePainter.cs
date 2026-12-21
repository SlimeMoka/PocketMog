using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Fondos de la habitación (con detalles animados), su luz según la hora (día, atardecer y noche)
/// y los muebles colocados en sus huecos. Todo se dibuja en unidades de una escena de 330 de alto.
/// </summary>
public static partial class ScenePainter
{
    /// <summary>Altura del suelo, en fracción de la escena.</summary>
    public const float FloorAt = 0.74f;

    private const float H = 330f;
    private const float F = H * FloorAt;

    private static readonly List<(Vector2 Pos, float Radius, uint Color)> Lights = new();

    /// <summary>Faroles que alumbran a su alrededor (el del tomberi): dónde está la luz, dónde da en el suelo y la escala.</summary>
    private static readonly List<(Vector2 Lamp, Vector2 Floor, float Scale)> Lanterns = new();

    /// <summary>Hora (0-24) con la que se ilumina el fondo. La pone el servicio cada fotograma.</summary>
    public static float Hour { get; set; } = 12;

    public static bool IsIndoor(string bg) => bg is "bg_house" or "bg_saucer" or "bg_sharlayan_b" || IsNewInterior(bg);

    /// <summary>Luz del día (0 = noche cerrada, 1 = pleno día) y cuánto atardecer hay (0-1).</summary>
    public static (float Day, float Dusk) LightAt(float hour)
    {
        float day;
        if (hour < 5 || hour >= 20.5f)
            day = 0;
        else if (hour < 7)
            day = (hour - 5) / 2;
        else if (hour < 17.5f)
            day = 1;
        else
            day = 1 - ((hour - 17.5f) / 3);
        var dusk = MathF.Max(0, 1 - (MathF.Abs(hour - 18.6f) / 1.8f)) + MathF.Max(0, 1 - (MathF.Abs(hour - 6.2f) / 1.4f));
        return (Math.Clamp(day, 0, 1), Math.Clamp(dusk, 0, 1));
    }

    /// <summary>Lo que necesitan los pintores de cada sitio.</summary>
    private readonly struct Ctx
    {
        public readonly ImDrawListPtr Dl;
        public readonly Vg Vg;
        public readonly Vector2 Min;
        public readonly Vector2 Max;
        public readonly float S;
        public readonly float W;
        public readonly float T;
        public readonly float Day;
        public readonly float Dusk;

        public Ctx(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, float hour)
        {
            Dl = dl;
            Min = min;
            Max = max;
            S = (max.Y - min.Y) / H;
            W = (max.X - min.X) / S;
            Vg = new Vg(dl, min, S);
            T = t;
            (Day, Dusk) = LightAt(hour);
        }

        public float Night => 1 - Day;

        public Vector2 P(float x, float y) => Min + (new Vector2(x, y) * S);

        /// <summary>Degradado vertical entre dos alturas (en unidades).</summary>
        public void Grad(float y0, float y1, uint top, uint bottom)
            => Dl.AddRectFilledMultiColor(P(0, y0), new Vector2(Max.X, Min.Y + (y1 * S)), top, top, bottom, bottom);

        public void Band(float y0, float y1, uint col) => Dl.AddRectFilled(P(0, y0), new Vector2(Max.X, Min.Y + (y1 * S)), col);

        /// <summary>Un punto de luz que brilla de noche (ventanas, farolillos...).</summary>
        public void Light(float x, float y, float r, uint col) => Lights.Add((P(x, y), r * S, col));
    }

    /// <summary>
    /// Dibuja el fondo. Con <paramref name="light"/> = false no aplica la luz del día/noche: entonces hay que llamar a
    /// <see cref="Lighting"/> después de los muebles para que también se oscurezcan y brillen las lámparas.
    /// </summary>
    public static void Background(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float time, bool light = true)
    {
        Lights.Clear();
        Lanterns.Clear();
        var c = new Ctx(dl, min, max, time, Hour);
        var place = PlaceOf(id, out var b);

        if (place != null)
            DrawPlace(c, place, b);
        else if (!DrawInterior(c, id))
            DrawClassic(c, id);

        // El tomberi de la guarida: sin muebles se pinta ya; con muebles, entre ellos según lo cerca que esté cada uno.
        tonberryPending = null;
        if (id == TonberryBg)
        {
            if (light)
                DrawTonberryWalker(dl, min, max, time);
            else
                tonberryPending = (min, max, time);
        }

        // Si luego van muebles (light = false), lo de delante lo pinta quien llama, después de ellos.
        if (light)
            Foreground(dl, min, max, id, time);

        if (light)
            Lighting(dl, min, max, id, time);
    }

    /// <summary>Una lucecita más que brilla de noche (la usan las lámparas), en coordenadas de pantalla.</summary>
    public static void AddLight(Vector2 pos, float radius, uint color) => Lights.Add((pos, radius, color));

    /// <summary>Luz de la hora: atardecer anaranjado, noche azulada y las luces encendidas.</summary>
    public static void Lighting(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float time)
    {
        var c = new Ctx(dl, min, max, time, Hour);
        var indoor = IsIndoor(id);
        // Luz: noche azulada y atardecer anaranjado (menos dentro de casa), y luego las lucecitas.
        var night = c.Night * (indoor ? 0.45f : 1f);
        if (c.Dusk > 0.01f && !indoor)
            dl.AddRectFilled(min, max, Vg.Col(255, 120, 60, (int)(c.Dusk * 45)));
        if (night > 0.01f)
            dl.AddRectFilled(min, max, Vg.Col(14, 18, 56, (int)(night * 135)));

        var glow = indoor ? 0.3f + (0.6f * c.Night) : (0.15f + (0.85f * c.Night));
        foreach (var (pos, r, col) in Lights)
        {
            var flick = 0.9f + (0.1f * MathF.Sin((time * 7) + pos.X));
            dl.AddCircleFilled(pos, r * 3f, Vg.WithAlpha(col, 0.12f * glow * flick), 20);
            dl.AddCircleFilled(pos, r * 1.8f, Vg.WithAlpha(col, 0.25f * glow * flick), 16);
            dl.AddCircleFilled(pos, r, Vg.Mix(Vg.Darken(col, 0.4f), col, 0.3f + (0.7f * glow)), 12);
        }
    }

    /// <summary>"bg_limsa_b" → "limsa" (b = true). Null si no es un fondo de zona.</summary>
    public static string? PlaceOf(string id, out bool b)
    {
        b = id.EndsWith("_b", StringComparison.Ordinal);
        if (!id.StartsWith("bg_", StringComparison.Ordinal) || !(b || id.EndsWith("_a", StringComparison.Ordinal)))
            return null;
        return id[3..^2];
    }

    /// <summary>Sitio de siempre de cada hueco, en fracciones del ancho y del alto de la escena.</summary>
    public static Vector2 DefaultSpot(Slot slot)
    {
        // Las alturas se dan en unidades de la escena (alto = H) respecto al suelo.
        float Y(float fromFloor) => FloorAt + (fromFloor / H);
        return slot switch
        {
            Slot.WallLeft => new(0.2f, Y(-90)),
            Slot.WallRight => new(0.8f, Y(-110)),
            Slot.Ceiling => new(0.5f, 0),
            Slot.FloorBack => new(0.32f, Y(2)),
            Slot.Rug => new(0.5f, Y(40)),
            Slot.FloorLeft => new(0.13f, Y(18)),
            Slot.FloorRight => new(0.87f, Y(18)),
            Slot.FloorFront => new(0.84f, Y(76)),
            _ => new(0.5f, FloorAt),
        };
    }

    /// <summary>Recuadro aproximado de un mueble respecto a su punto de apoyo, en unidades de la escena (para seleccionarlo y moverlo).</summary>
    public static (Vector2 Min, Vector2 Max) Bounds(Slot slot) => slot switch
    {
        Slot.Ceiling => (new(-50, 0), new(50, 80)),
        Slot.Rug => (new(-70, -16), new(70, 16)),
        Slot.WallLeft or Slot.WallRight => (new(-48, -60), new(48, 40)),
        _ => (new(-55, -100), new(55, 8)),
    };

    /// <summary>Dónde va cada mueble puesto (en pantalla), en el orden en que se dibuja: alfombra primero y luego de arriba abajo.</summary>
    public static List<(Slot Slot, string Id, Vector2 At, bool Moved)> FurnitureLayout(Vector2 min, Vector2 max, IReadOnlyDictionary<Slot, string> placed, IReadOnlyDictionary<string, FurniturePos>? moved)
    {
        var size = max - min;
        var list = new List<(Slot, string, Vector2, bool)>();
        foreach (var (slot, id) in placed)
        {
            FurniturePos? m = null;
            var isMoved = moved != null && moved.TryGetValue(id, out m);
            var spot = isMoved ? new Vector2(m!.X, m.Y) : DefaultSpot(slot);
            list.Add((slot, id, min + (spot * size), isMoved));
        }

        return list.OrderBy(f => f.Item1 == Slot.Rug ? 0 : 1).ThenBy(f => f.Item1 == Slot.Ceiling ? 0 : 1).ThenBy(f => f.Item3.Y).ToList();
    }

    /// <summary>Muebles de la pared y del suelo. Se dibujan antes que el moogle.</summary>
    public static void Furniture(ImDrawListPtr dl, Vector2 min, Vector2 max, IReadOnlyDictionary<Slot, string> placed, float time, bool walls = true, IReadOnlyDictionary<string, FurniturePos>? moved = null)
    {
        var h = max.Y - min.Y;
        var s = h / H;
        var floorY = min.Y + (h * FloorAt);

        var walker = tonberryPending;
        tonberryPending = null;
        var walkerY = walker is { } wk ? TonberryFeetY(wk.Min, wk.Max) : 0;
        foreach (var (slot, id, at, isMoved) in FurnitureLayout(min, max, placed, moved))
        {
            // Lo que está más adelante que el tomberi se pinta encima de él (la alfombra va siempre debajo).
            if (walker is { } w0 && slot != Slot.Rug && at.Y > walkerY)
            {
                DrawTonberryWalker(dl, w0.Min, w0.Max, w0.T);
                walker = null;
            }

            var pos = at;

            // Fuera de casa no hay pared ni techo: lo de pared va en un tablón con postes y lo del techo cuelga de una viga.
            if (!walls && slot is Slot.WallLeft or Slot.WallRight)
            {
                if (!isMoved)
                    pos.Y = floorY - (40 * s);
                if (pos.Y < floorY)
                    OutdoorStand(new Vg(dl, pos, s), (floorY - pos.Y) / s);
            }
            else if (!walls && slot == Slot.Ceiling)
            {
                OutdoorBeam(new Vg(dl, pos, s));
                pos.Y += 6 * s;
            }

            ItemPainter.Furniture(new Vg(dl, pos, s), id, time);
        }

        if (walker is { } w1)
            DrawTonberryWalker(dl, w1.Min, w1.Max, w1.T);
    }


    /// <summary>Tablón con dos postes para colgar cosas de pared en los fondos de exterior. Origen: base del objeto.</summary>
    private static void OutdoorStand(Vg v, float toFloor)
    {
        var wood = Vg.Col(150, 105, 65);
        var dark = Vg.Col(95, 65, 40);
        foreach (var side in new[] { -1, 1 })
        {
            v.Rect((side * 38) - 3, -70, (side * 38) + 3, toFloor + 14, wood, dark, 1);
            v.Ellipse(side * 38, toFloor + 14, 6, 2, Vg.Col(0, 0, 0, 50));
        }

        v.Rect(-44, -76, 44, -68, wood, dark, 1);
        v.Rect(-36, -66, 36, 4, Vg.Col(205, 175, 130), dark, 1);
        for (var y = -54; y < 4; y += 14)
            v.Line(-36, y, 36, y, Vg.Col(180, 150, 108), 1);
    }

    /// <summary>Viga de madera arriba de la escena, para colgar lo del techo en los fondos de exterior.</summary>
    private static void OutdoorBeam(Vg v)
    {
        var wood = Vg.Col(150, 105, 65);
        var dark = Vg.Col(95, 65, 40);
        v.Rect(-90, 0, 90, 7, wood, dark, 1);
        v.Line(-70, 7, -84, -4, dark, 2);
        v.Line(70, 7, 84, -4, dark, 2);
    }
    /// <summary>Miniatura de un fondo para la tienda y la casa.</summary>
    public static void Thumbnail(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float time)
    {
        dl.PushClipRect(min, max, true);
        Background(dl, min, max, id, time);
        dl.PopClipRect();
        dl.AddRect(min, max, Vg.Col(0, 0, 0, 120), 3, ImDrawFlags.None, 1);
    }

    // ---------------- Cielo ----------------

    /// <summary>Cielo con su color de día, que se va al atardecer y a la noche, con sol, luna y estrellas.</summary>
    private static void Sky(Ctx c, uint dayTop, uint dayBottom, float horizon = F)
    {
        var nightTop = Vg.Col(14, 18, 52);
        var nightBottom = Vg.Col(40, 44, 96);
        var duskTop = Vg.Col(90, 80, 150);
        var duskBottom = Vg.Col(250, 150, 100);
        var top = Vg.Mix(Vg.Mix(nightTop, dayTop, c.Day), duskTop, c.Dusk * 0.7f);
        var bottom = Vg.Mix(Vg.Mix(nightBottom, dayBottom, c.Day), duskBottom, c.Dusk * 0.8f);
        c.Grad(0, horizon, top, bottom);

        // Estrellas.
        if (c.Night > 0.05f)
        {
            for (var i = 0; i < 34; i++)
            {
                var x = ((i * 53) % (int)Math.Max(1, c.W)) + 5;
                var y = 6 + ((i * 29) % (int)(horizon * 0.7f));
                var tw = 0.5f + (0.5f * MathF.Sin((c.T * 2) + i));
                c.Vg.Circle(x, y, 1 + tw, Vg.Col(255, 255, 230, (int)((110 + (140 * tw)) * c.Night)));
            }
        }

        // Sol de día y luna de noche, cruzando el cielo con la hora.
        var h = Hour;
        if (h is > 5.5f and < 19.5f)
        {
            var f = (h - 5.5f) / 14f;
            var x = 30 + (f * (c.W - 60));
            var y = horizon - 30 - (MathF.Sin(f * MathF.PI) * (horizon - 70));
            var sun = Vg.Mix(Vg.Col(255, 150, 80), Vg.Col(255, 236, 140), c.Day);
            c.Vg.Circle(x, y, 26, Vg.WithAlpha(sun, 0.25f));
            c.Vg.Circle(x, y, 18, sun);
        }
        else
        {
            var f = ((h + 24 - 19.5f) % 24) / 10f;
            var x = 30 + (f * (c.W - 60));
            var y = horizon - 30 - (MathF.Sin(f * MathF.PI) * (horizon - 70));
            c.Vg.Circle(x, y, 16, Vg.Col(250, 245, 215));
            c.Vg.Circle(x + 7, y - 5, 14, Vg.Mix(Vg.Col(30, 34, 80), top, 0.3f));
        }
    }

    private static void Clouds(Ctx c, float y, uint col, float speed = 1)
    {
        for (var i = 0; i < 3; i++)
        {
            var x = (((c.T * (6 + (i * 2)) * speed) + (i * 160)) % (c.W + 120)) - 60;
            var cy = y + (i * 26);
            c.Vg.Ellipse(x, cy, 22, 9, col);
            c.Vg.Ellipse(x + 14, cy - 5, 14, 9, col);
            c.Vg.Ellipse(x - 14, cy + 1, 12, 7, col);
        }
    }

    private static void Snow(Ctx c, int n = 40)
    {
        for (var i = 0; i < n; i++)
        {
            var speed = 18 + (i % 5 * 6);
            var y = ((c.T * speed) + (i * 37)) % H;
            var x = ((i * 47) % c.W) + (MathF.Sin((c.T * 0.8f) + i) * 8);
            c.Vg.Circle(x, y, 1.4f + (i % 3 * 0.6f), Vg.Col(255, 255, 255, 220));
        }
    }

    private static void Petals(Ctx c, uint col, int n = 22)
    {
        for (var i = 0; i < n; i++)
        {
            var y = ((c.T * (14 + (i % 4 * 5))) + (i * 41)) % H;
            var x = ((i * 59) + (c.T * 10)) % c.W;
            var e = c.Vg;
            e.Origin = c.P(x + (MathF.Sin((c.T * 1.5f) + i) * 10), y);
            e.Rotation = (c.T * 2) + i;
            e.Ellipse(0, 0, 2.6f, 1.5f, col);
        }
    }

    private static void Sea(Ctx c, float y0, float y1, uint col)
    {
        var deep = Vg.Mix(Vg.Col(20, 30, 70), col, 0.35f + (0.65f * c.Day));
        c.Grad(y0, y1, Vg.Lighten(deep, 0.15f), deep);
        for (var x = 0f; x < c.W; x += 26)
        {
            var wy = y0 + 6 + (((int)x * 7) % (int)Math.Max(1, y1 - y0 - 8)) + (MathF.Sin((c.T * 2) + (x * 0.05f)) * 2);
            c.Vg.Line(x, wy, x + 12, wy, Vg.Col(230, 245, 255, 150), 1.6f);
        }
    }

    private static void Hills(Ctx c, float baseY, uint back, uint front, float r = 80)
    {
        for (var i = 0; i < 5; i++)
            c.Vg.Circle((c.W * (0.05f + (i * 0.25f))) + ((i % 2) * 20), baseY + 30, r + ((i % 3) * 14), i % 2 == 0 ? back : front);
    }

    // ---------------- Piezas ----------------

    private static void Tree(Ctx c, float x, float y, float size, uint leaf, uint trunk)
    {
        c.Vg.Rect(x - (size * 0.12f), y - (size * 0.9f), x + (size * 0.12f), y, trunk);
        c.Vg.Circle(x, y - size, size * 0.55f, leaf);
        c.Vg.Circle(x - (size * 0.4f), y - (size * 0.8f), size * 0.4f, Vg.Darken(leaf, 0.1f));
        c.Vg.Circle(x + (size * 0.4f), y - (size * 0.78f), size * 0.42f, Vg.Darken(leaf, 0.05f));
    }

    private static void Pine(Ctx c, float x, float y, float size, uint leaf, bool snow)
    {
        for (var i = 0; i < 3; i++)
        {
            var w = size * (0.55f - (i * 0.13f));
            var by = y - (i * size * 0.3f);
            c.Vg.Tri(x - w, by, x + w, by, x, by - (size * 0.5f), leaf);
            if (snow)
                c.Vg.Tri(x - (w * 0.45f), by - (size * 0.28f), x + (w * 0.45f), by - (size * 0.28f), x, by - (size * 0.5f), Vg.Col(245, 248, 255));
        }

        c.Vg.Rect(x - 3, y, x + 3, y + 8, Vg.Col(100, 70, 50));
    }

    private static void Palm(Ctx c, float x, float y, float h)
    {
        c.Vg.Curve(x, y, x - 6, y - (h * 0.5f), x + 4, y - h, Vg.Col(150, 105, 65), 6);
        for (var i = 0; i < 5; i++)
        {
            var a = -2.7f + (i * 0.6f) + (MathF.Sin(c.T + i) * 0.05f);
            c.Vg.Ellipse(x + 4 + (MathF.Cos(a) * 20), y - h + (MathF.Sin(a) * 9), 20, 5, Vg.Col(70, 160, 80));
        }
    }

    private static void House(Ctx c, float x, float y, float w, float h, uint wall, uint roof, float roofH, bool windows = true)
    {
        c.Vg.Rect(x - (w / 2), y - h, x + (w / 2), y, wall, Vg.Darken(wall, 0.3f), 1);
        c.Vg.Tri(x - (w / 2) - 5, y - h, x + (w / 2) + 5, y - h, x, y - h - roofH, roof);
        if (!windows)
            return;
        var win = Vg.Mix(Vg.Col(120, 150, 180), Vg.Col(255, 210, 120), c.Night);
        c.Vg.Rect(x - (w * 0.3f), y - (h * 0.7f), x - (w * 0.08f), y - (h * 0.4f), win);
        c.Vg.Rect(x + (w * 0.08f), y - (h * 0.7f), x + (w * 0.3f), y - (h * 0.4f), win);
        c.Light(x - (w * 0.19f), y - (h * 0.55f), 3, Vg.Col(255, 210, 120));
        c.Light(x + (w * 0.19f), y - (h * 0.55f), 3, Vg.Col(255, 210, 120));
    }

    private static void Lantern(Ctx c, float x, float y, uint col)
    {
        c.Vg.Line(x, y - 10, x, y - 6, Vg.Col(60, 40, 30), 1.2f);
        c.Vg.Ellipse(x, y, 5, 6.5f, col, Vg.Darken(col, 0.4f), 1);
        c.Light(x, y, 4, Vg.Lighten(col, 0.3f));
    }

    private static void LampPost(Ctx c, float x, float y, float h)
    {
        c.Vg.Line(x, y, x, y - h, Vg.Col(50, 50, 60), 3);
        c.Vg.Rect(x - 5, y - h - 10, x + 5, y - h, Vg.Col(60, 60, 70));
        c.Light(x, y - h - 5, 4, Vg.Col(255, 220, 140));
    }

    private static void Ground(Ctx c, uint col, uint line, float step = 40, float slant = 12)
    {
        c.Band(F, H, col);
        for (var x = 0f; x < c.W + slant; x += step)
            c.Vg.Line(x, F, x - slant, H, line, 1.2f);
    }

    private static void Boards(Ctx c, uint col)
    {
        c.Band(F, H, col);
        for (var y = F + 10; y < H; y += 14)
            c.Vg.Line(0, y, c.W, y, Vg.Darken(col, 0.18f), 1.4f);
    }
}
