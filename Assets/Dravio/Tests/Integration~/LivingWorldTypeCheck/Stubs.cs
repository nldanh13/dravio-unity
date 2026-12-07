// Hand-written stubs of the Unity 6 API (signatures as documented) and of the game types the Living World
// MonoBehaviours touch. Bodies are empty; this only lets dotnet build type-check the new files.
#pragma warning disable CS0067, CS0626, CS1591
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, DontSaveInEditor = 4, DontSave = 52, HideAndDontSave = 61 }
    public enum FindObjectsSortMode { None, InstanceID }
    public class Object
    {
        public string name { get; set; }
        public HideFlags hideFlags { get; set; }
        public static void Destroy(Object o) { }
        public static T FindAnyObjectByType<T>() where T : Object => null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object => Array.Empty<T>();
        public static implicit operator bool(Object o) => !ReferenceEquals(o, null);
    }
    public class ScriptableObject : Object { }
    public class Component : Object
    {
        public Transform transform => null;
        public GameObject gameObject => null;
        public T GetComponent<T>() => default;
    }
    public class Behaviour : Component { public bool enabled { get; set; } }
    public class MonoBehaviour : Behaviour { }
    public sealed class GameObject : Object
    {
        public GameObject(string name) { }
        public Transform transform => null;
        public T AddComponent<T>() where T : Component => null;
        public T GetComponent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public static GameObject Find(string name) => null;
    }
    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Vector3 eulerAngles { get; set; }
        public void SetParent(Transform p, bool worldPositionStays) { }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 zero => default;
        public static Vector3 operator +(Vector3 a, Vector3 b) => a;
        public static Vector3 operator *(Vector3 a, float k) => a;
        public static float Distance(Vector3 a, Vector3 b) => 0f;
    }
    public struct Quaternion { public static Quaternion Euler(float x, float y, float z) => default; }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1);
        public static Color Lerp(Color a, Color b, float t) => a;
    }
    public struct Ray { public Vector3 GetPoint(float d) => default; }
    public struct Plane { public Plane(Vector3 n, Vector3 p) { } public bool Raycast(Ray r, out float enter) { enter = 0; return false; } }
    public struct Rect { public Rect(float x, float y, float w, float h) { } }
    public struct Vector2 { public float x, y; public Vector2(float x,float y){this.x=x;this.y=y;} public Vector2 normalized=>this; }
    public sealed class Camera : Behaviour
    {
        public static Camera main => null;
        public Ray ViewportPointToRay(Vector3 p) => default;
        public Vector3 WorldToScreenPoint(Vector3 p) => default;
    }
    public enum LightType { Spot, Directional, Point }
    public sealed class Light : Behaviour { public Color color { get; set; } public float intensity { get; set; } public LightType type { get; set; } }
    public static class RenderSettings
    {
        public static Light sun { get; set; }
        public static bool fog { get; set; }
        public static Color fogColor { get; set; }
        public static float fogDensity { get; set; }
    }
    public class AudioClip : Object { public int samples => 0; public int frequency => 44100; }
    public enum AudioRolloffMode { Logarithmic, Linear, Custom }
    public sealed class AudioSource : Behaviour
    {
        public AudioClip clip { get; set; }
        public bool loop { get; set; }
        public bool playOnAwake { get; set; }
        public bool isPlaying => false;
        public float volume { get; set; }
        public float pitch { get; set; }
        public float spatialBlend { get; set; }
        public float dopplerLevel { get; set; }
        public float minDistance { get; set; }
        public float maxDistance { get; set; }
        public int priority { get; set; }
        public int timeSamples { get; set; }
        public AudioRolloffMode rolloffMode { get; set; }
        public Audio.AudioMixerGroup outputAudioMixerGroup { get; set; }
        public void Play() { }
        public void PlayScheduled(double time) { }
        public void Stop() { }
    }
    public sealed class AudioListener : Behaviour { }
    public static class AudioSettings { public static double dspTime => 0; }
    public enum ParticleSystemStopBehavior { StopEmittingAndClear, StopEmitting }
    public enum ParticleSystemSimulationSpace { Local, World, Custom }
    public enum ParticleSystemShapeType { Sphere, Box = 5 }
    public enum ParticleSystemRenderMode { Billboard, Stretch }
    public sealed class ParticleSystem : Component
    {
        public struct MinMaxCurve { public static implicit operator MinMaxCurve(float v) => default; }
        public struct MinMaxGradient { public static implicit operator MinMaxGradient(Color c) => default; }
        public struct MainModule
        {
            public MinMaxCurve startLifetime { get; set; }
            public MinMaxCurve startSpeed { get; set; }
            public MinMaxCurve startSize { get; set; }
            public MinMaxGradient startColor { get; set; }
            public int maxParticles { get; set; }
            public ParticleSystemSimulationSpace simulationSpace { get; set; }
        }
        public struct VelocityOverLifetimeModule
        {
            public bool enabled { get; set; }
            public ParticleSystemSimulationSpace space { get; set; }
            public MinMaxCurve x { get; set; }
            public MinMaxCurve y { get; set; }
            public MinMaxCurve z { get; set; }
        }
        public VelocityOverLifetimeModule velocityOverLifetime => default;
        public struct EmissionModule { public float rateOverTimeMultiplier { get; set; } }
        public struct ShapeModule { public ParticleSystemShapeType shapeType { get; set; } public Vector3 scale { get; set; } public Vector3 rotation { get; set; } }
        public MainModule main => default;
        public EmissionModule emission => default;
        public ShapeModule shape => default;
        public bool isPlaying => false;
        public void Play() { }
        public void Stop(bool withChildren, ParticleSystemStopBehavior b) { }
    }
    public class Renderer : Component { public Material sharedMaterial { get; set; } }
    public sealed class ParticleSystemRenderer : Renderer
    {
        public ParticleSystemRenderMode renderMode { get; set; }
        public float velocityScale { get; set; }
        public float lengthScale { get; set; }
        public float cameraVelocityScale { get; set; }
        public float minParticleSize { get; set; }
    }
    public sealed class Shader : Object { public static Shader Find(string n) => null; }
    public class Material : Object
    {
        public Material(Shader s) { }
        public Color color { get; set; }
        public bool HasProperty(string name)=>false;
        public void SetColor(string name,Color value) { }
        public void SetFloat(string name,float value) { }
        public void EnableKeyword(string keyword) { }
        public void DisableKeyword(string keyword) { }
        public void SetOverrideTag(string tag,string value) { }
        public int renderQueue { get; set; }
    }
    namespace Rendering
    {
        public enum BlendMode { SrcAlpha=5, OneMinusSrcAlpha=10 }
        public enum RenderQueue { Transparent=3000 }
    }
    public static class Time
    {
        public static float unscaledTime => 0f;
        public static float unscaledDeltaTime => 0f;
        public static double unscaledTimeAsDouble => 0;
    }
    public static class Mathf
    {
        public static float Clamp01(float v) => v;
        public static float Clamp(float v, float a, float b) => v;
        public static int Clamp(int v, int a, int b) => v;
        public static float Max(float a, float b) => a;
        public static int Max(int a, int b) => a;
        public const float Deg2Rad=(float)(Math.PI/180.0);
        public static float Sin(float a) => 0f;
        public static float Cos(float a) => 0f;
    }
    public static class Random { public static float value => 0f; public static float Range(float a, float b) => a; }
    public static class PlayerPrefs
    {
        public static float GetFloat(string k, float d) => d;
        public static void SetFloat(string k, float v) { }
        public static int GetInt(string k, int d) => d;
        public static void SetInt(string k, int v) { }
    }
    public static class Debug { public static void LogWarning(object m) { } public static void LogError(object m) { } }
    public static class Screen { public static int height => 0; }
    public static class Resources { public static T Load<T>(string path) where T : Object => null; }
    public enum FontStyle { Normal, Bold }
    public enum TextAnchor { UpperLeft, MiddleCenter = 4 }
    public sealed class GUIContent { public GUIContent(string t) { } }
    public sealed class GUIStyle
    {
        public GUIStyle(GUIStyle other) { }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public Vector2 CalcSize(GUIContent c) => default;
    }
    public sealed class GUISkin : Object { public GUIStyle button => null; public GUIStyle label => null; }
    public static class GUI
    {
        public static GUISkin skin => null;
        public static Color color { get; set; }
        public static bool Button(Rect r, string t, GUIStyle s) => false;
        public static void Label(Rect r, string t, GUIStyle s) { }
    }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    [AttributeUsage(AttributeTargets.Method)] public sealed class ContextMenu : Attribute { public ContextMenu(string n) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CreateAssetMenuAttribute : Attribute { public string menuName, fileName; }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
}

