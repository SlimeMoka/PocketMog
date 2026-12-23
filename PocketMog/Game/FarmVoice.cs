using System;
using System.Collections.Generic;

namespace PocketMog.Game;

/// <summary>
/// Las voces de la granja, sintetizadas como la voz «kupo» (sin archivos de sonido): cada animal tiene la suya,
/// el perro ladra o lloriquea contento y el tractor tose, arranca, traquetea, pita y se apaga.
/// </summary>
public static class FarmVoice
{
    /// <summary>Todo lo que sabe sonar.</summary>
    public static readonly string[] All =
    {
        "dodo", "karakul", "aurochs", "boar", "chocobo", "alpaca", "korpokkur",
        "dog", "dog_happy", "tractor_cough", "tractor_start", "tractor_run", "tractor_horn", "tractor_off",
        "hay_in", "hay", "hay_out", "bees",
        "pet_dodo", "pet_karakul", "pet_aurochs", "pet_boar", "pet_chocobo", "pet_alpaca", "pet_korpokkur",
        "brush_dodo", "brush_karakul", "brush_aurochs", "brush_boar", "brush_chocobo", "brush_alpaca", "brush_korpokkur",
    };

    private const int Rate = KupoVoice.Rate;

    /// <summary>La forma de la boca: dónde están sus tres resonancias, en Hz, y cuánto suena cada una.</summary>
    private readonly record struct Mouth(float A, float B, float C, float GainB = 0.6f, float GainC = 0.3f);

    private static readonly Mouth Hum = new(240, 900, 2200, 0.1f, 0.03f);
    private static readonly Mouth Oo = new(360, 780, 2300, 0.45f, 0.06f);
    private static readonly Mouth Oh = new(520, 960, 2500, 0.7f, 0.12f);
    private static readonly Mouth Ah = new(820, 1300, 2600, 0.8f, 0.3f);
    private static readonly Mouth Eh = new(560, 1850, 2600, 0.75f, 0.45f);
    private static readonly Mouth Snout = new(620, 1450, 2900, 0.9f, 0.5f);

    /// <summary>Un golpe de voz: tono al empezar, en medio y al acabar, boca de salida y de llegada, y cuánto aire, temblor y ronquera lleva.</summary>
    private sealed record Call(float Len, float Gap, float From, float Mid, float To, Mouth Open, Mouth Close)
    {
        public float Loud { get; init; } = 1;
        public float Air { get; init; } = 0.03f;
        public float Shake { get; init; }
        public float ShakeHz { get; init; } = 8;
        public float Rough { get; init; }
        public float RoughHz { get; init; } = 32;
        public float Attack { get; init; } = 0.02f;
        public float Release { get; init; } = 0.08f;

        /// <summary>Qué parte del golpe tarda la boca en abrirse.</summary>
        public float Bite { get; init; } = 0.5f;
    }

