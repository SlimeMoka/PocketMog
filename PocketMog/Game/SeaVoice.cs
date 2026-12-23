using System;
using System.Collections.Generic;

namespace PocketMog.Game;

/// <summary>Los sonidos de alta mar, sintetizados como los de la granja (sin archivos): agua, arpón, truenos, cañones, gaviotas y la campana del puerto.</summary>
public static class SeaVoice
{
    public static readonly string[] All =
    {
        "sea_splash", "sea_throw", "sea_hit", "sea_big", "sea_weak", "sea_bump", "sea_wave", "sea_thunder", "sea_cannon",
        "sea_gull", "sea_deflect", "sea_bell", "sea_beast", "sea_hammer", "sea_heal", "sea_clash", "sea_chop", "sea_snap",
        "camp_crackle", "camp_toss", "camp_whoosh", "camp_munch",
    };

    private const int Rate = KupoVoice.Rate;

    public static void Fill(string id, List<float> s, Random rng)
    {
        switch (id)
        {
            case "sea_throw":
                Rush(s, 0, 0.2f, 900, 3200, 0.8f, rng);
                Tone(s, 0, 0.09f, 240, 150, 0.4f, 26);
                Rush(s, 0.2f, 0.24f, 2400, 700, 0.55f, rng);
                break;
            case "sea_hit":
                Tone(s, 0, 0.16f, 210, 84, 0.9f, 20);
                Rush(s, 0.02f, 0.3f, 1900, 500, 0.8f, rng);
                Drips(s, 0.12f, 9, rng);
                break;
            case "sea_big":
                Tone(s, 0, 0.3f, 150, 52, 1, 11);
                Rush(s, 0, 0.42f, 1500, 320, 1, rng);
                Drips(s, 0.2f, 14, rng);
                break;
            case "sea_weak":
                // Acierto de lleno: el golpe y dos notas que suben.
                Tone(s, 0, 0.22f, 170, 60, 0.9f, 14);
                Rush(s, 0, 0.3f, 1700, 420, 0.7f, rng);
                Bell(s, 0.05f, 784, 0.32f, 7);
                Bell(s, 0.14f, 1175, 0.36f, 6);
                break;
            case "sea_bump":
                // Madera que cruje.
                Tone(s, 0, 0.26f, 128, 58, 1, 13);
                Tone(s, 0.01f, 0.1f, 410, 300, 0.4f, 34);
                Tone(s, 0.13f, 0.12f, 330, 250, 0.3f, 30);
                Rush(s, 0.05f, 0.4f, 1400, 380, 0.6f, rng);
                break;
            case "sea_wave":
                Rush(s, 0, 1.25f, 260, 1500, 1, rng);
                Rush(s, 0.8f, 0.8f, 3000, 900, 0.5f, rng);
                break;
            case "sea_thunder":
                Rush(s, 0, 0.14f, 3600, 1200, 0.8f, rng);
                for (var i = 0; i < 6; i++)
                    Rush(s, 0.06f + (i * 0.17f) + ((float)rng.NextDouble() * 0.06f), 0.42f, 210 - (i * 18), 80, 1.5f * (1 - (i * 0.13f)), rng);
                break;
            case "sea_cannon":
                Tone(s, 0, 0.34f, 130, 38, 1.3f, 10);
                Rush(s, 0, 0.36f, 900, 160, 1, rng);
                break;
            case "sea_gull":
                // «Aaaah, ah, ah».
                Cry(s, 0, 0.32f, 1180, 1560, 980);
                Cry(s, 0.38f, 0.13f, 1240, 1440, 1080);
                Cry(s, 0.55f, 0.13f, 1200, 1400, 1040);
                break;
            case "sea_deflect":
                Bell(s, 0, 1370, 0.5f, 20);
                Bell(s, 0, 2190, 0.34f, 26);
                Tone(s, 0, 0.08f, 300, 200, 0.5f, 30);
                break;
            case "sea_clash":
                // Acero contra remo.
                foreach (var (hz, force) in new[] { (1870f, 0.42f), (2790f, 0.3f), (4130f, 0.2f) })
                    Bell(s, 0, hz, force, 11);
                Tone(s, 0, 0.07f, 520, 300, 0.6f, 36);
                Rush(s, 0, 0.09f, 5200, 2600, 0.5f, rng);
                break;
            case "sea_chop":
                Tone(s, 0, 0.1f, 340, 190, 0.9f, 32);
                Rush(s, 0, 0.12f, 2600, 1100, 0.7f, rng);
                break;
            case "sea_snap":
                // La cuerda que se parte y silba.
                Rush(s, 0, 0.07f, 4200, 1800, 1, rng);
                Tone(s, 0.02f, 0.2f, 900, 220, 0.5f, 14);
                Rush(s, 0.06f, 0.24f, 3200, 900, 0.4f, rng);
                break;
            case "sea_bell":
                foreach (var at in new[] { 0f, 0.34f })
                {
                    Bell(s, at, 932, 0.6f, 4.2f);
                    Bell(s, at, 1398, 0.3f, 5);
                    Bell(s, at, 2517, 0.18f, 8);
                }

                break;
            case "sea_beast":
                // Un rugido de debajo del agua.
                Growl(s, 0, 0.95f, rng);
                Rush(s, 0.2f, 0.8f, 200, 700, 0.5f, rng);
                break;
            case "sea_hammer":
                foreach (var at in new[] { 0f, 0.2f, 0.4f })
                {
                    Tone(s, at, 0.09f, 620, 430, 0.8f, 40);
                    Tone(s, at, 0.12f, 190, 140, 0.6f, 28);
                }

                break;
            case "sea_duck":
                // El patito de goma: aire que se aprieta y se suelta.
                Cry(s, 0, 0.13f, 760, 1420, 1240);
                Cry(s, 0.15f, 0.11f, 1050, 1180, 640);
                break;
            case "sea_drip":
                Rush(s, 0, 0.16f, 1700, 700, 0.35f, rng);
                Drips(s, 0, 6, rng);
                Tone(s, 0.04f, 0.09f, 420, 760, 0.35f, 26);
                break;
            case "sea_creak":
                // La cuerda de la hamaca, que cruje al ir y al volver.
                Tone(s, 0, 0.11f, 236, 184, 0.3f, 20);
                Tone(s, 0.05f, 0.1f, 292, 226, 0.22f, 24);
                Tone(s, 0.3f, 0.12f, 208, 246, 0.24f, 18);
                Rush(s, 0, 0.42f, 380, 900, 0.22f, rng);
                break;
            case "sea_press":
                // Un «pof» blandito y una campanita.
                Tone(s, 0, 0.14f, 230, 96, 0.8f, 22);
                Rush(s, 0, 0.12f, 800, 300, 0.3f, rng);
                Bell(s, 0.07f, 880 + (rng.Next(4) * 110), 0.26f, 9);
                break;
            case "camp_crackle":
                // La leña, que chisporrotea.
                Rush(s, 0, 0.9f, 260, 420, 0.24f, rng);
                for (var i = 0; i < 7; i++)
                {
                    var at = (float)rng.NextDouble() * 0.75f;
                    Rush(s, at, 0.03f, 5200, 2400, 0.9f, rng);
                    Tone(s, at, 0.03f, 900 + (rng.Next(6) * 160), 400, 0.3f, 90);
                }

                break;
            case "camp_toss":
                Rush(s, 0, 0.26f, 700, 1900, 0.4f, rng);
                foreach (var at in new[] { 0.34f, 0.43f })
                {
                    Tone(s, at, 0.09f, 430, 270, 0.7f, 38);
                    Rush(s, at, 0.05f, 2600, 1200, 0.4f, rng);
                }

                break;
            case "camp_whoosh":
                // La llama que prende de golpe.
                Rush(s, 0, 0.7f, 240, 1300, 1, rng);
                Tone(s, 0, 0.4f, 74, 128, 0.5f, 7);
                for (var i = 0; i < 6; i++)
                    Rush(s, 0.2f + ((float)rng.NextDouble() * 0.5f), 0.03f, 5000, 2400, 0.7f, rng);
                break;
            case "camp_munch":
                foreach (var at in new[] { 0f, 0.19f, 0.38f })
                {
                    Rush(s, at, 0.09f, 1500, 520, 0.6f, rng);
                    Tone(s, at, 0.07f, 250, 140, 0.45f, 34);
                }

                break;
            case "sea_heal":
                // Arpegio de cajita de música.
                foreach (var (i, hz) in new[] { (0, 659f), (1, 784f), (2, 988f), (3, 1319f) })
                    Bell(s, i * 0.11f, hz, 0.5f, 4.5f);
                break;
            default:
                Tone(s, 0, 0.09f, 190, 420, 0.5f, 24);
                Rush(s, 0, 0.32f, 2300, 700, 0.8f, rng);
                Drips(s, 0.1f, 7, rng);
                break;
        }
    }

