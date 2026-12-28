using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PocketMog.Game;

public static class NeighborVoice
{
    public sealed record Throat(float Hz, float Mouth, float Rate, float Song)
    {
        public float Slide { get; init; }

        public float Hold { get; init; } = 0.8f;

        public float Air { get; init; } = 0.04f;

        public float Rough { get; init; }

        public float RoughHz { get; init; } = 30;

        public float Vibrato { get; init; }

        public float VibratoHz { get; init; } = 6;

        public float Nose { get; init; }

        public float Bright { get; init; }

        public int[]? Scale { get; init; }

        public float End { get; init; } = -2;

        public float Echo { get; init; }
    }

    public const string Squirrel = "avellana";

    public const string EchoId = "eco";

    public static readonly IReadOnlyDictionary<string, Throat> All = new Dictionary<string, Throat>
    {
        ["pukla"] = new(345, 1.06f, 7.4f, 5) { Slide = 1.5f, Hold = 0.86f, Bright = 0.1f, End = 2 },

        ["mogtaro"] = new(196, 0.92f, 6.6f, 3) { Slide = -1.5f, Hold = 0.68f, Rough = 0.14f, RoughHz = 38, Bright = 0.2f },

        ["kupalo"] = new(300, 1.16f, 9.6f, 1.4f) { Hold = 0.6f, Nose = 0.75f, Bright = 0.05f, End = 0 },

        ["momimo"] = new(440, 1.12f, 5.2f, 9) { Hold = 0.98f, Vibrato = 0.35f, VibratoHz = 6.2f, Scale = new[] { 0, 2, 4, 7, 9 }, End = 3, Air = 0.02f },

        ["pomkin"] = new(520, 1.24f, 12, 5) { Slide = 2.5f, Hold = 0.7f, Air = 0.28f, Bright = 0.16f, End = 4 },

        ["moppo"] = new(232, 0.98f, 4.5f, 4) { Slide = -4, Hold = 0.95f, Vibrato = 0.5f, VibratoHz = 5, End = -5 },

        ["mogferro"] = new(108, 0.8f, 5.4f, 2) { Slide = -1, Hold = 0.82f, Rough = 0.55f, RoughHz = 27, Air = 0.08f, Bright = 0.24f, End = -3 },

        ["relikupo"] = new(168, 1.04f, 5.8f, 3.4f) { Slide = 1, Hold = 0.9f, Air = 0.85f, Rough = 0.2f, RoughHz = 19, Bright = -0.2f, End = -1 },

        ["barbamog"] = new(136, 0.72f, 4.9f, 6.4f) { Slide = 3.4f, Hold = 0.92f, Rough = 0.3f, RoughHz = 14, Vibrato = 0.8f, VibratoHz = 3.1f, Air = 0.12f, Bright = -0.12f, End = -4 },

        ["nacarina"] = new(610, 1.34f, 7, 7) { Slide = 6, Hold = 0.62f, Vibrato = 0.7f, VibratoHz = 13, Scale = new[] { 0, 4, 7, 11 }, Air = 0.1f, Bright = 0.3f, End = 5 },

        ["bazamog"] = new(262, 1, 8, 7) { Slide = 5, Hold = 0.94f, Nose = 0.3f, Bright = 0.12f, End = 6 },

        [Squirrel] = new(780, 1.42f, 11, 7) { Slide = -5, Hold = 0.46f, Bright = 0.2f, End = 5 },

        [EchoId] = new(290, 1, 5.6f, 3) { Hold = 0.9f, Air = 0.3f, Bright = -0.25f, Echo = 0.55f, End = -2 },
    };

    private const int Rate = KupoVoice.Rate;

    public const float Longest = 2.6f;

    private enum Bite
    {
        None,
        Pop,
        Hiss,
        Hum,
        Glide,
        Stop,
    }

    private readonly record struct Beat(Bite Bite, char Vowel, bool Loud, bool Ask);

