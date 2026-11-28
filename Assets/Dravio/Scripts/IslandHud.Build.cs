using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// U6.6 — build mode, Clash-of-Clans style: "Xây" opens it, the buildable cells of the island show as a grid,
    /// drag a building to move it (green footprint = can stand there, red = cannot), drag elsewhere to look around,
    /// "Xong" closes it. Positions snap to the 1 m grid (<see cref="IslandLayout"/>) and are saved on this device by
    /// <see cref="IslandScenery.Commit"/>. While it is open a transparent overlay takes every tap, so dragons are not
    /// selected or fed and bubbles/plates are hidden. Presentation only: no command, no game-save change.
    /// </summary>
    public sealed partial class IslandHud
    {
        GameObject buildButton;
        RectTransform buildOverlay,buildBar;
        GameObject gridObject,footprintObject;
        Material buildMaterial;
        IslandBuilding selected,grabbed;
        (int x,int z) dragCell;
        Vector3 grabOffset;
        bool dragValid=true;

        public bool BuildModeOn=>buildOverlay!=null;

        GameObject MakeBuildButton(Transform parent)
        {
            var node=Node("Build mode",parent);
            var le=node.gameObject.AddComponent<LayoutElement>();le.minWidth=le.preferredWidth=le.minHeight=le.preferredHeight=52;
            var bg=node.gameObject.AddComponent<Image>();bg.sprite=circle;bg.color=new Color(.55f,.36f,.16f,.96f);
            var button=node.gameObject.AddComponent<Button>();button.targetGraphic=bg;
            node.gameObject.AddComponent<Dravio.UI.DravioPressFeedback>();
            button.onClick.AddListener(()=>{if(BuildModeOn)ExitBuildMode();else EnterBuildMode();});
            var label=Label(node,14,Ivory,FontStyle.Bold);label.alignment=TextAnchor.MiddleCenter;
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
            label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            label.text=ui.Vietnamese?"Xây":"Build";
            return node.gameObject;
        }

        void EnterBuildMode()
        {
            if(BuildModeOn || scenery==null || !scenery.Ready)return;
            ui.SetCollapsed(true);
            buildOverlay=Node("Build overlay",ui.SafeRoot);
            buildOverlay.anchorMin=Vector2.zero;buildOverlay.anchorMax=Vector2.one;buildOverlay.offsetMin=buildOverlay.offsetMax=Vector2.zero;
            buildOverlay.SetSiblingIndex(layer.GetSiblingIndex()+1);
            var img=buildOverlay.gameObject.AddComponent<Image>();img.color=new Color(0,0,0,0);
            var input=buildOverlay.gameObject.AddComponent<IslandBuildInput>();
            input.down=OnBuildDown;input.drag=OnBuildDrag;input.up=OnBuildUp;
            input.scroll=d=>{if(islandCamera!=null)islandCamera.ZoomStep(Mathf.Exp(-Mathf.Clamp(IslandViewMath.WheelNotches(d),-3f,3f)*.2f));};
            zoomPad.SetAsLastSibling();
            BuildBar();
            if(buildMaterial==null)
            {
                var shader=Shader.Find("Sprites/Default");
                if(shader!=null)buildMaterial=new Material(shader){renderQueue=3100};
            }
            gridObject=MeshObject("Build grid",GridMesh());
            selected=null;grabbed=null;
            ShowFootprint();
        }

        void ExitBuildMode()
        {
            if(grabbed!=null)scenery.Preview(grabbed,scenery.Layout.Of(grabbed),0f);
            grabbed=selected=null;
            if(buildOverlay!=null)Destroy(buildOverlay.gameObject);
            if(buildBar!=null)Destroy(buildBar.gameObject);
            if(gridObject!=null)Destroy(gridObject);
            if(footprintObject!=null)Destroy(footprintObject);
            buildOverlay=buildBar=null;gridObject=footprintObject=null;
        }

        /// <summary>Leaves build mode if the island goes away (world switch, drawer opened from elsewhere).</summary>
        void UpdateBuildMode()
        {
            if(!BuildModeOn)return;
            if(scenery==null || !scenery.Ready || !ui.Collapsed)ExitBuildMode();
        }

        void BuildBar()
        {
            bool vi=ui.Vietnamese;
            buildBar=Node("Build bar",ui.SafeRoot);
            buildBar.anchorMin=buildBar.anchorMax=buildBar.pivot=new Vector2(.5f,0f);
            buildBar.anchoredPosition=new Vector2(0,16);
            var bg=buildBar.gameObject.AddComponent<Image>();bg.sprite=rounded;bg.type=Image.Type.Sliced;bg.color=new Color(.18f,.12f,.06f,.94f);
            var row=buildBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding=new RectOffset(18,10,8,8);row.spacing=16;row.childAlignment=TextAnchor.MiddleCenter;
            row.childControlWidth=row.childControlHeight=true;row.childForceExpandWidth=row.childForceExpandHeight=false;
            var fit=buildBar.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit=fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var hint=Label(buildBar,15,Ivory,FontStyle.Bold);hint.horizontalOverflow=HorizontalWrapMode.Overflow;
            hint.text=vi?"Xây dựng · kéo công trình để dời chỗ · kéo nền để nhìn quanh":"Build · drag a building to move it · drag the ground to look around";
            var done=Node("Done",buildBar);
            var le=done.gameObject.AddComponent<LayoutElement>();le.minWidth=le.preferredWidth=96;le.minHeight=le.preferredHeight=40;
            var dbg=done.gameObject.AddComponent<Image>();dbg.sprite=rounded;dbg.type=Image.Type.Sliced;dbg.color=new Color(.30f,.62f,.30f);
            var button=done.gameObject.AddComponent<Button>();button.targetGraphic=dbg;button.onClick.AddListener(ExitBuildMode);
            var dl=Label(done,16,Color.white,FontStyle.Bold);dl.alignment=TextAnchor.MiddleCenter;
            dl.rectTransform.anchorMin=Vector2.zero;dl.rectTransform.anchorMax=Vector2.one;
            dl.rectTransform.offsetMin=dl.rectTransform.offsetMax=Vector2.zero;
            dl.text=vi?"Xong":"Done";
        }

        // ---------- pointer ----------
        void OnBuildDown(PointerEventData e)
        {
            var cam=Camera.main;if(cam==null)return;
            var ray=cam.ScreenPointToRay(e.position);
            grabbed=scenery.Pick(ray);
            if(grabbed==null)return;
            selected=grabbed;
            dragCell=scenery.Layout.Of(grabbed);
            IslandLayout.Centre(grabbed,dragCell,out float cx,out float cz);
            grabOffset=GroundPoint(ray,out var p)?p-new Vector3(cx,0,cz):Vector3.zero;
            grabOffset.y=0;
            dragValid=true;
            scenery.Preview(grabbed,dragCell,.25f);
            ShowFootprint();
        }

        void OnBuildDrag(PointerEventData e)
        {
            if(grabbed==null){if(islandCamera!=null)islandCamera.PanPixels(e.delta);return;}
            var cam=Camera.main;if(cam==null)return;
            if(!GroundPoint(cam.ScreenPointToRay(e.position),out var p))return;
            p-=grabOffset;
            var cell=IslandLayout.Snap(grabbed,p.x,p.z);
            if(cell==dragCell)return;
            dragCell=cell;
            dragValid=scenery.Layout.CanPlace(grabbed,cell,scenery.Blocked);
            scenery.Preview(grabbed,cell,.25f);
            ShowFootprint();
        }

        void OnBuildUp(PointerEventData e)
        {
            if(grabbed==null)return;
            if(dragValid)scenery.Commit(grabbed,dragCell);
            else scenery.Preview(grabbed,scenery.Layout.Of(grabbed),0f);
            grabbed=null;dragValid=true;
            ShowFootprint();
        }

        static bool GroundPoint(Ray ray,out Vector3 p)
        {
            var plane=new Plane(Vector3.up,Vector3.zero);
            if(plane.Raycast(ray,out float d)){p=ray.GetPoint(d);return true;}
            p=default;return false;
        }

        // ---------- grid and footprint ----------
        void ShowFootprint()
        {
            if(footprintObject!=null)Destroy(footprintObject);
            footprintObject=null;
            if(selected==null)return;
            var cell=grabbed!=null?dragCell:scenery.Layout.Of(selected);
            var col=grabbed!=null && !dragValid?new Color(.95f,.30f,.25f,.55f):new Color(.35f,.92f,.42f,.5f);
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            foreach(var (x,z) in IslandLayout.Cells(selected,cell))Quad(v,c,t,x,z,.06f,.05f,col);
            footprintObject=MeshObject("Build footprint",Mesh(v,c,t,"Build footprint"));
        }

        Mesh GridMesh()
        {
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            var tint=new Color(1f,1f,.92f,.16f);
            int x0=(int)Math.Floor(IslandShape.Cx-IslandShape.Hx),x1=(int)Math.Ceiling(IslandShape.Cx+IslandShape.Hx);
            int z0=(int)Math.Floor(IslandShape.Cz-IslandShape.Hz),z1=(int)Math.Ceiling(IslandShape.Cz+IslandShape.Hz);
            for(int i=x0;i<x1;i++)
                for(int j=z0;j<z1;j++)
                {
                    float x=(i+.5f)*IslandLayout.Cell,z=(j+.5f)*IslandLayout.Cell;
                    if(IslandLayout.Buildable(x,z,scenery.Blocked))Quad(v,c,t,x,z,.07f,.03f,tint);
                }
            return Mesh(v,c,t,"Build grid");
        }

        static void Quad(List<Vector3> v,List<Color> c,List<int> t,float x,float z,float inset,float lift,Color col)
        {
            float h=IslandLayout.Cell*.5f-inset,y=GroundY(x,z)+lift;
            int s=v.Count;
            v.Add(new Vector3(x-h,y,z-h));v.Add(new Vector3(x-h,y,z+h));v.Add(new Vector3(x+h,y,z+h));v.Add(new Vector3(x+h,y,z-h));
            for(int i=0;i<4;i++)c.Add(col);
            t.Add(s);t.Add(s+1);t.Add(s+2);t.Add(s);t.Add(s+2);t.Add(s+3);
        }

        static float GroundY(float x,float z)=>
            Physics.Raycast(new Vector3(x,40f,z),Vector3.down,out var hit,80f) && Mathf.Abs(hit.point.y)<.6f?hit.point.y:0f;

        static Mesh Mesh(List<Vector3> v,List<Color> c,List<int> t,string name)
        {
            var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.SetVertices(v);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateBounds();
            return m;
        }

        GameObject MeshObject(string name,Mesh mesh)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.GetComponent<MeshRenderer>();
            if(buildMaterial!=null)r.sharedMaterial=buildMaterial;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            return go;
        }
    }
}
