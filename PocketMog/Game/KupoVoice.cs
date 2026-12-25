using System;
using System.IO;
using System.Text;

namespace PocketMog.Game;

public enum VoiceType
{
    Classic,
    Squeaky,
    Deep,
    Whisper,
    Robot,
    Bubbly,
    Elder,
    Duet,
    Chirpy,
}

public readonly record struct VoiceProfile(
    float Pitch = 1f,
    float Speed = 1f,
    float Bright = 0f,
    float Vibrato = 0f,
    float VibratoRate = 7f,
    float Breath = 0f,
    bool Square = false,
    float Chorus = 0f,
    float Glide = 1f,
    float Tremolo = 0f)
{
    public static VoiceProfile For(VoiceType voice) => voice switch
    {
        VoiceType.Squeaky => new(Pitch: 1.4f, Speed: 0.85f, Bright: 0.15f),
        VoiceType.Deep => new(Pitch: 0.6f, Speed: 1.15f, Bright: -0.15f),
        VoiceType.Whisper => new(Pitch: 1.05f, Speed: 1.1f, Breath: 0.75f),
        VoiceType.Robot => new(Square: true, Speed: 0.95f),
        VoiceType.Bubbly => new(Pitch: 1.15f, Speed: 0.9f, Vibrato: 0.06f, VibratoRate: 12f),
        VoiceType.Elder => new(Pitch: 0.8f, Speed: 1.3f, Vibrato: 0.035f, VibratoRate: 5f, Tremolo: 0.25f),
        VoiceType.Duet => new(Chorus: 1.5f),
        VoiceType.Chirpy => new(Pitch: 1.7f, Speed: 0.8f, Glide: 1.6f, Bright: 0.1f),
        _ => default(VoiceProfile) with { Pitch = 1f, Speed = 1f, VibratoRate = 7f, Glide = 1f },
    };
}

public static class KupoVoice
{
    public const int Rate = 22050;

    public enum Consonant
    {
        None,
        K,
        P,
        M,
        F,
    }

    public readonly record struct Syllable(Consonant Start, float Pitch, float PitchEnd, float Seconds, float Bright = 0.5f, float Vibrato = 0, float Gap = 0.025f, float Volume = 1f);

