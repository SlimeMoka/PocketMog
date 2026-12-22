using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El cuerpo del moogle: pelo con volumen, brazos, orejas, pompón, alas y el pompón del que nace.</summary>
public static partial class MogPainter
{
    private static readonly uint White = Vg.Col(255, 255, 255);

    // ---------------- Formas suaves ----------------

    internal static Vector2 Quad(Vector2 a, Vector2 c, Vector2 b, float t) => ((1 - t) * (1 - t) * a) + (2 * (1 - t) * t * c) + (t * t * b);

    /// <summary>Pico curvo (oreja, mechón, pluma, pétalo): de <paramref name="a"/> a la punta y de la punta a <paramref name="b"/>.</summary>
    internal static void Horn(Vg v, Vector2 a, Vector2 c0, Vector2 tip, Vector2 c1, Vector2 b, uint fill, uint line = 0, float thick = 1.4f, bool open = false)
    {
        const int n = 7;
        Span<Vector2> pts = stackalloc Vector2[(n * 2) + 1];
        for (var i = 0; i <= n; i++)
            pts[i] = Quad(a, c0, tip, i / (float)n);
        for (var i = 1; i <= n; i++)
            pts[n + i] = Quad(tip, c1, b, i / (float)n);
        var mid = ((a + b) * 0.35f) + (tip * 0.3f);
        v.Fan(mid, pts, fill, open ? 0 : line, thick);
        if (open)
            v.Outline(pts, line, thick, false);
    }

    /// <summary>Pluma o pétalo alargado, con su nervio.</summary>
    internal static void Feather(Vg v, Vector2 root, Vector2 tip, float width, uint fill, uint line, float thick = 1.1f, uint vein = 0)
    {
        var d = tip - root;
        var n = Vector2.Normalize(new Vector2(-d.Y, d.X)) * width;
        Horn(v, root - (n * 0.35f), root + (d * 0.55f) - (n * 1.25f), tip, root + (d * 0.62f) + (n * 1.15f), root + (n * 0.35f), fill, line, thick);
        if (vein != 0)
        {
            var end = root + (d * 0.82f);
            v.Line(root.X, root.Y, end.X, end.Y, vein, 0.9f);
        }
    }

    /// <summary>Figura con volumen: sombra por el borde de abajo a la derecha y el color por dentro.</summary>
    internal static void Solid(Vg v, Vector2 mid, ReadOnlySpan<Vector2> pts, uint col, uint shade, uint line, float thick = 1.8f, float inset = 0.91f, float dx = -0.8f, float dy = -1.1f)
    {
        v.Fan(mid, pts, shade, line, thick);
        Span<Vector2> inner = stackalloc Vector2[pts.Length];
        for (var i = 0; i < pts.Length; i++)
            inner[i] = mid + ((pts[i] - mid) * inset) + new Vector2(dx, dy);
        v.Fan(mid, inner, col);
    }

    /// <summary>Corona de mechones alrededor de una elipse (pompones y moogles peludos).</summary>
    internal static void Fuzz(Vg v, float cx, float cy, float rx, float ry, int n, float len, float turn, uint fill, uint line = 0, float thick = 1.3f)
    {
        const int per = 4;
        Span<Vector2> pts = stackalloc Vector2[n * per];
        for (var i = 0; i < n * per; i++)
        {
            var k = (i % per) / (float)per;

            // Cada mechón sube redondo y cae de golpe, todos hacia el mismo lado.
            var h = k <= 0.7f ? MathF.Sin(k / 0.7f * MathF.PI / 2) : (1 - k) / 0.3f;
            var alt = (i / per) % 2 == 0 ? 1 : 0.7f;
            var a = turn + (i * MathF.Tau / (n * per));
            pts[i] = new Vector2(cx + (MathF.Cos(a) * (rx + (h * len * alt))), cy + (MathF.Sin(a) * (ry + (h * len * alt))));
        }

        v.Fan(new Vector2(cx, cy), pts, fill, line, thick);
    }