    private static Call[] Calls(string id, Random rng) => id switch
    {
        // Cloqueo grave y un «¡cooo!» final.
        "dodo" => new[]
        {
            new Call(0.09f, 0.07f, 330, 300, 230, Oh, Oo) { Air = 0.1f, Attack = 0.006f, Release = 0.04f },
            new Call(0.09f, 0.06f, 340, 310, 240, Oh, Oo) { Air = 0.1f, Attack = 0.006f, Release = 0.04f },
            new Call(0.1f, 0.05f, 360, 330, 260, Oh, Oo) { Air = 0.1f, Attack = 0.006f, Release = 0.04f },
            new Call(0.42f, 0, 300, 470, 350, Oo, Oh) { Air = 0.06f, Rough = 0.18f },
        },

        // «Beeee», con su temblor.
        "karakul" => new[] { new Call(0.78f, 0, 300, 335, 285, Hum, Eh) { Shake = 0.55f, ShakeHz = 7.6f, Air = 0.05f, Bite = 0.12f, Release = 0.16f } },

        // «Muuuu», largo y de pecho.
        "aurochs" => new[] { new Call(1.25f, 0, 104, 142, 92, Hum, Oh) { Air = 0.05f, Rough = 0.12f, RoughHz = 24, Bite = 0.34f, Attack = 0.07f, Release = 0.28f } },

        // Dos gruñidos con el hocico y un chillidito.
        "boar" => new[]
        {
            new Call(0.17f, 0.08f, 118, 138, 104, Snout, Oh) { Air = 0.5f, Rough = 0.75f, RoughHz = 38 },
            new Call(0.2f, 0.07f, 126, 150, 108, Snout, Oh) { Air = 0.5f, Rough = 0.75f, RoughHz = 42 },
            new Call(0.2f, 0, 420, 690, 480, Eh, Eh) { Air = 0.12f, Rough = 0.25f, Loud = 0.6f },
        },

        // Un pío grandullón que sube y se queda arriba.
        "chocobo" => new[]
        {
            new Call(0.15f, 0.07f, 560, 760, 820, Oo, Eh) { Air = 0.06f, Attack = 0.01f, Release = 0.05f, Loud = 0.8f },
            new Call(0.42f, 0, 600, 980, 740, Oo, Eh) { Air = 0.06f, Attack = 0.012f, Release = 0.16f, Shake = 0.14f, ShakeHz = 13, Bite = 0.3f },
        },

        // Un «mmm» curioso, que acaba en pregunta.
        "alpaca" => new[]
        {
            new Call(0.5f, 0.05f, 236, 214, 250, Hum, Oo) { Shake = 0.12f, ShakeHz = 6, Attack = 0.06f, Release = 0.1f, Bite = 1 },
            new Call(0.34f, 0, 250, 300, 400, Hum, Oo) { Shake = 0.1f, ShakeHz = 6, Attack = 0.04f, Release = 0.12f, Bite = 1, Loud = 0.85f },
        },

        // Vocecita de brote: tres saltitos.
        "korpokkur" => new[]
        {
            new Call(0.1f, 0.05f, 880, 1040, 980, Oo, Eh) { Attack = 0.008f, Release = 0.04f },
            new Call(0.1f, 0.05f, 740, 820, 780, Oo, Oh) { Attack = 0.008f, Release = 0.04f },
            new Call(0.24f, 0, 980, 1320, 1240, Oo, Eh) { Attack = 0.01f, Release = 0.1f, Shake = 0.2f, ShakeHz = 11 },
        },
        "dog" => rng.Next(3) == 0
            ? new[] { Woof(0.2f, 0, 1) }
            : new[] { Woof(0.15f, 0.11f, 1), Woof(0.17f, 0, 1.06f) },

        // Un lloriqueo de contento y un ladrido.
        "dog_happy" => new[] { new Call(0.24f, 0.05f, 620, 900, 700, Hum, Oo) { Air = 0.05f, Loud = 0.5f, Bite = 1, Attack = 0.04f }, Woof(0.14f, 0.09f, 1.1f), Woof(0.16f, 0, 1.16f) },

        // Lo que dicen bajito mientras se les acaricia: cada uno, su ronroneo.
        "pet_dodo" => new[]
        {
            new Call(0.2f, 0.06f, 250, 285, 240, Oo, Oo) { Air = 0.08f, Shake = 0.5f, ShakeHz = 22, Attack = 0.03f },
            new Call(0.34f, 0, 260, 300, 235, Oo, Oh) { Air = 0.08f, Shake = 0.5f, ShakeHz = 22, Attack = 0.03f, Release = 0.14f },
        },
        "pet_karakul" => new[] { new Call(0.6f, 0, 270, 300, 262, Hum, Hum) { Shake = 0.35f, ShakeHz = 7, Air = 0.04f, Attack = 0.08f, Release = 0.2f } },
        "pet_aurochs" => new[] { new Call(0.85f, 0, 92, 106, 84, Hum, Oo) { Rough = 0.3f, RoughHz = 21, Air = 0.12f, Attack = 0.12f, Release = 0.28f } },
        "pet_boar" => new[]
        {
            new Call(0.11f, 0.09f, 150, 172, 140, Snout, Oo) { Air = 0.35f, Rough = 0.6f, RoughHz = 34, Loud = 0.7f },
            new Call(0.12f, 0.1f, 160, 184, 146, Snout, Oo) { Air = 0.35f, Rough = 0.6f, RoughHz = 34, Loud = 0.8f },
            new Call(0.2f, 0, 150, 190, 134, Snout, Oo) { Air = 0.4f, Rough = 0.6f, RoughHz = 30 },
        },
        "pet_chocobo" => new[]
        {
            new Call(0.13f, 0.03f, 640, 720, 690, Oo, Oo) { Shake = 0.5f, ShakeHz = 26, Attack = 0.02f, Release = 0.05f },
            new Call(0.36f, 0, 660, 780, 640, Oo, Eh) { Shake = 0.55f, ShakeHz = 26, Attack = 0.02f, Release = 0.16f, Bite = 1 },
        },
        "pet_alpaca" => new[] { new Call(0.72f, 0, 208, 232, 262, Hum, Hum) { Shake = 0.1f, ShakeHz = 5, Attack = 0.1f, Release = 0.2f } },
        "pet_korpokkur" => new[]
        {
            new Call(0.07f, 0.04f, 960, 1080, 1000, Oo, Eh) { Air = 0.08f, Attack = 0.006f, Release = 0.03f },
            new Call(0.07f, 0.04f, 1040, 1160, 1080, Oo, Eh) { Air = 0.08f, Attack = 0.006f, Release = 0.03f },
            new Call(0.07f, 0.04f, 980, 1100, 1020, Oo, Eh) { Air = 0.08f, Attack = 0.006f, Release = 0.03f },
            new Call(0.13f, 0, 1080, 1240, 1060, Oo, Eh) { Air = 0.08f, Attack = 0.006f, Release = 0.06f },
        },
        _ => Array.Empty<Call>(),

    };

