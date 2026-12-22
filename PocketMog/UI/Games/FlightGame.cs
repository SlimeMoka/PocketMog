using System;
using System.Collections.Generic;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Vuelo entre las rocas flotantes hasta la meta. Cada clic es un aleteo y, si se mantiene, planea. Hay corrientes de viento,
/// estrellas (cinco dan una burbuja que aguanta un golpe) y el cielo pasa del día al atardecer y a la tormenta.
/// </summary>
internal sealed class FlightGame : SoloGame
{
    private const float Top = 34, Floor = 312, Body = 12, Gravity = 561, Flap = 205, Glide = 92;

    private readonly List<Gate> gates = new();
    private readonly List<Star> stars = new();
    private readonly List<Wind> winds = new();
    private float y = 150;
    private float speedY = -60;
    private float traveled;
    private float next;
    private float sinceFlap = 1;
    private float safe;
    private int passed;
    private int made;
    private int starCount;
    private int starTotal;
    private bool bubble;
    private bool gliding;
    private bool saved;
    private float clock;
    private float ended = -1;
    private bool won;
    private float flash;
    private float nextFlash = 5;

    public FlightGame(GameHost host)
        : base(host)
    {
        bubble = host.Easy;
        next = 330;
    }

    private sealed class Gate
    {
        public float X;
        public float Mid;
        public float Swing;
        public float Phase;
        public int Seed;
        public bool Done;
        public bool Finish;
    }

    private sealed class Star
    {
        public float X;
        public float Y;
        public bool Taken;
    }

    /// <summary>Corriente de aire: empuja hacia arriba o hacia abajo mientras se está dentro.</summary>
    private sealed class Wind
    {
        public float X;
        public float Wide;
        public int Dir;
    }

    public override bool CountsDown => true;

    private int Goal => Minigames.FlightGoalFor(H.Level);

    private float Gap => 330 * H.By(0.42f, 0.34f, 0.28f);

    private float Speed => H.By(100f, 130f, 155f);

    private float MogX => Math.Clamp(W * 0.24f, 84, 140);

    /// <summary>Por dónde va el viaje, de 0 (salida) a 1 (meta).</summary>
    private float Trip => Math.Clamp(passed / (float)Goal, 0, 1);

    public override string Hint => T(bubble ? "flight2.hint_bubble" : "flight2.hint", Goal);

    public override float Left => 1 - Trip;

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        sinceFlap += dt;
        safe = Math.Max(0, safe - dt);
        traveled += Speed * dt;
        if (input.Click || input.Space)
        {
            speedY = -Flap;
            sinceFlap = 0;
            Fx.Burst(BitShape.Feather, new Vector2(MogX - 10, y - 6), 1, 30, Vg.Col(255, 255, 255), 2.6f, 60, 0.9f);
        }

        // Los globos de viento empujan; planeando se nota más.
        var push = 0f;
        foreach (var w in winds)
        {
            if (MogX > w.X && MogX < w.X + w.Wide)
                push = w.Dir * 170;
        }

        gliding = (input.Held || input.SpaceHeld) && sinceFlap > 0.24f && speedY > 0;
        speedY += (Gravity + push) * dt;
        if (gliding)
            speedY = Math.Min(speedY, Glide + (push * 0.35f));
        speedY = Math.Min(speedY, 330);
        y += speedY * dt;
        if (y < Top)
            (y, speedY) = (Top, Math.Max(0, speedY));

