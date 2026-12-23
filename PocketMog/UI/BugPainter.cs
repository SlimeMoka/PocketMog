using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Los bichos de los Bosques Moguris. Cada uno se monta con su silueta, sus tres colores (cuerpo, parte clara y dibujo), un dibujo en la
/// piel y un adorno. Miran a la derecha (las mariposas y polillas, de frente) y caben en un cuadro de unas 48 unidades centrado en el origen.
/// </summary>
public static class BugPainter
{
    private const float Size = 0.62f;

    private static readonly uint Shade = Vg.Col(62, 70, 96);

    /// <summary>Pinta el bicho. <paramref name="move"/>: lo deprisa que mueve alas y patas (0 quieto, 1 tranquilo, 2 huyendo).</summary>
    public static void Draw(Vg v, BugDef b, float t, float move = 1, bool silhouette = false)
    {
        v.Scale *= Size;
        v.Flat |= silhouette;
        var p = new Pen(v, b, t, move, silhouette);
        switch (b.Shape)
        {
            case BugShape.Butterfly:
                Butterfly(p);
                break;
            case BugShape.Moth:
                Moth(p);
                break;
            case BugShape.Beetle:
                Beetle(p);
                break;
            case BugShape.Stag:
                Stag(p);
                break;
            case BugShape.Ladybug:
                Ladybug(p);
                break;
            case BugShape.Dragonfly:
                Dragonfly(p);
                break;
            case BugShape.Hopper:
                Hopper(p);
                break;
            case BugShape.Mantis:
                Mantis(p);
                break;
            case BugShape.Firefly:
                Firefly(p);
                break;
            case BugShape.Snail:
                Snail(p);
                break;
            case BugShape.Caterpillar:
                Caterpillar(p);
                break;
            case BugShape.Bee:
                Bee(p);
                break;
            case BugShape.Spider:
                Spider(p);
                break;
            case BugShape.Stick:
                Stick(p);
                break;
            case BugShape.Ant:
                Ant(p);
                break;
            default:
                Cicada(p);
                break;
        }
    }

    // ---------------- El pincel ----------------

