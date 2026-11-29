using UnityEngine;

namespace Dravio.Audio
{
    /// <summary>
    /// The diorama camera sits 36–64 m from what it frames, beyond the 32 m reach of the 3D ambience (spec §2.1).
    /// This moves hearing to where the player is looking: one AudioListener at the camera's look-at point, turned
    /// like the camera so left/right panning still matches the screen. The camera's own listener is disabled
    /// while this is active and restored when it is removed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DioramaAudioListener : MonoBehaviour
    {
        public IslandCamera islandCamera;
        [Tooltip("Metres above the look-at point (ears slightly above the ground).")]
        public float height = 4f;
        AudioListener own, replaced;

        void OnEnable()
        {
            var go = new GameObject("Audio Listener (diorama focus)") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l != null && l.enabled) { replaced = l; l.enabled = false; break; }
            own = go.AddComponent<AudioListener>();
        }

        void OnDisable()
        {
            if (own != null) Destroy(own.gameObject);
            if (replaced != null) replaced.enabled = true;
            own = null; replaced = null;
        }

        void LateUpdate()
        {
            if (own == null) return;
            if (islandCamera == null) islandCamera = FindAnyObjectByType<IslandCamera>();
            var cam = Camera.main;
            Vector3 focus;
            if (islandCamera != null && islandCamera.TryLookTarget(out var t)) focus = t;
            else if (cam != null && new Plane(Vector3.up, Vector3.zero).Raycast(cam.ViewportPointToRay(new Vector3(.5f, .5f, 0f)), out float d))
                focus = cam.ViewportPointToRay(new Vector3(.5f, .5f, 0f)).GetPoint(d);
            else if (cam != null) focus = cam.transform.position;
            else return;
            float yaw = cam != null ? cam.transform.eulerAngles.y : 0f;
            own.transform.SetPositionAndRotation(focus + Vector3.up * height, Quaternion.Euler(0f, yaw, 0f));
        }
    }
}
