using System;
using System.Collections.Generic;
using Dravio.Domain;

namespace Dravio.LivingWorld
{
    public enum WeatherState { SunnyMeadow = 0, PetalBreeze = 1, CozySunshower = 2, CloudMistEvent = 3 }
    public enum SanctuaryLightingMode { FixedDay = 0, SoftDusk = 1 }

    /// <summary>What a weather state looks and sounds like. All values are multipliers on the authored scene.</summary>
    public struct WeatherLook
    {
        public float LightR, LightG, LightB, LightIntensity;
        public float WindSpeed, PetalDensity, Rain, Ripples, Rainbow, Mist, Butterflies;
        public float WindAudio, RainAudio;

        public static WeatherLook Lerp(WeatherLook a, WeatherLook b, float t)
        {
            t = t < 0 ? 0 : t > 1 ? 1 : t;
            float L(float x, float y) => x + (y - x) * t;
            return new WeatherLook
            {
                LightR = L(a.LightR, b.LightR), LightG = L(a.LightG, b.LightG), LightB = L(a.LightB, b.LightB),
                LightIntensity = L(a.LightIntensity, b.LightIntensity), WindSpeed = L(a.WindSpeed, b.WindSpeed),
                PetalDensity = L(a.PetalDensity, b.PetalDensity), Rain = L(a.Rain, b.Rain), Ripples = L(a.Ripples, b.Ripples),
                Rainbow = L(a.Rainbow, b.Rainbow), Mist = L(a.Mist, b.Mist), Butterflies = L(a.Butterflies, b.Butterflies),
                WindAudio = L(a.WindAudio, b.WindAudio), RainAudio = L(a.RainAudio, b.RainAudio),
            };
        }
    }

    /// <summary>
    /// Spec §3 light weather. Pure C# (dotnet-tested); Unity side is <see cref="SanctuaryWeatherController"/>.
    /// The diorama must stay bright: no state drops the sun below <see cref="MinLightIntensity"/>.
    /// </summary>
    public static class SanctuaryWeatherPolicy
    {
        public const float MinTransitionSeconds = 12f, MaxTransitionSeconds = 15f;
        public const float MinStateSeconds = 240f, MaxStateSeconds = 420f;
        public const float MinLightIntensity = .88f;
        public static readonly WeatherState[] All = { WeatherState.SunnyMeadow, WeatherState.PetalBreeze, WeatherState.CozySunshower, WeatherState.CloudMistEvent };

        /// <summary>Spec weights in percent; CloudMist only once the mist act is open.</summary>
        public static int Weight(WeatherState s, bool mistAllowed) => s switch
        {
            WeatherState.SunnyMeadow => 55,
            WeatherState.PetalBreeze => 20,
            WeatherState.CozySunshower => 15,
            WeatherState.CloudMistEvent => mistAllowed ? 10 : 0,
            _ => 0,
        };

        /// <summary>
        /// Gameplay effects named by the spec (-10% expedition time in PetalBreeze, +10% HARVEST in CozySunshower).
        /// Presentation only reports them: applying them is a Domain rule change (economy parity, saves, golden tests)
        /// and is left to a Domain change. The controller never alters timers or yields.
        /// </summary>
        public static float ProposedExpeditionTimeMultiplier(WeatherState s) => s == WeatherState.PetalBreeze ? .9f : 1f;
        public static float ProposedHarvestMultiplier(WeatherState s, string zoneId) =>
            s == WeatherState.CozySunshower && (zoneId == "origin" || zoneId == "ocean" || zoneId == null) ? 1.1f : 1f;

        public static WeatherLook Look(WeatherState s)
        {
            // Sun #FFF1CC.
            var sunny = new WeatherLook
            {
                LightR = 1f, LightG = 241f / 255f, LightB = 204f / 255f, LightIntensity = 1f, WindSpeed = 1f, PetalDensity = 1f,
                Butterflies = 1f, Ripples = 1f,
            };
            switch (s)
            {
                case WeatherState.PetalBreeze:
                    sunny.WindSpeed = 1.5f; sunny.PetalDensity = 2.5f; sunny.WindAudio = .7f; return sunny;
                case WeatherState.CozySunshower:
                    sunny.LightIntensity = .96f; sunny.Rain = 1f; sunny.Ripples = 2.2f; sunny.Rainbow = .45f; sunny.Butterflies = .4f;
                    sunny.RainAudio = .8f; sunny.WindAudio = .2f; return sunny;
                case WeatherState.CloudMistEvent:
                    // 10% cooler and softer, still bright.
                    sunny.LightR = .9f; sunny.LightG = .93f; sunny.LightB = .96f; sunny.LightIntensity = .9f; sunny.Mist = 1f;
                    sunny.Butterflies = .2f; sunny.PetalDensity = .5f; sunny.WindAudio = .45f; return sunny;
                default: return sunny;
            }
        }