    /// <summary>Pincel de bichos: el de las criaturas, pero que también sabe pintar solo la sombra.</summary>
    private readonly struct Pen
    {
        public readonly Foe F;
        public readonly BugDef Bug;
        public readonly bool Dark;
        public readonly float T;
        public readonly float Move;
        public readonly uint Main;
        public readonly uint Light;
        public readonly uint Mark;

        public Pen(Vg v, BugDef b, float t, float move, bool dark)
        {
            F = new Foe(v, t, 1, false);
            Bug = b;
            Dark = dark;
            T = t;
            Move = move;
            Main = dark ? Shade : Rgb(b.Body);
            Light = dark ? Shade : Rgb(b.Light);
            Mark = dark ? Shade : Rgb(b.Mark);
        }

        private Pen(Pen p, Foe f)
        {
            this = p;
            F = f;
        }

        public Vg V => F.V;

        public uint Line => Dark ? Shade : F.Line;

        public Pen At(float x, float y, float sx = 1, float sy = 1, float rot = 0) => new(this, F.At(x, y, sx, sy, rot));

        private static uint Rgb(uint c) => Vg.Col((int)(c >> 16) & 255, (int)(c >> 8) & 255, (int)c & 255);

        public void Ball(float x, float y, float rx, float ry, uint col, float thick = 1.4f)
        {
            if (Dark)
                V.Ellipse(x, y, rx + 0.7f, ry + 0.7f, Shade);
            else
                F.Ball(x, y, rx, ry, col, thick);
        }

        public void Blob(uint col, params ReadOnlySpan<float> xy)
        {
            if (Dark)
                F.Patch(Shade, xy);
            else
                F.Blob(col, xy);
        }

        public void Patch(uint col, params ReadOnlySpan<float> xy)
        {
            if (!Dark)
                F.Patch(col, xy);
        }

        public void Limb(float x0, float y0, float cx, float cy, float x1, float y1, float w, uint col)
        {
            if (Dark)
            {
                V.Curve(x0, y0, cx, cy, x1, y1, Shade, w + 1.8f);
                V.Circle(x0, y0, (w / 2) + 0.9f, Shade);
                V.Circle(x1, y1, (w / 2) + 0.9f, Shade);
            }
            else
            {
                F.Limb(x0, y0, cx, cy, x1, y1, w, col);
            }
        }

        public void Spike(float x0, float y0, float x1, float y1, float tx, float ty, uint col)
        {
            if (Dark)
                V.Tri(x0, y0, x1, y1, tx, ty, Shade);
            else
                F.Spike(x0, y0, x1, y1, tx, ty, col);
        }

        /// <summary>Patita fina: del cuerpo a la rodilla y al suelo.</summary>
        public void Leg(float x0, float y0, float kx, float ky, float x1, float y1, uint col, float w = 2.4f)
        {
            V.Line(x0, y0, kx, ky, Line, w + 1.8f);
            V.Line(kx, ky, x1, y1, Line, w + 1.4f);
            V.Circle(kx, ky, (w / 2) + 0.9f, Line);
            V.Circle(x1, y1, (w / 2) + 0.7f, Line);
            if (Dark)
                return;
            V.Line(x0, y0, kx, ky, col, w);
            V.Circle(kx, ky, w / 2, col);
            V.Line(kx, ky, x1, y1, col, w * 0.8f);
        }

        /// <summary>Antena con bolita.</summary>
        public void Feeler(float x0, float y0, float cx, float cy, float x1, float y1, float bulb = 1.8f)
        {
            var sway = MathF.Sin((T * 2.6f) + x0) * 0.9f;
            V.Curve(x0, y0, cx, cy, x1 + sway, y1, Line, 1.6f);
            if (bulb > 0)
                V.Circle(x1 + sway, y1, bulb, Dark ? Shade : Mark, Line, 0.9f);
        }

        /// <summary>Ojo negro y brillante, que parpadea.</summary>
        public void Eye(float x, float y, float r)
        {
            if (Dark)
            {
                V.Circle(x, y, r * 0.55f, Vg.Col(112, 128, 122));
                return;
            }

            if ((T + (Bug.MaxCm * 0.37f)) % 3.9f > 3.76f)
            {
                V.Arc(x, y - (r * 0.2f), r * 0.85f, r * 0.55f, 0.15f, MathF.PI - 0.15f, Line, 1.4f);
                return;
            }

            V.Ellipse(x, y, r, r * 1.14f, Vg.Col(40, 30, 44));
            V.Ellipse(x, y + (r * 0.42f), r * 0.62f, r * 0.44f, Vg.WithAlpha(Vg.Lighten(Main, 0.25f), 0.6f));
            V.Circle(x - (r * 0.26f), y - (r * 0.4f), r * 0.38f, Vg.Col(255, 255, 255));
            V.Circle(x + (r * 0.36f), y + (r * 0.3f), r * 0.16f, Vg.Col(255, 255, 255, 210));
        }

        public void Cheek(float x, float y, float r = 2.4f)
        {
            if (!Dark)
                V.Ellipse(x, y, r, r * 0.62f, Vg.Col(250, 116, 134, 150));
        }

        public void Smile(float x, float y, float w)
        {
            if (!Dark)
                V.Arc(x, y, w, w * 0.75f, 0.25f, MathF.PI - 0.25f, Line, 1.2f);
        }

        /// <summary>Ala transparente: óvalo con venas y brillo, que sale de (0, 0) hacia arriba.</summary>
        public void Wing(float len, float wide, uint tint, float alpha = 0.72f)
        {
            if (Dark)
            {
                V.Ellipse(0, -len / 2, wide, len / 2, Shade);
                return;
            }

            V.Ellipse(0, -len / 2, wide, len / 2, Vg.WithAlpha(tint, alpha), Vg.WithAlpha(Line, 0.8f), 1.1f);
            V.Line(0, -2, 0, -len * 0.86f, Vg.Col(255, 255, 255, 130), 0.9f);
            V.Curve(0, -len * 0.25f, wide * 0.5f, -len * 0.45f, wide * 0.55f, -len * 0.72f, Vg.Col(255, 255, 255, 110), 0.8f);
            V.Ellipse(-wide * 0.4f, -len * 0.62f, wide * 0.2f, len * 0.16f, Vg.Col(255, 255, 255, 120));
        }

        /// <summary>El dibujo de la piel, dentro de un óvalo.</summary>
        public void Skin(float cx, float cy, float rx, float ry, uint col)
        {
            if (Dark)
                return;
            var v = V;
            float Half(float k) => MathF.Sqrt(Math.Max(0, 1 - (k * k)));
            switch (Bug.Pattern)
            {
                case FishPattern.Stripes:
                    for (var i = -1; i <= 1; i++)
                    {
                        var h = ry * Half(i * 0.58f) * 0.94f;
                        v.Curve(cx + (i * rx * 0.58f), cy - h, cx + (i * rx * 0.58f) + (rx * 0.16f), cy, cx + (i * rx * 0.58f), cy + h, col, Math.Max(1.2f, rx * 0.2f));
                    }

                    break;
                case FishPattern.Spots:
                    ReadOnlySpan<Vector3> dots = [new(-0.5f, -0.3f, 0.2f), new(0.12f, -0.55f, 0.18f), new(0.52f, -0.02f, 0.17f), new(-0.08f, 0.16f, 0.21f), new(-0.6f, 0.38f, 0.14f), new(0.34f, 0.56f, 0.15f)];
                    foreach (var d in dots)
                        v.Circle(cx + (d.X * rx), cy + (d.Y * ry), d.Z * (rx + ry) * 0.62f, col);
                    break;
                case FishPattern.Scales:
                    for (var row = 0; row < 3; row++)
                    {
                        for (var i = -2; i <= 2; i++)
                        {
                            var (x, y) = ((i + (row % 2 * 0.5f)) * 0.36f, (row - 1) * 0.46f);
                            if ((x * x) + (y * y) < 0.62f)
                                v.Arc(cx + (x * rx), cy + (y * ry), rx * 0.18f, ry * 0.24f, 0.1f, MathF.PI - 0.1f, col, 1.2f);
                        }
                    }

                    break;
                case FishPattern.Band:
                    v.Line(cx, cy - (ry * 0.94f), cx, cy + (ry * 0.94f), col, rx * 0.46f);
                    v.Line(cx, cy - (ry * 0.9f), cx, cy + (ry * 0.9f), Vg.Lighten(col, 0.35f), rx * 0.14f);
                    break;
                case FishPattern.Half:
                {
                    Span<Vector2> pts = stackalloc Vector2[13];
                    for (var i = 0; i < 13; i++)
                    {
                        var a = i * MathF.PI / 12;
                        pts[i] = new Vector2(cx + (MathF.Cos(a) * rx * 0.95f), cy + (MathF.Sin(a) * ry * 0.94f));
                    }

                    v.Poly(pts, col);
                    break;
                }

                case FishPattern.Stars:
                    v.Star(cx - (rx * 0.42f), cy - (ry * 0.16f), rx * 0.3f, col, 0.2f);
                    v.Star(cx + (rx * 0.36f), cy - (ry * 0.36f), rx * 0.22f, col, 0.6f);
                    v.Star(cx + (rx * 0.12f), cy + (ry * 0.42f), rx * 0.25f, col, -0.2f);
                    break;
                case FishPattern.Zigzag:
                    for (var i = -3; i < 3; i++)
                        v.Line(cx + (i * rx * 0.29f), cy + (i % 2 == 0 ? -ry : ry) * 0.24f, cx + ((i + 1) * rx * 0.29f), cy + (i % 2 == 0 ? ry : -ry) * 0.24f, col, Math.Max(1.4f, rx * 0.13f));
                    break;
                case FishPattern.Rings:
                    v.Ellipse(cx, cy, rx * 0.62f, ry * 0.62f, col);
                    v.Ellipse(cx, cy, rx * 0.44f, ry * 0.44f, Light);
                    v.Ellipse(cx, cy, rx * 0.22f, ry * 0.22f, Vg.Darken(col, 0.25f));
                    v.Circle(cx - (rx * 0.12f), cy - (ry * 0.16f), rx * 0.09f, Vg.Col(255, 255, 255, 230));
                    break;
            }
        }

        public void Extra(float hx, float hy, float bx, float by, float nx, float ny)
        {
            var v = V;
            v.Scale *= 1.25f;
            const float k = 0.8f;
            FishPainter.Adorn(v, Bug.Extra, Bug.Season == Season.Autumn || Bug.Zone == "autumn", new Vector2(hx, hy) * k, new Vector2(bx, by) * k, new Vector2(nx, ny) * k, T, Dark);
        }
    }

    // ---------------- Con alas grandes ----------------

    private static float Flap(Pen p) => 0.8f + (0.2f * MathF.Sin(p.T * (2.4f + (p.Move * 5))));