    private static Call Woof(float len, float gap, float k) => new(len, gap, 250 * k, 430 * k, 210 * k, Ah, Oo) { Air = 0.3f, Rough = 0.35f, RoughHz = 55, Attack = 0.006f, Release = 0.07f, Bite = 1 };

    /// <summary>El WAV de una de las voces. Cada vez sale con una pizca de diferencia.</summary>
    public static byte[] Render(string id, float volume, Random rng)
    {
        var samples = new List<float>();
        if (id.StartsWith("tractor", StringComparison.Ordinal))
            Engine(id, samples, rng);
        else if (id.StartsWith("hay", StringComparison.Ordinal))
            Hay(id, samples, rng);
        else if (id == "bees")
            Bees(samples, rng);
        else if (id.StartsWith("sea_", StringComparison.Ordinal) || id.StartsWith("camp_", StringComparison.Ordinal))
            SeaVoice.Fill(id, samples, rng);
        else if (id.StartsWith("brush_", StringComparison.Ordinal))
            Stroke(id[6..], samples, rng);
        else
            Voice(Calls(id, rng), samples, rng);
        var tail = Rate / 12;
        for (var i = 0; i < tail; i++)
            samples.Add(0);

        // Un rebote muy corto, de sitio abierto.
        var wav = samples.ToArray();
        var delay = (int)(0.061f * Rate);
        for (var i = delay; i < wav.Length; i++)
            wav[i] += wav[i - delay] * 0.13f;
        var peak = 0.001f;
        foreach (var v in wav)
            peak = Math.Max(peak, Math.Abs(v));
        return KupoVoice.ToWav(wav, 0.8f / peak * Math.Clamp(volume, 0, 1));
    }

    private static float Noise(Random rng) => ((float)rng.NextDouble() * 2) - 1;

    private static float Smooth(float k) => k * k * (3 - (2 * k));

    private static float Mix(float a, float b, float k) => a + ((b - a) * k);

