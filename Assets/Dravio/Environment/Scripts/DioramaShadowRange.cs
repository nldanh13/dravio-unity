using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dravio.EnvironmentArt
{
    // Only the diagnostic overview needs a range longer than the gameplay camera.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class DioramaShadowRange : MonoBehaviour
    {
        UniversalRenderPipelineAsset active;
        float previous;
        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            Restore();
        }
        void Begin(ScriptableRenderContext context, Camera camera)
        {
            if(camera.gameObject!=gameObject || active!=null) return;
            var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipeline==null || pipeline.shadowDistance>=145f) return;
            active=pipeline;
            previous=active.shadowDistance;
            active.shadowDistance=145f;
        }
        void End(ScriptableRenderContext context, Camera camera)
        {
            if(camera.gameObject==gameObject) Restore();
        }
        void Restore()
        {
            if(active==null) return;
            active.shadowDistance=previous;
            active=null;
        }
    }
}