    private static void Butterfly(Pen p)
    {
        var style = p.Bug.Style;
        var k = Flap(p);
        for (var side = -1; side <= 1; side += 2)
        {
            var w = p.At(0, 2, side * k, 1);
            var low = Vg.Mix(p.Main, p.Mark, 0.22f);

            // Alas de abajo.
            switch (style)
            {
                case 1:
                    w.Blob(low, 12, 14, 24, 12, 25, 21, 29, 28, 35, 31, 27, 31.5f, 19, 26);
                    w.Blob(low, 1, 0, 14, 0, 27, 6, 25, 17, 15, 23, 6, 15);
                    break;
                case 2:
                    w.Blob(low, 1, 0, 15, 1, 28, 4, 24, 11, 25, 18, 17, 18, 13, 26, 6, 16);
                    break;
                default:
                    w.Blob(low, 1, 0, 14, 0, 26, 6, 25, 18, 15, 24, 6, 15);
                    break;
            }

            w.Patch(p.Light, 6, 4, 14, 3.4f, 21, 8, 19, 15, 13, 18, 8, 12);
            w.Skin(14, 11, 7.4f, 7, p.Mark);

            // Alas de arriba, con el borde del color del dibujo.
            if (style == 2)
            {
                w.Blob(p.Mark, 1, -4, 8, -20, 22, -31, 35, -28, 30, -17, 32, -5, 21, -3, 12, 3);
                w.Patch(p.Main, 4, -5, 10, -18, 21, -26.5f, 30, -24, 26, -15.5f, 27, -7, 19, -6, 11, 0);
            }
            else
            {
                w.Blob(p.Mark, 1, -4, 7, -20, 21, -31, 33, -28, 34, -16, 26, -4, 12, 3);
                w.Patch(p.Main, 4, -5, 10, -18, 21, -27, 29.5f, -24.5f, 29.5f, -15.5f, 22.5f, -6.5f, 11, 0);
            }

            w.Patch(p.Light, 7, -6, 12, -15, 20, -21.5f, 25, -18, 22, -10, 13, -4);
            w.Skin(17.5f, -13, 7.6f, 7.4f, p.Mark);
            if (!p.Dark)
            {
                w.V.Circle(28.5f, -25, 1.4f, Vg.Col(255, 255, 255, 220));
                w.V.Circle(31.6f, -20, 1.1f, Vg.Col(255, 255, 255, 220));
            }
        }

        p.Feeler(-2, -16, -4, -26, -11, -29);
        p.Feeler(2, -16, 4, -26, 11, -29);
        var body = Vg.Darken(p.Mark, 0.18f);
        p.Ball(0, 6, 3.9f, 12, body);
        if (!p.Dark)
        {
            for (var i = 0; i < 3; i++)
                p.V.Line(-2.8f, 6 + (i * 3.8f), 2.8f, 6 + (i * 3.8f), Vg.WithAlpha(p.Light, 0.6f), 1.1f);
        }

        Face(p, 0, -10, 7.6f, Vg.Lighten(p.Mark, 0.12f));
        p.Extra(0, -16, 0, 4, 4, -10);
    }

    private static void Moth(Pen p)
    {
        var style = p.Bug.Style;
        var k = Flap(p);
        for (var side = -1; side <= 1; side += 2)
        {
            var w = p.At(0, 2, side * k, 1);
            var low = Vg.Mix(p.Main, p.Light, 0.4f);
            if (style == 2)
            {
                // Colas largas, como cintas.
                w.Blob(low, 9, 14, 22, 13, 21, 22, 24, 29, 32, 33, 23, 34, 15, 27);
                w.Patch(p.Mark, 22.6f, 29.6f, 27, 32, 23, 32.6f, 20, 30.6f);
            }

            w.Blob(low, 1, 2, 14, 2, 26, 9, 24, 19, 14, 23, 5, 14);
            w.Skin(15, 13, 6.4f, 6, p.Mark);
            if (style == 1)
                w.Blob(p.Main, 1, -5, 10, -18, 23, -27, 35, -28, 30, -18, 34, -8, 27, -1, 27, 7, 12, 6);
            else
                w.Blob(p.Main, 1, -5, 11, -16, 24, -24, 35, -25, 33, -10, 26, 4, 12, 7);
            w.Patch(p.Light, 8, -5, 14, -12, 22, -17, 27, -15, 25, -6, 20, 1, 12, 2);
            w.Skin(19, -7.5f, 7.6f, 7.2f, p.Mark);
            if (!p.Dark)
                w.V.Curve(33, -21, 31, -9, 24.5f, 2, Vg.WithAlpha(p.Mark, 0.75f), 1.7f);
        }

        // Antenas de pluma.
        for (var side = -1; side <= 1; side += 2)
        {
            var a = p.At(0, 0, side);
            a.V.Curve(2.4f, -15, 6, -25, 13, -27, p.Line, 1.6f);
            for (var i = 0; i < 4; i++)
                a.V.Line(5 + (i * 2.4f), -21 - (i * 1.6f), 3.6f + (i * 2.6f), -25 - (i * 1.3f), p.Dark ? Shade : p.Mark, 1.4f);
        }

        // Cuerpo y cuello de pelusa.
        p.Ball(0, 9, 6, 12, Vg.Mix(p.Main, p.Light, 0.55f));
        if (!p.Dark)
        {
            for (var i = 0; i < 3; i++)
                p.V.Arc(0, 7 + (i * 4), 4.6f, 2, 0.2f, MathF.PI - 0.2f, Vg.WithAlpha(p.Mark, 0.8f), 1.4f);
        }

        for (var i = -2; i <= 2; i++)
            p.Ball(i * 3.6f, 0.4f - (MathF.Abs(i) * 1.2f), 3.8f, 3.6f, p.Light, 1);
        Face(p, 0, -9, 8, Vg.Mix(p.Main, p.Light, 0.35f));
        p.Extra(0, -15.6f, 0, 6, 4, -9);
    }

    /// <summary>Cara de frente: dos ojos, mofletes y sonrisa.</summary>
    private static void Face(Pen p, float x, float y, float r, uint col)
    {
        p.Ball(x, y, r, r * 0.94f, col);
        p.Eye(x - (r * 0.42f), y - (r * 0.04f), r * 0.3f);
        p.Eye(x + (r * 0.42f), y - (r * 0.04f), r * 0.3f);
        p.Cheek(x - (r * 0.66f), y + (r * 0.4f), r * 0.22f);
        p.Cheek(x + (r * 0.66f), y + (r * 0.4f), r * 0.22f);
        p.Smile(x, y + (r * 0.3f), r * 0.2f);
    }

    // ---------------- Con caparazón ----------------