    private static void Voice(Call[] calls, List<float> samples, Random rng)
    {
        var pitch = 0.95f + ((float)rng.NextDouble() * 0.1f);
        var phase = 0.0;
        var gains = new float[40];
        foreach (var c in calls)
        {
            var count = (int)(c.Len * Rate);
            var (low, band) = (0f, 0f);
            var n = 1;
            for (var j = 0; j < count; j++)
            {
                var (t, p) = (j / (float)Rate, j / (float)count);
                var hz = pitch * (p < 0.4f ? Mix(c.From, c.Mid, Smooth(p / 0.4f)) : Mix(c.Mid, c.To, Smooth((p - 0.4f) / 0.6f)));
                if (c.Shake > 0)
                    hz *= 1 + (c.Shake * 0.035f * MathF.Sin(t * MathF.Tau * c.ShakeHz));
                var open = Smooth(Math.Clamp(p / Math.Max(0.02f, c.Bite), 0, 1));
                if (j % 64 == 0)
                {
                    // Cuánto deja pasar la boca de cada armónico.
                    n = Math.Clamp((int)(6500 / hz), 1, gains.Length);
                    for (var h = 0; h < n; h++)
                    {
                        var f = hz * (h + 1);
                        gains[h] = (Pass(f, Mix(c.Open.A, c.Close.A, open), 210)
                            + (Mix(c.Open.GainB, c.Close.GainB, open) * Pass(f, Mix(c.Open.B, c.Close.B, open), 260))
                            + (Mix(c.Open.GainC, c.Close.GainC, open) * Pass(f, Mix(c.Open.C, c.Close.C, open), 380)) + 0.04f) / MathF.Sqrt(h + 1);
                    }
                }

                phase += MathF.Tau * hz / Rate;
                var s = 0f;
                for (var h = 0; h < n; h++)
                    s += gains[h] * Wave.Sin((float)(phase / MathF.Tau % 1) * (h + 1));

                // El aire, pasado por la misma boca.
                var g = MathF.Min(0.9f, MathF.Tau * Mix(c.Open.B, c.Close.B, open) / Rate);
                low += g * band;
                band += g * (Noise(rng) - low - (0.7f * band));
                s += band * c.Air * 1.4f;
                if (c.Rough > 0)
                    s *= 1 - (c.Rough * (0.5f + (0.5f * MathF.Sin((t * MathF.Tau * c.RoughHz) + (MathF.Sin(t * 90) * 0.8f)))));
                if (c.Shake > 0)
                    s *= 1 - (c.Shake * 0.6f * (0.5f + (0.5f * MathF.Sin(t * MathF.Tau * c.ShakeHz))));
                samples.Add(s * c.Loud * Math.Min(1, t / c.Attack) * Smooth(Math.Clamp((c.Len - t) / c.Release, 0, 1)));
            }

            for (var j = 0; j < (int)(c.Gap * Rate); j++)
                samples.Add(0);
        }
    }

    private static float Pass(float f, float at, float width)
    {
        var d = (f - at) / width;
        return 1 / (1 + (d * d));
    }

    // ---------------- La paja y el cepillo ----------------

    /// <summary>La paja: un golpe blando y cientos de briznas que crujen. Al caer desde fuera suena más hondo; al salir, solo el roce.</summary>
    private static void Hay(string id, List<float> s, Random rng)
    {
        var (thump, crunch, len) = id switch { "hay_in" => (1f, 1f, 0.5f), "hay_out" => (0f, 0.75f, 0.3f), _ => (0.7f, 0.85f, 0.38f) };
        if (thump > 0)
        {
            var phase = 0f;
            for (var j = 0; j < (int)(0.17f * Rate); j++)
            {
                var t = j / (float)Rate;
                phase += MathF.Tau * (74 + (70 * MathF.Exp(-t * 40))) / Rate;
                Put(s, j, thump * 0.55f * MathF.Sin(phase) * MathF.Exp(-t * 22) * Math.Min(1, t / 0.004f));
            }
        }

        // El roce de fondo.
        var (low, high) = (0f, 0f);
        for (var j = 0; j < (int)(len * Rate); j++)
        {
            var p = j / (len * Rate);
            var n = Noise(rng);
            low += 0.55f * (n - low);
            high += 0.12f * (low - high);
            Put(s, j, (low - high) * crunch * 0.34f * Math.Min(1, p * 12) * MathF.Pow(1 - p, 1.8f));
        }

        // Y las briznas, muchas al principio y cada vez menos.
        for (var i = 0; i < (int)(170 * crunch); i++)
        {
            var at = MathF.Pow((float)rng.NextDouble(), 1.9f) * len;
            Straw(s, at, crunch * (0.12f + (0.3f * (float)rng.NextDouble())) * (1 - (at / len * 0.6f)), 1700 + (3600 * (float)rng.NextDouble()), rng);
        }
    }

