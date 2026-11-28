using System.Collections.Generic;
using Dravio.Character;
using UnityEngine;

namespace Dravio
{
    // World-space illustrations use the same ground anchors as the navigation and building systems.
    public sealed class SanctuaryIllustration : MonoBehaviour
    {
        static readonly string[] Keys={
            "research","codex","store","hatchery","emberling","droplet","sprout","zephyr",
            "cherry","falls","coral","islet","steamdrake","magma","sparkwing","frostfin",
            "mossback","blossom","solaris","leviathan","amberhorn","aurorawing","celestia","gaia"
        };
        static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        SpriteRenderer ink;
        DragonVisualInstance actor;
        Renderer[] originals;
        float size;
        Vector3 last;
        float stride;
        bool reducedMotion;

        public static Sprite Art(string key)
        {
            if(sprites.TryGetValue(key,out var cached))return cached;
            int i=System.Array.IndexOf(Keys,key);
            var sheet=i<0?null:Resources.Load<Texture2D>("IslandScenery/StorybookActors");
            if(sheet==null)return null;
            float w=sheet.width/4f,h=sheet.height/6f;
            var rect=new Rect((i%4)*w,(5-i/4)*h,w,h);
            var sprite=Sprite.Create(sheet,rect,new Vector2(.5f,.025f),w,0,SpriteMeshType.FullRect);
            sprite.name=key;sprites.Add(key,sprite);
            return sprite;
        }

        public static SanctuaryIllustration Place(Transform parent,string key,Vector3 position,float width)
        {
            var art=Art(key);
            if(art==null)return null;
            var go=new GameObject(key+" illustration");
            go.transform.SetParent(parent,false);
            go.transform.position=position;
            var view=go.AddComponent<SanctuaryIllustration>();
            view.ink=go.AddComponent<SpriteRenderer>();
            view.ink.sprite=art;
            view.size=width;view.last=position;
            view.Face(Camera.main,0,0);
            return view;
        }

        public void Track(DragonVisualInstance live,string species,DragonVisualStage stage,string variant,bool reducedMotion)
        {
            if(actor!=live)
            {
                Restore();
                actor=live;
                originals=live.GetComponentsInChildren<Renderer>(true);
            }
            this.reducedMotion=reducedMotion;
            ink.sprite=Art(species);
            size=stage==DragonVisualStage.Baby?1.35f:stage==DragonVisualStage.Juvenile?1.85f:2.35f;
            // Rare phenotypes keep their authored material and rig.
            bool painted=!live.Hidden && (string.IsNullOrEmpty(variant)||variant=="normal");
            ink.enabled=painted;
            foreach(var r in originals)if(r!=null && r!=ink)r.forceRenderingOff=painted;
        }

        public Bounds Bounds=>ink.bounds;

        void LateUpdate()
        {
            var cam=Camera.main;
            if(cam==null)return;
            float roll=0,lift=0;
            if(actor!=null)
            {
                Vector3 pos=actor.transform.position;
                float distance=(pos-last).magnitude;
                stride+=Mathf.Min(distance,.3f)*9;
                float facing=Vector3.Dot(actor.transform.forward,cam.transform.right);
                if(Mathf.Abs(facing)>.12f)ink.flipX=facing<0;
                bool walking=distance>.001f;
                lift=walking?Mathf.Abs(Mathf.Sin(stride))*.09f:0;
                roll=actor.CurrentInteraction==DragonInteraction.Eat?Mathf.Sin(Time.time*11)*8:
                     walking?Mathf.Sin(stride)*3:Mathf.Sin(Time.time*2)*1.2f;
                transform.position=pos;
                last=pos;
            }
            Face(cam,reducedMotion?0:roll,reducedMotion?0:lift);
        }
        void Face(Camera cam,float roll,float lift)
        {
            if(cam==null)return;
            transform.rotation=cam.transform.rotation*Quaternion.Euler(0,0,roll);
            transform.localScale=Vector3.one*size;
            if(lift>0)transform.position+=Vector3.up*lift;
        }
        void Restore()
        {
            if(originals!=null)foreach(var r in originals)if(r!=null)r.forceRenderingOff=false;
            originals=null;actor=null;
        }
        public void Release(){Restore();gameObject.SetActive(false);Destroy(gameObject);}
        void OnDestroy()=>Restore();
    }
}
