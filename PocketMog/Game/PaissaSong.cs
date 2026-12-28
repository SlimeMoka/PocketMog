using System;
using System.Collections.Generic;

namespace PocketMog.Game;

public static class PaissaSong
{
    public const int Count = 6;

    public const int Versions = Count * 2;

    public static byte[] RenderVersion(int version, float volume)
    {
        var song = Limit.Clamp(version, 0, Versions - 1) / 2;
        return Render(song, volume, new Random((song * 10) + (version % 2) + 3));
    }

    public static float VersionLength(int version) => Length(Limit.Clamp(version, 0, Versions - 1) / 2) * 1.05f;

    private const float BaseHz = 1046.5f;

    private enum Kind
    {
        Whistle,

        Chirp,

        Hoot,

        Trill,
    }

    private readonly record struct Note(Kind Kind, float From, float To, float Len, float Gap);

    private static Note W(float from, float to, float len, float gap = 0.04f) => new(Kind.Whistle, from, to, len, gap);

    private static Note C(float from, float to, float len, float gap = 0.03f) => new(Kind.Chirp, from, to, len, gap);

    private static Note H(float from, float to, float len, float gap = 0.06f) => new(Kind.Hoot, from, to, len, gap);

    private static Note T(float from, float to, float len, float gap = 0.04f) => new(Kind.Trill, from, to, len, gap);

    private static Note[] Song(int index) => index switch
    {
        0 => new[] { C(0, 4, 0.09f), C(4, 7, 0.09f), C(7, 12, 0.1f, 0.05f), W(12, 12, 0.6f) },

        1 => new[] { C(4, 7, 0.08f), T(7, 9, 0.55f, 0.05f), W(9, 2, 0.35f) },

        2 => new[] { H(0, -1, 0.15f), H(0, -1, 0.15f), H(5, 4, 0.15f), H(4, 4, 0.15f), H(7, 0, 0.45f) },

        3 => new[] { W(12, 12, 0.3f), W(9, 9, 0.3f), W(7, 7, 0.3f), W(4, 5, 0.3f), W(5, 0, 0.7f) },

        4 => new[] { C(5, 0, 0.12f), C(0, 5, 0.12f), W(5, 5, 0.2f, 0.08f), H(0, 0, 0.18f), W(7, 14, 0.4f) },

        _ => new[] { W(0, 0, 0.12f, 0.02f), W(4, 4, 0.12f, 0.02f), W(7, 7, 0.12f, 0.02f), W(12, 12, 0.22f), T(12, 14, 0.4f), W(12, 12, 0.5f) },
    };

    public static float Length(int index)
    {
        var total = 0f;
        foreach (var n in Song(index))
            total += n.Len + n.Gap;
        return total;
    }

    public static byte[] Render(int index, float volume, Random rng)
    {
        const int rate = KupoVoice.Rate;
        var transpose = MathF.Pow(2, ((float)rng.NextDouble() - 0.5f) * 2 / 12f);
        var tempo = 0.95f + ((float)rng.NextDouble() * 0.1f);
        var notes = Song(Limit.Clamp(index, 0, Count - 1));

        var samples = new List<float>();
        var phase = 0.0;
        foreach (var n in notes)
        {
            var len = n.Len * tempo;
            var count = (int)(len * rate);
            var hoot = n.Kind == Kind.Hoot;
            var baseHz = BaseHz * transpose * (hoot ? 0.45f : 1f);
            var (attack, release) = n.Kind switch
            {
                Kind.Chirp => (0.008f, 0.03f),
                Kind.Hoot => (0.03f, 0.08f),
                _ => (0.02f, 0.06f),
            };

            for (var j = 0; j < count; j++)
            {
                var t = j / (float)rate;
                var p = j / (float)count;

                var glide = n.Kind switch
                {
                    Kind.Chirp => MathF.Sqrt(p),
                    Kind.Trill => MathF.Cos(t * MathF.Tau * 17) > 0 ? 1f : 0f,
                    _ => p * p * (3 - (2 * p)),
                };
                var semis = n.From + ((n.To - n.From) * glide);
                var hz = baseHz * MathF.Pow(2, semis / 12f);
                if (n.Kind == Kind.Whistle && len > 0.25f)
                    hz *= 1 + (0.018f * Math.Clamp((p - 0.3f) / 0.3f, 0, 1) * MathF.Sin(t * MathF.Tau * 6.5f));

                phase += MathF.Tau * hz / rate;
                var s = hoot
                    ? MathF.Sin((float)phase) + (0.35f * MathF.Sin((float)phase * 2)) + (0.15f * MathF.Sin((float)phase * 3)) + (0.06f * (((float)rng.NextDouble() * 2) - 1))
                    : MathF.Sin((float)phase) + (0.12f * MathF.Sin((float)phase * 2));

                var env = Math.Min(1, t / attack) * Math.Clamp((len - t) / release, 0, 1);
                if (hoot)
                    env *= MathF.Sqrt(MathF.Sin(MathF.PI * p));
                if (n.Kind == Kind.Trill)
                    env *= 0.7f + (0.3f * MathF.Cos(t * MathF.Tau * 34));
                samples.Add(s * env * (hoot ? 0.9f : 0.75f));
            }

            for (var j = 0; j < (int)(n.Gap * tempo * rate); j++)
                samples.Add(0);
        }

        var tail = (int)(0.3f * rate);
        var mixed = new float[samples.Count + tail];
        for (var i = 0; i < samples.Count; i++)
            mixed[i] = samples[i];
        var delay = (int)(0.085f * rate);
        for (var i = delay; i < mixed.Length; i++)
            mixed[i] += mixed[i - delay] * 0.28f;

        var peak = 0.001f;
        foreach (var v in mixed)
            peak = Math.Max(peak, Math.Abs(v));
        return KupoVoice.ToWav(mixed, Math.Min(1f / peak, 2.5f) * 0.8f * Math.Clamp(volume, 0, 1));
    }
}