    /// <summary>Tres abejas que pasan zumbando, cada una con su tono, y el «plop» de la miel al caer en el tarro.</summary>
    private static void Bees(List<float> s, Random rng)
    {
        for (var b = 0; b < 3; b++)
        {
            var hz = 196f + (b * 31) + ((float)rng.NextDouble() * 12);
            var (at, len, phase) = (b * 0.13f, 0.62f - (b * 0.08f), 0f);
            for (var j = 0; j < (int)(len * Rate); j++)
            {
                var p = j / (len * Rate);
                var f = hz * (1 + (0.09f * MathF.Sin((p * 7) + b)) - (0.12f * p));
                phase += f / Rate;
                phase -= MathF.Floor(phase);

                // Diente de sierra suavizado, con el batir de las alas.
                var saw = (Wave.Sin(phase) + (0.55f * Wave.Sin(phase * 2)) + (0.4f * Wave.Sin(phase * 3)) + (0.26f * Wave.Sin(phase * 4)) + (0.16f * Wave.Sin(phase * 6)));
                Put(s, (int)(at * Rate) + j, 0.24f * saw * MathF.Sin(MathF.PI * p) * (0.78f + (0.22f * MathF.Sin(j / (float)Rate * MathF.Tau * 26))));
            }
        }

        foreach (var (at, from) in new[] { (0.46f, 300f), (0.64f, 360f) })
        {
            var phase = 0f;
            for (var j = 0; j < (int)(0.11f * Rate); j++)
            {
                var t = j / (float)Rate;
                phase += (from + (t * 2600)) / Rate;
                Put(s, (int)(at * Rate) + j, 0.5f * MathF.Sin(phase * MathF.Tau) * MathF.Exp(-t * 34) * Math.Min(1, t / 0.004f));
            }
        }
    }

    private static void Straw(List<float> s, float at, float force, float hz, Random rng)
    {
        var start = (int)(at * Rate);
        var (low, band) = (0f, 0f);
        var g = Math.Min(0.95f, MathF.Tau * hz / Rate);
        var len = 0.004f + ((float)rng.NextDouble() * 0.009f);
        for (var j = 0; j < (int)(len * Rate); j++)
        {
            low += g * band;
            band += g * (Noise(rng) - low - (0.5f * band));
            Put(s, start + j, band * force * MathF.Pow(1 - (j / (len * Rate)), 2));
        }
    }

    /// <summary>Una pasada de cepillo, ida y vuelta: cada pelaje suena a lo suyo (tono del roce, cuánto dura y lo áspero que es).</summary>
    private static void Stroke(string kind, List<float> s, Random rng)
    {
        var (hz, len, comb, force) = kind switch
        {
            "dodo" => (2900f, 0.2f, 46f, 0.7f),
            "karakul" => (950f, 0.3f, 24f, 0.35f),
            "aurochs" => (1500f, 0.34f, 58f, 0.6f),
            "boar" => (2300f, 0.24f, 82f, 0.95f),
            "chocobo" => (3500f, 0.22f, 38f, 0.55f),
            "alpaca" => (720f, 0.32f, 18f, 0.25f),
            _ => (4300f, 0.2f, 30f, 0.8f),
        };
        for (var way = 0; way < 2; way++)
        {
            var start = (int)(way * (len + 0.05f) * Rate);
            var (low, band) = (0f, 0f);
            var count = (int)(len * (way == 0 ? 1 : 0.85f) * Rate);
            for (var j = 0; j < count; j++)
            {
                var p = j / (float)count;
                var g = Math.Min(0.95f, MathF.Tau * hz * (way == 0 ? 0.8f + (0.5f * p) : 1.25f - (0.45f * p)) / Rate);
                low += g * band;
                band += g * (Noise(rng) - low - (0.75f * band));

                // Las púas, una detrás de otra.
                var teeth = 1 - (force * 0.7f * (0.5f + (0.5f * MathF.Sin(j / (float)Rate * MathF.Tau * comb))));
                Put(s, start + j, band * teeth * MathF.Sin(MathF.PI * MathF.Pow(p, 0.7f)) * (way == 0 ? 1 : 0.7f));
            }
        }
    }

    // ---------------- El tractor ----------------

