using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// Legacy 2D presentation: painted horizon band and landmark sprites behind the orthographic island.
    /// In Diorama 3D mode (<see cref="DioramaPresentationConfig.ShowRealmVista"/> false) the 3D diorama owns
    /// the horizon and landmarks, so this releases its sprites and draws nothing; switching back rebuilds them.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class RealmVista : MonoBehaviour
    {
        public LivingSanctuaryPresentation living;
        string zone;
        SpriteRenderer horizon;
        GameObject landmarks;
        Texture2D texture;
        Sprite slice;

        void LateUpdate()
        {
            var cam=Camera.main;
            bool legacy=DioramaPresentationConfig.ShowRealmVista(IslandCamera.ModeFor(cam));
            string next=legacy && living!=null && living.ViewActive?living.Locations?.zoneId:null;
            if(zone!=next){zone=next;Rebuild();}
            if(horizon==null || cam==null || !cam.orthographic)return;
            float distance=cam.farClipPlane*.94f;
            horizon.transform.SetPositionAndRotation(cam.transform.position+cam.transform.forward*distance,cam.transform.rotation);
            float height=cam.orthographicSize*2.02f;
            float scale=Mathf.Max(height/slice.bounds.size.y,height*cam.aspect/slice.bounds.size.x);
            horizon.transform.localScale=Vector3.one*scale;
        }
        void Rebuild()
        {
            Clear();
            if(zone==null)return;
            texture=Resources.Load<Texture2D>("IslandScenery/RealmHorizons");
            if(texture==null)return;
            int band=zone=="origin"?2:zone=="ocean"?1:0;
            int h=texture.height/3;
            slice=Sprite.Create(texture,new Rect(0,band*h+1,texture.width,h-2),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            landmarks=new GameObject("Painted "+zone);
            landmarks.transform.SetParent(transform,false);
            var bg=new GameObject("Distant landscape");
            bg.transform.SetParent(landmarks.transform,false);
            horizon=bg.AddComponent<SpriteRenderer>();
            horizon.sprite=slice;horizon.sortingOrder=-100;
            if(zone=="origin")
            {
                Place("cherry",-6,5.5f,5.4f);Place("falls",-13,-19,6);Place("islet",10,12,5);
            }
            else if(zone=="ocean")
            {
                Place("coral",-6,4.7f,3.6f);Place("coral",2,6,2.6f);Place("falls",7,5.7f,4.7f);
            }
            else
            {
                Place("islet",-7,6,5);Place("islet",8,8,3.6f);Place("cherry",5,-3,3.2f);
            }
        }
        void Place(string key,float x,float z,float size)
        {
            var p=new Vector3(x,0,z);
            if(living.Locations.TryGroundHeight(p,out float y))p.y=y;
            SanctuaryIllustration.Place(landmarks.transform,key,p,size);
        }
        void Clear()
        {
            if(landmarks!=null){landmarks.SetActive(false);Destroy(landmarks);}
            if(slice!=null)Destroy(slice);
            horizon=null;
        }
        void OnDestroy()=>Clear();
    }
}
