using System;

namespace Dravio.Audio
{
    /// <summary>
    /// Living World audio spec §1.1: one Master bus with five child buses the player can set in Settings.
    /// Pure C# (dotnet-tested). The Unity side is <see cref="DravioAudioMixerBridge"/>.
    /// </summary>
    public enum AudioBus { Master = 0, Music = 1, Ambience = 2, SfxDragons = 3, SfxGameplay = 4, SfxUi = 5 }

    public static class DravioAudioBuses
    {
        public static readonly AudioBus[] All =
            { AudioBus.Master, AudioBus.Music, AudioBus.Ambience, AudioBus.SfxDragons, AudioBus.SfxGameplay, AudioBus.SfxUi };

        /// <summary>Mixer group names in DravioMasterMixer.mixer (spec spelling).</summary>
        public static string GroupName(AudioBus b) => b switch
        {
            AudioBus.Master => "Master",
            AudioBus.Music => "Music",
            AudioBus.Ambience => "Ambience",
            AudioBus.SfxDragons => "SFX_Dragons",
            AudioBus.SfxGameplay => "SFX_Gameplay",
            AudioBus.SfxUi => "SFX_UI",
            _ => throw new ArgumentOutOfRangeException(nameof(b)),
        };

        /// <summary>Exposed mixer parameter (group fader volume in dB) for each bus.</summary>
        public static string VolumeParameter(AudioBus b) => "Vol_" + GroupName(b);

        /// <summary>Exposed parameter on the Music group used only by ducking, kept apart from the player's fader.</summary>
        public const string MusicDuckParameter = "Duck_Music";
        /// <summary>Child group of Music whose fader carries <see cref="MusicDuckParameter"/>.</summary>
        public const string MusicDuckGroup = "Music_Duck";

        public const float LimiterCeilingDbtp = -1.0f;
        public const float TargetLoudnessLufs = -14f;
        public const float SilentDb = -80f;
        public const int MaxRealVoices = 16;

        /// <summary>Settings slider 0..1 to mixer dB. 0 is silent, 1 is 0 dB; a log curve so the slider feels even.</summary>
        public static float LinearToDb(float linear)
        {
            if (float.IsNaN(linear) || linear <= 0.0001f) return SilentDb;
            if (linear >= 1f) return 0f;
            return Math.Max(SilentDb, 20f * (float)Math.Log10(linear));
        }

        public static float DbToLinear(float db) => db <= SilentDb ? 0f : (float)Math.Pow(10.0, db / 20.0);
    }

    /// <summary>
    /// Spec §1.1 ducking: music drops 3 dB over the attack, holds while a big moment plays (hatch, veil, level up)
    /// and returns over the release. Retriggering extends the hold instead of stacking.
    /// </summary>
    public sealed class MusicDucker
    {
        public const float DuckDb = -3f;
        public const float AttackSeconds = .25f;
        public const float HoldSeconds = 1.5f;
        public const float ReleaseSeconds = 1.2f;
        float hold;
        public float CurrentDb { get; private set; }
        public bool Active => hold > 0f || CurrentDb < -1e-4f;

        public void Trigger(float holdSeconds = HoldSeconds) { if (holdSeconds > hold) hold = holdSeconds; }

        public float Step(float dt)
        {
            if (float.IsNaN(dt) || dt <= 0f) return CurrentDb;
            if (hold > 0f)
            {
                hold = Math.Max(0f, hold - dt);
                CurrentDb = Math.Max(DuckDb, CurrentDb + DuckDb * dt / AttackSeconds);
            }
            else CurrentDb = Math.Min(0f, CurrentDb - DuckDb * dt / ReleaseSeconds);
            return CurrentDb;
        }
    }
}
