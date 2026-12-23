using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// La forma de andar de un moogle. Se le dice cada fotograma a qué velocidad va y lleva el paso: el pie que pisa se queda
/// quieto en el suelo mientras el cuerpo avanza, el otro pasa por el aire, y el cuerpo, los brazos, la cabeza y el pompón
/// acompañan. Despacio anda; deprisa, trota con un saltito. Arranca, para y se vuelve poco a poco.
/// </summary>
public sealed class Gait
{
    /// <summary>Tamaño del cuerpo (los pequeños dan más pasos para ir igual de rápido).</summary>
    public float Size { get; set; } = 1;

    /// <summary>En este fotograma ha apoyado un pie.</summary>
    public bool Landed { get; private set; }

    /// <summary>De 0 (anda) a 1 (corre).</summary>
    public float Run => Smooth((pace - 80) / 70);

    private float phase;
    private float amount;
    private float pace;
    private float yaw;
    private float side = 1;
    private Vector2 heading;

    /// <summary><paramref name="speed"/>: lo que avanza por segundo, en las medidas del moogle adulto (Y hacia abajo).</summary>
    public void Update(float dt, Vector2 speed)
    {
        Landed = false;
        dt = Math.Clamp(dt, 0, 0.1f);
        var v = speed / Math.Max(0.3f, Size);
        var fast = v.Length();
        var moving = fast > 2;
        if (moving)
        {
            var dir = v / fast;
            if (amount < 0.02f)
            {
                // Arranca con el pie de detrás ya despegando.
                (pace, heading) = (fast, dir);
                phase = dir.X < 0 ? 0.5f : 0;
            }

            pace += (fast - pace) * Ease(dt, 10);
            heading += (dir - heading) * Ease(dt, 12);
            if (MathF.Abs(dir.X) > 0.3f)
                side = MathF.Sign(dir.X);
        }

        amount = Math.Clamp(amount + (moving ? dt * 8 : -dt * 5.5f), 0, 1);
        if (amount > 0)
        {
            var before = MathF.Floor(phase * 2);
            phase += Cadence * dt * (moving ? 1 : amount);
            Landed = moving && MathF.Floor(phase * 2) > before;
            if (phase >= 1)
                phase -= MathF.Floor(phase);
        }

        // De lado va de tres cuartos; al alejarse también, y mira hacia arriba.
        var up = Math.Clamp((-heading.Y - 0.5f) * 2, 0, 1);
        var want = !moving ? 0 : Lerp(Math.Clamp(heading.X, -1, 1) * 0.075f, side * 0.085f, up);
        yaw += (want - yaw) * Ease(dt, 11);
        if (!moving && MathF.Abs(yaw) < 0.002f)
            yaw = 0;
    }

    /// <summary>Se queda parado ya (le han mandado hacer otra cosa).</summary>
    public void Stop() => (amount, yaw, Landed) = (0, 0, false);

    /// <summary>Vueltas de piernas por segundo.</summary>
    private float Cadence => Math.Clamp(0.95f + (pace * 0.018f), 1, 3.4f);