    private static void Legs(Pen p, float x0, float x1, float y, float foot, uint col, float spread = 5)
    {
        for (var i = 0; i < 3; i++)
        {
            var x = x0 + ((x1 - x0) * i / 2f);
            var s = MathF.Sin((p.T * 7 * p.Move) + (i * 2.1f));
            var lift = MathF.Max(0, MathF.Cos((p.T * 7 * p.Move) + (i * 2.1f))) * 1.6f * p.Move;
            var dir = i - 1;
            p.Leg(x, y, x + (dir * spread * 0.8f) + (s * 0.8f), y + ((foot - y) * 0.4f), x + (dir * spread) + (s * 1.8f * Math.Min(1, p.Move)), foot - lift, col);
        }
    }

    private static void Beetle(Pen p)
    {
        var dark = Vg.Darken(p.Mark, 0.12f);
        var style = p.Bug.Style;
        Legs(p, -15, 8, 11, 22, dark);
        p.Ball(-3, 9, 20, 6, p.Light);

        // Cabeza y coraza.
        p.Feeler(22, -6, 27, -14, 33, -13, 1.6f);
        p.Feeler(20, -7, 22, -17, 28, -19, 1.6f);
        if (style == 3)
        {
            // Trompa de gorgojo.
            p.Limb(25, 3, 32, 4, 33, 12, 3.4f, dark);
        }

        p.Ball(20.5f, 2.4f, 9.4f, 8.8f, dark);
        switch (style)
        {
            case 1:
                p.Blob(p.Main, -26, 8, -26, -7, -16, -21, 0, -25, 13, -16, 17, -2, 14, 9, -6, 11);
                break;
            case 2:
                p.Blob(p.Main, -31, 7, -28, -6, -15, -16, 1, -18, 13, -11, 16, 1, 13, 9, -8, 11);
                break;
            default:
                p.Blob(p.Main, -25, 8, -24, -6, -14, -18, 1, -21, 12, -13, 16, -1, 13, 9, -6, 11);
                break;
        }

        var top = style == 1 ? -24 : style == 2 ? -17.4f : -20;
        p.Skin(-6, (top + 10) / 2, 15, (10 - top) * 0.42f, p.Mark);
        if (!p.Dark)
        {
            // Junta de las alas, collar y brillo.
            p.V.Curve(9, -10, -3, -5, -24, 5, Vg.WithAlpha(p.Line, 0.75f), 1.4f);
            p.V.Curve(7, top + 6, 13, -5, 11, 8, Vg.WithAlpha(p.Light, 0.75f), 2.2f);
            if (style == 2)
            {
                for (var i = 0; i < 3; i++)
                    p.V.Curve(4 - (i * 2), -12 + (i * 2), -8, -11 + (i * 3), -24, -3 + (i * 3.4f), Vg.WithAlpha(Vg.Lighten(p.Main, 0.4f), 0.55f), 1);
            }

            p.V.Curve(-16, top + 9, -9, top + 3.4f, -1, top + 3.4f, Vg.Col(255, 255, 255, 170), 2.2f);
        }

        if (style == 1)
            p.Spike(18, -5, 23, -4, 24, -12, p.Light);
        Side(p, 23.6f, 1.4f, 3.3f);
        p.Extra(19, -7, -7, top + 1, 29, 2);
    }

    /// <summary>Cara de lado: un ojo, moflete y sonrisa.</summary>
    private static void Side(Pen p, float x, float y, float r)
    {
        p.Eye(x, y, r);
        p.Cheek(x - (r * 0.9f), y + (r * 1.25f), r * 0.7f);
        p.Smile(x + (r * 0.5f), y + (r * 1.15f), r * 0.55f);
    }

    private static void Stag(Pen p)
    {
        var q = p.At(-4, 0);
        var dark = Vg.Darken(p.Mark, 0.1f);
        Legs(q, -16, 12, 11, 22, dark);
        q.Ball(-5, 9, 18, 5.6f, p.Light);
        var horn = p.Dark ? Shade : p.Bug.Zone is "oak" or "amber" ? p.Light : Vg.Lighten(p.Mark, 0.08f);
        switch (p.Bug.Style)
        {
            case 1:
                // Cuerno de rinoceronte.
                q.Limb(35, -13, 34.4f, -21, 29, -28.4f, 2.8f, horn);
                q.Limb(24, 1, 34, -2, 35, -13, 5, horn);
                break;
            case 2:
                // Dos cuernos enfrentados: uno del pecho y otro de la cabeza.
                q.Limb(24, 3, 36, 3, 37, -7, 4.4f, horn);
                q.Limb(9, -9, 20, -26, 35, -19, 5.6f, horn);
                q.Spike(22, -20.6f, 27, -20, 27, -14.6f, horn);
                break;
            default:
                // Pinzas.
                q.Limb(24, -2, 34, -9, 33, -21, 3.8f, Vg.Darken(horn, 0.2f));
                q.Limb(25, 3, 39, -1, 38, -13, 4.4f, horn);
                q.Spike(34, -1, 37.6f, -5, 31, -8, horn);
                q.Spike(36, -13, 40, -13, 35, -19, horn);
                break;
        }

        q.Ball(20.5f, 3, 8, 7.4f, dark);
        q.Ball(9, 0, 10, 11, Vg.Darken(p.Main, 0.16f));
        q.Blob(p.Main, -29, 7, -27, -6, -17, -16, -3, -18, 7, -11, 8, 1, 5, 9, -11, 11);
        q.Skin(-11, -3.4f, 13, 11, p.Mark);
        if (!p.Dark)
        {
            q.V.Curve(5, -10, -6, -5, -27, 5, Vg.WithAlpha(p.Line, 0.75f), 1.4f);
            q.V.Curve(-20, -9.6f, -13, -14.4f, -5, -14.4f, Vg.Col(255, 255, 255, 170), 2.1f);
        }

        Side(q, 22.6f, 1.6f, 3);
        q.Extra(9, -10, -12, -17, 28, 2);
    }

    private static void Ladybug(Pen p)
    {
        var dark = Vg.Darken(p.Mark, 0.1f);
        Legs(p, -13, 8, 11, 21, dark);
        p.Ball(-3, 9, 19, 5.4f, dark);
        p.Feeler(18, -6, 21, -15, 27, -17, 2);
        p.Feeler(21, -5, 27, -11, 32, -10, 2);
        p.Ball(18, 2.4f, 10, 9.4f, dark);
        if (!p.Dark)
            p.V.Ellipse(13.6f, -3.4f, 3, 2.2f, Vg.WithAlpha(p.Light, 0.9f));
        p.Blob(p.Main, -26, 8, -25, -8, -14, -21, 0, -23, 11, -14, 14, 0, 11, 9, -7, 11);
        p.Skin(-7, -5, 14.4f, 12.6f, p.Mark);
        if (!p.Dark)
        {
            p.V.Curve(7, -13, -4, -6, -24, 5, Vg.WithAlpha(p.Line, 0.8f), 1.5f);
            p.V.Curve(-18, -12, -11, -18.6f, -2, -18.8f, Vg.Col(255, 255, 255, 185), 2.6f);
        }

        Side(p, 21.4f, 1.6f, 3.5f);
        p.Extra(17, -7.6f, -7, -21, 27, 2);
    }

