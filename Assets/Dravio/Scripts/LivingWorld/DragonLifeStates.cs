using System;
using System.Collections.Generic;
using Dravio.Audio;

namespace Dravio.LivingWorld
{
    /// <summary>Spec §4: the seven autonomous / reaction states the player can read on a dragon.</summary>
    public enum DragonLifeState
    {
        IdleLookAround = 1, CozyWander = 2, CurledNap = 3, PlayWithProp = 4,
        DragonSocialGreet = 5, PlayerPetReaction = 6, FeedAndLevelUpReaction = 7,
    }

    public enum PropPlay { None, ChaseButterfly, SniffFlowersEmber, SplashLeap }

    /// <summary>What the presentation already knows about one dragon this frame (from the Domain decision and the visual).</summary>
    public struct DragonLifeInput
    {
        public bool Sleeping, Walking, Playing, Eating;
        public bool SocialInteracting;
        public float SincePet, SinceFed, SinceLevelUp;
        public float CameraDistance;
        public static DragonLifeInput Quiet => new DragonLifeInput
        { SincePet = float.MaxValue, SinceFed = float.MaxValue, SinceLevelUp = float.MaxValue, CameraDistance = float.MaxValue };
    }

    public struct DragonLifeView
    {
        public DragonLifeState State;
        public bool LookAtCamera, ShowZzz, ShowHearts, ShowNotes, LevelUpSpin, GoldenPillar;
    }

    /// <summary>
    /// Pure rules for the seven states (dotnet-tested). Movement itself stays with the existing Domain behavior engine
    /// and LivingSanctuaryPresentation; this layer names the state, adds the readable cues (Zzz, hearts, notes,
    /// head look, level-up spin) and picks timings and sounds. It never sends a command.
    /// </summary>
    public static class DragonLifeRules
    {
        public const float IdleMinSeconds = 4f, IdleMaxSeconds = 8f;
        public const float WanderMinSeconds = 8f, WanderMaxSeconds = 15f;
        public const float LookAtCameraDistance = 34f;
        public const float GreetDistance = 3.5f;
        public const float GreetSeconds = 2.5f;
        public const float GreetCooldownSeconds = 45f;
        public const float PetReactionSeconds = 2.2f;
        public const float FeedReactionSeconds = 1.8f;
        public const float LevelUpReactionSeconds = 2.6f;
        public const float NapSpotRadius = 4f;
        public const float StartleSeconds = 1.6f;
        /// <summary>Landmarks a resting dragon likes to curl up next to.</summary>
        public static readonly string[] NapLandmarks = { "LM_DragonNest", "LM_CherryBlossom" };

        public static DragonLifeView Classify(in DragonLifeInput i)
        {
            var v = new DragonLifeView();
            if (i.SinceLevelUp < LevelUpReactionSeconds)
            { v.State = DragonLifeState.FeedAndLevelUpReaction; v.LevelUpSpin = true; v.GoldenPillar = true; return v; }
            if (i.Eating || i.SinceFed < FeedReactionSeconds) { v.State = DragonLifeState.FeedAndLevelUpReaction; return v; }
            if (i.SincePet < PetReactionSeconds) { v.State = DragonLifeState.PlayerPetReaction; v.ShowHearts = true; v.LookAtCamera = true; return v; }
            if (i.SocialInteracting) { v.State = DragonLifeState.DragonSocialGreet; v.ShowNotes = true; return v; }
            if (i.Sleeping) { v.State = DragonLifeState.CurledNap; v.ShowZzz = true; return v; }
            if (i.Playing) { v.State = DragonLifeState.PlayWithProp; return v; }
            if (i.Walking) { v.State = DragonLifeState.CozyWander; return v; }
            v.State = DragonLifeState.IdleLookAround;
            v.LookAtCamera = i.CameraDistance < LookAtCameraDistance;
            return v;
        }

        /// <summary>Species flavour for PlayWithProp (spec: Azure chases butterflies, Emberling sniffs flowers / puffs, water dragons leap).</summary>
        public static PropPlay PropFor(string speciesId)
        {
            switch (speciesId)
            {
                case "emberling": case "magma": case "steamdrake": case "solaris": return PropPlay.SniffFlowersEmber;
                case "droplet": case "frostfin": case "leviathan": return PropPlay.SplashLeap;
                case null: case "": return PropPlay.None;
                default: return PropPlay.ChaseButterfly;
            }
        }

        public static string PropSfx(PropPlay p) => p switch
        {
            PropPlay.SniffFlowersEmber => SanctuarySfxCatalog.EmberPuff,
            PropPlay.SplashLeap => SanctuarySfxCatalog.Splash,
            _ => null,
        };