    /// <summary>La postura de andar, partiendo de cómo estaría de pie (<paramref name="still"/>: de ahí salen los ojos y la boca).</summary>
    public MogPose Pose(MogPose still, PetData pet)
    {
        if (amount <= 0)
        {
            still.Spin += yaw;
            return still;
        }

        var run = Run;
        var duty = Lerp(0.6f, 0.38f, run);

        // A toda carrera el pie pisa menos rato, para que no patine.
        if (pace > 0)
            duty = Math.Min(duty, Math.Max(0.2f, 27 * Cadence / pace));
        var reach = Math.Min(pace / Cadence * duty / 2, Lerp(9, 12.5f, run));
        var full = Math.Min(1, reach / 6);
        var (x, y) = (heading.X, heading.Y);
        var flank = Math.Min(1, MathF.Abs(x));
        var u = phase;
        var lift = Lerp(4.2f, 8, run) * (0.5f + (0.5f * full));

        Vector2 Foot(float at, int s)
        {
            at -= MathF.Floor(at);
            float along, up;
            if (at < duty)
            {
                (along, up) = (1 - (2 * at / duty), 0);
            }
            else
            {
                var k = (at - duty) / (1 - duty);
                (along, up) = ((2 * Smooth(k)) - 1, MathF.Sin(MathF.Pow(k, 0.8f) * MathF.PI));
            }

            // De lado, los pies se juntan y el de detrás queda un poco más lejos.
            var far = s * x > 0 ? -1.4f : 0.9f;
            return new Vector2((x * along * reach) - (s * 2.8f * flank), (along * reach * y * 0.4f) + (far * flank) - (up * lift));
        }

        var p = still;
        p.FootL = Foot(u, -1);
        p.FootR = Foot(u + 0.5f, 1);

        // El cuerpo: andando sube al pasar por encima del pie; corriendo, sube mientras no pisa ninguno.
        var stroll = MathF.Cos(4 * MathF.PI * (u - (duty / 2)));
        var hop = MathF.Cos(4 * MathF.PI * (u - ((duty + 0.5f) / 2)));
        p.Dip = -Lerp(stroll * 1.5f * full, 1.4f + (hop * 2.8f), run);
        p.Squash = -Lerp(stroll * 0.014f * full, hop * 0.034f, run);
        p.Jump = p.Bob = p.X = 0;

        // Se inclina hacia donde va y se balancea hacia el pie que pisa.
        var onLeft = MathF.Cos(MathF.Tau * (u - (duty / 2)));
        var lean = x * Lerp(0.04f, 0.115f, run);
        var roll = -onLeft * full * Lerp(0.06f, 0.05f, run) * (1 - (0.55f * flank));
        p.Tilt = lean + roll;
        p.HeadTilt = (-lean * 0.45f) - (roll * 0.75f);
        p.HeadX = x * Lerp(1, 2, run);
        p.HeadY = Lerp(MathF.Cos((4 * MathF.PI * (u - (duty / 2))) - 1) * 0.7f * full, MathF.Cos((4 * MathF.PI * (u - ((duty + 0.5f) / 2))) - 1.1f) * 1.5f, run);
        p.LookX = x * 0.6f;
        p.LookY = y * (y < 0 ? 0.75f : 0.35f);

        // Cada brazo va al contrario que su pie.
        var swing = MathF.Cos(MathF.Tau * u) * full;
        var arm = Lerp(4.5f, 8.5f, run);
        // Hacia dentro va menos, para no sacar el codo por el otro lado.
        var sway = x * swing * arm * (x * swing < 0 ? 0.6f : 1);
        var high = Lerp(22, 25.5f, run);
        var rise = Lerp(1.4f, 3.6f, run);
        p.HandL = new Vector2(-20.5f - sway + (flank * 1.4f), -high + (swing * rise * (1 + (y * 0.6f))));
        p.HandR = new Vector2(20.5f + sway - (flank * 1.4f), -high - (swing * rise * (1 + (y * 0.6f))));
        p.ReachL = p.ReachR = 1;

        // Las alas y el pompón van un poco por detrás.
        p.Wing = (MathF.Sin((4 * MathF.PI * u) - 0.6f) * Lerp(0.08f, 0.17f, run)) + (run * 0.08f);
        p.Sway = (-x * Lerp(0.16f, 0.36f, run)) + (MathF.Sin((MathF.Tau * u) - 1.2f) * Lerp(0.09f, 0.05f, run)) + (MathF.Sin((4 * MathF.PI * u) - 1.4f) * run * 0.1f);
        if (run > 0.4f && pet.Happiness >= 25 && !pet.Sick)
            p.Mouth = Mouth.Open;

        var k = Smooth(amount);
        p = MogPose.Mix(still, p, k);
        p.Spin = still.Spin + yaw;
        return p;
    }

    private static float Ease(float dt, float rate) => 1 - MathF.Exp(-dt * rate);

    private static float Lerp(float a, float b, float k) => a + ((b - a) * k);

    private static float Smooth(float k)
    {
        k = Math.Clamp(k, 0, 1);
        return k * k * (3 - (2 * k));
    }
}

/// <summary>El polvillo que levantan los pies al correr.</summary>
internal sealed class StepDust
{
    private const float Lasts = 0.42f;

    private readonly System.Collections.Generic.List<(Vector2 At, float Since)> puffs = new();

    public void Add(Vector2 at, float t) => puffs.Add((at, t));

    public void Draw(Dalamud.Bindings.ImGui.ImDrawListPtr dl, TownCam cam, float t)
    {
        puffs.RemoveAll(p => t - p.Since > Lasts || t < p.Since);
        foreach (var (at, since) in puffs)
        {
            var k = (t - since) / Lasts;
            var v = new Vg(dl, cam.ToScreen(at), cam.Scale);
            var col = Vg.Col(255, 251, 240, (int)(120 * (1 - k)));
            var r = 2.2f + (k * 3.4f);
            v.Circle(-4 - (k * 4), -1.5f - (k * 3), r, col);
            v.Circle(4 + (k * 4), -1 - (k * 2.4f), r * 0.8f, col);
            v.Circle(0, -2 - (k * 5), r * 0.7f, col);
        }
    }
}