    /// <summary>Contorno de la cabeza: un poco más ancha por los mofletes.</summary>
    private static void HeadShape(Span<Vector2> pts, Geo g)
    {
        for (var i = 0; i < pts.Length; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / pts.Length);
            pts[i] = new Vector2(cos * g.HeadRx * (1 + (0.045f * sin)), g.HeadY + (sin * g.HeadRy));
        }
    }

    // ---------------- Tronco ----------------

    /// <summary>
    /// El tronco del moogle: con esto se hacen la barriga y toda la ropa, para que siempre siga su contorno en cualquier etapa y cuerpo.
    /// La altura va de -1 (arriba) a 1 (abajo).
    /// </summary>
    internal readonly record struct Torso(float Y, float Rx, float Ry)
    {
        /// <summary>Lo que se curva hacia abajo una costura al rodear la barriga.</summary>
        public float Bulge => Ry * 0.17f;

        public float Half(float v) => Rx * MathF.Sqrt(Math.Max(0, 1 - (v * v))) * (1 + (0.06f * v));

        public float Row(float v) => Y + (v * Ry);

        /// <summary>Punto sobre la tela: <paramref name="u"/> de -1 (izquierda) a 1.</summary>
        public Vector2 At(float u, float v) => new(u * Half(v), Row(v) + (Bulge * (1 - (u * u)) * Math.Min(1, (1 - MathF.Abs(v)) * 2.2f)));

        /// <summary>Altura (de -1 a 1) de una y del dibujo.</summary>
        public float V(float y) => Math.Clamp((y - Y) / Ry, -1, 1);

        /// <summary>Trozo de tela que rodea el cuerpo entre dos alturas. <paramref name="grow"/>: lo que abulta por fuera.</summary>
        public void Wrap(Vg vg, float v0, float v1, uint col, uint line, float grow = 0.7f, float thick = 1.6f, float u0 = -1, float u1 = 1)
        {
            const int n = 9;
            Span<Vector2> pts = stackalloc Vector2[n * 4];
            for (var i = 0; i < n; i++)
            {
                var k = i / (float)(n - 1);
                pts[i] = Out(u0 + ((u1 - u0) * k), v0, grow);
                pts[n + i] = Out(u1, v0 + ((v1 - v0) * k), grow);
                pts[(n * 2) + i] = Out(u1 + ((u0 - u1) * k), v1, grow);
                pts[(n * 3) + i] = Out(u0, v1 + ((v0 - v1) * k), grow);
            }

            var mid = At((u0 + u1) / 2, (v0 + v1) / 2);
            var small = MathF.Min(Half((v0 + v1) / 2) * (u1 - u0), (v1 - v0) * Ry);
            Solid(vg, mid, pts, col, Vg.Darken(col, 0.2f), line, thick, small < 9 ? 0.86f : 0.92f, -0.5f, small < 9 ? -0.3f : -0.7f);
        }

        private Vector2 Out(float u, float v, float grow)
        {
            var p = At(u, v);
            return p + new Vector2(u * grow * MathF.Sqrt(Math.Max(0, 1 - (v * v))), Math.Max(0, v) * grow * 0.8f);
        }

        /// <summary>Costura o cinta que rodea el cuerpo a una altura.</summary>
        public void Seam(Vg vg, float v, uint col, float thick = 1.2f, float u0 = -0.96f, float u1 = 0.96f)
        {
            Span<Vector2> pts = stackalloc Vector2[11];
            for (var i = 0; i < 11; i++)
                pts[i] = At(u0 + ((u1 - u0) * i / 10f), v);
            vg.Outline(pts, col, thick, false);
        }

        /// <summary>Costura de arriba abajo.</summary>
        public void Drop(Vg vg, float u, float v0, float v1, uint col, float thick = 1.2f)
        {
            Span<Vector2> pts = stackalloc Vector2[9];
            for (var i = 0; i < 9; i++)
                pts[i] = At(u, v0 + ((v1 - v0) * i / 8f));
            vg.Outline(pts, col, thick, false);
        }
    }

    /// <summary>Tono claro de la barriga y el hocico (en los pelajes oscuros, sin pasarse).</summary>
    private static uint Pale(uint fur)
    {
        var light = ((fur & 0xFF) + ((fur >> 8) & 0xFF) + ((fur >> 16) & 0xFF)) / 765f;
        return Vg.Lighten(fur, 0.18f + (0.4f * light));
    }

    /// <summary>Estrellitas que titilan en el pelaje de galaxia.</summary>
    private static void FurStars(Vg vg, Geo g, bool head, float time)
    {
        var (y, rx, ry) = head ? (g.HeadY, g.HeadRx, g.HeadRy) : (g.BodyY, g.BodyRx, g.BodyRy);
        ReadOnlySpan<Vector3> at = head
            ? new Vector3[] { new(-0.72f, -0.36f, 1.5f), new(0.52f, -0.62f, 1.9f), new(0.8f, -0.12f, 1.2f), new(-0.05f, -0.8f, 1.1f), new(-0.62f, 0.64f, 1.3f), new(0.56f, 0.7f, 1.6f), new(0.24f, -0.4f, 0.9f), new(-0.24f, -0.24f, 0.9f) }
            : new Vector3[] { new(-0.76f, 0.1f, 1.2f), new(0.74f, 0.3f, 1.4f), new(0.5f, -0.4f, 1), new(-0.46f, 0.76f, 1) };
        for (var i = 0; i < at.Length; i++)
        {
            var k = 0.55f + (0.45f * MathF.Sin((time * 2.2f) + (i * 1.9f)));
            vg.Star(at[i].X * rx, y + (at[i].Y * ry), at[i].Z * (0.7f + (k * 0.7f)), Vg.Col(255, 246, 214, (int)(110 + (k * 145))), i);
        }
    }

    private static Torso TorsoOf(Geo g) => new(g.BodyY, g.BodyRx, g.BodyRy);

    /// <summary>Los pies se quedan plantados aunque el cuerpo se incline; al tumbarse, saltar o dar volteretas van con él.</summary>
    private static Vg FeetFrame(Vg baseVg, Vg body, Geo g, MogPose pose)
    {
        if (pose.Flip != 0 || MathF.Abs(pose.Tilt) > 0.9f)
            return body;
        var k = Math.Clamp((MathF.Abs(pose.Tilt) - 0.4f) / 0.5f, 0, 1);
        return baseVg.At(new Vector2(pose.X, Math.Min(0, pose.Bob - pose.Jump)) * g.Size, pose.Tilt * (0.2f + (0.8f * k)), g.Size);
    }

    /// <summary>Pies. Si se separan mucho del cuerpo se ve la pierna, y sentado se ven las plantas.</summary>
    private static void DrawFeet(Vg vg, Vg body, Geo g, MogPose pose, uint fur, uint shade, uint line, bool fine)
    {
        foreach (var side in new[] { -1, 1 })
        {
            var off = side < 0 ? pose.FootL : pose.FootR;
            if (pose.Sit >= 0.5f)
            {
                // Sentado: las patitas hacia delante, con sus almohadillas.
                var s = vg.At(new Vector2(side * 13.4f, -5.4f) + off, side * 0.22f);
                s.Ellipse(0, 0, 8, 8.4f, shade, line, 1.8f);
                s.Ellipse(-0.4f, -0.5f, 6.8f, 7.1f, fur);
                var pad = Vg.Mix(EarIn, fur, 0.25f);
                s.Ellipse(0, 2, 3.7f, 3, pad);
                for (var i = -1; i <= 1; i++)
                    s.Ellipse(i * 3.1f, -3 - (i == 0 ? 1.3f : 0), 1.5f, 1.7f, pad);
                continue;
            }

            var at = new Vector2(side * 9.4f, 0) + off;
            if (off.LengthSquared() > 30)
            {
                // Pierna.
                var hip = new Vector2(side * 8.4f, Math.Min(-8, g.BodyY + (g.BodyRy * 0.5f)));
                var from = Unmap(vg, body.P(hip));
                var bend = ((from + at) / 2) + new Vector2(side * 2, -2.6f);
                new Foe(vg, 0, 1, false, line).Limb(from.X, from.Y, bend.X, bend.Y, at.X, at.Y - 4.4f, 8.4f, fur);
            }

            // Levantado, el pie apunta hacia donde da la patada.
            var f = vg.At(at, Math.Clamp(-off.Y / 30, 0, 1) * Math.Clamp(-(at.X) / 20, -1, 1) * -0.8f);
            f.Ellipse(0, -4, 8.6f, 5.2f, shade, line, 1.8f);
            f.Ellipse(-0.5f, -4.7f, 7.4f, 4, fur);
            if (!fine)
                continue;
            for (var i = -1; i <= 1; i += 2)
                f.Curve(i * 2.4f, 0.4f, i * 2.8f, -1.4f, i * 2.2f, -3, line, 1.1f);
        }
    }

    /// <summary>De la pantalla a las medidas de un lienzo.</summary>
    private static Vector2 Unmap(Vg v, Vector2 screen)
    {
        var o = v.P(0, 0);
        var ax = v.P(1, 0) - o;
        var ay = v.P(0, 1) - o;
        var d = screen - o;
        var det = (ax.X * ay.Y) - (ax.Y * ay.X);
        return MathF.Abs(det) < 1e-6f ? Vector2.Zero : new Vector2(((d.X * ay.Y) - (d.Y * ay.X)) / det, ((ax.X * d.Y) - (ax.Y * d.X)) / det);
    }

    private static void DrawTorso(Vg vg, Geo g, bool fluffy, uint fur, uint shade, uint line, bool bare, bool fine)
    {
        var t = TorsoOf(g);
        if (fluffy)
            Fuzz(vg, 0, g.BodyY, g.BodyRx * 0.97f, g.BodyRy * 0.96f, 16, 4.4f, 0.4f, shade, line, 1.6f);
        Span<Vector2> pts = stackalloc Vector2[40];
        for (var i = 0; i < pts.Length; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / pts.Length);
            pts[i] = new Vector2(cos * g.BodyRx * (1 + (0.06f * sin)), g.BodyY + (sin * g.BodyRy));
        }

        Solid(vg, new Vector2(0, g.BodyY), pts, fur, shade, fluffy ? 0 : line, 2, 0.93f, -0.9f, -0.9f);

        // Barriga clara, con el borde de pelo.
        var belly = Pale(fur);
        Fuzz(vg, -0.4f, g.BodyY + (g.BodyRy * 0.33f), g.BodyRx * 0.58f, g.BodyRy * 0.47f, 13, 1.5f, 0.2f, Vg.WithAlpha(belly, 0.95f));
        if (!bare)
            return;

        // Pechera de pelo bajo la barbilla.
        var chin = g.HeadY + g.HeadRy - 3;
        for (var i = -1; i <= 1; i++)
        {
            var x = i * g.BodyRx * 0.26f;
            var low = chin + (i == 0 ? 10.5f : 7.5f);
            Horn(vg, new Vector2(x - 4.6f, chin - 2), new Vector2(x - 3.6f, low - 4), new Vector2(x + 0.6f, low), new Vector2(x + 4, low - 5), new Vector2(x + 4.8f, chin - 2), i == 0 ? belly : Vg.Mix(fur, belly, 0.6f), fine ? Vg.WithAlpha(shade, 0.9f) : 0, 1.1f, open: true);
        }
    }

    // ---------------- Brazos ----------------

    /// <summary>
    /// Un brazo en una postura: hombro, mano, dónde se dibuja la manita, el codo y si pasa por delante de la cabeza.
    /// </summary>
    internal readonly record struct ArmShape(Vector2 Shoulder, Vector2 Hand, Vector2 End, Vector2 Bend, bool High);

    /// <summary>El brazo de un lado. Al levantarse, la mano se separa del cuerpo para no quedar detrás de la cabeza.</summary>
    private static ArmShape ArmOf(Geo g, int side, MogPose pose)
    {
        var (arm, reach, goal) = side < 0 ? (pose.ArmL, pose.ReachL, pose.HandL) : (pose.ArmR, pose.ReachR, pose.HandR);
        var from = new Vector2(side * g.BodyRx * 0.78f, g.BodyY - (g.BodyRy * 0.4f));
        var hand = new Vector2(side * (g.BodyRx + 1 + (Math.Clamp(arm - 4, 0, 26) * 0.42f)), g.BodyY - 2 - arm);
        var end = hand + new Vector2(0, 2.4f * Math.Clamp(1 - (MathF.Abs(arm) / 8), 0, 1));
        var high = arm > 7;
        var bend = new Vector2(side * 2.4f, -0.6f);
        if (reach > 0.01f)
        {
            var to = Fit(g, goal);
            hand = Vector2.Lerp(hand, to, reach);
            end = Vector2.Lerp(end, to, reach);
            high = end.Y < g.HeadY + g.HeadRy + 1;

            // El codo sale hacia fuera, más cuanto más cerca del cuerpo tiene la mano.
            var near = Math.Clamp(1 - ((side * (end.X - from.X)) / 14), 0, 1.6f);
            var face = high ? Math.Clamp((g.HeadRx * 0.8f) - (side * end.X), 0, 16) * 0.75f : 0;

            // Con las manos sobre la cabeza, los brazos la rodean en vez de taparle la cara.
            face += Math.Clamp((g.HeadY - (g.HeadRy * 0.3f) - end.Y) / 20, 0, 1) * Math.Max(0, g.HeadRx - (side * end.X)) * 0.9f;
            bend = Vector2.Lerp(bend, new Vector2(side * (1.6f + (near * 5) + face), 1 + (near * 2.4f) + (face * 0.35f)), reach);
        }

        return new(from, hand, end, ((from + end) / 2) + bend, high);
    }

    /// <summary>Un brazo con su manga (si la ropa tiene) y su manita.</summary>
    private static void DrawArm(Vg vg, ArmShape a, int side, Sleeve sleeve, uint fur, uint shade, uint line, bool fine)
    {
        var (from, end, bend) = (a.Shoulder, a.End, a.Bend);
        var brush = new Foe(vg, 0, 1, false, line);
        brush.Limb(from.X, from.Y, bend.X, bend.Y, end.X, end.Y, 8.6f, fur);
        if (sleeve.Color != 0)
        {
            var k = sleeve.Long ? 0.62f : 0.32f;
            var cuff = Quad(from, bend, end, k);
            var mid = Quad(from, bend, end, k * 0.5f) + new Vector2(side * 0.6f, 0);
            brush.Limb(from.X, from.Y, mid.X, mid.Y, cuff.X, cuff.Y, 10, sleeve.Color);
            var d = Quad(from, bend, end, k + 0.12f) - cuff;
            d = d.LengthSquared() < 0.01f ? new Vector2(0, 1) : Vector2.Normalize(d);
            var n = new Vector2(-d.Y, d.X) * (sleeve.Long ? 5.4f : 4.5f);
            var c = cuff + (d * (sleeve.Long ? 2.6f : 2.2f));
            vg.Line(c.X - n.X, c.Y - n.Y, c.X + n.X, c.Y + n.Y, line, sleeve.Long ? 4.6f : 3.6f);
            vg.Line(c.X - (n.X * 0.9f), c.Y - (n.Y * 0.9f), c.X + (n.X * 0.9f), c.Y + (n.Y * 0.9f), sleeve.Cuff == 0 ? Vg.Darken(sleeve.Color, 0.15f) : sleeve.Cuff, sleeve.Long ? 2.8f : 2f);
        }

        // Manita redonda, con los deditos marcados hacia donde apunta el brazo.
        var dir = end - bend;
        var h = vg.At(end + new Vector2(0, 1), a.High ? MathF.Atan2(dir.Y, dir.X) - (MathF.PI / 2) : 0);
        h.Ellipse(0, 0, 5.9f, 6, shade, line, 1.6f);
        vg.Ellipse(end.X - 0.5f, end.Y + 0.4f, 4.8f, 4.9f, fur);
        if (!fine)
            return;
        for (var i = -1; i <= 1; i += 2)
            h.Curve(i * 1.9f, 5.4f, i * 2.2f, 3.6f, i * 1.7f, 2.4f, line, 1);
    }

    /// <summary>Manga de una prenda (color 0: sin manga) y su puño.</summary>
    internal readonly record struct Sleeve(uint Color, uint Cuff = 0, bool Long = true);

    // ---------------- Cabeza ----------------

    private static void DrawHead(Vg vg, Geo g, bool fluffy, uint fur, uint shade, uint line, bool fine)
    {
        var hy = g.HeadY;
        if (fluffy)
        {
            Fuzz(vg, 0, hy, g.HeadRx * 0.98f, g.HeadRy * 0.97f, 22, 5, 0.2f, shade, line, 1.6f);
        }
        Span<Vector2> pts = stackalloc Vector2[48];
        HeadShape(pts, g);
        Solid(vg, new Vector2(0, hy), pts, fur, shade, fluffy ? 0 : line, 2, 0.935f, -0.9f, -1.2f);

        // Mechones de los mofletes: rompen el borde para que se note el pelo.
        if (!fluffy)
        {
            foreach (var side in new[] { -1, 1 })
            {
                Vector2 On(float k, float r) => new(side * MathF.Cos(k) * (g.HeadRx + 0.6f + r), hy + (MathF.Sin(k) * (g.HeadRy + r)));
                foreach (var (a, len) in new[] { (0.78f, 4.4f), (0.55f, 6.2f), (0.3f, 5.4f) })
                    Horn(vg, On(a - 0.12f, -1.6f), On(a - 0.02f, len * 0.5f), On(a + 0.16f, len), On(a + 0.2f, 0.4f), On(a + 0.17f, -2.4f), side < 0 ? fur : Vg.Mix(fur, shade, 0.7f), line, 1.8f, open: true);
            }
        }

        // Brillo de la frente y pelitos.
        vg.Ellipse(-g.HeadRx * 0.3f, hy - (g.HeadRy * 0.5f), g.HeadRx * 0.36f, g.HeadRy * 0.22f, Vg.WithAlpha(White, 0.3f));
        vg.Ellipse(-g.HeadRx * 0.36f, hy - (g.HeadRy * 0.56f), g.HeadRx * 0.17f, g.HeadRy * 0.1f, Vg.WithAlpha(White, 0.5f));
        if (!fine)
            return;
        var hair = Vg.WithAlpha(shade, 0.85f);
        foreach (var (x, y) in new[] { (0.02f, -0.72f), (0.2f, -0.66f), (0.72f, 0.02f), (-0.76f, 0.02f), (0.62f, 0.52f), (-0.62f, 0.52f), (0.46f, -0.5f) })
        {
            var (px, py) = (x * g.HeadRx, hy + (y * g.HeadRy));
            vg.Curve(px - 1.8f, py - 1, px - 0.6f, py + 1.4f, px + 1.8f, py + 0.4f, hair, 1);
        }
    }

    private static void DrawEar(Vg vg, EarType ears, int side, Geo g, uint fur, uint shade, uint line, bool front = false, bool back = false)
    {
        var hy = g.HeadY;
        var top = hy - g.HeadRy;
        var inner = back ? fur : Vg.Mix(EarIn, fur, 0.12f);
        var deep = back ? fur : Vg.Mix(Vg.Darken(EarIn, 0.16f), fur, 0.1f);
        Vector2 S(float x, float y) => new(side * x, y);

        // Pelitos que tapan la base de la oreja por dentro.
        void Hair(float x, float y, float lean)
        {
            for (var i = 0; i < 2; i++)
            {
                var p = S(x + (i * 3.4f), y + (i * 1.6f));
                Horn(vg, p + S(-2, 2), p + S(-1.4f, -2), p + S(lean, -6 + (i * 1.4f)), p + S(1.6f, -1.6f), p + S(2.4f, 2), fur);
            }
        }

        switch (ears)
        {
            case EarType.Round:
                vg.Circle(side * 21, top + 3.4f, 9, shade, line, 1.8f);
                vg.Circle((side * 21) - 0.6f, top + 2.8f, 7.8f, fur);
                vg.Circle(side * 20.6f, top + 4.4f, 5.4f, deep);
                vg.Circle(side * 20.2f, top + 5.2f, 4.6f, inner);
                Hair(15.5f, top + 8, 1);
                break;
            case EarType.Long:
                Horn(vg, S(9.5f, top + 8), S(14, top - 10), S(25, top - 21), S(31, top - 6), S(25.5f, hy - 9), shade, line, 1.8f);
                Horn(vg, S(10.4f, top + 8), S(14.6f, top - 9), S(24.2f, top - 19), S(28.6f, top - 6), S(23.6f, hy - 9), fur);
                Horn(vg, S(14, top + 8), S(17, top - 6), S(24, top - 15), S(27, top - 4), S(23, hy - 11), deep);
                Horn(vg, S(15, top + 9), S(18.4f, top - 4), S(23.6f, top - 11), S(25, top - 2), S(22, hy - 11), inner);
                Hair(13.5f, top + 7, 2);
                break;
            case EarType.Tiny:
                Horn(vg, S(15.5f, top + 9), S(19, top + 1), S(30, top + 0.4f), S(31, top + 9), S(27.5f, top + 16), shade, line, 1.6f);
                Horn(vg, S(16.2f, top + 9), S(19.6f, top + 2), S(28.8f, top + 1.6f), S(29.4f, top + 9), S(26, top + 15), fur);
                Horn(vg, S(18.5f, top + 9), S(21, top + 4), S(27.4f, top + 3.6f), S(27.6f, top + 9), S(25, top + 13), inner);
                break;
            case EarType.Floppy:
            {
                // Caídas a los lados: se dibujan delante de la cabeza.
                if (!front)
                    return;
                var e = vg;
                e.Origin = vg.P(side * 22, top + 7);
                e.Rotation = side * -0.42f;
                Horn(e, new Vector2(-5, -1), new Vector2(-10, 13), new Vector2(0, 21), new Vector2(10, 13), new Vector2(5, -1), shade, line, 1.8f);
                Horn(e, new Vector2(-4.4f, -0.6f), new Vector2(-8.8f, 12), new Vector2(-0.4f, 19), new Vector2(8.2f, 12), new Vector2(4, -0.6f), fur);
                Horn(e, new Vector2(-2, 4), new Vector2(-5, 12), new Vector2(0, 16.5f), new Vector2(5, 12), new Vector2(2, 4), inner);
                break;
            }

            default:
                Horn(vg, S(11, top + 7), S(16, top - 5), S(27, top - 11), S(32, top + 2), S(28.4f, hy - 8), shade, line, 1.8f);
                Horn(vg, S(12, top + 7), S(16.8f, top - 4), S(26.2f, top - 9), S(29.8f, top + 2), S(26.6f, hy - 8), fur);
                Horn(vg, S(15, top + 7), S(19, top - 1.6f), S(25.8f, top - 5.6f), S(28, top + 3), S(25.6f, hy - 10), deep);
                Horn(vg, S(16.2f, top + 8), S(20, top), S(25.2f, top - 2.6f), S(26.4f, top + 4), S(24.4f, hy - 10), inner);
                Hair(14.6f, top + 6.6f, 2);
                break;
        }
    }

    /// <summary>Mechón de pelo en lo alto de la cabeza.</summary>
    private static void DrawTuft(Vg vg, Tuft tuft, Geo g, uint fur, uint shade, uint line)
    {
        var top = g.HeadY - g.HeadRy;
        var light = Vg.Lighten(fur, 0.2f);
        switch (tuft)
        {
            case Tuft.Curl:
                vg.Circle(-9, top + 0.6f, 6, shade, line, 1.4f);
                vg.Circle(-9.5f, top, 4.8f, fur);
                vg.Arc(-9, top + 0.6f, 3.6f, 3.6f, 0, MathF.PI * 1.6f, line, 1.2f);
                vg.Arc(-9, top + 0.6f, 1.5f, 1.5f, MathF.PI * 0.4f, MathF.PI * 1.6f, line, 1.1f);
                break;
            case Tuft.Spikes:
                for (var i = -1; i <= 1; i++)
                {
                    var x = i * 7f;
                    Horn(vg, new Vector2(x - 5.4f, top + 4), new Vector2(x - 3, top - 5), new Vector2(x + 2 + (i * 2), top - 10), new Vector2(x + 4, top - 3), new Vector2(x + 5.4f, top + 4), shade, line, 1.3f);
                    Horn(vg, new Vector2(x - 4.4f, top + 4.4f), new Vector2(x - 2.4f, top - 4), new Vector2(x + 1.4f + (i * 2), top - 8), new Vector2(x + 2.4f, top - 2), new Vector2(x + 3.4f, top + 4.4f), light);
                }

                break;
            case Tuft.Fringe:
                for (var i = 2; i >= -2; i--)
                {
                    var x = i * 6.2f;
                    Horn(vg, new Vector2(x - 4.6f, top + 1.4f + (MathF.Abs(i) * 1.2f)), new Vector2(x - 5, top + 8), new Vector2(x - 2, top + 13 + (i % 2)), new Vector2(x + 4, top + 9), new Vector2(x + 4.8f, top + 1.4f + (MathF.Abs(i) * 1.2f)), i % 2 == 0 ? light : fur, line, 1.1f, open: true);
                }

                break;
            case Tuft.Bow:
                Ribbon(vg, 14, top + 4, 1, Vg.Col(240, 110, 160), line);
                break;
            case Tuft.Ahoge:
                vg.Curve(-4, top + 3, -12, top - 12, 2, top - 17, line, 4.2f);
                vg.Curve(2, top - 17, 8, top - 17, 4, top - 11, line, 3.4f);
                vg.Curve(-4, top + 3, -12, top - 12, 2, top - 17, fur, 2);
                vg.Curve(2, top - 17, 8, top - 17, 4, top - 11, fur, 1.4f);
                break;
            case Tuft.Bun:
                foreach (var side in new[] { -1, 1 })
                {
                    vg.Circle(side * 14, top + 1, 7, shade, line, 1.4f);
                    vg.Circle((side * 14) - 0.5f, top + 0.4f, 5.8f, fur);
                    vg.Arc(side * 14, top + 1.4f, 4.4f, 4, 0.3f, MathF.PI, Vg.Darken(shade, 0.12f), 1.1f);
                    vg.Arc(side * 14, top + 0.6f, 2.4f, 2.2f, 0.3f, MathF.PI, Vg.Darken(shade, 0.12f), 1);
                    vg.Ellipse(side * 14, top + 6.6f, 5, 1.8f, Vg.Col(240, 110, 160), line, 0.9f);
                }

                break;
            case Tuft.Leaf:
                vg.Curve(-9, top + 4, -10, top - 1, -12, top - 4, line, 3);
                vg.Curve(-9, top + 4, -10, top - 1, -12, top - 4, Vg.Col(110, 170, 80), 1.6f);
                Feather(vg, new Vector2(-12, top - 4), new Vector2(-25, top - 9), 4.4f, Vg.Col(110, 185, 90), line, 1, Vg.Col(70, 140, 66));
                Feather(vg, new Vector2(-12, top - 4), new Vector2(-4, top - 13), 3.2f, Vg.Col(140, 208, 108), line, 1, Vg.Col(84, 156, 74));
                break;
        }
    }

    /// <summary>Lazo con sus dos vueltas, las puntas y el nudo.</summary>
    internal static void Ribbon(Vg vg, float x, float y, float k, uint col, uint line, bool tails = true)
    {
        var dark = Vg.Darken(col, 0.2f);
        if (tails)
        {
            foreach (var s in new[] { -1f, 1f })
                vg.Poly(new Vector2[] { new(x, y), new(x + (s * 3 * k), y), new(x + (s * 8 * k), y + (9 * k)), new(x + (s * 4.6f * k), y + (8.4f * k)), new(x + (s * 2.6f * k), y + (10 * k)) }, dark, line, 1);
        }

        foreach (var s in new[] { -1f, 1f })
        {
            Horn(vg, new Vector2(x, y - (1.6f * k)), new Vector2(x + (s * 6 * k), y - (9 * k)), new Vector2(x + (s * 10.5f * k), y - (5 * k)), new Vector2(x + (s * 11 * k), y + (7 * k)), new Vector2(x, y + (1.8f * k)), col, line, 1.2f);
            vg.Curve(x + (s * 2 * k), y - (0.6f * k), x + (s * 5 * k), y - (3 * k), x + (s * 7.4f * k), y - (3.4f * k), dark, 1.1f);
            vg.Curve(x + (s * 2 * k), y + (0.6f * k), x + (s * 5 * k), y + (1.4f * k), x + (s * 7.6f * k), y + (1.4f * k), dark, 1.1f);
        }

        vg.Ellipse(x, y, 2.9f * k, 3.2f * k, col, line, 1.1f);
        vg.Circle(x - (0.8f * k), y - (1 * k), 0.9f * k, Vg.Lighten(col, 0.6f));
    }

    // ---------------- Pompón ----------------

    private static void DrawAntenna(Vg vg, MogLook look, Geo g, MogPose pose, uint line, float time)
    {
        var baseY = g.HeadY - g.HeadRy + 2;
        var len = g.Antenna;
        var rise = look.AdvHead is { } helm ? AdventureGear.Rise(helm.Base) : HatRise(HatOf(look));
        if (rise > 0)
            len = Math.Max(len, (rise * (look.AdvHead != null ? g.HeadRx / 31f : HatScale(HatOf(look), g))) + 2);
        var droop = look.Form == Form.Grumpy ? (rise > 0 ? 0.25f : 0.9f) : 0f;
        var ang = pose.Sway + droop;
        var tip = new Vector2(MathF.Sin(ang) * len, baseY - (MathF.Cos(ang) * len));
        var eorzean = look.Body == BodyType.Eorzean;
        var wide = eorzean ? 2 : 2.9f;
        vg.Curve(0, baseY, 0, baseY - (len * 0.6f), tip.X, tip.Y, line, wide);
        vg.Curve(-0.3f, baseY, -0.3f, baseY - (len * 0.6f), tip.X - 0.3f, tip.Y, Vg.Lighten(line, 0.32f), wide * 0.36f);
        var r = (look.Form == Form.Playful ? 10.5f : 8.5f) * (eorzean ? 1.15f : 1f);
        DrawPom(vg, look.PomShape, PomColor(look.Pom, time), new Vector2(tip.X, tip.Y - r + 2), r, line, time);
    }

    /// <summary>El pompón en sí (también lo usa la pantalla de creación).</summary>
    public static void DrawPom(Vg vg, PomShape shape, uint pom, Vector2 c, float r, uint line, float time)
    {
        var shine = Vg.WithAlpha(White, 0.7f);
        var dark = Vg.Darken(pom, 0.24f);
        var light = Vg.Lighten(pom, 0.24f);
        var spin = MathF.Sin(time) * 0.2f;
        void Ball(float x, float y, float s)
        {
            Fuzz(vg, x, y, s * 0.88f, s * 0.88f, 14, s * 0.2f, time * 0.15f, dark, line, 1.5f);
            Fuzz(vg, x - (s * 0.07f), y - (s * 0.1f), s * 0.72f, s * 0.72f, 12, s * 0.15f, 0.4f, pom);
            Fuzz(vg, x - (s * 0.22f), y - (s * 0.28f), s * 0.36f, s * 0.34f, 9, s * 0.1f, 0.8f, light);
            vg.Ellipse(x - (s * 0.32f), y - (s * 0.4f), s * 0.2f, s * 0.15f, shine);
        }

        switch (shape)
        {
            case PomShape.Star:
                vg.Star(c.X, c.Y, r * 1.5f, line, spin);
                vg.Star(c.X, c.Y, r * 1.28f, dark, spin);
                vg.Star(c.X - (r * 0.05f), c.Y - (r * 0.08f), r * 1.06f, pom, spin);
                vg.Star(c.X - (r * 0.08f), c.Y - (r * 0.12f), r * 0.6f, light, spin);
                vg.Circle(c.X - (r * 0.25f), c.Y - (r * 0.32f), r * 0.17f, shine);
                break;
            case PomShape.Heart:
                vg.Heart(c.X, c.Y - (r * 0.1f), r * 1.22f, line);
                vg.Heart(c.X, c.Y - (r * 0.14f), r * 1.02f, dark);
                vg.Heart(c.X - (r * 0.05f), c.Y - (r * 0.2f), r * 0.86f, pom);
                vg.Ellipse(c.X - (r * 0.42f), c.Y - (r * 0.48f), r * 0.24f, r * 0.17f, shine);
                vg.Circle(c.X + (r * 0.45f), c.Y - (r * 0.45f), r * 0.1f, shine);
                break;
            case PomShape.Double:
                Ball(c.X - (r * 0.58f), c.Y + (r * 0.12f), r * 0.74f);
                Ball(c.X + (r * 0.56f), c.Y - (r * 0.22f), r * 0.78f);
                break;
            default:
                Ball(c.X, c.Y, r * 1.04f);
                break;
        }
    }

    // ---------------- Alas ----------------

    private static void DrawWing(Vg vg, string style, int side, Vector2 at, float size, float flap, uint line, float time)
    {
        var w = vg;
        w.Origin = vg.P(at);
        w.Rotation = side * (-0.35f + flap);
        w.Stretch = new Vector2(side, 1);
        w.Scale = vg.Scale * size;
        if (FindCatalog.Parse(style) is { } found)
        {
            Bat(w, Vg.Hsv(found.Hue, 0.55f, 0.8f), line, new(8, -19), new(31, -25), new(34, -7), new(24, 6));
            w.Star(20, -12, 1.6f + (1.2f * MathF.Abs(MathF.Sin(time * 2))), Vg.Col(255, 255, 255, 220), time);
            w.Star(27, -6, 1 + MathF.Abs(MathF.Cos(time * 2)), Vg.Col(255, 255, 255, 190), -time);
            return;
        }

        switch (style)
        {
            case "wing_eorzea":
                // Alas de murciélago moradas, grandes y con cuatro puntas, como las de Eorzea.
                Bat(w, Vg.Col(124, 68, 160), line, new(6, -19), new(36, -30), new(39, -13), new(33, 3), new(18, 9));
                break;
            case "wing_bat":
                Bat(w, Vg.Col(84, 70, 100), line, new(7, -20), new(31, -25), new(34, -8), new(26, 7));
                break;
            case "wing_dragon":
                Bat(w, Vg.Col(64, 160, 126), line, new(8, -21), new(35, -29), new(37, -10), new(30, 6));
                foreach (var (x, y) in new[] { (35f, -29f), (37f, -10f), (30f, 6f) })
                {
                    var d = Vector2.Normalize(new Vector2(x - 8, y + 21));
                    Horn(w, new Vector2(x, y) + new Vector2(-d.Y * 1.8f, d.X * 1.8f), new Vector2(x, y) + (d * 3), new Vector2(x, y) + (d * 6) + new Vector2(0, 1.6f), new Vector2(x, y) + (d * 2), new Vector2(x, y) - new Vector2(-d.Y * 1.8f, d.X * 1.8f), Vg.Col(240, 230, 200), line, 0.9f);
                }

                // Escamas en el hueso de arriba.
                for (var i = 0; i < 4; i++)
                    w.Arc(13 + (i * 5), -21.5f - (i * 1.4f), 2, 1.8f, 0.2f, 2.9f, Vg.Col(34, 104, 80), 1);
                break;
            case "wing_fairy":
            {
                var skin = Vg.Col(170, 236, 255, 150);
                var edge = Vg.Col(76, 160, 212);
                foreach (var (tx, ty, fat) in new[] { (22f, 9f, 6.5f), (34f, -20f, 9f) })
                {
                    Feather(w, Vector2.Zero, new Vector2(tx, ty), fat, skin, edge, 1.3f);
                    Feather(w, new Vector2(tx, ty) * 0.2f, new Vector2(tx, ty) * 0.86f, fat * 0.55f, Vg.Col(255, 255, 255, 110), 0);
                    var n = Vector2.Normalize(new Vector2(-ty, tx)) * fat * 0.5f;
                    var m = new Vector2(tx, ty);
                    w.Line(0, 0, m.X * 0.88f, m.Y * 0.88f, Vg.WithAlpha(edge, 0.7f), 0.9f);
                    foreach (var k in new[] { 0.4f, 0.6f })
                    {
                        w.Line(m.X * (k - 0.16f), m.Y * (k - 0.16f), (m.X * k) + n.X, (m.Y * k) + n.Y, Vg.WithAlpha(edge, 0.6f), 0.8f);
                        w.Line(m.X * (k - 0.16f), m.Y * (k - 0.16f), (m.X * k) - n.X, (m.Y * k) - n.Y, Vg.WithAlpha(edge, 0.6f), 0.8f);
                    }
                }

                for (var i = 0; i < 3; i++)
                    w.Star(14 + (i * 8), -10 - (i * 5), 0.8f + (1.8f * MathF.Max(0, MathF.Sin((time * 3) + (i * 2)))), Vg.Col(255, 255, 255, 230), time);
                break;
            }

            case "wing_butterfly":
            {
                var a = Vg.Col(252, 156, 64);
                var b = Vg.Col(242, 96, 156);
                var rim = Vg.Col(74, 46, 60);
                Horn(w, new Vector2(2, 2), new Vector2(6, 16), new Vector2(20, 16), new Vector2(30, 4), new Vector2(4, -2), rim, line, 1.3f);
                Horn(w, new Vector2(4, 2), new Vector2(8, 12), new Vector2(18, 13), new Vector2(25, 4), new Vector2(5, -0.6f), b);
                Horn(w, new Vector2(1, 0), new Vector2(3, -26), new Vector2(30, -29), new Vector2(42, -8), new Vector2(4, 1), rim, line, 1.3f);
                Horn(w, new Vector2(3, -2), new Vector2(6, -21), new Vector2(26, -24), new Vector2(34, -8), new Vector2(6, -0.4f), a);
                Horn(w, new Vector2(5, -3), new Vector2(8, -15), new Vector2(19, -17), new Vector2(23, -7), new Vector2(7, -1.6f), Vg.Col(255, 206, 104));
                foreach (var (x, y) in new[] { (25f, -21f), (28f, -9f), (17f, -21f) })
                    w.Line(4, -2, x, y, Vg.WithAlpha(rim, 0.75f), 1);
                foreach (var (x, y, r) in new[] { (29f, -24f, 1.5f), (32f, -19f, 1.3f), (33f, -13f, 1.1f), (20f, 13.5f, 1.2f), (24f, 9f, 1.1f) })
                    w.Circle(x, y, r, White);
                w.Circle(22, -14, 3, rim);
                w.Circle(21.6f, -14.4f, 1.9f, Vg.Col(120, 214, 246));
                w.Circle(14, 6, 2.2f, Vg.Col(255, 230, 190));
                break;
            }

            case "wing_angel":
                Feathers(w, Vg.Col(252, 253, 255), Vg.Col(214, 224, 242), Vg.Col(150, 160, 190), line);
                break;
            case "wing_chocobo":
                Feathers(w, Vg.Col(255, 224, 96), Vg.Col(246, 188, 56), Vg.Col(196, 136, 32), line);
                break;
            case "wing_ice":
            case "wing_crystal":
            {
                var ice = style == "wing_ice";
                var fill = ice ? Vg.Col(176, 226, 255, 225) : Vg.Hsv(0.78f + (MathF.Sin(time) * 0.1f), 0.34f, 1f, 215);
                var edge = ice ? Vg.Col(88, 150, 208) : Vg.Hsv(0.78f + (MathF.Sin(time) * 0.1f), 0.55f, 0.62f);
                w.Circle(16, -9, 17, Vg.WithAlpha(fill, 0.16f));
                foreach (var (tx, ty, fat) in new[] { (22f, 9f, 3.4f), (33f, -4f, 4.2f), (29f, -21f, 4.8f), (13f, -28f, 4f) })
                {
                    // Esquirla con una cara clara y otra oscura.
                    var tip = new Vector2(tx, ty);
                    var n = Vector2.Normalize(new Vector2(-ty, tx)) * fat;
                    var knee = tip * 0.66f;
                    w.Poly(new Vector2[] { Vector2.Zero, knee - n, tip, knee + n }, Vg.Darken(fill, 0.1f), edge, 1.2f);
                    w.Tri(0, 0, knee.X - n.X, knee.Y - n.Y, tip.X, tip.Y, Vg.WithAlpha(Vg.Lighten(fill, 0.5f), 0.9f));
                    w.Line(tip.X * 0.2f, tip.Y * 0.2f, tip.X * 0.94f, tip.Y * 0.94f, Vg.Col(255, 255, 255, 190), 0.9f);
                }

                for (var i = 0; i < 3; i++)
                    w.Star(12 + (i * 9), -18 + (i * 7), 0.8f + (2 * MathF.Max(0, MathF.Sin((time * 2.6f) + (i * 2)))), White, time);
                break;
            }

            case "wing_leaf":
                Leaf(w, new Vector2(24, 10), 6, Vg.Col(84, 156, 74), line);
                Leaf(w, new Vector2(18, -27), 7, Vg.Col(146, 210, 98), line);
                Leaf(w, new Vector2(35, -10), 7.6f, Vg.Col(108, 184, 86), line);
                w.Circle(17, -18, 1.7f, Vg.Col(225, 250, 255, 170 + (int)(70 * MathF.Sin(time * 2))));
                w.Circle(16.4f, -18.6f, 0.6f, White);
                break;
            case "wing_heart":
                foreach (var (x, y, r, col) in new[] { (13f, 8f, 8.6f, Vg.Col(252, 172, 200)), (18f, -11f, 16f, Vg.Col(246, 124, 166)) })
                {
                    w.Heart(x, y, r * 1.1f, line);
                    w.Heart(x, y - 0.2f, r, Vg.Darken(col, 0.16f));
                    w.Heart(x - 0.6f, y - 0.8f, r * 0.86f, col);
                    w.Ellipse(x - (r * 0.44f), y - (r * 0.42f), r * 0.24f, r * 0.15f, Vg.Col(255, 240, 246, 230));
                    w.Circle(x + (r * 0.5f), y - (r * 0.44f), r * 0.07f, Vg.Col(255, 240, 246, 220));
                }

                break;
            case "wing_fire":
            {
                var f = new Foe(w, time, 1, false, line);
                w.Circle(15, -10, 19, Vg.Col(255, 140, 50, 40));
                foreach (var (rot, len, fat, seed) in new[] { (1.95f, 24f, 12f, 1f), (0.45f, 32f, 14f, 2f), (1.2f, 37f, 16f, 3f) })
                {
                    var one = f.At(3, 0, 1, 1, 0);
                    var q = w;
                    q.Origin = w.P(3, 0);
                    q.Rotation = side * (-0.35f + flap + rot);
                    q.Stretch = new Vector2(side, 1);
                    new Foe(q, time, 1, false, line).Flame(0, 0, fat, len, Vg.Col(238, 78, 34, 235), Vg.Col(255, 150, 46, 240), Vg.Col(255, 232, 130, 245), seed);
                }

                f.Sparks(18, -14, 26, 18, 4, Vg.Col(255, 220, 120), 1.2f);
                break;
            }

            default:
                Bat(w, style switch
                {
                    "wing_teal" => Vg.Col(64, 178, 178),
                    "wing_pink" => Vg.Col(240, 138, 182),
                    "wing_orange" => Vg.Col(246, 158, 66),
                    _ => Vg.Col(150, 108, 202),
                }, line, new(9, -17), new(28, -22), new(30, -6), new(21, 6));
                break;
        }
    }

    /// <summary>Hoja con nervios.</summary>
    internal static void Leaf(Vg w, Vector2 tip, float fat, uint fill, uint line)
    {
        Feather(w, Vector2.Zero, tip, fat, Vg.Darken(fill, 0.14f), line, 1.3f);
        Feather(w, tip * 0.06f, tip * 0.94f, fat * 0.8f, fill, 0);
        var vein = Vg.Darken(fill, 0.3f);
        var n = Vector2.Normalize(new Vector2(-tip.Y, tip.X)) * fat;
        w.Line(0, 0, tip.X * 0.9f, tip.Y * 0.9f, vein, 1.2f);
        foreach (var k in new[] { 0.32f, 0.5f, 0.68f })
        {
            var (from, to) = (tip * k, tip * (k + 0.13f));
            var s = 0.62f - (MathF.Abs(k - 0.5f) * 0.9f);
            w.Line(from.X, from.Y, to.X + (n.X * s), to.Y + (n.Y * s), vein, 0.8f);
            w.Line(from.X, from.Y, to.X - (n.X * s), to.Y - (n.Y * s), vein, 0.8f);
        }
    }

    /// <summary>Ala de plumas en tres filas.</summary>
    internal static void Feathers(Vg w, uint light, uint mid, uint deep, uint line)
    {
        var edge = Vg.Mix(deep, line, 0.45f);
        Vector2 Dir(float a, float len) => new(MathF.Cos(a) * len, MathF.Sin(a) * len);
        for (var i = 0; i < 6; i++)
        {
            var k = i / 5f;
            Feather(w, new Vector2(5, -4), new Vector2(5, -4) + Dir(0.62f - (k * 1.62f), 18 + (k * 15)), 3.8f, Vg.Mix(mid, light, k * 0.6f), edge, 1.1f, Vg.WithAlpha(deep, 0.5f));
        }

        for (var i = 0; i < 5; i++)
        {
            var k = i / 4f;
            Feather(w, new Vector2(4, -4), new Vector2(4, -4) + Dir(0.5f - (k * 1.6f), 12 + (k * 9.5f)), 3.4f, light, Vg.WithAlpha(edge, 0.75f), 1);
        }

        for (var i = 0; i < 4; i++)
        {
            var p = new Vector2(3, -3) + Dir(0.4f - (i * 0.55f), 6.4f + i);
            w.Ellipse(p.X, p.Y, 4, 3.4f, Vg.Lighten(light, 0.4f), Vg.WithAlpha(edge, 0.55f), 0.9f);
        }

        w.Ellipse(3, -4, 5, 5, Vg.Lighten(light, 0.4f));
    }

    /// <summary>Ala de murciélago: membrana entre los dedos, huesos y una uña en la muñeca.</summary>
    internal static void Bat(Vg w, uint fill, uint line, Vector2 wrist, params ReadOnlySpan<Vector2> tips)
    {
        const int per = 6;
        var root = new Vector2(0, 2);
        var last = new Vector2(8, 6);
        Span<Vector2> pts = stackalloc Vector2[(tips.Length + 2) * per];
        var at = 0;
        for (var i = 0; i < per; i++)
            pts[at++] = Quad(root, new Vector2(1, wrist.Y * 0.62f), wrist, i / (float)per);
        for (var i = 0; i < per; i++)
            pts[at++] = Quad(wrist, ((wrist + tips[0]) / 2) + new Vector2(0, -2.4f), tips[0], i / (float)per);
        for (var j = 0; j < tips.Length; j++)
        {
            var to = j + 1 < tips.Length ? tips[j + 1] : last;
            var dip = Vector2.Lerp((tips[j] + to) / 2, wrist, j + 1 < tips.Length ? 0.5f : 0.3f);
            for (var i = 0; i < per; i++)
                pts[at++] = Quad(tips[j], dip, to, i / (float)per);
        }

        var mid = (wrist * 0.55f) + (tips[1] * 0.28f);
        w.Fan(mid, pts, Vg.Darken(fill, 0.17f), line, 1.7f);

        // Paños claros entre hueso y hueso.
        Span<Vector2> cloth = stackalloc Vector2[per + 2];
        for (var j = 0; j < tips.Length; j++)
        {
            var to = j + 1 < tips.Length ? tips[j + 1] : last;
            var dip = Vector2.Lerp((tips[j] + to) / 2, wrist, j + 1 < tips.Length ? 0.56f : 0.36f);
            var core = (wrist + tips[j] + to) / 3;
            cloth[0] = Vector2.Lerp(wrist, core, 0.12f);
            for (var i = 0; i <= per; i++)
                cloth[i + 1] = Vector2.Lerp(Quad(tips[j], dip, to, i / (float)per), core, 0.17f);
            w.Fan(Vector2.Lerp(core, wrist, 0.3f), cloth, j % 2 == 0 ? fill : Vg.Lighten(fill, 0.09f));
        }

        var bone = Vg.Lighten(fill, 0.28f);
        foreach (var tip in tips)
        {
            var bend = ((wrist + tip) / 2) + new Vector2(0, -1.6f);
            var end = Vector2.Lerp(wrist, tip, 0.94f);
            w.Curve(wrist.X, wrist.Y, bend.X, bend.Y, end.X, end.Y, line, 2.5f);
            w.Curve(wrist.X, wrist.Y, bend.X, bend.Y, end.X, end.Y, bone, 1.1f);
        }

        w.Curve(root.X + 1, root.Y - 1, 2, wrist.Y * 0.6f, wrist.X, wrist.Y, line, 4.4f);
        w.Curve(root.X + 1, root.Y - 1, 2, wrist.Y * 0.6f, wrist.X, wrist.Y, bone, 2.2f);
        Horn(w, wrist + new Vector2(-2.2f, 0.6f), wrist + new Vector2(-2.6f, -4), wrist + new Vector2(0.8f, -6.4f), wrist + new Vector2(0.6f, -3), wrist + new Vector2(2.2f, -0.6f), Vg.Col(248, 238, 214), line, 1);
    }

    // ---------------- El pompón del que nace ----------------

    private static void DrawEgg(Vg vg, MogLook look, MogPose pose, float time)
    {
        var (fur, dark) = FurColors(look.Fur, time);
        var shade = Vg.Mix(fur, dark, 0.7f);
        vg.Ellipse(0, 1, 22, 5, Vg.Col(40, 25, 15, 50));
        vg.Origin += new Vector2(0, (pose.Bob - pose.Jump) * vg.Scale);
        vg.Rotation = pose.Tilt;

        // Un pompón grande y peludo con alitas y su antena.
        foreach (var side in new[] { -1, 1 })
            DrawWing(vg, look.Wings, side, new Vector2(side * 16, -26), 0.6f * Math.Clamp(look.WingSize, 0.5f, 1.8f), pose.Wing, Line, time);
        Fuzz(vg, 0, -26, 21.5f, 24, 20, 4.2f, MathF.Sin(time) * 0.05f, shade, Line, 1.9f);
        Fuzz(vg, -0.8f, -27, 19, 21.4f, 17, 2.6f, 0.3f, fur);
        for (var i = 0; i < 12; i++)
        {
            var a = (i * MathF.Tau / 12) + 0.3f;
            var r = 0.62f + (0.16f * (i % 2));
            var p = new Vector2(MathF.Cos(a) * 20 * r, -26 + (MathF.Sin(a) * 23 * r));
            vg.Curve(p.X - 2, p.Y - 1, p.X - 0.4f, p.Y + 1.8f, p.X + 2.2f, p.Y + 0.2f, Vg.WithAlpha(shade, 0.9f), 1.1f);
        }

        vg.Ellipse(-7, -38, 8, 5, Vg.WithAlpha(White, 0.45f));
        vg.Ellipse(-9, -40, 3.4f, 2, Vg.WithAlpha(White, 0.7f));
        void Crack(params ReadOnlySpan<Vector2> pts)
        {
            vg.Outline(pts, Line, 2.6f, false);
            vg.Outline(pts, Vg.Col(255, 236, 170), 0.9f, false);
        }

        if (look.HatchProgress > 0.45f)
            Crack(new(-15, -32), new(-9, -29), new(-11, -24), new(-5, -20), new(-7, -16));
        if (look.HatchProgress > 0.8f)
            Crack(new(16, -38), new(10, -35), new(13, -29), new(7, -25), new(9, -20));

        var sway = pose.Sway;
        var tip = new Vector2(MathF.Sin(sway) * 12, -51 - (MathF.Cos(sway) * 12));
        vg.Curve(0, -50, 0, -58, tip.X, tip.Y, Line, 2.6f);
        vg.Curve(-0.3f, -50, -0.3f, -58, tip.X - 0.3f, tip.Y, Vg.Lighten(Line, 0.32f), 0.9f);
        DrawPom(vg, look.PomShape, PomColor(look.Pom, time), new Vector2(tip.X, tip.Y - 5), 6.5f, Line, time);

        // Ojitos cerrados: está durmiendo dentro.
        foreach (var side in new[] { -1, 1 })
        {
            vg.Arc(side * 7, -27.6f, 3.8f, 3, 0.15f, MathF.PI - 0.15f, Line, 2);
            vg.Line((side * 7) + (side * 3.4f), -27, (side * 7) + (side * 5.2f), -26, Line, 1.2f);
            vg.Ellipse(side * 12.6f, -21, 4.4f, 2.6f, BlushCol);
        }

        vg.Arc(0, -21.6f, 1.8f, 1.4f, 0.2f, MathF.PI - 0.2f, Line, 1.3f);
    }
}
