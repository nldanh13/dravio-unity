using UnityEngine;
using UnityEngine.InputSystem;

namespace Dravio
{
    /// <summary>
    /// Android Back button (the Input System reports it as Escape). Every screen that closes something on Back calls
    /// <see cref="Consume"/>; when nothing did this frame, the app goes to the background like any Android app (the
    /// session saves on pause), instead of doing nothing. Desktop Escape is unchanged.
    /// </summary>
    public static class MobileBack
    {
        static int consumedFrame = -1;

        public static bool Pressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        /// <summary>A screen closed something on this Back press.</summary>
        public static void Consume() => consumedFrame = Time.frameCount;

        public static bool ConsumedThisFrame => consumedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!Application.isMobilePlatform || Object.FindAnyObjectByType<Root>() != null) return;
            var go = new GameObject("Mobile Back Button") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Root>();
        }

        /// <summary>Runs after every Update: Back that closed nothing sends the app to the background.</summary>
        [DefaultExecutionOrder(10000)]
        sealed class Root : MonoBehaviour
        {
            void LateUpdate()
            {
                if (!Pressed || ConsumedThisFrame) return;
                MoveAppToBack();
            }
        }

        public static void MoveAppToBack()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call<bool>("moveTaskToBack", true);
            }
            catch (System.Exception e) { Debug.LogWarning("[Dravio] Back: " + e.Message); }
#endif
        }
    }
}
