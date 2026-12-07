using System.Collections.Generic;
using Dravio.Audio;
using Dravio.Character;
using Dravio.Domain.Core;
using Dravio.Platform;
using Dravio.Platform.Unity;
using UnityEngine;

namespace Dravio.LivingWorld
{
    /// <summary>
    /// Spec §4: the seven dragon states made readable. Movement stays with the Domain behaviour engine and
    /// LivingSanctuaryPresentation; this adds the cues on top: head turns to a close camera, cosy naps by the nest
    /// and cherry tree (the existing cosmetic doze), Zzz / hearts / notes bubbles, prop-play and greet sounds, and
    /// a level-up flourish. Read-only on the Domain: it never sends a command.
    /// </summary>
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class DragonLifeCues : MonoBehaviour
    {
        public LivingSanctuaryPresentation sanctuary;
        public DragonVisualManager visuals;
        [Tooltip("Chance per idle beat that a dragon near a nap spot curls up.")]
        [Range(0f, 1f)] public float napChance = .35f;
        public bool showDebugLabel;
        /// <summary>Set by the corner HUD while a modal or the drawer is open: OnGUI cues draw above every canvas, so they pause.</summary>
        public static bool HiddenByModal;

        sealed class Track
        {
            public DragonLifeState state;
            public DragonLifeView view;
            public float pet = float.MaxValue, fed = float.MaxValue, level = float.MaxValue;
            public float idleFor, napCooldown;
            public int beat;
        }

        readonly Dictionary<string, Track> tracks = new Dictionary<string, Track>();
        readonly List<KeyValuePair<string, Vector3>> anchors = new List<KeyValuePair<string, Vector3>>();
        readonly List<KeyValuePair<string, (float x, float z)>> flat = new List<KeyValuePair<string, (float x, float z)>>();
        readonly List<(float x, float z)> napSpots = new List<(float x, float z)>();
        readonly DragonGreetPairing greet = new DragonGreetPairing();
        readonly LivelinessMeter meter = new LivelinessMeter();
        DravioSessionHost host;
        GameSession session;
        float nextSpotScan;
        GUIStyle cue;

        public DragonLifeState StateOf(string uid) => uid != null && tracks.TryGetValue(uid, out var t) ? t.state : DragonLifeState.IdleLookAround;
        public int LivelyStatesLastMinute => meter.LastWindowCount;

        void OnDestroy() { if (session != null) session.DomainEvents -= OnEvents; }

        Track Get(string uid)
        {
            if (!tracks.TryGetValue(uid, out var t)) { t = new Track(); tracks[uid] = t; }
            return t;
        }

        void OnEvents(IReadOnlyList<DomainEvent> events)
        {
            foreach (var e in events)
            {
                if (e is DragonPetted p && p.DragonUid != null) Get(p.DragonUid).pet = 0f;
                else if (e is FoodConsumed f && f.DragonUid != null) Get(f.DragonUid).fed = 0f;
                else if (e is StageChanged s && s.DragonUid != null) Get(s.DragonUid).level = 0f;
            }
        }

        void Update()
        {
            if (session == null)
            {
                if (host == null) host = FindAnyObjectByType<DravioSessionHost>();
                if (host != null && host.Session != null) { session = host.Session; session.DomainEvents += OnEvents; }
            }
            if (sanctuary == null) sanctuary = FindAnyObjectByType<LivingSanctuaryPresentation>();
            if (visuals == null) visuals = FindAnyObjectByType<DragonVisualManager>();
            if (sanctuary == null || visuals == null) return;
            if (Time.unscaledTime >= nextSpotScan) { nextSpotScan = Time.unscaledTime + 5f; ScanNapSpots(); }

            float dt = Time.unscaledDeltaTime;
            double now = Time.unscaledTimeAsDouble;
            var cam = Camera.main;
            sanctuary.ResidentAnchors(anchors);
            flat.Clear();
            foreach (var a in anchors) flat.Add(new KeyValuePair<string, (float x, float z)>(a.Key, (a.Value.x, a.Value.z)));

            foreach (var pair in greet.Step(now, flat, uid => Eligible(uid)))
            {
                if (TryAnchor(pair.a, out var pa) && TryAnchor(pair.b, out var pb)) SanctuaryAudio.FireAt(SanctuarySfxCatalog.Greet, (pa + pb) * .5f);
                else SanctuaryAudio.Fire(SanctuarySfxCatalog.Greet);
            }

            foreach (var a in anchors)
            {
                var t = Get(a.Key);
                t.pet += dt; t.fed += dt; t.level += dt; t.napCooldown -= dt;
                if (!visuals.TryGet(a.Key, out var inst)) continue;
                var input = DragonLifeInput.Quiet;
                input.SincePet = t.pet; input.SinceFed = t.fed; input.SinceLevelUp = t.level;
                var loco = inst.ShownLocomotion;
                var act = inst.CurrentInteraction;
                input.Sleeping = loco == DragonLocomotion.Sleep || sanctuary.Napping(a.Key);
                input.Walking = loco == DragonLocomotion.Walk || loco == DragonLocomotion.Run || loco == DragonLocomotion.Swim || loco == DragonLocomotion.Glide;
                input.Eating = act == DragonInteraction.Eat;
                input.Playing = act == DragonInteraction.Happy || act == DragonInteraction.Curious;
                input.SocialInteracting = act == DragonInteraction.Greet || act == DragonInteraction.Nuzzle || greet.IsGreeting(a.Key);
                input.CameraDistance = cam != null ? Vector3.Distance(cam.transform.position, a.Value) : float.MaxValue;
                var view = DragonLifeRules.Classify(input);
                if (view.State != t.state) Enter(a.Key, t, view.State, a.Value);
                t.view = view;
                meter.Observe(now, view.State);

                if (view.State == DragonLifeState.IdleLookAround)
                {
                    t.idleFor += dt;
                    if (t.idleFor >= DragonLifeRules.IdleSeconds(a.Key, t.beat)) { t.idleFor = 0f; t.beat++; MaybeNap(a.Key, t, a.Value); }
                }
                else t.idleFor = 0f;
            }
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || visuals == null) return;
            foreach (var kv in tracks)
            {
                if (!kv.Value.view.LookAtCamera || !visuals.TryGet(kv.Key, out var inst) || inst.LookActive) continue;
                visuals.SetLook(kv.Key, true, cam.transform.position, .45f, .6f);
            }
        }

