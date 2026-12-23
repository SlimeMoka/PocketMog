using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Localization;

namespace PocketMog.UI.Games;

/// <summary>Los marcadores de los minijuegos: tabla de arriba, consejo de abajo, cuenta atrás y resultado con estrellas. Se adaptan al ancho y a la letra.</summary>
internal static class GameHud
{
    /// <summary>Cuánto crecen los letreros: en grande van con la escena; en el tamaño de siempre, 1.</summary>
    public static float Zoom { get; private set; } = 1;

    private static float U => UiKit.S * Zoom;

    private static float Font => ImGui.GetFontSize() * Zoom;

    public static void Fit(Vector2 size) => Zoom = Math.Clamp(size.Y / (460 * UiKit.S), 1, 1.6f);

    private static uint White => Vg.Col(255, 248, 232);

    /// <summary>Tabla (o losa), siempre opaca para que se lea encima de la escena.</summary>
    public static void Panel(ImDrawListPtr dl, Vector2 a, Vector2 b, uint seed)
    {
        dl.AddRectFilled(a, b, UiKit.Classic ? Vg.Col(40, 43, 51) : Vg.Col(60, 36, 24), 6 * UiKit.S);
        UiKit.Plate(dl, a, b, UiKit.PanelColor, seed, UiKit.Classic ? Vg.Col(150, 158, 172) : Vg.Col(214, 156, 76), 1.4f, 6, 0.7f);
    }

    public static uint LevelColor(GameDifficulty d) => d switch
    {
        GameDifficulty.Easy => Vg.Col(84, 164, 92),
        GameDifficulty.Hard => Vg.Col(204, 78, 70),
        _ => Vg.Col(206, 146, 48),
    };

    private static float Wide(string text, float px) => UiKit.Measure(text, px).X;

    public static void Bar(ImDrawListPtr dl, Vector2 min, Vector2 max, List<HudPart> parts, float left, GameDifficulty level, float t)
    {
        var u = U;
        var font = Font;
        var chip = Loc.T("diff." + level.ToString().ToLowerInvariant());
        float Total(float px) => parts.Sum(p => (p.Icon == null ? 0 : px * p.Wide) + Wide(p.Text, px) + (px * 0.8f)) + Wide(chip, px) + (px * 0.7f);
        var room = max.X - min.X - (30 * u);
        var size = font;
        if (Total(size) > room)
            size = Math.Max(font * 0.68f, size * room / Total(size));
        var wide = Total(size);
        var bar = left >= 0 ? 8 * u : 0;
        var a = new Vector2(((min.X + max.X) / 2) - (wide / 2) - (9 * u), min.Y + (5 * u));
        var b = new Vector2(a.X + wide + (18 * u), a.Y + (size * 1.55f) + bar + (2 * u));
        Panel(dl, a, b, 71);
        var x = a.X + (9 * u);
        var mid = a.Y + (size * 0.78f) + u;
        foreach (var (icon, text, col, gap) in parts)
        {
            if (icon != null)
            {
                icon(new Vg(dl, new Vector2(x + (size * (gap - 0.26f) / 2), mid), size / 26f));
                x += size * gap;
            }

            Text(dl, size, new Vector2(x, mid - (size / 2)), col == 0 ? White : col, text);
            x += Wide(text, size) + (size * 0.8f);
        }

        var cw = Wide(chip, size) + (size * 0.7f);
        dl.AddRectFilled(new Vector2(x, mid - (size * 0.62f)), new Vector2(x + cw, mid + (size * 0.62f)), LevelColor(level), 5 * u);
        Text(dl, size, new Vector2(x + (size * 0.35f), mid - (size / 2)), Vg.Col(255, 255, 255), chip);
        if (left < 0)
            return;

        // Barra de lo que queda: verde, ámbar y roja (que late cuando se acaba).
        left = Math.Clamp(left, 0, 1);
        var p0 = new Vector2(a.X + (9 * u), b.Y - (8.5f * u));
        var p1 = new Vector2(b.X - (9 * u), b.Y - (3.5f * u));
        dl.AddRectFilled(p0, p1, Vg.Col(20, 14, 20, 190), 3 * u);
        var tint = left > 0.5f ? Vg.Mix(Vg.Col(240, 196, 78), Vg.Col(120, 206, 104), (left - 0.5f) * 2) : Vg.Mix(Vg.Col(232, 80, 72), Vg.Col(240, 196, 78), left * 2);
        if (left < 0.2f)
            tint = Vg.Lighten(tint, 0.25f + (0.25f * MathF.Sin(t * 10)));
        var end = p0.X + ((p1.X - p0.X) * left);
        if (end > p0.X + (3 * u))
        {
            dl.AddRectFilled(p0, new Vector2(end, p1.Y), tint, 3 * u);
            dl.AddLine(p0 + new Vector2(2 * u, 1.4f * u), new Vector2(end - (2 * u), p0.Y + (1.4f * u)), Vg.Col(255, 255, 255, 110), u);
        }
    }

