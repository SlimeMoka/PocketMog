using System;
using System.Runtime.InteropServices;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using PocketMog.Pet;

namespace PocketMog.Game;

public enum SoundCue
{
    Eat,
    Play,
    Clean,
    Pet,
    Sleep,
    Wake,
    Hatch,
    Evolve,
    Celebrate,
    Buy,
    Sad,
    Cranky,
    Coin,
    Click,
    Win,
    Lose,
    Speak,
}

public sealed class Sounds : IDisposable
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;

    private readonly Configuration config;
    private readonly IPluginLog log;
    private readonly Random rng = new();
    private GCHandle playing;
    private DateTime lastPlayed = DateTime.MinValue;
    private DateTime busyUntil = DateTime.MinValue;
    private bool chatting;

    public Sounds(Configuration config, IPluginLog log)
    {
        this.config = config;
        this.log = log;
    }

    public float BaseHz { get; set; } = 620;

    public VoiceType Voice { get; set; } = VoiceType.Classic;

    public static float VoiceFor(Stage stage, Form form, Personality personality)
    {
        var hz = stage switch
        {
            Stage.Egg or Stage.Baby => 860f,
            Stage.Child => 760f,
            Stage.Teen => 680f,
            _ => 620f,
        };
        if (form is Form.Grumpy or Form.TeenGrumpy)
            hz *= 0.85f;
        else if (form == Form.Royal)
            hz *= 0.94f;
        else if (form == Form.Playful)
            hz *= 1.06f;
        if (personality == Personality.Shy)
            hz *= 1.05f;
        return hz;
    }

    public void Play(SoundCue cue) => Play(cue, Voice, false);

    public void Preview(VoiceType voice) => Play(SoundCue.Speak, voice, true);

    public void PlayNote(int index)
    {
        if (!config.Sounds || config.SoundVolume <= 0 || !Plugin.InGame)
            return;
        try
        {
            ReadOnlySpan<float> steps = [1f, 1.122f, 1.26f, 1.335f, 1.498f, 1.682f];
            var p = steps[Limit.Clamp(index, 0, steps.Length - 1)];
            var syl = new[] { new KupoVoice.Syllable(KupoVoice.Consonant.M, p, p, 0.22f, 0.4f) };
            PlayWav(KupoVoice.Render(syl, BaseHz * config.VoicePitch * 0.8f, config.SoundVolume / 100f, rng, VoiceProfile.For(Voice)));
            lastPlayed = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            log.Warning(ex, "No se pudo reproducir la nota");
        }
    }

    private void Play(SoundCue cue, VoiceType voice, bool force)
    {
        if (!config.Sounds || config.SoundVolume <= 0 || !Plugin.InGame)
            return;
        var now = DateTime.UtcNow;
        if (!force && (now - lastPlayed).TotalSeconds < 0.35 && cue != SoundCue.Click)
            return;
        lastPlayed = now;

        try
        {
            var hz = BaseHz * config.VoicePitch * (0.96f + ((float)rng.NextDouble() * 0.08f));
            var wav = KupoVoice.Render(KupoVoice.Phrase(cue, rng), hz, config.SoundVolume / 100f, rng, VoiceProfile.For(voice));
            PlayWav(wav);
        }
        catch (Exception ex)
        {
            log.Warning(ex, $"No se pudo reproducir el sonido {cue}");
        }
    }

    public void PlayPaissa(int version)
    {
        if (!config.Sounds || config.SoundVolume <= 0 || !Plugin.InGame)
            return;
        try
        {
            PlayWav(PaissaSong.RenderVersion(version, config.SoundVolume / 100f));
            lastPlayed = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            log.Warning(ex, "No se pudo reproducir el canto del Paissa");
        }
    }

    public void PlayFarm(string id, bool soft = false, float level = 1, bool now = false)
    {
        if (!config.Sounds || config.SoundVolume <= 0 || !Plugin.InGame)
            return;
        var quiet = (DateTime.UtcNow - lastPlayed).TotalSeconds;
        if (!now && quiet < (soft ? 1.05 : 0.25))
            return;
        try
        {
            PlayWav(FarmVoice.Render(id, config.SoundVolume / 100f * (soft ? 0.32f : 0.85f) * level, rng));
            lastPlayed = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            log.Warning(ex, $"No se pudo reproducir la voz {id}");
        }
    }

    public void PlayNeighbor(string id, string text, float seconds = NeighborVoice.Longest, bool force = false)
    {
        if (!config.Sounds || (!config.NeighborVoices && !force) || config.SoundVolume <= 0 || !Plugin.InGame)
            return;
        try
        {
            if (NeighborVoice.Render(id, text, seconds, config.SoundVolume / 100f * 0.8f, rng) is not { } wav)
                return;
            PlayWav(wav);
            lastPlayed = DateTime.UtcNow;
            chatting = true;
        }
        catch (Exception ex)
        {
            log.Warning(ex, $"No se pudo reproducir la voz de {id}");
        }
    }

    public void Hush()
    {
        if (!chatting)
            return;
        chatting = false;
        if (busyUntil > DateTime.UtcNow)
            PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
        busyUntil = DateTime.MinValue;
    }

    public bool Busy => !chatting && DateTime.UtcNow < busyUntil;

    public void PlayTonberry()
    {
        if (!config.Sounds || config.SoundVolume <= 0 || !Plugin.InGame)
            return;
        try
        {
            var syl = new[]
            {
                new KupoVoice.Syllable(KupoVoice.Consonant.M, 1f, 0.9f, 0.13f, 0.3f, 0, 0.05f, 0.9f),
                new KupoVoice.Syllable(KupoVoice.Consonant.P, 1.12f, 1.4f, 0.17f, 0.38f, 0.03f, 0.02f, 1f),
            };
            PlayWav(KupoVoice.Render(syl, 330 * (0.97f + ((float)rng.NextDouble() * 0.06f)), config.SoundVolume / 100f * 0.8f, rng, VoiceProfile.For(VoiceType.Bubbly)));
            lastPlayed = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            log.Warning(ex, "No se pudo reproducir el sonido del tomberi");
        }
    }

    public void PlayChat(int effect)
    {
        if (effect is < 1 or > 16)
            return;
        try
        {
            UIGlobals.PlayChatSoundEffect((uint)effect);
        }
        catch (Exception ex)
        {
            log.Warning(ex, "No se pudo reproducir el sonido del chat");
        }
    }

    public void Dispose()
    {
        try
        {
            PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
        }
        catch
        {
        }

        if (playing.IsAllocated)
            playing.Free();
    }

    private void PlayWav(byte[] wav)
    {
        chatting = false;
        busyUntil = DateTime.UtcNow.AddSeconds((wav.Length - 44) / 2f / KupoVoice.Rate);
        var handle = GCHandle.Alloc(wav, GCHandleType.Pinned);
        PlaySound(handle.AddrOfPinnedObject(), IntPtr.Zero, SndMemory | SndAsync | SndNoDefault);
        if (playing.IsAllocated)
            playing.Free();
        playing = handle;
    }

    [DllImport("winmm.dll", SetLastError = false)]
    private static extern bool PlaySound(IntPtr sound, IntPtr module, uint flags);
}