    private static void Firefly(Pen p)
    {
        var k = 0.62f + (0.38f * MathF.Sin((p.T * 2.4f) + p.Bug.MaxCm));
        if (!p.Dark)
        {
            p.V.Circle(-15, 7, 20 + (k * 3), Vg.WithAlpha(p.Mark, 0.10f + (0.10f * k)));
            p.V.Circle(-15, 7, 15 + (k * 2), Vg.WithAlpha(p.Mark, 0.16f + (0.14f * k)));
        }

        // Alas.
        var beat = MathF.Sin(p.T * 20 * Math.Max(0.4f, p.Move)) * 0.16f;
        p.At(-1, -7, 1, 1, -1.05f + beat).Wing(25, 6.4f, p.Light, 0.45f);
        Legs(p, -4, 11, 9, 18, p.Main, 4);
        p.Ball(-14, 7, 13, 11, Vg.Mix(p.Mark, Vg.Col(255, 255, 255), 0.25f + (0.3f * k)));
        if (!p.Dark)
        {
            p.V.Curve(-19, -1.6f, -23, 7, -19, 15.4f, Vg.WithAlpha(p.Main, 0.4f), 1.4f);
            p.V.Curve(-12, -3, -15, 7, -12, 16.6f, Vg.WithAlpha(p.Main, 0.4f), 1.4f);
            p.V.Ellipse(-17, 2, 4, 2.6f, Vg.Col(255, 255, 255, 200));
        }

        p.Blob(p.Main, -22, -4, -10, -12, 5, -12, 12, -4, 10, 8, -1, 11, -8, 3);
        p.Skin(-1, -2, 8, 7, p.Mark);
        p.At(0, -8, 1, 1, -0.62f - beat).Wing(27, 7, p.Light, 0.7f);
        p.Feeler(18, -10, 20, -19, 27, -21, 1.8f);
        p.Feeler(21, -9, 27, -15, 33, -13, 1.8f);
        p.Ball(17.5f, -1.4f, 10.4f, 10, Vg.Lighten(p.Main, 0.22f));
        Side(p, 20.8f, -2.4f, 3.7f);
        p.Extra(16.6f, -11, -3, -11.6f, 27, -2);
    }

    private static void Snail(Pen p)
    {
        var slide = MathF.Sin(p.T * 2.4f * Math.Max(0.3f, p.Move)) * 1.4f;
        p.Limb(20, -2, 20, -10, 17 + (slide * 0.6f), -18, 3.4f, p.Light);
        p.Limb(25, -1, 28, -8, 28 + (slide * 0.6f), -15, 3.4f, p.Light);
        p.Blob(p.Light, -31 - slide, 21, -20, 13, -4, 11, 9, 8, 14, -3, 24, -6, 30, 2, 27, 14, 22 + slide, 21, -4, 22.4f);
        p.Ball(-6, -1, 18, 17.4f, p.Main, 1.6f);
        p.Skin(-6, -1, 14.4f, 13.8f, p.Mark);
        if (!p.Dark && p.Bug.Pattern != FishPattern.Rings)
        {
            // Espiral.
            var last = new Vector2(-6, -1);
            for (var i = 1; i <= 34; i++)
            {
                var a = i * 0.36f;
                var r = 1 + (i * 0.41f);
                var at = new Vector2(-6 + (MathF.Cos(a) * r), -1 + (MathF.Sin(a) * r * 0.96f));
                p.V.Line(last.X, last.Y, at.X, at.Y, Vg.WithAlpha(p.Line, 0.72f), 1.6f);
                last = at;
            }
        }
        else if (!p.Dark)
        {
            p.V.Ellipse(-6, -1, 13.6f, 13, 0, Vg.WithAlpha(p.Line, 0.5f), 1.4f);
        }

        if (!p.Dark)
            p.V.Curve(-17, -8, -13, -14.6f, -5, -15, Vg.Col(255, 255, 255, 180), 2.2f);
        p.Eye(17 + (slide * 0.6f), -18, 3.6f);
        p.Eye(28 + (slide * 0.6f), -15, 3.6f);
        p.Cheek(20.4f, 5.4f);
        p.Smile(25.4f, 4, 2.4f);
        p.Extra(-6, -17.6f, -6, -17, 29, -2);
    }

    // ---------------- Alargados ----------------

    private static void Caterpillar(Pen p)
    {
        for (var i = 0; i < 5; i++)
        {
            var a = (p.T * 4.4f * Math.Max(0.35f, p.Move)) - (i * 0.95f);
            var x = -27 + (i * 9.6f);
            var y = 9 - (MathF.Max(0, MathF.Sin(a)) * 7);
            p.Leg(x - 2, y + 6, x - 2.4f, y + 9, x - 2.4f, 20, p.Mark, 2.6f);
            p.Leg(x + 3, y + 6, x + 2.8f, y + 9, x + 2.8f, 20, p.Mark, 2.6f);
        }

        if (!p.Dark)
            p.Spike(-34, 6, -30, 2, -36, -3, p.Mark);
        for (var i = 0; i < 5; i++)
        {
            var a = (p.T * 4.4f * Math.Max(0.35f, p.Move)) - (i * 0.95f);
            var x = -27 + (i * 9.6f);
            var y = 9 - (MathF.Max(0, MathF.Sin(a)) * 7);
            p.Ball(x, y, 8.6f, 9, i % 2 == 0 ? p.Main : Vg.Mix(p.Main, p.Light, 0.5f));
            if (p.Dark)
                continue;
            switch (p.Bug.Pattern)
            {
                case FishPattern.Stripes:
                    p.V.Curve(x, y - 8, x + 2, y, x, y + 8, p.Mark, 2.4f);
                    break;
                case FishPattern.Spots:
                    p.V.Circle(x, y - 1, 2.8f, p.Mark);
                    p.V.Circle(x - 0.8f, y - 1.8f, 1, Vg.Col(255, 255, 255, 170));
                    break;
                case FishPattern.Zigzag:
                    p.V.Line(x - 4.6f, y + 2, x, y - 4, p.Mark, 2);
                    p.V.Line(x, y - 4, x + 4.6f, y + 2, p.Mark, 2);
                    break;
                case FishPattern.Scales:
                    p.V.Arc(x - 2.4f, y - 1, 2.2f, 2.2f, 0.1f, MathF.PI, p.Mark, 1.2f);
                    p.V.Arc(x + 2.4f, y - 1, 2.2f, 2.2f, 0.1f, MathF.PI, p.Mark, 1.2f);
                    p.V.Arc(x, y + 3, 2.2f, 2.2f, 0.1f, MathF.PI, p.Mark, 1.2f);
                    break;
            }
        }

        p.Feeler(18, -9, 17, -18, 12, -22, 2.2f);
        p.Feeler(25, -9, 28, -17, 33, -19, 2.2f);
        p.Ball(22, 0.6f, 11.6f, 11.2f, Vg.Mix(p.Main, p.Light, 0.25f));
        Face(p.At(23, 1), 0, 0, 9.6f, Vg.Mix(p.Main, p.Light, 0.25f));
        p.Extra(21.6f, -10, -8, -1, 32, 0);
    }

