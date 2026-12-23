using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Constelaciones: el telescopio va con el ratón y solo dentro del cristal se ven bien las estrellas. En la carta está el dibujo;
/// hay que encontrarlo en el cielo y unirlo por orden, desde la que parpadea. Las tres que salen quedan apuntadas en el atlas.
/// </summary>
internal sealed class StarsGame : SoloGame
{
    public const int Figures = 3;

    private const float Eye = 52;

    private readonly List<Dot> dots = new();
    private readonly List<SkyFigure> list = new();
    private readonly float total;
    private SkyFigure figure = SkyCatalog.All[0];
    private Vector2 lens;
    private Vector2 centre;
    private float turn;
    private float scale;
    private float clock;
    private float time;
    private float idle;
    private float show;
    private float miss;
    private int linked;
    private int index;
    private int points;
    private int wrong;
    private int wrongNow;
    private int perfect;

    public StarsGame(GameHost host)
        : base(host)
    {
        total = host.By(95f, 85f, 80f);
        lens = new Vector2(W * 0.5f, 170);

        // Primero las que faltan en el atlas; en fácil, solo las seis sencillas (y si ya están, cualquiera de ellas).
        var pool = host.Easy ? SkyCatalog.All.Take(6) : host.Hard ? SkyCatalog.All.Skip(3) : SkyCatalog.All;
        list.AddRange(pool.OrderBy(f => host.Sky.Contains(f.Id) ? 1 : 0).ThenBy(_ => host.Rng.Next()).Take(Figures));
        Next();
    }

    private readonly record struct Dot(Vector2 At, int Step, float Size, int Seed);

    /// <summary>Las constelaciones completadas, para el atlas.</summary>
    public List<string> Found { get; } = new();

    public override float Left => 1 - Math.Clamp(time / total, 0, 1);

    public override string Hint => show > 0 ? string.Empty : linked == 0 ? T("stars.hint_first") : T("stars.hint");

    /// <summary>Lo que ve un jugador, para las pruebas: la estrella que toca, dónde está la lente y si se está enseñando una.</summary>
    public (Vector2 Next, Vector2 Lens, bool Wait, Vector2 Decoy) Look => (
        dots.FirstOrDefault(d => d.Step == Want).At,
        lens,
        show > 0,
        dots.Where(d => d.Step < 0).Select(d => d.At).FirstOrDefault());

    /// <summary>La que hay que tocar ahora. En las cerradas se acaba volviendo a la primera.</summary>
    private int Want => linked % figure.Stars.Length;

    private int Links => figure.Closed ? figure.Stars.Length + 1 : figure.Stars.Length;

    private float Low => H.Low - 34;

    // ---------------- Reglas ----------------

    private void Next()
    {
        figure = list[index];
        linked = 0;
        wrongNow = 0;
        idle = 0;
        dots.Clear();
        scale = H.By(1.9f, 1.75f, 1.6f);
        turn = H.By(0f, 0.32f, 0.75f) * H.Dice(-1, 1);
        var half = new Vector2(50, 40) * scale;
        var (s, c) = MathF.SinCos(MathF.Abs(turn));
        var box = new Vector2((half.X * c) + (half.Y * s) + 14, (half.X * s) + (half.Y * c) + 12);
        var (y0, y1) = (H.Top + box.Y, Low - box.Y);

        // La carta ocupa la esquina de abajo a la izquierda: el dibujo cae en el resto.
        var x0 = Math.Min(W - box.X - 6, box.X + 118);
        centre = new Vector2(H.Dice(x0, Math.Max(x0, W - box.X - 6)), y0 >= y1 ? (H.Top + Low) / 2 : H.Dice(y0, y1));
        for (var i = 0; i < figure.Stars.Length; i++)
            dots.Add(new Dot(Place(i), i, 1, i * 7));
        var want = H.By(16, 26, 38);
        for (var tries = 0; tries < 500 && want > 0; tries++)
        {
            var at = new Vector2(H.Dice(10, W - 10), H.Dice(H.Top + 8, Low));
            if (OnChart(at) || dots.Any(d => Vector2.Distance(d.At, at) < (d.Step >= 0 ? 24 : 17)))
                continue;
            dots.Add(new Dot(at, -1, H.Dice(0.6f, 0.95f), H.Rng.Next(99)));
            want--;
        }
    }