        /// <summary>Sound when a dragon enters a state (null = silent; pet/feed/level sounds come from the Domain events).</summary>
        public static string EnterSfx(DragonLifeState s, PropPlay prop) => s switch
        {
            DragonLifeState.PlayWithProp => PropSfx(prop),
            _ => null,
        };

        public static bool NearNapSpot(float x, float z, IReadOnlyList<(float x, float z)> spots)
        {
            if (spots == null) return false;
            foreach (var p in spots)
            {
                float dx = x - p.x, dz = z - p.z;
                if (dx * dx + dz * dz <= NapSpotRadius * NapSpotRadius) return true;
            }
            return false;
        }

        /// <summary>Idle beat length between wanders for one dragon (deterministic per uid and beat).</summary>
        public static float IdleSeconds(string uid, int beat) => Lerp(IdleMinSeconds, IdleMaxSeconds, Unit(uid, beat, 11));
        public static float WanderGapSeconds(string uid, int beat) => Lerp(WanderMinSeconds, WanderMaxSeconds, Unit(uid, beat, 23));

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static float Unit(string uid, int beat, int salt)
        {
            uint h = 2166136261u;
            if (uid != null) foreach (char c in uid) { h ^= c; h *= 16777619u; }
            h ^= (uint)beat * 0x9E3779B1u ^ (uint)salt;
            h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12;
            return (h & 0xFFFF) / 65535f;
        }
    }

    /// <summary>
    /// Spec §4.5: two dragons closer than 3.5 m stop, face each other and greet for 2.5 s. This finds new pairs from
    /// positions only; a dragon greets at most once per cooldown so a crowd does not chirp all the time.
    /// The Domain-driven <see cref="Dravio.SocialPresentationScheduler"/> keeps priority: a dragon in a lease is skipped.
    /// </summary>
    public sealed class DragonGreetPairing
    {
        readonly Dictionary<string, double> lastGreet = new Dictionary<string, double>(StringComparer.Ordinal);
        readonly List<(string a, string b, double until)> active = new List<(string, string, double)>();
        public IReadOnlyList<(string a, string b, double until)> Active => active;

        public bool IsGreeting(string uid)
        {
            foreach (var p in active) if (p.a == uid || p.b == uid) return true;
            return false;
        }

        /// <summary>Returns pairs that start greeting now (each pair once).</summary>
        public List<(string a, string b)> Step(double now, IReadOnlyList<KeyValuePair<string, (float x, float z)>> dragons,
            Func<string, bool> eligible)
        {
            var started = new List<(string, string)>();
            active.RemoveAll(p => now >= p.until);
            if (dragons == null) return started;
            var list = new List<KeyValuePair<string, (float x, float z)>>(dragons);
            list.Sort((l, r) => string.CompareOrdinal(l.Key, r.Key));
            for (int i = 0; i < list.Count; i++)
            {
                string a = list[i].Key;
                if (!Free(a, now, eligible)) continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    string b = list[j].Key;
                    if (!Free(b, now, eligible)) continue;
                    float dx = list[i].Value.x - list[j].Value.x, dz = list[i].Value.z - list[j].Value.z;
                    if (dx * dx + dz * dz >= DragonLifeRules.GreetDistance * DragonLifeRules.GreetDistance) continue;
                    lastGreet[a] = now; lastGreet[b] = now;
                    active.Add((a, b, now + DragonLifeRules.GreetSeconds));
                    started.Add((a, b));
                    break;
                }
            }
            return started;
        }

        bool Free(string uid, double now, Func<string, bool> eligible)
        {
            if (string.IsNullOrEmpty(uid) || IsGreeting(uid)) return false;
            if (eligible != null && !eligible(uid)) return false;
            return !lastGreet.TryGetValue(uid, out double t) || now - t >= DragonLifeRules.GreetCooldownSeconds;
        }
    }

    /// <summary>
    /// Spec acceptance 3: watching the main yard for 60 s without input shows at least two lively behaviours.
    /// Counts distinct non-idle states seen per window; the debug overlay shows it.
    /// </summary>
    public sealed class LivelinessMeter
    {
        public const float WindowSeconds = 60f;
        readonly HashSet<DragonLifeState> seen = new HashSet<DragonLifeState>();
        double windowStart = double.NaN;
        public int LastWindowCount { get; private set; }
        public int CurrentCount => seen.Count;

        public void Observe(double now, DragonLifeState s)
        {
            if (double.IsNaN(windowStart)) windowStart = now;
            if (now - windowStart >= WindowSeconds) { LastWindowCount = seen.Count; seen.Clear(); windowStart = now; }
            if (s == DragonLifeState.CozyWander || s == DragonLifeState.CurledNap || s == DragonLifeState.PlayWithProp || s == DragonLifeState.DragonSocialGreet)
                seen.Add(s);
        }
    }
}