    public static byte[]? Render(string id, string text, float seconds, float volume, Random rng)
    {
        if (!All.TryGetValue(id, out var who))
            return null;
        seconds = Limit.Clamp(seconds, 0.35f, Longest);
        var beats = Beats(text, Math.Max(2, (int)(seconds * who.Rate)));
        if (beats.Count == 0)
            return null;
        var wav = Speak(who, beats, rng);
        if (who.Echo > 0)
            wav = Repeat(wav, who.Echo);
        var peak = 0.001f;
        foreach (var v in wav)
            peak = Math.Max(peak, Math.Abs(v));
        return KupoVoice.ToWav(wav, 0.62f / peak * Math.Clamp(volume, 0, 1));
    }

    private static List<Beat> Beats(string text, int most)
    {
        var all = new List<Beat>();
        var bite = Bite.None;
        var plain = text.Normalize(NormalizationForm.FormD).ToLowerInvariant();
        for (var i = 0; i < plain.Length; i++)
        {
            var c = plain[i];
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;
            if (c is 'a' or 'e' or 'i' or 'o' or 'u')
            {
                all.Add(new Beat(bite, c, false, false));
                bite = Bite.None;
                continue;
            }

            if (c is '.' or ',' or '!' or '?' or ':' or ';')
            {
                if (all.Count > 0 && all[^1].Bite != Bite.Stop)
                {
                    all[^1] = all[^1] with { Loud = c == '!', Ask = c == '?' };
                    all.Add(new Beat(Bite.Stop, ' ', false, false));
                }

                continue;
            }

            bite = c switch
            {
                'p' or 'b' or 't' or 'd' or 'k' or 'g' or 'c' or 'q' => Bite.Pop,
                's' or 'z' or 'f' or 'j' or 'x' or 'h' => Bite.Hiss,
                'm' or 'n' => Bite.Hum,
                'l' or 'r' or 'y' or 'w' or 'v' => Bite.Glide,
                _ => bite,
            };
        }

        while (all.Count > 0 && all[^1].Bite == Bite.Stop)
            all.RemoveAt(all.Count - 1);
        if (all.Count <= most)
            return all;
        var some = new List<Beat>(most);
        for (var i = 0; i < most; i++)
            some.Add(all[i * (all.Count - 1) / Math.Max(1, most - 1)]);
        return some;
    }

    private static (float A, float B, float C) Vowel(char c) => c switch
    {
        'a' => (790, 1280, 2600),
        'e' => (520, 1820, 2550),
        'i' => (320, 2260, 3000),
        'o' => (510, 920, 2500),
        _ => (340, 760, 2300),
    };

