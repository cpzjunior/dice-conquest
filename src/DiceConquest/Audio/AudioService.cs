using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using DiceConquest.Settings;

namespace DiceConquest.Audio;

/// <summary>Every sound effect of the game.</summary>
public enum SoundCue
{
    /// <summary>A reinforcement die lands on the map.</summary>
    Place,

    /// <summary>A territory is selected.</summary>
    Select,

    /// <summary>The dice are rolling: played a few times in a row.</summary>
    Roll,

    /// <summary>A territory was taken.</summary>
    Conquer,

    /// <summary>An attack failed.</summary>
    Repelled,

    /// <summary>A player lost the last territory.</summary>
    Eliminated,

    /// <summary>The human player's turn begins.</summary>
    YourTurn,

    /// <summary>The whole map is conquered.</summary>
    Victory,

    /// <summary>The human player is out.</summary>
    Defeat,

    /// <summary>A star appears on the result screen.</summary>
    Star,

    /// <summary>Menu selection moved or value changed.</summary>
    MenuMove,

    /// <summary>Menu item activated.</summary>
    MenuConfirm,

    /// <summary>Going back, or a disabled item.</summary>
    MenuBack,
}

/// <summary>
/// Plays the synthesized sound effects. Master volume goes to MonoGame's global
/// <c>SoundEffect.MasterVolume</c> (shared with the music); the effects volume is applied per sound.
/// </summary>
public sealed class AudioService : IDisposable
{
    private readonly Dictionary<SoundCue, SoundEffect> _effects = new();
    private float _sfxVolume = 1f;

    /// <summary>Synthesizes every effect. On machines without audio, the service stays silent.</summary>
    public AudioService()
    {
        try
        {
            Add(SoundCue.Place, ToneGenerator.Generate(300f, 240f, 0.05f, Waveform.Triangle, 0.5f));
            Add(SoundCue.Select, ToneGenerator.Generate(440f, 520f, 0.06f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Roll, ToneGenerator.Generate(210f, 150f, 0.035f, Waveform.Square, 0.16f));
            Add(SoundCue.Conquer, ToneGenerator.Generate(392f, 784f, 0.22f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Repelled, ToneGenerator.Generate(260f, 130f, 0.22f, Waveform.Triangle, 0.45f));
            Add(SoundCue.Eliminated, ToneGenerator.Generate(520f, 130f, 0.5f, Waveform.Triangle, 0.4f));
            Add(SoundCue.YourTurn, ToneGenerator.Generate(523f, 659f, 0.18f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Victory, ToneGenerator.Generate(392f, 1175f, 0.8f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Defeat, ToneGenerator.Generate(330f, 98f, 0.8f, Waveform.Triangle, 0.45f));
            Add(SoundCue.Star, ToneGenerator.Generate(784f, 1175f, 0.14f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuMove, ToneGenerator.Generate(520f, 520f, 0.03f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuConfirm, ToneGenerator.Generate(660f, 990f, 0.09f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuBack, ToneGenerator.Generate(440f, 300f, 0.08f, Waveform.Triangle, 0.35f));
        }
        catch (Exception)
        {
            // No audio device (e.g. OpenAL missing): run silently instead of crashing.
            Dispose();
        }
    }

    /// <summary>Applies the volumes chosen in the options.</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings)
    {
        if (_effects.Count == 0)
        {
            return;
        }

        SoundEffect.MasterVolume = settings.MasterVolume / (float)GameSettings.MaxVolume;
        _sfxVolume = settings.SfxVolume / (float)GameSettings.MaxVolume;
    }

    /// <summary>Plays an effect.</summary>
    /// <param name="cue">Which effect.</param>
    /// <param name="pitch">-1 (one octave down) to 1 (one octave up).</param>
    /// <param name="pan">-1 (left speaker) to 1 (right speaker).</param>
    public void Play(SoundCue cue, float pitch = 0f, float pan = 0f)
    {
        if (_sfxVolume <= 0f || !_effects.TryGetValue(cue, out var effect))
        {
            return;
        }

        effect.Play(_sfxVolume, Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Releases the sound buffers.</summary>
    public void Dispose()
    {
        foreach (var effect in _effects.Values)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    /// <summary>Wraps PCM bytes into a MonoGame sound.</summary>
    private void Add(SoundCue cue, byte[] pcm) =>
        _effects[cue] = new SoundEffect(pcm, ToneGenerator.SampleRate, AudioChannels.Mono);
}
