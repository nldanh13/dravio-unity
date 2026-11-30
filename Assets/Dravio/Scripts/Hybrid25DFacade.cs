using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio
{
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class Hybrid25DFacade:MonoBehaviour
    {
        Mesh mesh;
        Material material;
        float originalWidth;
        public Sprite Art{get;private set;}
        public bool Configure(Sprite sprite,Shader shader,float width)
        {
            if(sprite==null||shader==null||width<=0||sprite.rect.width<=0)return false;
            originalWidth=width;
            material=new Material(shader){name="Hybrid facade "+sprite.name};
            var renderer=GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            SetArt(sprite);Align();return true;
        }
        public bool SetArt(Sprite sprite)
        {
            if(sprite==null||material==null||sprite.rect.width<=0||sprite==Art)return false;
            float width=originalWidth;
            // FullRect authored sprites, with bottom-centre contact. Preserve original UVs.
            var rect=sprite.rect;var tex=sprite.texture;
            float h=width*rect.height/rect.width;
            float u0=rect.xMin/tex.width,u1=rect.xMax/tex.width,v0=rect.yMin/tex.height,v1=rect.yMax/tex.height;
            if(mesh==null)mesh=new Mesh{name="Hybrid painted facade"};else mesh.Clear();
            mesh.vertices=new[]{new Vector3(-width*.5f,0,0),new Vector3(width*.5f,0,0),new Vector3(width*.5f,h,0),new Vector3(-width*.5f,h,0)};
            mesh.uv=new[]{new Vector2(u0,v0),new Vector2(u1,v0),new Vector2(u1,v1),new Vector2(u0,v1)};
            mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateBounds();mesh.RecalculateNormals();
            GetComponent<MeshFilter>().sharedMesh=mesh;
            material.SetTexture("_BaseMap",tex);Art=sprite;
            Align();return true;
        }
        void Align()
        {
            var camera=Camera.main;
            if(camera!=null)transform.rotation=camera.transform.rotation;
        }
        void LateUpdate()=>Align();
        void OnDestroy(){if(mesh!=null)Destroy(mesh);if(material!=null)Destroy(material);}
    }
}