    private static void Stick(Pen p)
    {
        var sway = MathF.Sin(p.T * 1.7f) * (1 + p.Move);
        var body = p.Main;
        var dark = Vg.Darken(p.Main, 0.25f);
        for (var i = 0; i < 3; i++)
        {
            var x = -14 + (i * 14);
            var y = 6 - (i * 7.4f);
            p.Leg(x, y, x - 8 + (i * 2), y - 11 + (i * 3), x - 12 + (i * 5) + (sway * 0.4f), 21, dark, 1.8f);
        }

        p.Limb(-31, 14 + (sway * 0.3f), -6, 2, 19, -13, 6, body);
        if (!p.Dark)
        {
            for (var i = 0; i < 4; i++)
            {
                var at = new Vector2(-24 + (i * 11), 10.4f - (i * 5.8f));
                p.V.Line(at.X - 1.4f, at.Y - 2.8f, at.X + 1.4f, at.Y + 2.8f, p.Mark, i % 2 == 0 ? 2.2f : 1.4f);
            }

            if (p.Bug.Pattern == FishPattern.Rings)
            {
                for (var i = 0; i < 3; i++)
                    p.V.Circle(-18 + (i * 12), 7 - (i * 6.2f), 1.7f, p.Light);
            }
        }

        for (var i = 0; i < 3; i++)
        {
            var x = -10 + (i * 13);
            var y = 5 - (i * 7.2f);
            p.Leg(x, y, x + 7, y - 8 + (i * 2), x + 11 + (sway * 0.4f), 21, body, 2);
        }

        // Hojitas que lo disimulan.
        var leaf = p.At(-20, 9, 1, 1, -2.2f + (sway * 0.05f));
        leaf.Ball(5, 0, 6, 2.8f, p.Mark, 1.1f);
        var leaf2 = p.At(4, -3, 1, 1, -1.2f - (sway * 0.05f));
        leaf2.Ball(6, 0, 6.6f, 3, p.Mark, 1.1f);
        p.V.Curve(24, -20, 27, -28, 34, -29 + (sway * 0.4f), p.Line, 1.6f);
        p.V.Curve(27, -17, 33, -21, 36, -18 + (sway * 0.4f), p.Line, 1.6f);
        p.Ball(23, -14.6f, 8, 7.4f, Vg.Mix(p.Main, p.Light, 0.3f));
        Side(p, 25.4f, -15.4f, 2.9f);
        p.Extra(21.6f, -21, -8, 0, 30, -16);
    }

    private static void Dragonfly(Pen p)
    {
        var beat = MathF.Sin(p.T * 24 * Math.Max(0.35f, p.Move)) * 0.17f;
        var far = Vg.Mix(p.Light, p.Mark, 0.3f);
        p.At(-1, -5, 1, 1, -0.92f - beat).Wing(30, 5.4f, far, 0.6f);
        p.At(4, -5, 1, 1, 0.22f - beat).Wing(29, 5.4f, far, 0.6f);

        // Cola a rayas, que ondea.
        for (var i = 5; i >= 0; i--)
        {
            var x = -8 - (i * 5);
            var y = 3 + (i * 0.7f) + (MathF.Sin((p.T * 2.6f) - (i * 0.5f)) * i * 0.4f);
            var stripe = p.Bug.Pattern is FishPattern.Stripes or FishPattern.Zigzag or FishPattern.Rings ? i % 2 == 1 : i == 5;
            p.Ball(x, y, 4.2f, 4.4f - (i * 0.28f), stripe ? p.Mark : p.Main, 1.2f);
        }

        for (var i = 0; i < 3; i++)
            p.Leg(1 + (i * 4), 6, 3 + (i * 4), 11, 1 + (i * 4), 15, Vg.Darken(p.Mark, 0.2f), 1.5f);
        p.Ball(3, 1, 10, 8.4f, p.Main);
        p.Skin(2.4f, 0.4f, 7.4f, 6, p.Bug.Pattern == FishPattern.Half ? p.Light : p.Mark);
        p.At(-2, -5, 1, 1, -0.6f + beat).Wing(32, 6.2f, p.Light, 0.78f);
        p.At(4, -5, 1, 1, 0.52f + beat).Wing(30, 6.2f, p.Light, 0.78f);
        p.Ball(17, 0.4f, 9.6f, 9, Vg.Mix(p.Main, p.Light, 0.18f));

        // Ojazos.
        p.Ball(14.6f, -5.4f, 5, 5.6f, p.Mark, 1.2f);
        p.Ball(22.6f, -3.4f, 6, 6.6f, p.Mark, 1.2f);
        p.Eye(23.6f, -2.8f, 3.6f);
        p.Cheek(18.4f, 5);
        p.Smile(23.6f, 5, 2);
        p.Extra(15, -9.6f, 1, -7, 28, 0);
    }