        /// <summary>Settings option: keep the day palette, or warm the sun slightly and lift lantern windows.</summary>
        public static WeatherLook ApplyLighting(WeatherLook l, SanctuaryLightingMode mode)
        {
            if (mode != SanctuaryLightingMode.SoftDusk) return l;
            l.LightG *= .94f; l.LightB *= .82f;
            return l;
        }
        public static float LanternBoost(SanctuaryLightingMode mode) => mode == SanctuaryLightingMode.SoftDusk ? 1.6f : 1f;

        static uint Hash(int seed, long index, int salt)
        {
            uint h = (uint)seed * 0x9E3779B1u ^ (uint)(index * 0x85EBCA77L) ^ (uint)salt * 0xC2B2AE3Du;
            h ^= h >> 16; h *= 0x7feb352d; h ^= h >> 15; h *= 0x846ca68b; h ^= h >> 16;
            return h;
        }
        static float Unit(int seed, long index, int salt) => (Hash(seed, index, salt) & 0xFFFFFF) / (float)0x1000000;

        /// <summary>Weather for window n. Deterministic so a debug replay or a test sees the same sky.</summary>
        public static WeatherState Roll(int seed, long window, bool mistAllowed)
        {
            int total = 0;
            foreach (var s in All) total += Weight(s, mistAllowed);
            int pick = (int)(Unit(seed, window, 1) * total);
            foreach (var s in All)
            {
                int w = Weight(s, mistAllowed);
                if (pick < w) return s;
                pick -= w;
            }
            return WeatherState.SunnyMeadow;
        }

        public static float TransitionSeconds(int seed, long window) =>
            MinTransitionSeconds + (MaxTransitionSeconds - MinTransitionSeconds) * Unit(seed, window, 2);
        public static float StateSeconds(int seed, long window) =>
            MinStateSeconds + (MaxStateSeconds - MinStateSeconds) * Unit(seed, window, 3);

        /// <summary>
        /// The Domain has no "Act 2B" yet. Proxy: mist weather opens once a second zone is unlocked
        /// (the player has left the starting meadow). Replace with the real act flag when it exists.
        /// </summary>
        public static bool MistAllowed(GameState s)
        {
            if (s?.Zones == null) return false;
            int open = 0;
            foreach (var z in s.Zones) if (z != null && z.Unlocked) open++;
            return open >= 2;
        }

        /// <summary>True while the Domain itself has a hazard forecast or an open disaster: the sky shows mist for it.</summary>
        public static bool DomainHazardOpen(GameState s)
        {
            if (s?.Disasters == null) return false;
            foreach (var d in s.Disasters) if (d != null && d.Phase != DisasterPhase.Closed) return true;
            return false;
        }

        /// <summary>Dragons with an open Domain health case: these get the "Cần chăm sóc" icon during mist.</summary>
        public static void OpenCareDragons(GameState s, List<string> into)
        {
            into.Clear();
            if (s?.HealthCases == null) return;
            foreach (var c in s.HealthCases)
                if (c != null && c.Status != CaseStatus.Closed && !string.IsNullOrEmpty(c.DragonId) && !into.Contains(c.DragonId)) into.Add(c.DragonId);
        }
    }

    /// <summary>
    /// Runs the sky: holds a state for a few minutes, then blends 12–15 s into the next roll. CloudMist ends
    /// once every care prompt is resolved (spec acceptance 4) and the sky returns to SunnyMeadow.
    /// </summary>
    public sealed class SanctuaryWeatherDirector
    {
        readonly int seed;
        long window;
        float held, holdFor, blend, blendFor;
        public WeatherState From { get; private set; } = WeatherState.SunnyMeadow;
        public WeatherState Current { get; private set; } = WeatherState.SunnyMeadow;
        /// <summary>0..1 progress from <see cref="From"/> to <see cref="Current"/>.</summary>
        public float Blend => blendFor <= 0 ? 1f : Math.Min(1f, blend / blendFor);
        public bool Transitioning => Blend < 1f;

