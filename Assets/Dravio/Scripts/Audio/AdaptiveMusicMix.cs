using System;

namespace Dravio.Audio
{
    public enum MusicStem { Meadow = 0, AquaticAbyss = 1, SkyAstral = 2, RuinedPlateau = 3 }

    /// <summary>
    /// Spec §1.2: four stems in sync (84 BPM, G major / E minor pentatonic) always play; only their volume follows
    /// the camera's look-at target on the ground plane. Pure C# (dotnet-tested). Unity side: <see cref="AdaptiveSanctuaryMusic"/>.
    ///
    /// Zone boxes come from the spec (Aquatic X &lt; -15, Sky X &gt; 15 and Z &gt; 15, Ruined "lower right") and match the
    /// diorama anchors in <see cref="DioramaCameraMath.TargetOf"/>. Each edge is a soft ramp a few metres wide so a slow
    /// pan never snaps a layer in.
    /// </summary>
    public static class AdaptiveMusicMix
    {
        /// <summary>
        /// One-track mode: Music/Music_Main.wav. When the bank has it, it plays alone at a steady level (no zone
        /// crossfade) and the four stems are not used. After each play-through the music rests for
        /// <see cref="MainThemeRestSeconds"/> (negative space for waterfalls, leaves and dragon calls), then starts again.
        /// </summary>
        public const string MainThemeClip = "Music_Main";
        public const float MainThemeRestSeconds = 3f;
        /// <summary>Next start on the DSP clock: end of this play-through plus the rest.</summary>
        public static double NextMainThemeStart(double startDsp, double clipSeconds) => startDsp + clipSeconds + MainThemeRestSeconds;
        public const int Bpm = 84;
        public const int BeatsPerBar = 4;
        public const int BarsPerPhrase = 8;
        public const float CrossfadeSeconds = 1.8f;
        public const float MeadowBed = .35f;
        public const float RuinedPeak = .85f;
        /// <summary>Half-width of the soft edge around each spec threshold (metres).</summary>
        public const float Ramp = 4f;
        public const float AquaticEdgeX = -15f, SkyEdgeX = 15f, SkyEdgeZ = 15f, RuinedEdgeX = 15f, RuinedEdgeZ = -8f;

        public static readonly MusicStem[] All = { MusicStem.Meadow, MusicStem.AquaticAbyss, MusicStem.SkyAstral, MusicStem.RuinedPlateau };

        public static string ClipName(MusicStem s) => "Stem_" + s;

        public static double SecondsPerBar => 60.0 * BeatsPerBar / Bpm;
        public static double PhraseSeconds => SecondsPerBar * BarsPerPhrase;

        /// <summary>0 well below edge, 1 well above, smoothstep in between.</summary>
        static float Above(float v, float edge)
        {
            float t = (v - (edge - Ramp)) / (2f * Ramp);
            t = t < 0 ? 0 : t > 1 ? 1 : t;
            return t * t * (3f - 2f * t);
        }

        /// <summary>Target volumes (0..1) for the four stems at a look-at point.</summary>
        public static void Targets(float x, float z, float[] into)
        {
            if (into == null || into.Length < 4) throw new ArgumentException("needs 4 slots", nameof(into));
            if (float.IsNaN(x) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(z)) { x = 0; z = 0; }
            float aquatic = 1f - Above(x, AquaticEdgeX);
            float sky = Above(x, SkyEdgeX) * Above(z, SkyEdgeZ);
            float ruined = Above(x, RuinedEdgeX) * (1f - Above(z, RuinedEdgeZ)) * RuinedPeak;
            float away = Math.Max(aquatic, Math.Max(sky, ruined / RuinedPeak));
            into[(int)MusicStem.Meadow] = 1f - (1f - MeadowBed) * away;
            into[(int)MusicStem.AquaticAbyss] = aquatic;
            into[(int)MusicStem.SkyAstral] = sky;
            into[(int)MusicStem.RuinedPlateau] = ruined;
        }

        /// <summary>The zone whose stem leads at this point (for debug labels).</summary>
        public static MusicStem Dominant(float x, float z)
        {
            var t = new float[4];
            Targets(x, z, t);
            int best = 0;
            for (int i = 1; i < 4; i++) if (t[i] > t[best] + 1e-4f) best = i;
            return (MusicStem)best;
        }
    }

    /// <summary>Moves each stem toward its target so a full swing takes <see cref="AdaptiveMusicMix.CrossfadeSeconds"/>.</summary>
    public sealed class StemCrossfader
    {
        readonly float[] current = new float[4];
        readonly float[] target = new float[4];
        public StemCrossfader() { AdaptiveMusicMix.Targets(0, 0, current); }
        public float this[MusicStem s] => current[(int)s];
        public void Snap(float x, float z) => AdaptiveMusicMix.Targets(x, z, current);

        public void Step(float x, float z, float dt)
        {
            AdaptiveMusicMix.Targets(x, z, target);
            if (float.IsNaN(dt) || dt <= 0f) return;
            float max = dt / AdaptiveMusicMix.CrossfadeSeconds;
            for (int i = 0; i < 4; i++)
            {
                float d = target[i] - current[i];
                current[i] += d > max ? max : d < -max ? -max : d;
            }
        }
    }

    /// <summary>
    /// Spec §1.2 anti-fatigue: at the end of every 8-bar stem loop the stems drop to a soft bed for 4–6 s so only
    /// nature sounds and a light pad remain. The window starts on bar 8 (where the stems' melodies rest) and runs
    /// into the next loop; it is tied to the loop, so it never drifts against the music. Lengths are deterministic
    /// half bars (4.3–5.7 s at 84 BPM).
    /// </summary>
    public sealed class MusicBreathSchedule
    {
        public const float BreathLevel = .18f;
        public const float BreathFadeSeconds = 1.2f;
        public const double MinBreathSeconds = 4.0, MaxBreathSeconds = 6.0;
        readonly int seed;
        public MusicBreathSchedule(int seed = 84) { this.seed = seed; }

        public static double WindowStart(long loop) => (loop + 1) * AdaptiveMusicMix.PhraseSeconds - AdaptiveMusicMix.SecondsPerBar;

        /// <summary>Breath length after phrase n (4..6 s, snapped to half bars).</summary>
        public double BreathAfter(long phrase)
        {
            uint h = (uint)(seed * 73856093) ^ (uint)(phrase * 19349663L);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            double halfBar = AdaptiveMusicMix.SecondsPerBar / 2;
            int minHalf = (int)Math.Ceiling(MinBreathSeconds / halfBar), maxHalf = (int)Math.Floor(MaxBreathSeconds / halfBar);
            int pick = minHalf + (int)(h % (uint)(maxHalf - minHalf + 1));
            return pick * halfBar;
        }

        /// <summary>Stem multiplier (BreathLevel..1) at a time since the stems started.</summary>
        public float Level(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0) return 1f;
            long loop = (long)Math.Floor((seconds + AdaptiveMusicMix.SecondsPerBar) / AdaptiveMusicMix.PhraseSeconds) - 1;
            // The window of the previous loop can still be running at the start of this one.
            for (long n = Math.Max(0, loop); n >= Math.Max(0, loop - 1); n--)
            {
                double t = seconds - WindowStart(n), gap = BreathAfter(n);
                if (t < 0 || t >= gap) continue;
                double edge = Math.Min(t, gap - t);
                float k = edge >= BreathFadeSeconds ? 1f : (float)(edge / BreathFadeSeconds);
                return 1f - (1f - BreathLevel) * k;
            }
            return 1f;
        }
    }
}