    private static void Hopper(Pen p)
    {
        var cricket = p.Bug.Style == 1;
        var dark = Vg.Darken(p.Main, 0.22f);
        var kick = MathF.Max(0, MathF.Sin(p.T * 3)) * 1.4f * p.Move;

        // Pata trasera del fondo y las de delante.
        p.Limb(-4, 6, -13, -4, -19, -14, 4.4f, dark);
        p.Limb(-19, -14, -22, 4, -27, 20, 2.4f, dark);
        p.Leg(6, 9, 8, 15, 5, 21, dark, 2);
        p.Leg(13, 8, 17, 14, 16, 21, dark, 2);
        if (cricket)
            p.V.Curve(23, -10, 24, -29, 2, -31, p.Line, 1.7f);
        else
            p.V.Curve(23, -10, 26, -24, 14, -31, p.Line, 1.7f);
        p.V.Curve(25, -8, 33, -18, 33, -27, p.Line, 1.7f);
        p.Blob(p.Main, -31, 4, -22, -5, -4, -11, 12, -10, 18, 0, 12, 10, -6, 12, -22, 9);
        p.Patch(p.Light, -23, 6, -6, 5, 12, 3, 9, 8.4f, -6, 10, -18, 8.6f);
        if (!p.Dark)
        {
            // Alas plegadas.
            p.Patch(cricket ? Vg.Darken(p.Mark, 0.1f) : Vg.Mix(p.Main, p.Mark, 0.45f), -32, 1, -18, -8, 0, -11, 9, -8, 3, -1, -14, 3);
            p.V.Curve(-29, 0.6f, -10, -4, 6, -8, Vg.WithAlpha(p.Light, 0.7f), 1.2f);
        }

        p.Skin(-7, 0, 13, 7.6f, p.Bug.Pattern == FishPattern.None ? p.Main : Vg.Darken(p.Mark, 0.08f));

        // Muslo de saltador.
        p.Limb(1, 7, -8, -3, -13 - kick, -17, 7.4f, p.Main);
        p.Limb(-13 - kick, -17, -16, 2, -20, 20.4f, 3, dark);
        p.Limb(-20, 20.4f, -18, 21, -14, 21, 2.2f, dark);
        if (!p.Dark)
        {
            for (var i = 0; i < 3; i++)
                p.V.Line(-3 - (i * 3.2f), 1.6f - (i * 4), 0 - (i * 3.4f), -0.4f - (i * 4.4f), Vg.WithAlpha(p.Mark, 0.8f), 1.3f);
        }

        p.Ball(20, -1.6f, 10.4f, 10.8f, Vg.Mix(p.Main, p.Light, 0.2f));
        Side(p, 23.4f, -3.4f, 3.8f);
        p.Extra(18, -12, -6, -10.6f, 30, -2);
    }

    private static void Mantis(Pen p)
    {
        var dark = Vg.Darken(p.Main, 0.22f);
        var sway = MathF.Sin(p.T * 2) * 1.4f;
        p.Leg(-6, 9, -13, 2, -19, 22, dark, 2);
        p.Leg(0, 9, 6, 6, 9, 22, dark, 2);
        if (p.Bug.Style == 2)
        {
            p.Ball(-14, 8, 3.4f, 5.4f, p.Light, 1.1f);
            p.Ball(6.6f, 11, 3.2f, 5.2f, p.Light, 1.1f);
        }

        // Barriga, alas plegadas y pecho.
        p.Blob(Vg.Mix(p.Main, p.Light, 0.35f), -33, 1, -24, 2, -8, 4, 3, 6, 0, 14, -14, 15, -27, 9);
        p.Blob(p.Main, -34, -3, -20, -5, -4, 0, 5, 5, -4, 9, -20, 7, -30, 3);
        p.Skin(-15, 1.6f, 11, 5, p.Mark);
        p.Limb(0, 6, 4, -4, 7 + sway, -15, 7, p.Main);
        p.Leg(-3, 11, -9, 7, -11, 22, p.Main, 2.4f);
        p.Leg(3, 11, 12, 9, 15, 22, p.Main, 2.4f);

        // Brazos con sierra.
        p.Limb(6 + sway, -8, 13, -4, 20 + sway, -9, 4, dark);
        p.Limb(20 + sway, -9, 27, -15, 26 + sway, -22, 3, dark);
        p.Limb(6 + sway, -6, 14, 2, 23 + sway, -4, 5.2f, p.Main);
        p.Limb(23 + sway, -4, 32, -9, 31 + sway, -18, 3.8f, Vg.Mix(p.Main, p.Mark, 0.4f));
        for (var i = 0; i < 3; i++)
            p.V.Line(26.6f + sway + (i * 1.5f), -8.4f - (i * 2.8f), 24.4f + sway + (i * 1.7f), -10.4f - (i * 2.8f), p.Line, 1.5f);

        // Cabeza en triángulo, con ojos en las esquinas.
        p.V.Curve(7 + sway, -26, 5, -32, -3 + sway, -35, p.Line, 1.5f);
        p.V.Curve(12 + sway, -26, 16, -33, 23 + sway, -34, p.Line, 1.5f);
        p.Blob(Vg.Mix(p.Main, p.Light, 0.2f), -2 + sway, -25, 9 + sway, -29, 20 + sway, -25, 16 + sway, -17, 10 + sway, -12, 3 + sway, -17);
        p.Eye(1.6f + sway, -23.6f, 3.7f);
        p.Eye(16.6f + sway, -23.6f, 3.7f);
        p.Cheek(4.4f + sway, -18.4f, 1.8f);
        p.Cheek(14 + sway, -18.4f, 1.8f);
        p.Smile(9.4f + sway, -17.4f, 1.9f);
        p.Extra(9 + sway, -28, -14, -4.6f, 20 + sway, -21);
    }

    // ---------------- Los demás ----------------

    private static void Bee(Pen p)
    {
        var wasp = p.Bug.Style == 1;
        var beat = MathF.Sin(p.T * 30 * Math.Max(0.35f, p.Move)) * 0.2f;
        p.At(0, -9, 1, 1, 0.1f - beat).Wing(23, 7.4f, Vg.Mix(p.Light, Vg.Col(190, 225, 250), 0.6f), 0.6f);
        for (var i = 0; i < 3; i++)
            p.Leg(-3 + (i * 6), 12, -4 + (i * 6), 16, -6 + (i * 6), 20, Vg.Darken(p.Mark, 0.15f), 1.8f);
        if (wasp)
        {
            p.Spike(-29, 6, -27, 11, -37, 12, p.Mark);
            p.Blob(p.Main, -31, 8, -24, -5, -12, -9, -2, -2, -3, 8, -14, 13, -25, 13);
            Stripes(p, -15, 2.6f, 12.4f, 10);
            p.Ball(3, 0, 9.4f, 9, p.Main);
        }
        else
        {
            p.Spike(-23, 1, -22, 8, -32, 6, p.Mark);
            p.Ball(-5, 3, 19, 15.4f, p.Main);
            Stripes(p, -6, 3, 17.6f, 14.2f);
        }

        // Cuello de pelo.
        for (var i = 0; i < 4; i++)
            p.Ball(9 + (i % 2 * 1.2f), -6 + (i * 5), 4.2f, 3.8f, p.Light, 1);
        p.At(-3, -10, 1, 1, -0.55f + beat).Wing(26, 8.2f, Vg.Mix(p.Light, Vg.Col(200, 230, 252), 0.6f), 0.78f);
        p.Feeler(16, -11, 17, -21, 23, -24, 2);
        p.Feeler(20, -10, 25, -18, 31, -18, 2);
        p.Ball(18, -0.4f, 11.6f, 11.2f, Vg.Mix(p.Main, p.Light, 0.3f));
        Side(p, 21.8f, -1.8f, 4);
        p.Extra(16, -11, -7, -11.4f, 29, 0);
    }