    public static Syllable[] Phrase(SoundCue cue, Random rng)
    {
        Syllable S(Consonant c, float p, float pe, float sec, float bright = 0.5f, float vib = 0, float gap = 0.025f, float vol = 1)
            => new(c, p, pe, sec, bright, vib, gap, vol);

        return cue switch
        {
            SoundCue.Speak => rng.Next(3) switch
            {
                0 => new[] { S(Consonant.K, 1f, 1.05f, 0.08f, 0.2f), S(Consonant.P, 1.3f, 1.2f, 0.15f, 0.6f, 0.02f) },
                1 => new[] { S(Consonant.K, 1.1f, 1.15f, 0.07f, 0.2f), S(Consonant.P, 1.25f, 1.45f, 0.14f, 0.6f) },
                _ => new[] { S(Consonant.K, 1f, 1f, 0.06f, 0.2f), S(Consonant.P, 1.2f, 1.1f, 0.07f, 0.6f), S(Consonant.P, 1.35f, 1.5f, 0.12f, 0.6f) },
            },
            SoundCue.Eat => new[]
            {
                S(Consonant.M, 1.1f, 1.05f, 0.07f, 0.3f), S(Consonant.M, 1.2f, 1.1f, 0.07f, 0.3f), S(Consonant.M, 1.1f, 1.25f, 0.1f, 0.4f, 0, 0.06f),
            },
            SoundCue.Play => new[]
            {
                S(Consonant.K, 1.1f, 1.15f, 0.06f, 0.2f), S(Consonant.P, 1.25f, 1.3f, 0.06f, 0.6f), S(Consonant.P, 1.45f, 1.7f, 0.12f, 0.7f),
            },
            SoundCue.Clean => new[]
            {
                S(Consonant.P, 1.5f, 1.6f, 0.05f, 0.1f, 0, 0.04f, 0.8f), S(Consonant.P, 1.7f, 1.8f, 0.05f, 0.1f, 0, 0.04f, 0.8f), S(Consonant.P, 1.6f, 2f, 0.07f, 0.1f, 0, 0.04f, 0.8f),
            },
            SoundCue.Pet => new[] { S(Consonant.K, 1.1f, 1.15f, 0.07f, 0.2f), S(Consonant.P, 1.3f, 1.35f, 0.32f, 0.5f, 0.05f) },
            SoundCue.Sleep => new[] { S(Consonant.F, 1.05f, 0.75f, 0.5f, 0.1f, 0.015f, 0.02f, 0.55f) },
            SoundCue.Wake => new[] { S(Consonant.K, 0.95f, 1.4f, 0.16f, 0.3f) },
            SoundCue.Hatch => new[]
            {
                S(Consonant.P, 1.8f, 2f, 0.07f, 0.3f), S(Consonant.P, 1.9f, 2.3f, 0.1f, 0.4f), S(Consonant.K, 1.6f, 2f, 0.14f, 0.5f, 0.03f),
            },
            SoundCue.Evolve => new[]
            {
                S(Consonant.K, 1f, 1f, 0.08f, 0.3f), S(Consonant.P, 1.26f, 1.26f, 0.08f, 0.5f), S(Consonant.K, 1.5f, 1.5f, 0.08f, 0.5f),
                S(Consonant.P, 2f, 2.1f, 0.25f, 0.7f, 0.04f),
            },
            SoundCue.Celebrate or SoundCue.Win => new[]
            {
                S(Consonant.K, 1.1f, 1.1f, 0.06f, 0.3f), S(Consonant.P, 1.3f, 1.3f, 0.06f, 0.5f), S(Consonant.P, 1.5f, 1.5f, 0.06f, 0.6f),
                S(Consonant.P, 1.8f, 1.95f, 0.18f, 0.7f, 0.03f),
            },
            SoundCue.Sad or SoundCue.Lose => new[] { S(Consonant.K, 1f, 0.95f, 0.12f, 0.2f, 0, 0.08f, 0.8f), S(Consonant.P, 0.9f, 0.7f, 0.28f, 0.3f, 0.02f, 0.03f, 0.8f) },
            SoundCue.Cranky => new[] { S(Consonant.K, 0.8f, 0.75f, 0.2f, 1f, 0, 0.02f, 0.9f) },
            SoundCue.Coin or SoundCue.Buy => new[] { S(Consonant.None, 1.5f, 1.5f, 0.06f, 0.9f, 0, 0.005f, 0.6f), S(Consonant.None, 2f, 2f, 0.14f, 0.9f, 0, 0.02f, 0.6f) },
            SoundCue.Click => new[] { S(Consonant.None, 1.6f, 1.6f, 0.025f, 0.6f, 0, 0.005f, 0.4f) },
            _ => new[] { S(Consonant.K, 1f, 1f, 0.08f, 0.2f), S(Consonant.P, 1.3f, 1.2f, 0.15f, 0.6f) },
        };
    }