    private static void Text(ImDrawListPtr dl, float size, Vector2 at, uint col, string text)
    {
        UiKit.Write(dl, text, size, at + new Vector2(1, 1), Vg.Col(0, 0, 0, 150));
        UiKit.Write(dl, text, size, at, col);
    }

    /// <summary>Abajo: lo que hay que hacer ahora.</summary>
    public static void Hint(ImDrawListPtr dl, Vector2 min, Vector2 max, string text)
    {
        var u = U;
        var lines = UiKit.WrapToWidth(text, (max.X - min.X - (40 * u)) / Zoom);
        var lh = Font;
        var w = lines.Max(l => Wide(l, lh));
        var h = (lines.Count * lh) + (6 * u);
        var a = new Vector2(((min.X + max.X) / 2) - (w / 2) - (9 * u), max.Y - h - (4 * u));
        dl.AddRectFilled(a, a + new Vector2(w + (18 * u), h), Vg.Col(20, 16, 22, 186), 6 * u);
        for (var i = 0; i < lines.Count; i++)
            UiKit.Write(dl, lines[i], lh, new Vector2(((min.X + max.X) / 2) - (Wide(lines[i], lh) / 2), a.Y + (3 * u) + (i * lh)), Vg.Col(250, 244, 230));
    }

    private static void Big(ImDrawListPtr dl, Vector2 c, string text, float px, uint col, float alpha)
    {
        UiKit.WriteOutlined(dl, text, px, c - (UiKit.Measure(text, px) / 2), Vg.WithAlpha(col, alpha), Vg.Col(70, 36, 40, (int)(230 * alpha)), px * 0.055f);
    }

    public static void Count(ImDrawListPtr dl, Vector2 min, Vector2 max, float left)
    {
        var f = left - MathF.Floor(left);
        dl.AddRectFilled(min, max, Vg.Col(24, 16, 34, 90));
        var h = max.Y - min.Y;
        var c = (min + max) / 2;
        var v = new Vg(dl, c, h / 330);
        v.Circle(0, 0, 52, Vg.Col(255, 250, 236, 235), Vg.Col(120, 74, 60), 3);
        v.Arc(0, 0, 45, 45, -MathF.PI / 2, (-MathF.PI / 2) + (f * MathF.Tau), Vg.Col(240, 110, 100), 5);
        Big(dl, c, MathF.Ceiling(left).ToString("0"), h * (0.17f + (0.07f * f * f)), Vg.Col(255, 214, 96), 1);
    }

    public static void Go(ImDrawListPtr dl, Vector2 min, Vector2 max, float left)
    {
        var k = left / 0.7f;
        Big(dl, (min + max) / 2, Loc.T("game2.go"), (max.Y - min.Y) * (0.12f + ((1 - k) * 0.1f)), Vg.Col(255, 226, 120), Math.Min(1, k * 2));
    }