    /// <summary>Rayas de abeja: siempre las lleva, además de su dibujo.</summary>
    private static void Stripes(Pen p, float cx, float cy, float rx, float ry)
    {
        if (p.Dark)
            return;
        for (var i = 0; i < 3; i++)
        {
            var k = -0.62f + (i * 0.5f);
            var h = ry * MathF.Sqrt(1 - (k * k)) * 0.95f;
            p.V.Curve(cx + (k * rx), cy - h, cx + (k * rx) - 3, cy, cx + (k * rx), cy + h, p.Mark, rx * 0.24f);
        }
    }

    private static void Spider(Pen p)
    {
        var dark = Vg.Darken(p.Mark, 0.1f);
        for (var far = 1; far >= 0; far--)
        {
            for (var i = 0; i < 4; i++)
            {
                var s = MathF.Sin((p.T * 6 * p.Move) + (i * 1.7f) + (far * 1.6f)) * 1.8f * Math.Min(1.4f, p.Move);
                var kx = -21 + (i * 13.4f) + (far * 4);
                var fx = -30 + (i * 19) + (far * 4) + s;
                p.Leg(-3 + (i * 4), 5, kx, -9 + (MathF.Abs(i - 1.5f) * 3) - (far * 4), fx, 20 - (far * 2), far == 1 ? Vg.Darken(dark, 0.25f) : dark, 2.6f);
            }
        }

        p.Ball(-8, -3, 17.4f, 15.6f, p.Main);
        p.Skin(-8, -3, 14, 12, p.Bug.Pattern == FishPattern.Half ? p.Light : p.Mark);
        if (!p.Dark)
        {
            p.V.Curve(-19, -9, -14, -15, -6, -15.4f, Vg.Col(255, 255, 255, 170), 2.3f);
        }

        p.Ball(14, 4, 12.4f, 11, Vg.Mix(p.Main, p.Light, 0.28f));
        p.Eye(10.6f, 2.6f, 3.4f);
        p.Eye(19.4f, 2.6f, 3.9f);
        p.Eye(9.4f, -3.4f, 1.6f);
        p.Eye(20.4f, -3.6f, 1.7f);
        p.Cheek(8, 7.8f, 2);
        p.Cheek(22.4f, 7.8f, 2);
        p.Smile(15.2f, 8, 2.2f);
        if (!p.Dark)
            p.V.Tri(14, 10, 16.4f, 10, 15.2f, 12.6f, Vg.Col(255, 255, 255), p.Line, 0.8f);
        p.Extra(13, -6.4f, -9, -17.6f, 26, 3);
    }

    private static void Ant(Pen p)
    {
        var dark = Vg.Darken(p.Mark, 0.08f);
        Legs(p, -7, 5, 7, 21, dark, 11);
        p.Ball(-19, 3, 14, 11.6f, p.Main);
        if (!p.Dark)
        {
            p.V.Curve(-13, -6.4f, -10, 3, -13, 12.4f, Vg.WithAlpha(p.Light, 0.85f), 2.2f);
            p.V.Curve(-20, -7.6f, -17, 3, -20, 13.4f, Vg.WithAlpha(p.Light, 0.55f), 1.8f);
            p.V.Curve(-27, -2, -24, -6, -20, -6.4f, Vg.Col(255, 255, 255, 170), 2);
        }

        p.Ball(-2, 2.4f, 8.4f, 7, p.Main);
        p.V.Line(16, -12, 20, -22, p.Line, 2);
        p.Feeler(20, -22, 24, -24, 29, -20, 1.8f);
        p.V.Line(11, -13, 11, -23, p.Line, 2);
        p.Feeler(11, -23, 14, -27, 20, -27, 1.8f);
        p.Spike(22, 4, 24, 1, 30, 7, p.Light);
        p.Ball(14.6f, -2.4f, 12.4f, 11.4f, Vg.Mix(p.Main, p.Light, 0.14f));
        p.Eye(11.4f, -3.4f, 3.5f);
        p.Eye(20.6f, -3.4f, 3.7f);
        p.Cheek(9, 1.8f, 2);
        p.Cheek(23.6f, 1.8f, 1.8f);
        p.Smile(16.2f, 1.6f, 2.2f);
        p.Extra(14, -13, -19, -7.8f, 27, -2);
    }

    private static void Cicada(Pen p)
    {
        var hum = MathF.Sin(p.T * 26) * 0.03f * (0.4f + p.Move);
        var dark = Vg.Darken(p.Mark, 0.1f);
        p.At(6, -8, 1, 1, -1.62f - hum).Wing(42, 8, Vg.Mix(p.Light, p.Mark, 0.3f), 0.6f);
        Legs(p, -6, 13, 11, 21, dark);
        p.Blob(p.Main, -25, 7, -14, -4, 2, -10, 16, -9, 22, 2, 13, 12, -6, 13);
        p.Patch(p.Light, -17, 9, 0, 6, 16, 6, 11, 10.6f, -5, 11.4f);
        p.Skin(4, -1, 9.6f, 7, p.Mark);
        p.Ball(19, 0.6f, 10, 10.6f, Vg.Mix(p.Main, p.Mark, 0.2f));

        // Alas transparentes, plegadas sobre el lomo.
        var w = p.At(6, -7, 1, 1, -1.86f + hum);
        w.Wing(44, 8.6f, p.Light, 0.62f);
        if (!p.Dark)
        {
            w.V.Curve(0, -6, -6, -20, -3, -37, Vg.WithAlpha(p.Mark, 0.85f), 1.3f);
            w.V.Line(-4.6f, -17, 3.4f, -22, Vg.WithAlpha(p.Mark, 0.7f), 1.1f);
            w.V.Line(-4.8f, -26, 3.4f, -31, Vg.WithAlpha(p.Mark, 0.7f), 1.1f);
        }

        p.V.Line(23, -9, 27, -15, p.Line, 1.6f);
        p.V.Line(18, -10, 19, -16, p.Line, 1.6f);
        p.Ball(24.4f, -4.4f, 5, 5.2f, p.Dark ? Shade : Vg.Mix(p.Mark, Vg.Col(255, 120, 90), 0.4f), 1.2f);
        p.Eye(25, -4, 3.4f);
        p.Cheek(19.6f, 4.4f);
        p.Smile(25, 4.6f, 2.1f);
        p.Extra(18, -10, 2, -10, 29, 0);
    }
}