    private static float[] Speak(Throat who, List<Beat> beats, Random rng)
    {
        var each = 1 / who.Rate;
        var samples = new float[(int)(((beats.Count * each * 1.1f) + 0.12f) * Rate)];
        var gains = new float[48];
        var at = 0;
        var phase = 0f;
        var note = 0f;
        var (low, band, soft) = (0f, 0f, 0f);
        var from = Vowel('u');
        for (var b = 0; b < beats.Count; b++)
        {
            var beat = beats[b];
            if (beat.Bite == Bite.Stop)
            {
                at += (int)(each * 0.8f * Rate);
                note = 0;
                continue;
            }

            var last = b == beats.Count - 1;
            note = (note * 0.45f) + (((float)rng.NextDouble() - 0.5f) * who.Song * 1.5f);
            var pitch = note + (beat.Loud ? 2.5f : 0);
            var slide = who.Slide + (beat.Ask ? 6 : last ? who.End : 0);
            if (who.Scale is { } scale)
            {
                var step = (int)MathF.Round(pitch / 12 * scale.Length);
                pitch = scale[((step % scale.Length) + scale.Length) % scale.Length] + (12 * (int)MathF.Floor(step / (float)scale.Length));
            }

            var to = Vowel(beat.Vowel);
            var len = each * (last ? 1.5f : 0.92f + ((float)rng.NextDouble() * 0.16f));
            var sound = len * (last ? Math.Max(who.Hold, 0.75f) : who.Hold);
            var burst = beat.Bite == Bite.Pop ? 0.014f : beat.Bite == Bite.Hiss ? Math.Min(0.05f, len * 0.4f) : 0;
            var count = (int)(sound * Rate);
            var n = 1;
            for (var j = 0; j < count && at + j < samples.Length; j++)
            {
                var (t, p) = (j / (float)Rate, j / (float)count);
                var clock = (at + j) / (float)Rate;
                var semis = pitch + (slide * (p - 0.35f)) + (who.Vibrato * MathF.Sin(clock * MathF.Tau * who.VibratoHz));
                var hz = who.Hz * MathF.Pow(2, semis / 12);
                if (j % 96 == 0)
                {
                    var k = Math.Clamp(p / 0.32f, 0, 1);
                    var (fa, fb, fc) = (Mix(from.A, to.A, k) * who.Mouth, Mix(from.B, to.B, k) * who.Mouth, Mix(from.C, to.C, k) * who.Mouth);
                    var hum = beat.Bite == Bite.Hum ? Math.Clamp(1 - (p / 0.3f), 0, 1) : 0;
                    n = Limit.Clamp((int)(6200 / hz), 1, gains.Length);
                    for (var h = 0; h < n; h++)
                    {
                        var f = hz * (h + 1);
                        var open = Pass(f, fa, 170 * who.Mouth) + (0.62f * Pass(f, fb, 210 * who.Mouth)) + ((0.26f + who.Bright) * Pass(f, fc, 330 * who.Mouth));

                        var nose = Pass(f, 260, 110) + (0.55f * Pass(f, 1050 * who.Mouth, 130)) + (0.4f * Pass(f, 2450 * who.Mouth, 260));
                        open = Mix(open, nose, Math.Max(who.Nose * 0.7f, hum * 0.9f)) * (1 - (hum * 0.45f));
                        gains[h] = (Math.Max(0, open) + 0.03f) / MathF.Pow(h + 1, 0.55f - (who.Bright * 0.4f));
                    }
                }

                phase += hz / Rate;
                phase -= MathF.Floor(phase);
                var s = 0f;
                for (var h = 0; h < n; h++)
                    s += gains[h] * Wave.Sin(phase * (h + 1));
                if (who.Rough > 0)
                    s *= 1 - (who.Rough * (0.5f + (0.5f * Wave.Sin((clock * who.RoughHz) + (0.13f * Wave.Sin(clock * 11))))));

                var noise = ((float)rng.NextDouble() * 2) - 1;
                var g = Math.Min(0.85f, MathF.Tau * to.B * who.Mouth / Rate);
                low += g * band;
                band += g * (noise - low - (0.6f * band));
                s = (s * (1 - (who.Air * 0.72f))) + (band * who.Air * 1.5f);

                var bite = 0f;
                if (t < burst)
                {
                    soft += 0.6f * (noise - soft);
                    bite = (beat.Bite == Bite.Hiss ? (noise - soft) * 1.1f : soft * 1.7f) * (1 - (t / burst));
                }

                var rise = beat.Bite switch { Bite.Pop => 0.006f, Bite.Hiss => burst * 0.8f, Bite.Glide => 0.03f, _ => 0.014f };
                var env = Smooth(Math.Clamp(t / rise, 0, 1)) * Smooth(Math.Clamp((sound - t) / Math.Min(0.05f, sound * 0.45f), 0, 1));
                samples[at + j] += ((s * env) + (bite * 0.55f)) * (beat.Loud ? 1.2f : 1);
            }

            from = to;
            at += (int)(len * Rate);
        }

        return samples;
    }

    private static float[] Repeat(float[] s, float k)
    {
        var delay = (int)(0.34f * Rate);
        var far = new float[s.Length + (delay * 3)];
        for (var i = 0; i < s.Length; i++)
        {
            for (var (n, gain) = (0, 1f); n < 4; n++, gain *= k)
                far[i + (n * delay)] += s[i] * gain;
        }

        return far;
    }

    private static float Mix(float a, float b, float k) => a + ((b - a) * k);

    private static float Smooth(float k) => k * k * (3 - (2 * k));

    private static float Pass(float f, float at, float width)
    {
        var d = (f - at) / width;
        return 1 / (1 + (d * d));
    }
}

internal static class Wave
{
    private const int Size = 4096;

    private static readonly float[] Table = Make();

    private static float[] Make()
    {
        var a = new float[Size];
        for (var i = 0; i < Size; i++)
            a[i] = MathF.Sin(i * MathF.Tau / Size);
        return a;
    }

    public static float Sin(float turns) => Table[(int)((turns - MathF.Floor(turns)) * Size) & (Size - 1)];
}