        Spawn();
        Move(dt);
        Weather(dt);
        if (Outcome == null && y > Floor)
            Hit(true);
    }

    private void Spawn()
    {
        if (traveled < next || made > Goal)
            return;
        var every = Speed * H.By(2.1f, 1.8f, 1.6f);
        next += every;
        made++;
        var x = W + 60;
        if (made > Goal)
        {
            gates.Add(new Gate { X = x, Mid = 165, Finish = true });
            return;
        }

        var half = Gap / 2;
        var last = gates.Count > 0 ? gates[^1].Mid : 165;
        var mid = Math.Clamp(last + H.Dice(-105, 105), 48 + half, 296 - half);
        var moves = H.Hard ? made > 4 && H.Chance(0.55) : !H.Easy && made > 10 && H.Chance(0.3);
        gates.Add(new Gate { X = x, Mid = mid, Swing = moves ? 26 : 0, Phase = H.Dice(0, 6), Seed = made });

        // Entre roca y roca, estrellas o viento.
        var between = x + (every / 2);
        if (H.Chance(0.62))
        {
            var up = H.Dice(-34, 34);
            for (var i = 0; i < 3; i++)
                stars.Add(new Star { X = between + ((i - 1) * 24), Y = Math.Clamp(mid + up + (i == 1 ? -12 : 0), 60, 286) });
        }

        if (made > 5 && made < Goal && H.Chance(H.By(0.18, 0.3, 0.4)))
            winds.Add(new Wind { X = x + 44, Wide = every - 88, Dir = mid > 165 ? -1 : 1 });
    }

    private void Move(float dt)
    {
        var step = Speed * dt;
        foreach (var w in winds)
            w.X -= step;
        winds.RemoveAll(w => w.X + w.Wide < -40);
        foreach (var s in stars)
        {
            s.X -= step;
            if (s.Taken || MathF.Abs(s.X - MogX) > 22 || MathF.Abs(s.Y - y) > 25)
                continue;
            s.Taken = true;
            starTotal++;
            Fx.Burst(BitShape.Star, new Vector2(s.X, s.Y), 5, 80, Vg.Col(255, 226, 110), 3, 120, 0.5f);
            H.Note(Math.Min(7, starCount));
            if (++starCount < 5)
                continue;
            starCount = 0;
            if (bubble)
                continue;
            bubble = true;
            Fx.Ring(new Vector2(MogX, y), 40, Vg.Col(170, 224, 255));
            Fx.Say(new Vector2(MogX + 10, y - 38), T("flight2.bubble"), Vg.Col(190, 232, 255));
            H.Sound(SoundCue.Pet);
        }

        stars.RemoveAll(s => s.Taken || s.X < -30);
        foreach (var g in gates)
        {
            g.X -= step;
            if (g.Done)
                continue;
            if (g.Finish)
            {
                if (g.X > MogX)
                    continue;
                g.Done = true;
                End(true);
                return;
            }

            var mid = MidOf(g);
            if (safe <= 0 && MathF.Abs(g.X - MogX) < 24 + Body && (y - Body < mid - (Gap / 2) || y + Body > mid + (Gap / 2)))
            {
                Hit(false);
                if (Outcome != null)
                    return;
            }

            if (g.X + 24 >= MogX - Body)
                continue;
            g.Done = true;
            passed++;
            H.Sound(SoundCue.Coin);

            // Pasar rozando tiene mérito.
            if (Math.Min(y - Body - (mid - (Gap / 2)), mid + (Gap / 2) - y - Body) < 7)
                Fx.Say(new Vector2(MogX + 26, y - 28), T("flight2.close"), Vg.Col(255, 214, 140), 1, 0.8f);
        }

        gates.RemoveAll(g => g.X < -70);
    }

    private float MidOf(Gate g) => g.Mid + (MathF.Sin((clock * 1.3f) + g.Phase) * g.Swing);

    private void Hit(bool fell)
    {
        Fx.Shake(0.4f, 6);
        if (bubble)
        {
            // La burbuja se rompe, lo devuelve al centro y da un momento para recolocarse.
            bubble = false;
            saved = true;
            safe = 1.6f;
            speedY = -Flap * (fell ? 1.35f : 0.8f);
            if (fell)
                y = Floor - 4;
            Fx.Burst(BitShape.Drop, new Vector2(MogX, y), 14, 130, Vg.Col(190, 232, 255), 3, 200, 0.7f);
            Fx.Ring(new Vector2(MogX, y), 46, Vg.Col(200, 236, 255));
            Fx.Say(new Vector2(MogX + 10, y - 38), T("flight2.saved"), Vg.Col(190, 232, 255));
            H.Sound(SoundCue.Cranky);
            return;
        }

        Fx.Burst(BitShape.Feather, new Vector2(MogX, y), 12, 120, Vg.Col(255, 255, 255), 3.4f, 90, 1.4f);
        End(false);
    }

    private void End(bool goal)
    {
        won = goal;
        ended = 0;
        var title = goal ? T("flight2.win") : T("flight2.over");
        Outcome = new GameOutcome(passed, (passed * 1.6f) + (starTotal * 0.4f), 8 + Math.Min(14, passed * 0.6f), title, T("flight2.score", passed, Goal)) { Won = goal };
        Outcome.Facts.Add(T("flight2.stars", starTotal));
        if (goal && !saved)
            Outcome.Facts.Add(T("flight2.clean"));
        if (goal)
            Fx.Party(W);
        H.Sound(goal ? SoundCue.Win : SoundCue.Lose);
        if (!goal)
            speedY = -160;
    }

    public override void After(float dt)
    {
        ended += dt;
        clock += dt;
        if (won)
        {
            traveled += Speed * dt * 0.4f;
            y += (140 - y) * Math.Min(1, dt * 3);
            foreach (var g in gates)
                g.X -= Speed * dt * Math.Max(0, 0.6f - ended);
            return;
        }

        speedY += Gravity * dt * 0.7f;
        y = Math.Min(Floor + 60, y + (speedY * dt));
    }

    private void Weather(float dt)
    {
        flash = Math.Max(0, flash - (dt * 3));
        if (Trip < 0.7f)
            return;
        nextFlash -= dt;
        if (nextFlash > 0)
            return;
        nextFlash = H.Dice(3.5f, 7);
        flash = 1;
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => Flag(v.At(new Vector2(-5, 11), 0, 0.72f), 0), $"{passed}/{Goal}"));
        parts.Add(new HudPart(v => GardenPainter.FatStar(v, 0, 0, 11, Vg.Col(255, 224, 110)), $"{starCount}/5"));
        if (bubble)
            parts.Add(new HudPart(v => GameArt.Bubble(v, 11, clock), string.Empty));
    }

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Sky(v, t);
        foreach (var w in winds)
            Gust(v, w, t);
        foreach (var g in gates)
        {
            if (g.Finish)
                Finish(v, g.X, t, back: true);
            else
                Rocks(v, g, t);
        }

        foreach (var s in stars)
        {
            var bob = MathF.Sin((t * 3) + (s.X * 0.03f)) * 2;
            v.Circle(s.X, s.Y + bob, 14, Vg.Col(255, 236, 150, 46));
            GardenPainter.FatStar(v, s.X, s.Y + bob, 8.6f, Vg.Col(196, 126, 40));
            GardenPainter.FatStar(v, s.X, s.Y + bob, 7, Vg.Col(255, 224, 104));
            v.Circle(s.X - 2, s.Y + bob - 2.4f, 1.3f, Vg.Col(255, 255, 240));
        }

        Flyer(v, t);
        foreach (var g in gates)
        {
            if (g.Finish)
                Finish(v, g.X, t, back: false);
        }

        Near(v, t);
        if (flash > 0)
            v.Rect(-GameArt.Spare, -GameArt.Spare, W + GameArt.Spare, 342, Vg.Col(236, 240, 255, (int)(90 * flash)));
    }

    /// <summary>Tres cielos (día, atardecer y tormenta) que se funden según avanza el viaje.</summary>
    private void Sky(Vg v, float t)
    {
        var k = Trip * 2;
        uint Three(uint a, uint b, uint c) => k < 1 ? Vg.Mix(a, b, k) : Vg.Mix(b, c, k - 1);
        var top = Three(Vg.Col(98, 176, 236), Vg.Col(122, 96, 176), Vg.Col(28, 32, 70));
        var mid = Three(Vg.Col(176, 222, 248), Vg.Col(246, 150, 130), Vg.Col(66, 68, 118));
        var low = Three(Vg.Col(240, 248, 250), Vg.Col(255, 216, 150), Vg.Col(112, 106, 148));
        var sp = GameArt.Spare;
        GameArt.Grad(v, -sp, -sp, W + sp, 170, top, mid);
        GameArt.Grad(v, -sp, 170, W + sp, 342, mid, low);

        // Estrellas y luna cuando anochece.
        var night = Math.Clamp((Trip - 0.55f) * 3, 0, 1);
        for (var i = 0; i < 34 && night > 0; i++)
        {
            var tw = 0.5f + (0.5f * MathF.Sin((t * 2) + (i * 1.7f)));
            v.Circle(i * 71 % 620 / 620f * W, 14 + (i * 47 % 150), 0.7f + (i % 3 * 0.35f), Vg.Col(255, 250, 226, (int)(210 * night * tw)));
        }

        // El sol baja y sale la luna.
        var sunY = 62 + (Trip * 360);
        if (sunY < 360)
        {
            var sun = Vg.Mix(Vg.Col(255, 246, 190), Vg.Col(255, 170, 110), Math.Min(1, Trip * 2));
            for (var i = 3; i > 0; i--)
                v.Circle(W * 0.76f, sunY, 24 + (i * 13), Vg.WithAlpha(sun, 0.13f));
            v.Circle(W * 0.76f, sunY, 24, sun);
            v.Circle((W * 0.76f) - 5, sunY - 5, 16, Vg.Lighten(sun, 0.35f));
        }

        if (night > 0)
        {
            var my = 96 - (night * 34);
            v.Circle(W * 0.72f, my, 34, Vg.Col(240, 236, 214, (int)(40 * night)));
            v.Circle(W * 0.72f, my, 21, Vg.Col(246, 240, 214, (int)(255 * night)));
            v.Circle((W * 0.72f) + 6, my - 4, 4, Vg.Col(222, 212, 186, (int)(220 * night)));
            v.Circle((W * 0.72f) - 7, my + 6, 3, Vg.Col(222, 212, 186, (int)(220 * night)));
        }

        // Montañas flotantes a lo lejos, a distintas velocidades.
        for (var layer = 0; layer < 2; layer++)
        {
            var shift = traveled * (0.08f + (layer * 0.1f));
            var tone = Vg.Mix(low, Three(Vg.Col(104, 156, 178), Vg.Col(150, 92, 120), Vg.Col(40, 42, 84)), 0.42f + (layer * 0.24f));
            for (var i = -1; i < 5; i++)
            {
                var gap = 190f;
                var x = (i * gap) - (shift % gap);
                var id = (int)MathF.Floor(shift / gap) + i;
                Island(v, x + 60, 196 + (layer * 34) + ((id * 37 % 40) - 20), 0.7f + (layer * 0.35f) + (MathF.Abs(id * 13 % 5) * 0.05f), tone, layer == 1, t, id);
            }
        }

        // Nubes que pasan.
        var light = Three(Vg.Col(255, 255, 255), Vg.Col(255, 222, 206), Vg.Col(116, 116, 158));
        var shade = Three(Vg.Col(206, 226, 242), Vg.Col(232, 164, 164), Vg.Col(76, 76, 122));
        for (var i = 0; i < 6; i++)
        {
            var speed = 0.16f + (i % 3 * 0.09f);
            var span = W + 160;
            var x = (((i * 149f) - (traveled * speed)) % span + span) % span - 80;
            GameArt.Cloud(v, x, 46 + (i * 61 % 150), 0.62f + (i % 3 * 0.2f), Vg.WithAlpha(light, 0.9f), Vg.WithAlpha(shade, 0.9f), 0);
        }

        // Mar de nubes abajo.
        for (var layer = 0; layer < 2; layer++)
        {
            var shift = traveled * (0.35f + (layer * 0.25f));
            var ly = 300 + (layer * 14);
            var tone = Vg.Mix(shade, light, 0.35f + (layer * 0.45f));
            for (var i = -1; i < (W / 46) + 2; i++)
            {
                var x = (i * 46) - (shift % 46);
                var id = (int)MathF.Floor(shift / 46) + i;
                v.Ellipse(x + 20, ly + 12, 36, 20 + (MathF.Abs(id * 7 % 4) * 3), tone);
            }
        }

        // Lluvia fina en la tormenta.
        var rain = Math.Clamp((Trip - 0.74f) * 5, 0, 1);
        for (var i = 0; i < 40 && rain > 0; i++)
        {
            var x = (((i * 83f) - (t * 170)) % (W + 40) + W + 40) % (W + 40) - 20;
            var ry = ((i * 57f) + (t * 430)) % 340;
            v.Line(x, ry, x - 4, ry + 11, Vg.Col(196, 210, 255, (int)(110 * rain)), 1.1f);
        }
    }

    private static void Island(Vg v, float x, float y, float k, uint col, bool trees, float t, int id)
    {
        var i = v.At(new Vector2(x, y + (MathF.Sin((t * 0.5f) + id) * 3)), 0, k);
        i.Fan(new Vector2(0, 4), new Vector2[] { new(-52, 0), new(-30, -7), new(4, -9), new(34, -6), new(54, 0), new(36, 12), new(20, 30), new(4, 48), new(-12, 34), new(-34, 16) }, col);
        i.Fan(new Vector2(-6, 6), new Vector2[] { new(-46, 1), new(-6, -2), new(10, 14), new(-2, 38), new(-14, 28), new(-32, 14) }, Vg.Lighten(col, 0.12f));
        if (!trees)
            return;
        var leaf = Vg.Darken(col, 0.12f);
        foreach (var (tx, h) in new[] { (-26f, 22f), (-10f, 30f), (22f, 24f) })
        {
            i.Rect(tx - 1.6f, -8 - (h * 0.4f), tx + 1.6f, -4, leaf);
            i.Tri(tx - 9, -10, tx + 9, -10, tx, -8 - h, leaf);
        }
    }

    /// <summary>Roca de arriba y de abajo, con vetas, musgo y cristales; las que se mueven llevan una runa que brilla.</summary>
    private void Rocks(Vg v, Gate g, float t)
    {
        var mid = MidOf(g);
        var dusk = Trip;
        var stone = Vg.Mix(Vg.Col(150, 138, 164), Vg.Col(96, 88, 132), dusk);
        var gem = (g.Seed % 3) switch { 0 => Vg.Col(120, 214, 236), 1 => Vg.Col(238, 146, 206), _ => Vg.Col(176, 154, 246) };
        foreach (var up in new[] { true, false })
        {
            var edge = up ? mid - (Gap / 2) : mid + (Gap / 2);
            var end = up ? -GameArt.Spare : 344f;
            var d = up ? -1 : 1;
            var line = Vg.Darken(stone, 0.6f);
            float Wide(int i) => 20 + (((g.Seed * 7) + (i * 5) + (up ? 3 : 0)) % 7);
            var rows = (int)(MathF.Abs(end - edge) / 26) + 2;
            var pts = new List<Vector2> { new(g.X, edge) };
            for (var i = 0; i < rows; i++)
                pts.Add(new Vector2(g.X + (i == 0 ? 19 : Wide(i)), edge + (d * ((i * 26) + 7))));
            for (var i = rows - 1; i >= 0; i--)
                pts.Add(new Vector2(g.X - (i == 0 ? 19 : Wide(i + 9)), edge + (d * ((i * 26) + 7))));
            v.Fan(new Vector2(g.X, edge + (d * 40)), pts.ToArray(), Vg.Darken(stone, 0.12f), line, 2);

            // Cara iluminada, grietas y vetas.
            for (var i = 0; i < rows - 1; i++)
            {
                var (y0, y1) = (edge + (d * ((i * 26) + 9)), edge + (d * ((i * 26) + 33)));
                var (a, b) = (Wide(i + 9) - 3, Wide(i + 10) - 3);
                if (i == 0)
                    a = 15;
                v.Poly(new Vector2[] { new(g.X - a, y0), new(g.X + 4, y0), new(g.X + 1, y1), new(g.X - b, y1) }, Vg.Lighten(stone, 0.1f + (i % 2 * 0.06f)));
                v.Line(g.X - a + 1, y0, g.X + 16, y0 + (d * 5), Vg.WithAlpha(line, 0.5f), 1.2f);
                v.Curve(g.X + 7, y0 + (d * 4), g.X + 13, y0 + (d * 12), g.X + 6, y0 + (d * 20), Vg.WithAlpha(line, 0.4f), 1.1f);
            }

            // Cristales en la punta.
            foreach (var (cx, h, w) in new[] { (-10f, 12f, 4f), (0f, 17f, 5f), (10f, 11f, 4f) })
            {
                var at = new Vector2(g.X + cx, edge + (d * 6));
                v.Poly(new Vector2[] { at + new Vector2(-w, 0), at + new Vector2(-w * 0.8f, -d * h * 0.5f), at + new Vector2(0, -d * h * 0.42f), at + new Vector2(w * 0.8f, -d * h * 0.5f), at + new Vector2(w, 0) }, gem, Vg.Darken(gem, 0.5f), 1.2f);
                v.Line(at.X - (w * 0.3f), at.Y - (d * 1), at.X - (w * 0.3f), at.Y - (d * h * 0.42f), Vg.Lighten(gem, 0.6f), 1.2f);
            }

            // Musgo que cuelga o que crece.
            var moss = Vg.Mix(Vg.Col(120, 176, 104), Vg.Col(74, 108, 112), dusk);
            for (var i = -2; i <= 2; i++)
            {
                var mx = g.X + (i * 8);
                var hang = up ? 9 + (MathF.Abs(i * 5 + g.Seed) % 6) : 5;
                v.Ellipse(mx, edge + (d * 10), 6, 4, moss, Vg.Darken(moss, 0.4f), 1);
                if (up)
                    v.Curve(mx, edge - 8, mx + (MathF.Sin((t * 2) + i) * 2), edge - 8 + (hang * 0.6f), mx + (MathF.Sin((t * 2) + i) * 3), edge - 10 + hang, moss, 1.8f);
            }

            if (g.Swing > 0)
            {
                var glow = 0.55f + (0.45f * MathF.Sin(t * 4));
                var ry = edge + (d * 36);
                v.Circle(g.X, ry, 11, Vg.WithAlpha(gem, 0.3f * glow));
                v.Arc(g.X, ry, 6, 6, 0, MathF.Tau, Vg.WithAlpha(Vg.Lighten(gem, 0.4f), glow), 1.8f);
                v.Line(g.X, ry - 9, g.X, ry + 9, Vg.WithAlpha(Vg.Lighten(gem, 0.4f), glow), 1.6f);
            }
        }
    }

    /// <summary>La corriente: cintas de aire que suben o bajan, con flechitas.</summary>
    private static void Gust(Vg v, Wind w, float t)
    {
        var col = w.Dir < 0 ? Vg.Col(200, 246, 255) : Vg.Col(255, 226, 206);
        v.Rect(w.X, -GameArt.Spare, w.X + w.Wide, 342, Vg.WithAlpha(col, 0.13f));
        var n = Math.Max(2, (int)(w.Wide / 26));
        for (var i = 0; i < n; i++)
        {
            var x = w.X + ((i + 0.5f) * w.Wide / n);
            var run = ((t * 120) + (i * 77)) % 380;
            var y = w.Dir < 0 ? 350 - run : run - 20;
            var a = Vg.WithAlpha(col, 0.75f);
            v.Curve(x, y + (w.Dir * -34), x + 6, y + (w.Dir * -18), x, y, a, 2);
            v.Line(x, y, x - 5, y - (w.Dir * 7), a, 2);
            v.Line(x, y, x + 5, y - (w.Dir * 7), a, 2);
        }
    }

    private void Flyer(Vg v, float t)
    {
        // Parpadea mientras no le pueden dar.
        if (safe > 0 && (int)(safe * 12) % 2 == 0)
            return;
        var p = MogPose.Neutral;
        var up = Math.Clamp(-speedY / Flap, -1.2f, 1);
        p.LookX = 0.8f;
        p.Tilt = -up * 0.22f;
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        if (Outcome != null && !won)
        {
            p.Eyes = Eyes.Dizzy;
            p.Mouth = Mouth.Wavy;
            p.Tilt = ended * 5;
            p.HandL = new Vector2(-28, -50);
            p.HandR = new Vector2(28, -50);
        }
        else if (Outcome != null)
        {
            p = GameArt.Cheer(t);
            p.Jump = 0;
        }
        else if (gliding)
        {
            // Planea con los brazos en cruz y las alas quietas.
            p.HandL = new Vector2(-34, -40 + (MathF.Sin(t * 9) * 2));
            p.HandR = new Vector2(34, -40 - (MathF.Sin(t * 9) * 2));
            p.Wing = -0.55f + (MathF.Sin(t * 14) * 0.08f);
            p.Eyes = Eyes.Happy;
            p.Tilt = 0.1f;
        }
        else
        {
            var beat = Math.Clamp(1 - (sinceFlap / 0.26f), 0, 1);
            p.Wing = (beat * 1.1f) + (MathF.Sin(t * 16) * 0.2f);
            p.HandL = new Vector2(-24, -30 - (beat * 14));
            p.HandR = new Vector2(24, -30 - (beat * 14));
            p.Mouth = beat > 0.3f ? Mouth.Open : Mouth.Smile;
            p.Squash = -beat * 0.05f;
        }

        p.FootL = new Vector2(-5, 3 + (MathF.Sin(t * 10) * 2));
        p.FootR = new Vector2(-5, 3 - (MathF.Sin(t * 10) * 2));
        var k = 0.5f;
        GameArt.Mog(v, MogX, y + (42 * k), k, H.Look, p, t, shadow: false);
        if (bubble)
            GameArt.Bubble(v.At(new Vector2(MogX, y - 3)), 31, t);
    }

    /// <summary>Nubes rápidas por delante, para dar velocidad.</summary>
    private void Near(Vg v, float t)
    {
        var col = Vg.Mix(Vg.Col(255, 255, 255), Vg.Col(120, 118, 160), Trip);
        for (var i = 0; i < 3; i++)
        {
            var span = W + 260;
            var x = (((i * 260f) - (traveled * 1.5f)) % span + span) % span - 130;
            v.Ellipse(x, 336, 90, 17, Vg.WithAlpha(col, 0.55f));
            v.Ellipse(x + 46, 330, 46, 15, Vg.WithAlpha(col, 0.5f));
        }
    }

    private void Finish(Vg v, float x, float t, bool back)
    {
        var post = Vg.Col(226, 186, 110);
        var side = back ? -1 : 1;
        var px = x + (side * 16);
        Craft.Wood(v, px - 4, 60, px + 4, 340, post, 2, true, 1.6f);
        v.Circle(px, 56, 8, Craft.Gold, MogPainter.Line, 1.6f);
        v.Circle(px - 2.4f, 53.4f, 2.4f, Vg.Col(255, 250, 220));
        if (back)
            return;

        // Pancarta de cuadros con pompón.
        for (var i = 0; i < 4; i++)
        {
            for (var j = 0; j < 2; j++)
                v.Rect(x - 16 + (i * 8), 70 + (j * 9), x - 8 + (i * 8), 79 + (j * 9), (i + j) % 2 == 0 ? Vg.Col(250, 246, 236) : Vg.Col(70, 58, 78));
        }

        v.Outline(new Vector2[] { new(x - 16, 70), new(x + 16, 70), new(x + 16, 88), new(x - 16, 88) }, MogPainter.Line, 1.6f);
        MogPainter.DrawPom(v, PomShape.Round, Vg.Col(232, 78, 92), new Vector2(x, 98 + (MathF.Sin(t * 3) * 1.6f)), 9, MogPainter.Line, t);
    }

    private static void Flag(Vg v, float t)
    {
        v.Line(0, 0, 0, -30, MogPainter.Line, 4);
        v.Line(0, 0, 0, -30, Vg.Col(232, 198, 130), 2);
        v.Poly(new Vector2[] { new(1, -30), new(20, -24), new(1, -16) }, Vg.Col(232, 78, 92), MogPainter.Line, 1.4f);
    }
}