        bool Eligible(string uid)
        {
            if (!visuals.TryGet(uid, out var inst)) return false;
            if (inst.ShownLocomotion == DragonLocomotion.Sleep || sanctuary.Napping(uid)) return false;
            if (inst.CurrentInteraction != DragonInteraction.None) return false; // already in a Domain social / reaction
            return true;
        }

        void Enter(string uid, Track t, DragonLifeState next, Vector3 at)
        {
            t.state = next;
            if (next == DragonLifeState.PlayWithProp)
            {
                var species = session?.State?.FindDragon(uid)?.SpeciesId;
                var sfx = DragonLifeRules.EnterSfx(next, DragonLifeRules.PropFor(species));
                if (sfx != null) SanctuaryAudio.FireAt(sfx, at);
            }
        }

        void MaybeNap(string uid, Track t, Vector3 at)
        {
            if (t.napCooldown > 0f || napSpots.Count == 0) return;
            if (!DragonLifeRules.NearNapSpot(at.x, at.z, napSpots)) return;
            if (Random.value > napChance) return;
            if (sanctuary.RequestNap(uid, Random.Range(10f, 20f))) t.napCooldown = 90f;
        }

        void ScanNapSpots()
        {
            napSpots.Clear();
            foreach (var n in DragonLifeRules.NapLandmarks)
            {
                var go = GameObject.Find(n);
                if (go != null) napSpots.Add((go.transform.position.x, go.transform.position.z));
            }
        }

        bool TryAnchor(string uid, out Vector3 p)
        {
            foreach (var a in anchors) if (a.Key == uid) { p = a.Value; return true; }
            p = default; return false;
        }

        void OnGUI()
        {
            if (CozyOverlay.Hidden || HiddenByModal) return;
            var cam = Camera.main;
            if (cam == null || anchors.Count == 0) return;
            if (cue == null) cue = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 36), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            float bob = Mathf.Sin(Time.unscaledTime * 2.2f) * 6f;
            foreach (var a in anchors)
            {
                if (!tracks.TryGetValue(a.Key, out var t)) continue;
                string text = t.view.ShowZzz ? "z Z z" : t.view.ShowHearts ? "♥ ♥" : t.view.ShowNotes ? "♪ ♥ ♪" :
                    t.view.LevelUpSpin ? "★ Lên cấp! ★" : null;
                if (showDebugLabel) text = (text != null ? text + "\n" : "") + t.state;
                if (text == null) continue;
                var sp = cam.WorldToScreenPoint(a.Value + Vector3.up * .25f);
                if (sp.z <= 0f) continue;
                var c = GUI.color;
                GUI.color = t.view.ShowZzz ? new Color(.85f, .9f, 1f, .9f) : t.view.LevelUpSpin ? new Color(1f, .86f, .4f) : new Color(1f, .55f, .7f);
                GUI.Label(new Rect(sp.x - 90f, Screen.height - sp.y - 40f + bob, 180f, 40f), text, cue);
                GUI.color = c;
            }
        }
    }
}
