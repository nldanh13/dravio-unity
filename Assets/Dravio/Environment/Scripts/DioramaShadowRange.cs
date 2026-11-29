using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dravio.EnvironmentArt
{
    // The diorama cameras sit 60-100 m from the island, beyond the 50 m URP shadow distance, so nothing
    // casts shadows. This lifts the pipeline shadow distance for the frame and restores it afterwards.
    // It runs at beginContextRendering (before URP builds per-camera data and shadow culling) — changing it
    // in beginCameraRendering was too late, so the shadow pass still used the 50 m value.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class DioramaShadowRange : MonoBehaviour
    {
        [Tooltip("Shadow distance never drops below this while the diorama camera renders.")]
        public float minimumDistance=145f;
        [Tooltip("Extra metres past the camera-to-island distance, so the far islands keep shadows too.")]
        public float margin=70f;
        public const float MaximumDistance=260f;

        UniversalRenderPipelineAsset active;
        float previous;
        Camera cam;

        void OnEnable()
        {
            cam=GetComponent<Camera>();
            RenderPipelineManager.beginContextRendering += Begin;
            RenderPipelineManager.endContextRendering += End;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginContextRendering -= Begin;
            RenderPipelineManager.endContextRendering -= End;
            Restore();
        }

        /// <summary>Shadow distance that covers the island from this camera (pure, used by tests and the Editor fix tool).</summary>
        public static float Required(float cameraToIslandCentre,float minimum,float extra)
            =>Mathf.Clamp(Mathf.Max(minimum,cameraToIslandCentre+extra),0f,MaximumDistance);

        /// <summary>
        /// Tier-aware range: the tier's own shadow distance is the floor, and the margin past the island centre shrinks
        /// on lower tiers (Low 25 m, Medium 45 m, High the full margin) so Low keeps its cheaper shadows.
        /// </summary>
        public static float RequiredForTier(float cameraToIslandCentre,Dravio.DravioQualityTier tier,float minimum,float extra)
        {
            var p=Dravio.DravioQualityTiers.Of(tier);
            float tierExtra=tier==Dravio.DravioQualityTier.Low?Mathf.Min(extra,25f):tier==Dravio.DravioQualityTier.Medium?Mathf.Min(extra,45f):extra;
            float floor=tier==Dravio.DravioQualityTier.High?Mathf.Max(minimum,p.ShadowDistance):p.ShadowDistance;
            return Required(cameraToIslandCentre,floor,tierExtra);
        }

        void Begin(ScriptableRenderContext context,System.Collections.Generic.List<Camera> cameras)
        {
            if(active!=null || cam==null || !cam.isActiveAndEnabled || !cameras.Contains(cam)) return;
            var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipeline==null) return;
            float needed=RequiredForTier(cam.transform.position.magnitude,Dravio.DravioQualityRuntime.Current,minimumDistance,margin);
            if(pipeline.shadowDistance>=needed) return;
            active=pipeline;
            previous=active.shadowDistance;
            active.shadowDistance=needed;
        }
        void End(ScriptableRenderContext context,System.Collections.Generic.List<Camera> cameras)=>Restore();
        void Restore()
        {
            if(active==null) return;
            active.shadowDistance=previous;
            active=null;
        }
    }
}