    /// <summary>Cartel con el resultado: estrellas (si las hay), título, puntos, datos curiosos y nueces ganadas.</summary>
    public static void Card(ImDrawListPtr dl, Vector2 min, Vector2 max, float age, GameOutcome end, int stars, int reward, bool record, string? note, float t)
    {
        if (age <= 0)
            return;
        var u = U;
        var pop = age < 0.25f ? 1 - MathF.Pow(1 - (age / 0.25f), 3) : 1;
        dl.AddRectFilled(min, max, Vg.Col(18, 12, 26, (int)(118 * pop)));

        var gold = Vg.Col(255, 214, 104);
        var soft = Vg.Col(222, 208, 190);
        var room = Math.Min(max.X - min.X - (24 * u), 390 * u);
        var lines = new List<(string Text, uint Col, float Size, bool Nut)>();
        void Add(string text, uint col, float size, bool nut = false)
        {
            foreach (var l in UiKit.WrapToWidth(text, (room - (30 * u)) / size / Zoom))
                lines.Add((l, col, size, nut));
        }

        Add(end.Title, end.Won ? gold : Vg.Col(240, 180, 160), 1.35f);
        Add(end.Score, Vg.Col(255, 250, 240), 1.12f);
        if (record)
            Add(Loc.T("game.record"), Vg.Col(150, 226, 130), 1.05f);
        foreach (var f in end.Facts)
            Add(f, soft, 1);
        Add(Loc.T("game2.reward", reward), gold, 1.12f, true);
        if (note != null)
            Add(note, soft, 0.95f);

        // En ventanas pequeñas se encoge la letra para que quepa entera.
        var lh = Font;
        var head = stars >= 0 ? 44 * u : 6 * u;
        var tall = lines.Sum(l => (l.Size * lh) + (3 * u)) + head + (18 * u);
        var fit = Math.Min(1, (max.Y - min.Y - (14 * u)) / tall);
        var w = (Math.Min(room, Math.Max(lines.Max(l => Wide(l.Text, Font * l.Size) + (l.Nut ? lh * 1.5f : 0)) + (34 * u), 190 * u))) * fit;
        tall *= fit;
        var c = (min + max) / 2;
        var half = new Vector2(w, tall) / 2 * (0.8f + (0.2f * pop));
        dl.AddRectFilled(c - half + new Vector2(3, 5) * u, c + half + new Vector2(3, 5) * u, Vg.Col(0, 0, 0, 90), 8 * u);
        Panel(dl, c - half, c + half, 23);
        if (pop < 1)
            return;

        var y = c.Y - (tall / 2) + (9 * u * fit);
        if (stars >= 0)
        {
            var v = new Vg(dl, new Vector2(c.X, y + (18 * u * fit)), u * fit);
            for (var i = 0; i < 3; i++)
            {
                var at = new Vector2((i - 1) * 42, i == 1 ? -2 : 2);
                v.Star(at.X, at.Y, 17, Vg.Col(24, 16, 22, 150));
                v.Star(at.X, at.Y, 14.5f, Vg.Col(96, 84, 92));
                var a = age - 0.4f - (i * 0.35f);
                if (i >= stars || a <= 0)
                    continue;
                var k = a < 0.3f ? 1 + ((1 - (a / 0.3f)) * 1.3f) : 1 + (0.05f * MathF.Sin((t * 3) + i));
                if (a < 0.5f)
                    v.Circle(at.X, at.Y, 14 + (a * 46), 0, Vg.Col(255, 230, 140, (int)(220 * (1 - (a * 2)))), 2.4f);
                GardenPainter.FatStar(v, at.X, at.Y, 17 * k, Vg.Col(255, 206, 74), (k - 1) * 1.6f);
            }
        }

        y += (head - (6 * u)) * fit;
        foreach (var (text, col, size, nut) in lines)
        {
            var px = Font * size * fit;
            var tw = Wide(text, px) + (nut ? px * 1.4f : 0);
            var x = c.X - (tw / 2);
            if (nut)
            {
                ItemPainter.Food(new Vg(dl, new Vector2(x + (px * 0.55f), y + (px * 0.5f)), px / 27), "kupo_nut", t);
                x += px * 1.4f;
            }

            Text(dl, px, new Vector2(x, y), col, text);
            y += ((size * lh) + (3 * u)) * fit;
        }
    }
}
