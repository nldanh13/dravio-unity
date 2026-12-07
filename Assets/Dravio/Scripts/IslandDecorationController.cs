using System.Collections.Generic;
using Dravio.Character;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Cozy extras 2 (Docs/DRAVIO_COZY_EXTRAS_SPEC.md): free island decorations. A bottom tray lists the 8 starter props
    /// (locked ones show how to open them); the chosen prop follows the pointer on a 0.5 m grid, turns 45° per tap of the
    /// rotate button and shows a green / red ring from <see cref="IslandPropPlacementPolicy"/> (no habitat plot, no main
    /// path to the Sun Gate, no water except aquatic props). A tap places it through <see cref="PlaceIslandPropCommand"/>;
    /// remove mode taps a placed prop. Placed props are rebuilt from the save (playerProgress.islandProps).
    /// </summary>
    public sealed class IslandDecorationController : MonoBehaviour
    {
        const int PropLayer=2; // Ignore Raycast: dragon taps and the camera never hit the props
        CozyModeKit kit;
        RectTransform tray;
        Text hintText,removeText;
        readonly List<(string id,Button button,Text label)> cards=new List<(string,Button,Text)>();
        string chosen;
        int rotY;
        bool removing;
        Transform placedRoot,ghost;
        Renderer ring;
        readonly List<IslandPropPlacement> shown=new List<IslandPropPlacement>();
        bool pressed;Vector2 pressAt;
        IslandPropPlacementPolicy.Block lastBlock;
        Vector3 lastPoint;bool lastValid;

        public bool On{get;private set;}

        public void Init(CozyModeKit k){kit=k;Build();}

        void Build()
        {
            var ink=CozyModeKit.C(DravioUiTokens.TextInkPrimary);
            var parchment=CozyModeKit.C(DravioUiTokens.SurfaceParchment);
            tray=kit.Panel("Decoration tray",kit.Root,CozyModeKit.C(DravioUiTokens.SurfaceParchment,.95f));
            CozyModeKit.Pin(tray,new Vector2(.5f,0),new Vector2(0,16),new Vector2(1640,176));
            var hint=CozyModeKit.Node("Hint",tray);hint.anchorMin=new Vector2(0,1);hint.anchorMax=new Vector2(1,1);hint.pivot=new Vector2(.5f,1);
            hint.offsetMin=new Vector2(16,-40);hint.offsetMax=new Vector2(-16,-6);
            hintText=kit.Label(hint,16,ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            var row=kit.Row("Props",tray,8);row.anchorMin=new Vector2(0,0);row.anchorMax=new Vector2(1,1);row.offsetMin=new Vector2(8,8);row.offsetMax=new Vector2(-8,-44);
            foreach(var def in IslandPropCatalog.All)
            {
                string id=def.Id;
                var b=kit.Pill(row,id,CozyModeKit.C(DravioUiTokens.BorderWoodDark),parchment,()=>Choose(id),out var label,150,112);
                label.fontSize=15;label.resizeTextMaxSize=15;
                cards.Add((id,b,label));
            }
            kit.Pill(row,"Rotate",CozyModeKit.C(DravioUiTokens.ActionTealPrimary),parchment,()=>{rotY=IslandPropPlacementPolicy.Rotate(rotY);Refresh();},out var rot,96,112);
            rot.text=kit.Vietnamese?"Xoay 45°":"Turn 45°";
            kit.Pill(row,"Remove",CozyModeKit.C(DravioUiTokens.ActionWarmDanger),parchment,()=>{removing=!removing;if(removing)chosen=null;Refresh();},out removeText,96,112);
            kit.Pill(row,"Done",CozyModeKit.C(DravioUiTokens.BorderWoodLight),ink,Toggle,out var done,96,112);
            done.text=kit.Vietnamese?"Xong":"Done";
            tray.gameObject.SetActive(false);

            placedRoot=new GameObject("Island props").transform;
        }

        public void Toggle()
        {
            if(!On)
            {
                if(kit.Session.Active)return;
                var cam=kit.Camera3D;
                if(cam==null || !cam.InDiorama){kit.Toast("Trang trí cần thế giới 3D (Dravio > Open Game)","Decorating needs the 3D world (Dravio > Open Game)");return;}
                if(kit.Hud!=null && kit.Hud.BuildModeOn)kit.Hud.ToggleBuild();
                if(!kit.Ui.Collapsed)kit.Ui.SetCollapsed(true);
                On=true;removing=false;chosen=null;
                tray.gameObject.SetActive(true);
                Refresh();
            }
            else
            {
                On=false;chosen=null;removing=false;
                tray.gameObject.SetActive(false);
                DropGhost();
            }
        }

        void Choose(string id)
        {
            var s=kit.State;
            if(s==null || !IslandPropCatalog.TryGet(id,out var def))return;
            if(!IslandPropCatalog.IsUnlocked(s,def)){kit.Toast(def.HintVi,def.HintEn);return;}
            chosen=chosen==id?null:id;removing=false;
            DropGhost();
            if(chosen!=null)
            {
                ghost=IslandPropVisuals.Build(chosen,null).transform;
                ghost.name="Prop ghost";
                foreach(var c in ghost.GetComponentsInChildren<Collider>(true))Destroy(c);
                var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(disc.GetComponent<Collider>());
                disc.transform.SetParent(ghost,false);disc.transform.localPosition=new Vector3(0,.03f,0);disc.transform.localScale=new Vector3(1.4f,.02f,1.4f);
                ring=disc.GetComponent<Renderer>();
            }
            Refresh();
        }

        void DropGhost(){if(ghost!=null)Destroy(ghost.gameObject);ghost=null;ring=null;}

        void OnEnable(){Dravio.Themes.SanctuaryThemeController.ThemeApplied+=OnTheme;}
        void OnDisable(){Dravio.Themes.SanctuaryThemeController.ThemeApplied-=OnTheme;}
        /// <summary>A theme change rebuilds the placed props with the new theme's models.</summary>
        void OnTheme(Dravio.Themes.SanctuaryThemePack pack){shown.Clear();}

        void Update()
        {
            var s=kit!=null?kit.State:null;
            var props=s?.PlayerProgress?.IslandProps;
            if(!Same(props,shown)){shown.Clear();if(props!=null)shown.AddRange(props);Rebuild(s);}
            if(!On)return;
            if(kit.Session.Active){Toggle();return;}
            Track(s);
        }

        void Track(GameState s)
        {
            var cam=Camera.main;
            if(cam==null || !CozyModeKit.Pointer(out var p,out bool down,out _))return;
            bool overUi=CozyModeKit.PointerOverUi(p);
            var ray=cam.ScreenPointToRay(p);
            lastValid=!overUi && Ground(ray,out lastPoint);
            if(ghost!=null)
            {
                ghost.gameObject.SetActive(lastValid);
                if(lastValid)
                {
                    float x=IslandPropPlacementPolicy.ToMetres(IslandPropPlacementPolicy.SnapMm(lastPoint.x)),z=IslandPropPlacementPolicy.ToMetres(IslandPropPlacementPolicy.SnapMm(lastPoint.z));
                    ghost.SetPositionAndRotation(new Vector3(x,lastPoint.y,z),Quaternion.Euler(0,rotY,0));
                    lastBlock=IslandPropPlacementPolicy.Check(s,chosen,x,lastPoint.y,z);
                    if(ring!=null)IslandPropVisuals.Tint(ring,lastBlock==IslandPropPlacementPolicy.Block.None?new Color(.36f,.8f,.45f):new Color(.9f,.32f,.28f),.0f);
                }
            }
            // A tap = press and release without a drag (drags still pan the camera).
            if(down && !pressed){pressed=true;pressAt=p;return;}
            if(down || !pressed)return;
            pressed=false;
            if(overUi || (p-pressAt).sqrMagnitude>144f || (kit.Camera3D!=null && kit.Camera3D.Dragging))return;
            if(removing){RemoveAt(ray);return;}
            if(chosen==null || !lastValid)return;
            if(lastBlock!=IslandPropPlacementPolicy.Block.None){kit.Toast(IslandPropPlacementPolicy.Reason(lastBlock,true),IslandPropPlacementPolicy.Reason(lastBlock,false));return;}
            int xm=IslandPropPlacementPolicy.SnapMm(lastPoint.x),zm=IslandPropPlacementPolicy.SnapMm(lastPoint.z),ym=IslandPropPlacementPolicy.ToMm(lastPoint.y);
            string id=chosen;int r=rotY;
            var err=kit.Send(rid=>new PlaceIslandPropCommand(rid,id,xm,ym,zm,r));
            if(err!=null)kit.Toast("Chưa đặt được: "+err.WireCode,"Cannot place: "+err.WireCode);
        }

        /// <summary>First hit that is not a dragon, else the y = 0 meadow plane.</summary>
        static bool Ground(Ray ray,out Vector3 point)
        {
            var hits=Physics.RaycastAll(ray,400f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float best=float.MaxValue;point=default;bool found=false;
            foreach(var h in hits)
            {
                if(h.distance>=best || h.collider.GetComponentInParent<DragonVisualInstance>()!=null)continue;
                best=h.distance;point=h.point;found=true;
            }
            if(found)return true;
            var plane=new Plane(Vector3.up,Vector3.zero);
            if(plane.Raycast(ray,out float d)){point=ray.GetPoint(d);return true;}
            return false;
        }

        void RemoveAt(Ray ray)
        {
            if(!Physics.Raycast(ray,out var hit,400f,1<<PropLayer,QueryTriggerInteraction.Collide))return;
            var t=hit.collider.transform;
            while(t!=null && t.parent!=placedRoot)t=t.parent;
            if(t==null || !t.name.StartsWith("Prop#") || !int.TryParse(t.name.Substring(5),out int index))return;
            var err=kit.Send(rid=>new RemoveIslandPropCommand(rid,index));
            if(err!=null)kit.Toast("Chưa gỡ được: "+err.WireCode,"Cannot remove: "+err.WireCode);
        }

        static bool Same(List<IslandPropPlacement> a,List<IslandPropPlacement> b)
        {
            int n=a?.Count??0;
            if(n!=b.Count)return false;
            for(int i=0;i<n;i++)if(!a[i].Equals(b[i]))return false;
            return true;
        }

        void Rebuild(GameState s)
        {
            if(placedRoot==null)return;
            for(int i=placedRoot.childCount-1;i>=0;i--)Destroy(placedRoot.GetChild(i).gameObject);
            var list=s?.PlayerProgress?.IslandProps;
            if(list==null)return;
            for(int i=0;i<list.Count;i++)
            {
                var p=list[i];
                var go=IslandPropVisuals.Build(p.PropId,placedRoot);
                go.transform.SetPositionAndRotation(new Vector3(IslandPropPlacementPolicy.ToMetres(p.XMm),IslandPropPlacementPolicy.ToMetres(p.YMm),IslandPropPlacementPolicy.ToMetres(p.ZMm)),
                    Quaternion.Euler(0,p.RotY,0));
                go.name="Prop#"+i; // index in playerProgress.islandProps, read back by remove mode
                foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=PropLayer;
            }
        }

        void Refresh()
        {
            var s=kit.State;
            bool vi=kit.Vietnamese;
            foreach(var (id,button,label) in cards)
            {
                IslandPropCatalog.TryGet(id,out var def);
                bool open=s!=null && IslandPropCatalog.IsUnlocked(s,def);
                label.text=(vi?def.NameVi:def.NameEn)+"\n"+(open?(vi?def.RegionVi:def.RegionEn):(vi?"Khóa: ":"Locked: ")+(vi?def.HintVi:def.HintEn));
                button.GetComponent<Image>().color=id==chosen?CozyModeKit.C(DravioUiTokens.ActionTealPrimary)
                    :open?CozyModeKit.C(DravioUiTokens.BorderWoodDark):CozyModeKit.C(DravioUiTokens.SurfaceLocked);
            }
            removeText.text=removing?(vi?"Đang gỡ":"Removing"):(vi?"Gỡ":"Remove");
            int count=s?.PlayerProgress?.IslandProps.Count??0;
            hintText.text=removing?(vi?"Chạm vào món đồ để gỡ.":"Tap a prop to remove it.")
                :chosen==null?(vi?"Chọn một món · kéo để xoay camera · ":"Pick a prop · drag to move the camera · ")+count+"/"+IslandPropRules.MaxProps
                :(vi?"Chạm để đặt · vòng xanh = đặt được · xoay ":"Tap to place · green ring = OK · rotation ")+rotY+"°";
        }
    }

    /// <summary>Simple primitive models for the 8 props (no new art assets): warm, rounded, cozy colours.</summary>
    public static class IslandPropVisuals
    {
        static readonly Dictionary<Color,Material> cache=new Dictionary<Color,Material>();
        static Shader lit;

        static Material Mat(Color c,float glow=0f)
        {
            var key=new Color(c.r,c.g,c.b,glow);
            if(cache.TryGetValue(key,out var m) && m!=null)return m;
            if(lit==null)lit=Shader.Find("Universal Render Pipeline/Lit");
            if(lit==null)lit=Shader.Find("Standard");
            m=new Material(lit){name="Prop "+ColorUtility.ToHtmlStringRGB(c)};
            m.SetColor("_BaseColor",c);m.color=c;
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.2f);
            if(glow>0f){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*glow);}
            cache[key]=m;
            return m;
        }

        /// <summary>Ghost ring colour; a property block keeps the shared material untouched.</summary>
        public static void Tint(Renderer r,Color c,float glow)
        {
            if(r.sharedMaterial==null || r.sharedMaterial.name!="Prop ring")
                r.sharedMaterial=new Material(Mat(Color.white)){name="Prop ring"};
            var block=new MaterialPropertyBlock();
            r.GetPropertyBlock(block);block.SetColor("_BaseColor",c);block.SetColor("_Color",c);r.SetPropertyBlock(block);
        }

        static Transform Part(Transform root,PrimitiveType type,Vector3 pos,Vector3 scale,Color c,float glow=0f,float rotY=0f,float rotZ=0f)
        {
            var go=GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(root,false);
            go.transform.localPosition=pos;go.transform.localScale=scale;go.transform.localRotation=Quaternion.Euler(0,rotY,rotZ);
            var r=go.GetComponent<Renderer>();r.sharedMaterial=Mat(c,glow);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            return go.transform;
        }

        static void Glow(Transform root,Vector3 pos,Color c,float range)
        {
            var go=new GameObject("Glow");go.transform.SetParent(root,false);go.transform.localPosition=pos;
            var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.range=range;l.intensity=1.4f;l.shadows=LightShadows.None;
        }

        public static GameObject Build(string propId,Transform parent)
        {
            // Theme packs may ship a real model for the prop (asset key = prop id); otherwise the primitive model below.
            if(Dravio.Themes.SanctuaryThemeController.TryPrefab(propId,out var themed))
            {
                var model=Object.Instantiate(themed);
                model.name=propId;
                if(parent!=null)model.transform.SetParent(parent,false);
                if(model.GetComponentInChildren<Collider>()==null)
                {var hit=model.AddComponent<BoxCollider>();hit.center=new Vector3(0,.9f,0);hit.size=new Vector3(1.2f,1.8f,1.2f);hit.isTrigger=true;}
                return model;
            }
            var root=new GameObject(propId);
            if(parent!=null)root.transform.SetParent(parent,false);
            var t=root.transform;
            Color stone=new Color(.62f,.64f,.6f),moss=new Color(.45f,.6f,.36f),wood=new Color(.55f,.38f,.24f),woodDark=new Color(.42f,.28f,.18f);
            Color pink=new Color(.96f,.7f,.8f),warm=new Color(1f,.82f,.5f),cyan=new Color(.49f,.93f,1f),cream=new Color(.97f,.94f,.86f);
            switch(propId)
            {
                case "DEC_StoneLantern":
                    Part(t,PrimitiveType.Cylinder,new Vector3(0,.15f,0),new Vector3(.7f,.15f,.7f),stone);
                    Part(t,PrimitiveType.Cylinder,new Vector3(0,.55f,0),new Vector3(.25f,.3f,.25f),stone);
                    Part(t,PrimitiveType.Cube,new Vector3(0,1.05f,0),new Vector3(.55f,.45f,.55f),warm,2.2f);
                    Part(t,PrimitiveType.Cube,new Vector3(0,1.4f,0),new Vector3(.8f,.14f,.8f),moss,0f,45f);
                    Part(t,PrimitiveType.Sphere,new Vector3(0,1.55f,0),new Vector3(.22f,.22f,.22f),stone);
                    Glow(t,new Vector3(0,1.05f,0),warm,4f);
                    break;
                case "DEC_WoodSignpost":
                    Part(t,PrimitiveType.Cylinder,new Vector3(0,.8f,0),new Vector3(.12f,.8f,.12f),woodDark);
                    Part(t,PrimitiveType.Cube,new Vector3(.3f,1.3f,0),new Vector3(.8f,.24f,.06f),wood,0f,8f);
                    Part(t,PrimitiveType.Cube,new Vector3(-.25f,.95f,0),new Vector3(.7f,.22f,.06f),wood,0f,-12f);
                    break;
                case "DEC_CozyBench":
                    Part(t,PrimitiveType.Cube,new Vector3(0,.45f,0),new Vector3(1.6f,.1f,.5f),wood);
                    Part(t,PrimitiveType.Cube,new Vector3(0,.8f,-.22f),new Vector3(1.6f,.4f,.08f),wood);
                    foreach(float x in new[]{-.7f,.7f})foreach(float z in new[]{-.18f,.18f})
                        Part(t,PrimitiveType.Cube,new Vector3(x,.22f,z),new Vector3(.1f,.44f,.1f),woodDark);
                    break;
                case "DEC_FlowerSwing":
                    Part(t,PrimitiveType.Cylinder,new Vector3(-.8f,1f,0),new Vector3(.12f,1f,.12f),woodDark);
                    Part(t,PrimitiveType.Cylinder,new Vector3(.8f,1f,0),new Vector3(.12f,1f,.12f),woodDark);
                    Part(t,PrimitiveType.Cylinder,new Vector3(0,2f,0),new Vector3(.1f,.85f,.1f),woodDark,0f,0f,90f);
                    Part(t,PrimitiveType.Cube,new Vector3(0,.6f,0),new Vector3(.8f,.07f,.35f),wood);
                    Part(t,PrimitiveType.Cylinder,new Vector3(-.35f,1.3f,0),new Vector3(.02f,.7f,.02f),moss);
                    Part(t,PrimitiveType.Cylinder,new Vector3(.35f,1.3f,0),new Vector3(.02f,.7f,.02f),moss);
                    foreach(float x in new[]{-.6f,-.2f,.2f,.6f})Part(t,PrimitiveType.Sphere,new Vector3(x,2.08f,0),new Vector3(.2f,.2f,.2f),pink);
                    break;
                case "DEC_DragonStatue":
                    Part(t,PrimitiveType.Cube,new Vector3(0,.25f,0),new Vector3(1f,.5f,1f),stone);
                    Part(t,PrimitiveType.Sphere,new Vector3(0,.85f,0),new Vector3(.8f,.7f,1f),stone);
                    Part(t,PrimitiveType.Capsule,new Vector3(0,1.3f,.3f),new Vector3(.3f,.35f,.3f),stone,0f,0f,0f).localRotation=Quaternion.Euler(30,0,0);
                    Part(t,PrimitiveType.Sphere,new Vector3(0,1.65f,.5f),new Vector3(.4f,.35f,.5f),stone);
                    Part(t,PrimitiveType.Sphere,new Vector3(.25f,1f,-.1f),new Vector3(.5f,.25f,.6f),moss);
                    Part(t,PrimitiveType.Cube,new Vector3(0,.52f,0),new Vector3(1.04f,.06f,1.04f),moss);
                    break;
                case "DEC_SakuraBush":
                    Part(t,PrimitiveType.Cylinder,new Vector3(0,.3f,0),new Vector3(.12f,.3f,.12f),woodDark);
                    Part(t,PrimitiveType.Sphere,new Vector3(0,.85f,0),new Vector3(1f,.8f,1f),pink);
                    Part(t,PrimitiveType.Sphere,new Vector3(.4f,.7f,.2f),new Vector3(.6f,.5f,.6f),new Color(1f,.8f,.87f));
                    Part(t,PrimitiveType.Sphere,new Vector3(-.35f,.68f,-.2f),new Vector3(.55f,.45f,.55f),new Color(.93f,.62f,.75f));
                    break;
                case "DEC_AbyssLamp":
                    Part(t,PrimitiveType.Cylinder,new Vector3(0,.6f,0),new Vector3(.1f,.6f,.1f),new Color(.3f,.36f,.45f));
                    Part(t,PrimitiveType.Capsule,new Vector3(0,1.45f,0),new Vector3(.28f,.32f,.28f),cyan,2.6f);
                    Part(t,PrimitiveType.Capsule,new Vector3(.2f,1.25f,.05f),new Vector3(.12f,.16f,.12f),cyan,2.2f,0f,-25f);
                    Glow(t,new Vector3(0,1.45f,0),cyan,4.5f);
                    break;
                default: // DEC_SkyWindChime
                    Part(t,PrimitiveType.Cylinder,new Vector3(0,1f,0),new Vector3(.1f,1f,.1f),woodDark);
                    Part(t,PrimitiveType.Cylinder,new Vector3(.3f,1.95f,0),new Vector3(.06f,.4f,.06f),woodDark,0f,0f,90f);
                    foreach(float x in new[]{.05f,.3f,.55f})Part(t,PrimitiveType.Cylinder,new Vector3(x,1.6f,0),new Vector3(.06f,.22f,.06f),new Color(.75f,.88f,1f),.6f);
                    Part(t,PrimitiveType.Cube,new Vector3(-.25f,1.6f,0),new Vector3(.03f,.6f,.45f),cream,0f,0f,-8f);
                    break;
            }
            var box=root.AddComponent<BoxCollider>();box.center=new Vector3(0,.9f,0);box.size=new Vector3(1.2f,1.8f,1.2f);box.isTrigger=true;
            return root;
        }
    }
}
