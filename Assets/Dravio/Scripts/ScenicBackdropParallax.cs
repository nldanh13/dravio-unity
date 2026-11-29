using UnityEngine;

namespace Dravio
{
    // A camera-facing background quad, before opaque world geometry. No raycast or gameplay input.
    [DisallowMultipleComponent]
    public sealed class ScenicBackdropParallax : MonoBehaviour
    {
        public Camera targetCamera;
        public MeshRenderer surface;
        public Texture2D backdrop;
        [Range(.05f,.08f)] public float parallax=.065f;
        MaterialPropertyBlock properties;
        IslandCamera island;

        void OnEnable(){properties=new MaterialPropertyBlock();}
        void LateUpdate(){RefreshBackdrop();}
        public void RefreshBackdrop()
        {
            if(targetCamera==null || surface==null || backdrop==null || targetCamera.orthographic)return;
            if(properties==null)properties=new MaterialPropertyBlock();
            var cam=targetCamera;
            float aspect=Mathf.Max(.1f,cam.aspect),imageAspect=backdrop.width/(float)Mathf.Max(1,backdrop.height);
            float depth=Mathf.Max(cam.nearClipPlane+.1f,cam.farClipPlane*.96f);
            float half=depth*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
            transform.localPosition=new Vector3(0,0,depth);
            transform.localRotation=Quaternion.identity;
            transform.localScale=new Vector3(2*half*aspect*1.003f,2*half*1.003f,1f);
            var pose=DioramaCameraMath.PoseOf(DioramaAnchor.Overview);
            if(Application.isPlaying && island==null)island=FindFirstObjectByType<IslandCamera>();
            float distance=island!=null && island.InDiorama?island.RigPose.Distance:pose.Distance;
            var reference=new Vector3(pose.Target.X,pose.Target.Y,pose.Target.Z);
            Vector3 look=cam.transform.position+cam.transform.forward*distance;
            // Cover rather than stretch, then overscan to reserve space for bounded parallax.
            float zoomCrop=Mathf.Clamp(1+(distance/pose.Distance-1)*parallax,.94f,1.06f);
            float cx=Mathf.Min(1f,aspect/imageAspect)*.86f*zoomCrop;
            float cy=Mathf.Min(1f,imageAspect/aspect)*.86f*zoomCrop;
            float worldH=Mathf.Max(1f,2*pose.Distance*Mathf.Tan(pose.Fov*Mathf.Deg2Rad*.5f));
            var delta=look-reference;
            float x=Mathf.Clamp(Vector3.Dot(delta,cam.transform.right)/Mathf.Max(1,worldH*aspect)*parallax,-(1-cx)*.5f,(1-cx)*.5f);
            float y=Mathf.Clamp(Vector3.Dot(delta,cam.transform.up)/worldH*parallax,-(1-cy)*.5f,(1-cy)*.5f);
            surface.GetPropertyBlock(properties);
            properties.SetVector("_Crop",new Vector4(cx,cy,(1-cx)*.5f+x,(1-cy)*.5f+y));
            surface.SetPropertyBlock(properties);
        }
    }
}
