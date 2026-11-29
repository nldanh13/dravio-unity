using System.Collections.Generic;
using Dravio.Audio;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.EnvironmentArt;
using Dravio.Platform;
using Dravio.Platform.Unity;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dravio.LivingWorld
{
    /// <summary>
    /// Spec §3 light weather on the diorama: sun tint, wind, petals, a soft sunshower, cool mist. Reads the Domain
    /// (open hazards, health cases, unlocked zones) and sends only the existing Pet command when the player warms a
    /// dragon during mist. It never changes expedition timers or harvest yields (see
    /// <see cref="SanctuaryWeatherPolicy.ProposedHarvestMultiplier"/>).
    ///
    /// Debug: Shift+W cycles the weather, Shift+M forces CloudMist (Editor and development builds).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SanctuaryWeatherController : MonoBehaviour
    {
        public SanctuaryAudioBank bank;
        public Light sun;
        public EnvironmentWind wind;
        public LivingSanctuaryPresentation sanctuary;
        public SanctuaryLightingMode lightingMode = SanctuaryLightingMode.FixedDay;
        public int seed = 1957;
        [Range(0f, 1f)] public float weatherAudioLevel = .6f;
        [Tooltip("Particle systems found by name and scaled by the weather (diorama VFX prefabs).")]
        public string petalsName = "VFX_CherryPetals", ripplesName = "VFX_LotusPondRipples", butterfliesName = "VFX_GoldenButterflies";

        public const string LightingPref = "dravio.lighting.mode";
        SanctuaryWeatherDirector director;
        readonly MistCarePrompts care = new MistCarePrompts();
        readonly List<string> openCases = new List<string>();
        readonly List<string> residents = new List<string>();
        readonly List<KeyValuePair<string, Vector3>> anchors = new List<KeyValuePair<string, Vector3>>();
        Color baseColor = Color.white; float baseIntensity = 1f, baseWind = 1f, baseFog;
        Color baseFogColor;
        bool captured;
        AudioSource rainSource, breezeSource;
        ParticleSystem rain;
        Material rainMaterial;
        readonly Dictionary<string, (ParticleSystem ps, float rate)> vfx = new Dictionary<string, (ParticleSystem, float)>();
        DravioSessionHost host;
        GameSession session;
        WeatherState lastState;
        float nextScan;
        GUIStyle bubble;

        public WeatherState Current => director != null ? director.Current : WeatherState.SunnyMeadow;
        public IReadOnlyList<string> CarePrompts => care.Prompts;
        /// <summary>Mist care resolved this session. The Domain has no ResolvedHealthEvents counter yet (see PR notes).</summary>
        public int ResolvedMistCare => care.ResolvedThisSession;

        void Awake()
        {
            director = new SanctuaryWeatherDirector(seed);
            lightingMode = (SanctuaryLightingMode)Mathf.Clamp(PlayerPrefs.GetInt(LightingPref, (int)lightingMode), 0, 1);
        }

        void Start()
        {
            if (bank == null) bank = SanctuaryAudioBank.Load();
            if (bank != null)
            {
                rainSource = Bed("Weather rain", bank.rainLoop);
                breezeSource = Bed("Weather breeze", bank.breezeLoop);
            }
        }

        void OnDestroy() { if (session != null) session.DomainEvents -= OnEvents; Restore(); if(rainMaterial!=null)Destroy(rainMaterial); }

        public void SetLightingMode(SanctuaryLightingMode mode)
        {
            lightingMode = mode;
            PlayerPrefs.SetInt(LightingPref, (int)mode);
        }

        /// <summary>Debug / QA: jump to a weather state (acceptance 4 uses CloudMistEvent).</summary>
        public void Force(WeatherState s)
        {
            director.Force(s);
            if (s == WeatherState.CloudMistEvent) BeginCare();
        }
        [ContextMenu("Debug: CloudMist")] void DebugMist() => Force(WeatherState.CloudMistEvent);
        [ContextMenu("Debug: Sunny")] void DebugSunny() => Force(WeatherState.SunnyMeadow);

        AudioSource Bed(string name, AudioClip clip)
        {
            if (clip == null) return null;
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.spatialBlend = 0f; s.volume = 0f; s.priority = 140; s.playOnAwake = false;
            s.outputAudioMixerGroup = DravioAudioMixerBridge.GroupOf(AudioBus.Ambience);
            s.Play();
            return s;
        }

        void Capture()
        {
            if (sun == null) sun = RenderSettings.sun;
            if (sun == null)
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
            if (wind == null) wind = FindAnyObjectByType<EnvironmentWind>();
            if (sun == null) return;
            baseColor = sun.color; baseIntensity = sun.intensity;
            if (wind != null) baseWind = wind.strength;
            baseFog = RenderSettings.fogDensity; baseFogColor = RenderSettings.fogColor;
            captured = true;
        }

        void Restore()
        {
            if (!captured) return;
            if (sun != null) { sun.color = baseColor; sun.intensity = baseIntensity; }
            if (wind != null) wind.strength = baseWind;
            RenderSettings.fogDensity = baseFog; RenderSettings.fogColor = baseFogColor;
            foreach (var v in vfx.Values) if (v.ps != null) { var e = v.ps.emission; e.rateOverTimeMultiplier = v.rate; }
        }

        GameState State => session?.State;

        void Update()
        {
            if (session == null)
            {
                if (host == null) host = FindAnyObjectByType<DravioSessionHost>();
                if (host != null && host.Session != null) { session = host.Session; session.DomainEvents += OnEvents; }
            }
            if (sanctuary == null) sanctuary = FindAnyObjectByType<LivingSanctuaryPresentation>();
            if (!captured) Capture();
            DebugKeys();

            var state = State;
            bool hazard = SanctuaryWeatherPolicy.DomainHazardOpen(state);
            SanctuaryWeatherPolicy.OpenCareDragons(state, openCases);
            care.Sync(openCases);
            director.Step(Time.unscaledDeltaTime, SanctuaryWeatherPolicy.MistAllowed(state), care.Outstanding, hazard);
            if (director.Current != lastState)
            {
                if (director.Current == WeatherState.CloudMistEvent) BeginCare();
                else care.Clear();
                lastState = director.Current;
            }
            Apply(SanctuaryWeatherPolicy.ApplyLighting(director.Look, lightingMode));
        }

        void BeginCare()
        {
            residents.Clear();
            if (sanctuary != null) { sanctuary.ResidentAnchors(anchors); foreach (var a in anchors) residents.Add(a.Key); }
            SanctuaryWeatherPolicy.OpenCareDragons(State, openCases);
            care.Begin(openCases, residents, seed + (int)(Time.unscaledTime * 10));
        }

        void DebugKeys()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var k = Keyboard.current;
            if (k == null || !k.shiftKey.isPressed) return;
            if (k.wKey.wasPressedThisFrame) Force((WeatherState)(((int)director.Current + 1) % 4));
            if (k.mKey.wasPressedThisFrame) Force(WeatherState.CloudMistEvent);
#endif
        }

        void Apply(WeatherLook l)
        {
            if (captured && sun != null)
            {
                var sunny = SanctuaryWeatherPolicy.Look(WeatherState.SunnyMeadow);
                sun.color = new Color(baseColor.r * l.LightR / sunny.LightR, baseColor.g * l.LightG / sunny.LightG, baseColor.b * l.LightB / sunny.LightB, baseColor.a);
                sun.intensity = baseIntensity * Mathf.Max(SanctuaryWeatherPolicy.MinLightIntensity, l.LightIntensity);
                if (wind != null) wind.strength = baseWind * l.WindSpeed;
                if (RenderSettings.fog)
                {
                    // Mist is pale blue-white, so it lifts the horizon instead of darkening it.
                    RenderSettings.fogColor = Color.Lerp(baseFogColor, new Color(.84f, .91f, .97f), .6f * l.Mist);
                    RenderSettings.fogDensity = baseFog * (1f + .8f * l.Mist);
                }
            }
            if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + 3f; ScanVfx(); }
            Scale(petalsName, l.PetalDensity);
            Scale(ripplesName, l.Ripples);
            Scale(butterfliesName, l.Butterflies);
            UpdateRain(l.Rain);
            float gain = weatherAudioLevel * DravioAudioMixerBridge.GainOf(AudioBus.Ambience);
            if (rainSource != null) rainSource.volume = l.RainAudio * gain;
            if (breezeSource != null) breezeSource.volume = l.WindAudio * gain;
        }

        void ScanVfx()
        {
            foreach (var n in new[] { petalsName, ripplesName, butterfliesName })
            {
                if (string.IsNullOrEmpty(n) || (vfx.TryGetValue(n, out var have) && have.ps != null)) continue;
                var go = GameObject.Find(n);
                var ps = go != null ? go.GetComponentInChildren<ParticleSystem>() : null;
                if (ps != null) vfx[n] = (ps, ps.emission.rateOverTimeMultiplier);
            }
        }

        void Scale(string n, float k)
        {
            if (n == null || !vfx.TryGetValue(n, out var v) || v.ps == null) return;
            var e = v.ps.emission; e.rateOverTimeMultiplier = v.rate * k;
        }

        /// <summary>Soft, fine sunshower streaks aligned with the actual world wind.</summary>
        void UpdateRain(float amount)
        {
            if (amount <= .01f) { if (rain != null && rain.isPlaying) rain.Stop(true, ParticleSystemStopBehavior.StopEmitting); return; }
            if (rain == null) rain = BuildRain();
            if (rain == null) return;
            var cam = Camera.main;
            if (cam != null)
            {
                var ray = cam.ViewportPointToRay(new Vector3(.5f, .5f, 0f));
                if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d)) rain.transform.position = ray.GetPoint(d) + Vector3.up * 18f;
            }
            // World-space velocity keeps the emitter horizontal and the streaks aligned with the wind.
            var direction=wind!=null?wind.Direction: new Vector2(.85f,.35f).normalized;
            float angle=11f*Mathf.Deg2Rad;
            var velocity=rain.velocityOverLifetime;
            velocity.x=16f*Mathf.Sin(angle)*direction.x;
            velocity.y=-16f*Mathf.Cos(angle);
            velocity.z=16f*Mathf.Sin(angle)*direction.y;
            var e = rain.emission; e.rateOverTimeMultiplier = 260f * amount;
            if (!rain.isPlaying) rain.Play();
        }

        ParticleSystem BuildRain()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;
            var go = new GameObject("Weather sunshower") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 1.1f; main.startSpeed = 0f; main.startSize = .025f; main.maxParticles = 600;
            main.startColor = new Color(.91f, .96f, 1f, .26f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(48f, 1f, 48f);
            shape.rotation = Vector3.zero;
            var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=16f*Mathf.Sin(11f*Mathf.Deg2Rad);velocity.y=-16f*Mathf.Cos(11f*Mathf.Deg2Rad);velocity.z=0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .045f; r.lengthScale = .85f;
            r.cameraVelocityScale=0f; r.minParticleSize=0f;
            // Alpha is applied once, by the particle colour. Explicit transparent blending avoids
            // the URP particle shader's opaque material defaults when created from code.
            rainMaterial=new Material(shader){hideFlags=HideFlags.DontSave};
            if(rainMaterial.HasProperty("_BaseColor"))rainMaterial.SetColor("_BaseColor",Color.white);
            if(rainMaterial.HasProperty("_Color"))rainMaterial.SetColor("_Color",Color.white);
            if(rainMaterial.HasProperty("_Surface"))rainMaterial.SetFloat("_Surface",1);
            if(rainMaterial.HasProperty("_Blend"))rainMaterial.SetFloat("_Blend",0);
            if(rainMaterial.HasProperty("_SrcBlend"))rainMaterial.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if(rainMaterial.HasProperty("_DstBlend"))rainMaterial.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if(rainMaterial.HasProperty("_ZWrite"))rainMaterial.SetFloat("_ZWrite",0);
            if(rainMaterial.HasProperty("_AlphaClip"))rainMaterial.SetFloat("_AlphaClip",0);
            rainMaterial.DisableKeyword("_ALPHATEST_ON");
            rainMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            rainMaterial.SetOverrideTag("RenderType","Transparent");
            rainMaterial.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
            r.sharedMaterial=rainMaterial;
            return ps;
        }

        void OnEvents(IReadOnlyList<DomainEvent> events)
        {
            foreach (var e in events)
                if (e is DragonPetted p && care.IsCosmetic(p.DragonUid)) care.Resolve(p.DragonUid);
        }

        void WarmUp(string uid)
        {
            if (session == null || uid == null) return;
            if (!care.IsCosmetic(uid)) { sanctuary?.FocusDragon(uid); return; } // real case: open it in the care flow
            var error = session.Send(id => new PetCommand(id, uid));
            // Pet on cooldown still counts as the warm-up the player gave; Bond follows Domain rules either way.
            if (error != null && error.Code == DomainErrorCode.PetCooldown) care.Resolve(uid);
        }

        void OnGUI()
        {
            if (CozyOverlay.Hidden) return;
            if (care.Prompts.Count == 0 || sanctuary == null || Camera.main == null) return;
            if (bubble == null) bubble = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Max(12, Screen.height / 48) };
            sanctuary.ResidentAnchors(anchors);
            foreach (var a in anchors)
            {
                if (!ContainsPrompt(a.Key)) continue;
                var sp = Camera.main.WorldToScreenPoint(a.Value + Vector3.up * .4f);
                if (sp.z <= 0f) continue;
                string label = care.IsCosmetic(a.Key) ? "Cần sưởi ấm" : "Cần chăm sóc";
                var size = bubble.CalcSize(new GUIContent(label));
                var rect = new Rect(sp.x - size.x / 2f, Screen.height - sp.y - size.y, size.x, size.y);
                if (GUI.Button(rect, label, bubble)) WarmUp(a.Key);
            }
        }

        bool ContainsPrompt(string uid) { foreach (var p in care.Prompts) if (p == uid) return true; return false; }
    }
}