    private Vector2 Place(int i)
    {
        var p = (figure.Stars[i] - new Vector2(50, 40)) * scale;
        var (s, c) = MathF.SinCos(turn);
        return centre + new Vector2((p.X * c) - (p.Y * s), (p.X * s) + (p.Y * c));
    }

    private bool OnChart(Vector2 p) => p.X < 116 && p.Y > Low - 78;

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        miss = Math.Max(0, miss - dt);
        if (input.Inside)
            lens += (new Vector2(Math.Clamp(input.Mouse.X, 0, W), Math.Clamp(input.Mouse.Y, 0, 330)) - lens) * (1 - MathF.Exp(-dt * 18));
        if (show > 0)
        {
            show -= dt;
            if (show > 0)
                return;
            index++;
            if (index >= list.Count)
                End();
            else
                Next();
            return;
        }

        time += dt;
        idle += dt;
        if (time >= total)
        {
            End();
            return;
        }

        if (!input.Click)
            return;
        var mouse = input.Mouse;
        var hit = dots.OrderBy(d => Vector2.Distance(d.At, mouse)).First();
        if (Vector2.Distance(hit.At, input.Mouse) > 15 || OnChart(input.Mouse))
            return;
        if (hit.Step == Want)
            Link(hit.At);
        else if (hit.Step < 0 || hit.Step > Want || linked >= figure.Stars.Length)
            Wrong(hit.At);
    }

    private void Link(Vector2 at)
    {
        linked++;
        idle = 0;
        H.Note(linked % 9);
        Fx.Burst(BitShape.Star, at, 7, 90, Vg.Col(255, 240, 170), 3, 40, 0.7f);
        Fx.Ring(at, 20, Vg.Col(255, 244, 190));
        if (linked < Links)
            return;

        // Completa: brilla entera y se apunta.
        show = 2.6f;
        var clean = wrongNow == 0;
        var worth = 8 + (clean ? 3 : 0) + (figure.Stars.Length > 7 ? 2 : 0);
        points += worth;
        perfect += clean ? 1 : 0;
        Found.Add(figure.Id);
        Fx.Say(centre + new Vector2(0, -20), T(figure.NameKey) + " +" + worth, Vg.Col(255, 240, 160), 1.4f, 2.2f);
        H.Sound(SoundCue.Celebrate);
        foreach (var d in dots.Where(d => d.Step >= 0))
            Fx.Burst(BitShape.Star, d.At, 4, 70, Vg.Col(255, 230, 140), 3, 30, 1);
    }

    private void Wrong(Vector2 at)
    {
        wrong++;
        wrongNow++;
        miss = 0.5f;
        time += 3;
        Fx.Say(at + new Vector2(0, -14), T("stars.wrong"), Vg.Col(255, 178, 170), 1.05f, 0.9f);
        Fx.Shake(0.12f, 2);
        H.Sound(SoundCue.Cranky);
    }

    private void End()
    {
        var all = Found.Count == Figures;
        points += all ? (int)((total - time) / H.By(10f, 7f, 5f)) : 0;
        points += show <= 0 && !all ? linked / 3 : 0;
        Outcome = new GameOutcome(points, GameStars.Pay(points * 1.1f, 44, 0.1f), 8 + (Found.Count * 3), T(all ? "stars.end" : Found.Count > 0 ? "stars.some" : "stars.none"), T("stars.score", points)) { Won = Found.Count > 0 };
        foreach (var f in list.Where(f => Found.Contains(f.Id)))
            Outcome.Facts.Add(T(f.NameKey));
        if (perfect > 0)
            Outcome.Facts.Add(T("stars.facts", perfect));
        if (all)
            Fx.Party(W, 50);
    }

    public override void After(float dt) => clock += dt;

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => GardenPainter.FatStar(v, 0, 0, 11, Vg.Col(255, 220, 100)), points.ToString()));
        parts.Add(new HudPart(v => GameArt.Lens(v.At(new Vector2(-2, -2), 0, 0.9f)), $"{Math.Min(Figures, Found.Count + (Outcome == null && show <= 0 ? 1 : 0))}/{Figures}"));
    }

    // ---------------- Dibujo ----------------

    /// <summary>El cielo de noche: la vía láctea, las estrellitas de lejos, el perfil de la colina y el pueblo.</summary>
    private static void Night(Vg v, float w, float t, float low)
    {
        GameArt.Grad(v, -12, -20, w + 12, 200, Vg.Col(18, 22, 62), Vg.Col(44, 48, 110));
        GameArt.Grad(v, -12, 200, w + 12, 350, Vg.Col(44, 48, 110), Vg.Col(120, 90, 150));
        for (var i = 0; i < 9; i++)
        {
            var k = i / 8f;
            var x = w * k;
            var y = 236 - (k * 190) + (MathF.Sin(k * 7) * 16);
            v.Soft(x, y, 74, 42, i % 2 == 0 ? Vg.Col(150, 140, 230) : Vg.Col(120, 170, 240), 0.32f, 0.02f);
        }

        for (var i = 0; i < 120; i++)
        {
            var x = ScenePainter.Rnd(i, 41) * w;
            var y = ScenePainter.Rnd(i, 42) * low;
            v.Circle(x, y, 0.5f + (ScenePainter.Rnd(i, 43) * 0.7f), Vg.Col(210, 220, 255, 60 + (int)(70 * MathF.Abs(MathF.Sin((t * (0.6f + ScenePainter.Rnd(i, 44))) + i)))));
        }

        // De vez en cuando, una fugaz.
        var q = (t % 7) / 0.9f;
        if (q < 1)
        {
            var n = (int)(t / 7);
            var at = new Vector2(w * (0.2f + (ScenePainter.Rnd(n, 45) * 0.7f)), 40 + (ScenePainter.Rnd(n, 46) * 70)) + (new Vector2(-120, 60) * q);
            v.Line(at.X, at.Y, at.X + 34, at.Y - 17, Vg.Col(255, 250, 220, (int)(210 * MathF.Sin(q * MathF.PI))), 2);
            v.Star(at.X, at.Y, 4, Vg.Col(255, 252, 230, (int)(255 * MathF.Sin(q * MathF.PI))), t * 5);
        }

        GameArt.Ground(v, w, x => low + 14 + (MathF.Sin(x * 0.016f) * 7), 350, Vg.Col(58, 64, 116), Vg.Col(84, 92, 150), 1.4f);
        for (var i = 0; i < 10; i++)
        {
            var x = (i * w / 9.4f) + (ScenePainter.Rnd(i, 47) * 14);
            var y = low + 16 + (MathF.Sin(x * 0.016f) * 7);
            if (i % 3 == 1)
            {
                Craft.Round(v, x - 8, y - 9, x + 8, y + 4, 1, Vg.Col(76, 74, 126), Vg.Col(34, 36, 76), 1.1f);
                v.Tri(x - 11, y - 8, x + 11, y - 8, x, y - 18, Vg.Col(58, 54, 106), Vg.Col(34, 36, 76), 1.1f);
                v.Rect(x - 3, y - 6, x + 3, y, Vg.Col(255, 220, 130));
                v.Soft(x, y - 3, 14, 12, Vg.Col(255, 214, 130), 0.5f, 0.05f);
            }
            else
            {
                v.Tri(x - 8, y + 4, x + 8, y + 4, x, y - 22, Vg.Col(38, 48, 94));
                v.Tri(x - 6, y - 8, x + 6, y - 8, x, y - 28, Vg.Col(38, 48, 94));
            }
        }

        GameArt.Ground(v, w, x => low + 26 + (MathF.Sin((x * 0.021f) + 2) * 5), 350, Vg.Col(40, 52, 88), Vg.Col(66, 84, 128), 1.6f);
    }

    private void DotAt(Vg v, in Dot d, float t)
    {
        var near = Math.Clamp(1 - ((Vector2.Distance(d.At, lens) - Eye + 12) / 14), 0, 1);
        if (show > 0 && d.Step >= 0)
            near = 1;
        var twinkle = 1 + (0.18f * MathF.Sin((t * 3) + d.Seed));

        // Fuera del cristal son todas iguales. Dentro, las del dibujo tiran a doradas (en difícil, no).
        var gold = d.Step >= 0 && !H.Hard;
        var col = gold ? Vg.Col(255, 232, 150) : H.Hard && d.Step >= 0 ? Vg.Col(226, 232, 255) : Vg.Col(190, 210, 255);
        var r = (2.2f + (near * 3.6f * d.Size)) * twinkle;
        if (near > 0.05f)
            v.Soft(d.At.X, d.At.Y, 13, 13, col, 0.6f * near, 0.05f);
        v.Star(d.At.X, d.At.Y, r, Vg.WithAlpha(Vg.Mix(Vg.Col(170, 184, 236), Vg.Lighten(col, 0.3f), near), 0.5f + (near * 0.5f)), d.Seed);
    }

    public override void Draw(Vg v, float t)
    {
        Night(v, W, t, H.Low - 36);

        // Lo que ya está unido.
        var line = Vg.Col(255, 236, 160);
        var links = Math.Min(linked, Links) - 1;
        for (var i = 0; i < links; i++)
        {
            var (a, b) = (Place(i), Place((i + 1) % figure.Stars.Length));
            v.Line(a.X, a.Y, b.X, b.Y, Vg.WithAlpha(line, 0.3f), 7);
            v.Line(a.X, a.Y, b.X, b.Y, line, 2.2f);
        }

        foreach (var d in dots)
            DotAt(v, d, t);
        for (var i = 0; i < Math.Min(linked, figure.Stars.Length); i++)
        {
            var p = Place(i);
            v.Arc(p.X, p.Y, 9, 9, 0, MathF.Tau, line, 1.8f);
        }

        // La primera parpadea siempre; las demás, si tardas.
        if (show <= 0 && Outcome == null && (linked == 0 || idle > H.By(4f, 7f, 11f)))
        {
            var p = Place(Want);
            var k = (t * 1.2f) % 1;
            v.Arc(p.X, p.Y, 8 + (k * 14), 8 + (k * 14), 0, MathF.Tau, Vg.Col(255, 240, 160, (int)(230 * (1 - k))), 2.2f);
        }

        if (show > 0)
            v.Soft(centre.X, centre.Y, 120 * scale / 1.8f, 90 * scale / 1.8f, Vg.Col(255, 226, 140), 0.35f, 0.02f);
        if (H.Hard)
        {
            for (var i = 0; i < 3; i++)
                GameArt.Cloud(v, ((((i * W * 0.42f) + (t * 13)) % (W + 160)) + W + 160) % (W + 160) - 80, H.Top + 56 + (i * 62), 1.5f, Vg.Col(96, 98, 158, 236), Vg.Col(70, 72, 132, 236), Vg.Col(50, 52, 104, 236));
        }

        Glass(v, t);
        Chart(v, t);
    }

    /// <summary>El cristal del telescopio: un aro de latón con su brillo.</summary>
    private void Glass(Vg v, float t)
    {
        var m = v.At(lens);
        m.Soft(0, 0, Eye, Eye, Vg.Col(150, 180, 255), 0.22f, 0.5f);
        m.Arc(0, 0, Eye, Eye, 0, MathF.Tau, Craft.L, 7.6f);
        m.Arc(0, 0, Eye, Eye, 0, MathF.Tau, miss > 0 ? Vg.Col(240, 110, 104) : Craft.Gold, 4.6f);
        m.Arc(0, 0, Eye + 0.6f, Eye + 0.6f, 3.5f, 4.7f, Vg.Col(255, 246, 206), 1.8f);
        m.Arc(0, 0, Eye - 9, Eye - 9, 3.6f, 4.3f, Vg.Col(255, 255, 255, 110), 3);
        for (var i = 0; i < 8; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 8) + 0.39f);
            Craft.Knob(m, c * Eye, s * Eye, 2.4f, Vg.Col(196, 142, 66));
        }

        m.Line(-5, 0, 5, 0, Vg.Col(255, 255, 255, 90), 1);
        m.Line(0, -5, 0, 5, Vg.Col(255, 255, 255, 90), 1);
    }

    /// <summary>La carta de la esquina: el dibujo entero y por dónde se va.</summary>
    private void Chart(Vg v, float t)
    {
        var m = v.At(new Vector2(58, Low - 30), -0.03f);
        Craft.Round(m, -53, -43, 53, 43, 3, Vg.Col(250, 236, 200), Craft.L, 2);
        Craft.Round(m, -48, -38, 48, 38, 2, Vg.Col(62, 74, 136), Vg.Col(196, 160, 104), 1.6f);
        var n = figure.Stars.Length;
        const float k = 0.8f;
        Vector2 At(int i) => (figure.Stars[i % n] - new Vector2(50, 40)) * k;
        for (var i = 0; i < (figure.Closed ? n : n - 1); i++)
        {
            var (a, b) = (At(i), At(i + 1));
            m.Line(a.X, a.Y, b.X, b.Y, i < linked - 1 ? Vg.Col(255, 232, 140) : Vg.Col(170, 186, 236, 170), i < linked - 1 ? 2.2f : 1.5f);
        }

        for (var i = 0; i < n; i++)
        {
            var p = At(i);
            var now = i == Want && show <= 0;
            if (now)
                m.Arc(p.X, p.Y, 6 + MathF.Sin(t * 6), 6 + MathF.Sin(t * 6), 0, MathF.Tau, Vg.Col(255, 206, 110), 1.8f);
            m.Star(p.X, p.Y, now ? 5 : 3.8f, i < linked ? Vg.Col(255, 236, 150) : Craft.White, i);
        }

        foreach (var (x, y) in new[] { (-50f, -40f), (50f, -40f), (-50f, 40f), (50f, 40f) })
            m.Circle(x, y, 2.6f, Vg.Col(226, 96, 96), Craft.L, 1.1f);
    }

    // ---------------- La portada ----------------

    public static void Banner(Vg v, float w, MogLook look, bool lit, float t)
    {
        Night(v.At(Vector2.Zero, 0, 0.5f), w * 2, t, 152);
        var f = SkyCatalog.Get("moogle")!;
        ClubPainter.Figure(v.At(new Vector2(w * 0.66f, 40), 0, 0.7f), f, lit ? 1 : 0.35f + (0.65f * MathF.Abs(MathF.Sin(t * 0.4f))), Vg.Col(255, 232, 150), t);

        // El telescopio y tu moogle asomado.
        var m = v.At(new Vector2(w * 0.3f, 97));
        foreach (var x in new[] { -13f, 0f, 13f })
        {
            m.Line(0, -26, x, 0, Craft.L, 4.6f);
            m.Line(0, -26, x, 0, Craft.Oak, 2.6f);
        }

        var tube = m.At(new Vector2(0, -28), -0.62f);
        Craft.Round(tube, -20, -6, 18, 6, 2, Vg.Col(84, 116, 196), Craft.L, 1.8f);
        Craft.Round(tube, 14, -8, 32, 8, 2, Craft.Gold, Craft.L, 1.8f);
        Craft.Round(tube, -28, -4, -18, 4, 1.6f, Craft.Gold, Craft.L, 1.6f);
        tube.Line(-16, -3, 12, -3, Vg.Col(190, 210, 255, 190), 1.8f);
        var p = lit ? GameArt.Cheer(t) : GameArt.Idle(t);
        p.LookX = 0.6f;
        p.LookY = -0.8f;
        GameArt.Mog(v, w * 0.12f, 98, 0.52f, look, p, t);
    }
}