    private static float Noise(Random rng) => ((float)rng.NextDouble() * 2) - 1;

    private static void Put(List<float> s, int at, float v)
    {
        while (s.Count <= at)
            s.Add(0);
        s[at] += v;
    }

    /// <summary>Aire o agua: ruido que pasa por una banda que se mueve de un tono a otro.</summary>
    private static void Rush(List<float> s, float at, float len, float from, float to, float force, Random rng)
    {
        var start = (int)(at * Rate);
        var n = (int)(len * Rate);
        var (low, band) = (0f, 0f);
        for (var j = 0; j < n; j++)
        {
            var p = j / (float)n;
            var g = MathF.Min(0.95f, MathF.Tau * (from + ((to - from) * p)) / Rate);
            low += g * band;
            band += g * (Noise(rng) - low - (0.9f * band));
            var env = MathF.Min(1, p * 9) * MathF.Pow(1 - p, 1.4f);
            Put(s, start + j, (band + (low * 0.5f)) * force * env);
        }
    }

    /// <summary>Un golpe con tono que cae (o sube).</summary>
    private static void Tone(List<float> s, float at, float len, float from, float to, float force, float fade)
    {
        var start = (int)(at * Rate);
        var phase = 0f;
        for (var j = 0; j < (int)(len * Rate); j++)
        {
            var t = j / (float)Rate;
            phase += MathF.Tau * (to + ((from - to) * MathF.Exp(-t * fade * 1.6f))) / Rate;
            Put(s, start + j, (MathF.Sin(phase) + (0.3f * MathF.Sin(phase * 2))) * force * MathF.Exp(-t * fade) * MathF.Min(1, t / 0.002f));
        }
    }