    public static byte[] Render(Syllable[] syllables, float baseHz, float volume, Random rng, VoiceProfile? voice = null)
    {
        var p = voice ?? VoiceProfile.For(VoiceType.Classic);
        baseHz *= p.Pitch;
        var total = 0f;
        foreach (var s in syllables)
            total += ((s.Seconds + s.Gap) * p.Speed) + 0.02f;
        var samples = new float[(int)((total + 0.05f) * Rate)];

        var pos = 0;
        var phase = 0.0;
        var phase2 = 0.0;
        var breathLp = 0f;
        foreach (var s in syllables)
        {
            var burst = s.Start switch
            {
                Consonant.K => 0.018f,
                Consonant.P => 0.010f,
                Consonant.F => 0.06f,
                _ => 0f,
            };
            var burstN = (int)(burst * Rate);
            var lp = 0f;
            var lpK = s.Start == Consonant.K ? 0.75f : s.Start == Consonant.F ? 0.5f : 0.25f;
            for (var i = 0; i < burstN && pos + i < samples.Length; i++)
            {
                var noise = ((float)rng.NextDouble() * 2) - 1;
                lp += lpK * (noise - lp);
                var env = 1 - (i / (float)burstN);
                samples[pos + i] += lp * env * 0.35f * s.Volume;
            }

            pos += (int)(burstN * 0.6f);

            var n = (int)(s.Seconds * p.Speed * Rate);
            var attack = s.Start == Consonant.M ? 0.25f : 0.08f;
            for (var i = 0; i < n && pos + i < samples.Length; i++)
            {
                var t = i / (float)n;
                var pitch = s.Pitch + ((s.PitchEnd - s.Pitch) * t);
                pitch = 1 + ((pitch - 1) * p.Glide);
                var vib = 1 + ((s.Vibrato + p.Vibrato) * MathF.Sin(i / (float)Rate * MathF.Tau * p.VibratoRate));
                var hz = baseHz * Math.Max(0.2f, pitch) * vib;
                if (p.Square)
                    hz = 440f * MathF.Pow(2, MathF.Round(12 * MathF.Log2(hz / 440f)) / 12f);
                phase += hz / Rate;
                var ph = (float)(phase * Math.Tau);
                var bright = Math.Clamp(s.Bright + p.Bright, 0, 1);

                var wave = p.Square
                    ? (MathF.Sign(MathF.Sin(ph)) * 0.55f) + (0.25f * MathF.Sin(ph * 2))
                    : MathF.Sin(ph)
                    + (0.15f + (0.35f * bright)) * MathF.Sin(ph * 2)
                    + (0.05f + (0.25f * bright)) * MathF.Sin(ph * 3)
                    + (0.12f * bright * MathF.Sin(ph * 4));

                if (p.Chorus > 0)
                {
                    phase2 += hz * p.Chorus / Rate;
                    wave += 0.5f * MathF.Sin((float)(phase2 * Math.Tau));
                }

                if (p.Breath > 0)
                {
                    breathLp += 0.35f * ((((float)rng.NextDouble() * 2) - 1) - breathLp);
                    wave = (wave * (1 - p.Breath)) + (breathLp * p.Breath * 2.2f);
                }

                if (s.Bright >= 1f)
                    wave = Math.Clamp(wave * 1.8f, -1.2f, 1.2f);

                var env = t < attack ? t / attack : MathF.Pow(1 - ((t - attack) / (1 - attack)), 0.7f);
                if (p.Tremolo > 0)
                    env *= 1 - (p.Tremolo * (0.5f + (0.5f * MathF.Sin(i / (float)Rate * MathF.Tau * 9))));
                samples[pos + i] += wave * env * 0.45f * s.Volume;
            }

            pos += n + (int)(s.Gap * p.Speed * Rate);
        }

        var peak = 0.001f;
        foreach (var v in samples)
            peak = Math.Max(peak, Math.Abs(v));
        var gain = Math.Min(1f / peak, 2.5f) * 0.8f * Math.Clamp(volume, 0, 1);

        return ToWav(samples, gain);
    }

    internal static byte[] ToWav(float[] samples, float gain)
    {
        using var ms = new MemoryStream(44 + (samples.Length * 2));
        using var w = new BinaryWriter(ms, Encoding.ASCII);
        var dataBytes = samples.Length * 2;
        w.Write(Encoding.ASCII.GetBytes("RIFF"));
        w.Write(36 + dataBytes);
        w.Write(Encoding.ASCII.GetBytes("WAVE"));
        w.Write(Encoding.ASCII.GetBytes("fmt "));
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(Rate);
        w.Write(Rate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data"));
        w.Write(dataBytes);
        foreach (var v in samples)
            w.Write((short)(Math.Clamp(v * gain, -1, 1) * short.MaxValue));
        w.Flush();
        return ms.ToArray();
    }
}