        public SanctuaryWeatherDirector(int seed = 1957)
        {
            this.seed = seed;
            holdFor = SanctuaryWeatherPolicy.StateSeconds(seed, 0);
        }

        public WeatherLook Look => WeatherLook.Lerp(SanctuaryWeatherPolicy.Look(From), SanctuaryWeatherPolicy.Look(Current), Blend);

        public void Force(WeatherState s)
        {
            if (s == Current && !Transitioning) return;
            From = Current; Current = s; blend = 0; blendFor = SanctuaryWeatherPolicy.TransitionSeconds(seed, window); held = 0;
            holdFor = SanctuaryWeatherPolicy.StateSeconds(seed, window);
        }

        /// <param name="mistAllowed">Mist act open (see <see cref="SanctuaryWeatherPolicy.MistAllowed"/>).</param>
        /// <param name="careOutstanding">Some dragon still shows a care prompt; mist will not leave before it is resolved.</param>
        /// <param name="domainHazard">The Domain has an open hazard: hold mist for its whole life.</param>
        public void Step(float dt, bool mistAllowed, bool careOutstanding, bool domainHazard)
        {
            if (float.IsNaN(dt) || dt <= 0f) return;
            if (Transitioning) { blend += dt; return; }
            if (domainHazard)
            {
                if (Current != WeatherState.CloudMistEvent) Force(WeatherState.CloudMistEvent);
                return;
            }
            if (Current == WeatherState.CloudMistEvent)
            {
                // Mist (rolled or debug) waits for its care prompts, then clears to sun.
                if (careOutstanding) return;
                window++; Force(WeatherState.SunnyMeadow); return;
            }
            held += dt;
            if (held < holdFor) return;
            window++;
            var next = SanctuaryWeatherPolicy.Roll(seed, window, mistAllowed);
            if (next == Current) { held = 0; holdFor = SanctuaryWeatherPolicy.StateSeconds(seed, window); return; }
            Force(next);
        }
    }

    /// <summary>
    /// Care prompts shown during CloudMist. Real Domain health cases come first; otherwise 1–2 resident dragons
    /// are asked to be warmed up. Warming up is the existing Pet command, so Bond follows Domain rules
    /// (+1, daily cap) and nothing new is written to the save.
    /// </summary>
    public sealed class MistCarePrompts
    {
        readonly List<string> prompts = new List<string>();
        readonly HashSet<string> cosmetic = new HashSet<string>(StringComparer.Ordinal);
        public IReadOnlyList<string> Prompts => prompts;
        public int ResolvedThisSession { get; private set; }
        public bool Outstanding => prompts.Count > 0;
        public bool IsCosmetic(string uid) => cosmetic.Contains(uid);

        public void Begin(IReadOnlyList<string> domainCases, IReadOnlyList<string> residents, int seed)
        {
            prompts.Clear(); cosmetic.Clear();
            if (domainCases != null) foreach (var uid in domainCases) if (!string.IsNullOrEmpty(uid) && !prompts.Contains(uid)) prompts.Add(uid);
            if (prompts.Count > 0 || residents == null || residents.Count == 0) return;
            var sorted = new List<string>(residents);
            sorted.Sort(StringComparer.Ordinal);
            int want = sorted.Count >= 2 && (seed & 1) == 1 ? 2 : 1;
            int start = (int)((uint)seed % (uint)sorted.Count);
            for (int i = 0; i < want; i++)
            {
                string uid = sorted[(start + i) % sorted.Count];
                if (prompts.Contains(uid)) continue;
                prompts.Add(uid); cosmetic.Add(uid);
            }
        }

        /// <summary>A Domain health case for this dragon is no longer open, or the cosmetic warm-up was accepted.</summary>
        public bool Resolve(string uid)
        {
            if (uid == null || !prompts.Remove(uid)) return false;
            cosmetic.Remove(uid);
            ResolvedThisSession++;
            return true;
        }

        /// <summary>Drops Domain-backed prompts whose case closed; keeps cosmetic ones until they are cared for.</summary>
        public void Sync(IReadOnlyList<string> openDomainCases)
        {
            for (int i = prompts.Count - 1; i >= 0; i--)
            {
                string uid = prompts[i];
                if (cosmetic.Contains(uid)) continue;
                bool open = false;
                if (openDomainCases != null) foreach (var c in openDomainCases) if (c == uid) { open = true; break; }
                if (!open) Resolve(uid);
            }
        }

        public void Clear() { prompts.Clear(); cosmetic.Clear(); }
    }
}