    private static void Bell(List<float> s, float at, float hz, float force, float fade)
    {
        var start = (int)(at * Rate);
        for (var j = 0; j < (int)(MathF.Min(1.1f, 4.6f / fade) * Rate); j++)
        {
            var t = j / (float)Rate;
            Put(s, start + j, (MathF.Sin(t * MathF.Tau * hz) + (0.22f * MathF.Sin(t * MathF.Tau * hz * 2.76f) * MathF.Exp(-t * fade * 2))) * force * MathF.Exp(-t * fade) * MathF.Min(1, t / 0.002f));
        }
    }

    /// <summary>Gotas sueltas que vuelven a caer.</summary>
    private static void Drips(List<float> s, float at, int n, Random rng)
    {
        for (var i = 0; i < n; i++)
        {
            var hz = 700 + ((float)rng.NextDouble() * 1500);
            Tone(s, at + ((float)rng.NextDouble() * 0.34f), 0.05f, hz, hz * 1.35f, 0.13f, 60);
        }
    }

    private static void Cry(List<float> s, float at, float len, float from, float mid, float to)
    {
        var start = (int)(at * Rate);
        var phase = 0f;
        var n = (int)(len * Rate);
        for (var j = 0; j < n; j++)
        {
            var p = j / (float)n;
            var hz = p < 0.3f ? from + ((mid - from) * (p / 0.3f)) : mid + ((to - mid) * ((p - 0.3f) / 0.7f));
            phase += MathF.Tau * hz / Rate;
            var v = MathF.Sin(phase) + (0.55f * MathF.Sin(phase * 2)) + (0.4f * MathF.Sin(phase * 3)) + (0.2f * MathF.Sin(phase * 4));
            v *= 1 - (0.35f * (0.5f + (0.5f * MathF.Sin(phase * 0.031f))));
            Put(s, start + j, v * 0.4f * MathF.Min(1, p * 14) * MathF.Min(1, (1 - p) * 6));
        }
    }

    private static void Growl(List<float> s, float at, float len, Random rng)
    {
        var start = (int)(at * Rate);
        var (phase, low) = (0f, 0f);
        var n = (int)(len * Rate);
        for (var j = 0; j < n; j++)
        {
            var (p, t) = (j / (float)n, j / (float)Rate);
            phase += MathF.Tau * (74 + (34 * MathF.Sin(p * MathF.PI)) + (6 * MathF.Sin(t * 31))) / Rate;
            low += 0.06f * (Noise(rng) - low);
            var v = 0f;
            for (var h = 1; h <= 7; h++)
                v += MathF.Sin(phase * h) / (h * 0.8f);
            Put(s, start + j, ((v * 0.4f) + (low * 3)) * MathF.Sin(p * MathF.PI) * (0.7f + (0.3f * MathF.Sin(t * MathF.Tau * 23))));
        }
    }
}