    private static void Engine(string id, List<float> s, Random rng)
    {
        switch (id)
        {
            case "tractor_cough":
                // La manivela da vueltas, tose tres veces y se rinde.
                Clank(s, 0, 0.5f);
                Clank(s, 0.13f, 0.5f);
                Putt(s, 0.28f, 1, 62, rng);
                Putt(s, 0.44f, 0.8f, 56, rng);
                Putt(s, 0.66f, 0.6f, 48, rng);
                Hiss(s, 0.72f, 0.4f, 0.16f, rng);
                break;
            case "tractor_start":
            {
                // Tose, coge ritmo, acelera y se queda ronroneando.
                Clank(s, 0, 0.45f);
                var at = 0.14f;
                for (var i = 0; i < 26; i++)
                {
                    var k = i / 25f;
                    var rev = MathF.Sin(MathF.PI * Math.Clamp((k - 0.2f) / 0.65f, 0, 1));
                    Putt(s, at, (0.55f + (0.45f * rev)) * (k > 0.8f ? 1 - ((k - 0.8f) * 3.4f) : 1), 62 + (rev * 26), rng);
                    at += k < 0.2f ? 0.15f - (k * 0.3f) : 0.082f - (rev * 0.036f);
                }

                break;
            }

            case "tractor_run":
                for (var i = 0; i < 12; i++)
                    Putt(s, i * 0.098f, i % 2 == 0 ? 0.9f : 0.68f, i % 2 == 0 ? 66 : 60, rng);
                break;
            case "tractor_off":
            {
                var at = 0f;
                for (var i = 0; i < 7; i++)
                {
                    Putt(s, at, 0.9f - (i * 0.1f), 62 - (i * 3), rng);
                    at += 0.085f + (i * 0.022f);
                }

                Hiss(s, at, 0.45f, 0.14f, rng);
                break;
            }

            default:
                Horn(s, 0, 0.13f);
                Horn(s, 0.2f, 0.36f);
                break;
        }
    }

    private static void Put(List<float> s, int at, float v)
    {
        while (s.Count <= at)
            s.Add(0);
        s[at] += v;
    }

    /// <summary>Una explosión del motor: un golpe grave que cae, con su soplido por el escape.</summary>
    private static void Putt(List<float> s, float at, float force, float hz, Random rng)
    {
        var start = (int)((at + ((float)rng.NextDouble() * 0.006f)) * Rate);
        var (phase, low) = (0f, 0f);
        for (var j = 0; j < (int)(0.16f * Rate); j++)
        {
            var t = j / (float)Rate;
            phase += MathF.Tau * hz * (1 + (1.6f * MathF.Exp(-t * 60))) / Rate;
            low += 0.2f * (Noise(rng) - low);
            var body = MathF.Sin(phase) + (0.85f * MathF.Sin(phase * 2)) + (0.75f * MathF.Sin(phase * 3)) + (0.5f * MathF.Sin(phase * 5)) + (0.3f * MathF.Sin(phase * 8));
            var v = (body * MathF.Exp(-t * 24)) + (low * 2.2f * MathF.Exp(-t * 38));
            Put(s, start + j, v * force * Math.Min(1, t / 0.002f) * Math.Clamp((0.16f - t) / 0.03f, 0, 1));
        }
    }

    private static void Clank(List<float> s, float at, float force)
    {
        var start = (int)(at * Rate);
        for (var j = 0; j < (int)(0.12f * Rate); j++)
        {
            var t = j / (float)Rate;
            var v = MathF.Sin(t * MathF.Tau * 1370) + (0.7f * MathF.Sin(t * MathF.Tau * 2215)) + (0.4f * MathF.Sin(t * MathF.Tau * 3480));
            Put(s, start + j, v * force * MathF.Exp(-t * 46) * Math.Min(1, t / 0.001f));
        }
    }

    private static void Hiss(List<float> s, float at, float len, float force, Random rng)
    {
        var start = (int)(at * Rate);
        var low = 0f;
        for (var j = 0; j < (int)(len * Rate); j++)
        {
            var p = j / (len * Rate);
            low += 0.45f * (Noise(rng) - low);
            Put(s, start + j, low * force * MathF.Sin(MathF.PI * MathF.Sqrt(p)));
        }
    }

    /// <summary>La bocina: dos notas a la vez, algo nasales.</summary>
    private static void Horn(List<float> s, float at, float len)
    {
        var start = (int)(at * Rate);
        for (var j = 0; j < (int)(len * Rate); j++)
        {
            var t = j / (float)Rate;
            var v = 0f;
            foreach (var hz in new[] { 349f, 440f })
            {
                for (var h = 1; h <= 7; h += 2)
                    v += MathF.Sin(t * MathF.Tau * hz * h) / h;
            }

            Put(s, start + j, v * 0.5f * Math.Min(1, t / 0.012f) * Math.Clamp((len - t) / 0.04f, 0, 1));
        }
    }
}