namespace UnityEngine.Audio
{
    public class AudioMixerGroup : Object { }
    public class AudioMixer : Object
    {
        public AudioMixerGroup[] FindMatchingGroups(string subPath) => null;
        public bool GetFloat(string name, out float value) { value = 0; return false; }
        public bool SetFloat(string name, float value) => false;
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { }
    public enum LoadSceneMode { Single, Additive }
    public static class SceneManager { public static event Action<Scene, LoadSceneMode> sceneLoaded; }
}

namespace UnityEngine.InputSystem
{
    public class ButtonControl { public bool isPressed => false; public bool wasPressedThisFrame => false; }
    public sealed class Keyboard
    {
        public static Keyboard current => null;
        public ButtonControl shiftKey => null;
        public ButtonControl wKey => null;
        public ButtonControl mKey => null;
    }
}

// ---- game types (only the members the Living World layer uses) ----
namespace Dravio.Platform
{
    using Dravio.Domain;
    using Dravio.Domain.Core;
    public sealed class GameSession
    {
        public event Action<IReadOnlyList<DomainEvent>> DomainEvents;
        public GameState State => null;
        public DomainError Send(Func<string, GameCommand> build) => null;
    }
}
namespace Dravio.Platform.Unity
{
    public sealed class DravioSessionHost : UnityEngine.MonoBehaviour { public Dravio.Platform.GameSession Session => null; }
}
namespace Dravio.EnvironmentArt
{
    public sealed class EnvironmentWind : UnityEngine.MonoBehaviour { public float strength = 1f; public UnityEngine.Vector2 Direction=>new UnityEngine.Vector2(.85f,.35f).normalized; }
}
namespace Dravio.Character
{
    public enum DragonLocomotion { Idle = 0, Walk = 1, Run = 2, Swim = 3, Fly = 4, Burrow = 5, Sleep = 6, Rest = 7, Bask = 8, SwimIdle = 9, SwimRest = 10, SwimSurface = 11, Perch = 12, Glide = 13 }
    public enum DragonInteraction { None = 0, Eat = 1, Happy = 2, Drink = 3, Wake = 4, Stretch = 5, LookAround = 6, Curious = 7, Greet = 8, Nuzzle = 16 }
    public sealed class DragonVisualInstance { public DragonLocomotion ShownLocomotion => 0; public DragonInteraction CurrentInteraction => 0; public bool LookActive => false; }
    public sealed class DragonVisualManager : UnityEngine.MonoBehaviour
    {
        public bool TryGet(string uid, out DragonVisualInstance instance) { instance = null; return false; }
        public void SetLook(string uid, bool active, UnityEngine.Vector3 worldTarget, float weight, float hold) { }
    }
}
namespace Dravio
{
    public sealed class IslandCamera : UnityEngine.MonoBehaviour { public bool TryLookTarget(out UnityEngine.Vector3 t) { t = default; return false; } }
    public sealed class LivingSanctuaryPresentation : UnityEngine.MonoBehaviour
    {
        public void ResidentAnchors(List<KeyValuePair<string, UnityEngine.Vector3>> into) { }
        public bool RequestNap(string uid, float seconds) => false;
        public bool Napping(string uid) => false;
        public bool FocusDragon(string uid) => false;
    }
}
