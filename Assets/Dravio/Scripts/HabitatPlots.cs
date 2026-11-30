using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Queries;
using Dravio.EnvironmentArt;
using Dravio.Platform.Unity;
using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// U6.4 (phase B) — each microhabitat of the world in view is drawn as its element's plot: a coloured border
    /// following the walkable habitat polygon from SanctuaryLocationData and a light tint inside. Locked habitats
    /// get a grey border and no tint. <see cref="IslandHud"/> puts a name chip on each plot from <see cref="Plots"/>.
    /// Presentation only (no collider, no shadow, no raycast target); rebuilt when the world or an unlock changes.
    /// Diorama 3D mode (<see cref="DioramaPresentationConfig"/>): each habitat is drawn on its mapped diorama plot
    /// slot instead (antique-gold rim, parchment-warmed element tint), the 2D-only extras are skipped because the
    /// diorama models them, and <see cref="Plot.Anchor"/> names the camera anchor that frames the plot.
    /// </summary>
    public sealed class HabitatPlots : MonoBehaviour
    {
        const float Border=.40f,Lift=.08f;
        public sealed class Plot
        {
            public string Id,NameVi,NameEn;
            public ElementType Element;
            public bool Unlocked;
            public Vector3 LabelPoint,BuildPoint;
            public string Decoration;
            /// <summary>Diorama plot slot id (Diorama 3D only, else null) and the camera anchor framing this plot.</summary>
            public string DioramaSlot;
            public DioramaAnchor Anchor;
            public string Name(bool vi)=>vi?NameVi:NameEn;
        }

        public LivingSanctuaryPresentation living;
        public DravioSessionHost host;
        readonly List<Plot> plots=new List<Plot>();
        public IReadOnlyList<Plot> Plots=>plots;
        GameObject root;
        Material material,glowMaterial;
        readonly List<GameObject> glows=new List<GameObject>();
        /// <summary>Set by IslandHud while build mode is open: open, empty diorama plots get a soft pulsing glow.</summary>
        public static bool BuildGlowOn;
        SanctuaryLocationData builtFor;
        string unlockKey;
        WorldPresentationMode builtMode;
        public WorldPresentationMode Mode=>builtMode;

        public static Color ElementColor(ElementType e)=>e switch
        {
            ElementType.Fire=>new Color(1f,.55f,.25f),
            ElementType.Water=>new Color(.32f,.70f,1f),
            ElementType.Sky=>new Color(.82f,.84f,1f),
            _=>new Color(.52f,.86f,.34f),
        };

        void LateUpdate()
        {
            var data=living!=null && living.ViewActive?living.Locations:null;
            var s=host!=null && host.Session!=null?host.Session.State:null;
            string key=data==null||s==null?null:UnlockKey(data,s);
            var mode=IslandCamera.ModeFor(Camera.main);
            UpdateGlow();
            if(data==builtFor && key==unlockKey && mode==builtMode)return;
            builtFor=data;unlockKey=key;builtMode=mode;
            if(mode==WorldPresentationMode.Diorama3D)RebuildDiorama(data,s);
            else Rebuild(data,s);
        }

        static string UnlockKey(SanctuaryLocationData data,GameState s)
        {
            var sb=new System.Text.StringBuilder();
            foreach(var h in data.habitats)
            {
                var o=Ecosystem.Habitat(s,h.id);
                sb.Append(o!=null && o.Unlocked?'1':'0').Append(':').Append(s.PlayerProgress?.HabitatTierOf(h.id)??1).Append(';');
            }
            if (data.zoneId=="origin")
                foreach (WorldEdge edge in WorldGraph.Edges)
                    sb.Append(s.FindZone(edge.B)?.Unlocked==true ? '1' : '0');
            var zone=s.FindZone(data.zoneId);
            if(zone!=null)foreach(var id in zone.ActiveDecorationIds)sb.Append('|').Append(id);
            return sb.ToString();
        }

        void Rebuild(SanctuaryLocationData data,GameState s)
        {
            ClearMeshes();
            plots.Clear();
            if(data==null || s==null)return;
            if(material==null)
            {
                var shader=Shader.Find("Sprites/Default");
                if(shader==null){Debug.LogWarning("Dravio U6.4: Sprites/Default shader missing; habitat plots off.");enabled=false;return;}
                material=new Material(shader){renderQueue=3000};
            }
            root=new GameObject("Habitat plots (U6.4)");
            foreach(var h in data.habitats)
            {
                if(h.polygonXZ==null || h.polygonXZ.Length<6)continue;
                HabitatCatalog.TryGet(h.id,out var profile);
                var overview=Ecosystem.Habitat(s,h.id);
                bool open=overview==null || overview.Unlocked;
                var element=HabitatLook.ElementOf(profile);
                float y=GroundY(data,h)+Lift;
                var color=open?ElementColor(element):new Color(.62f,.62f,.60f);
                int tier=s.PlayerProgress?.HabitatTierOf(h.id)??1;
                if(open && Hybrid25DWorld.Active && tier>1)color=Color.Lerp(color,new Color(.96f,.77f,.35f),(tier-1)*.25f);
                var mesh=BuildMesh(h.polygonXZ,y,color,open?1f:.6f,open?.24f:(data.zoneId=="ocean"?.50f:0f));
                var go=new GameObject(h.id,typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(root.transform,false);
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=go.GetComponent<MeshRenderer>();
                r.sharedMaterial=material;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
                HabitatLook.Centroid(h.polygonXZ,out float cx,out float cz);
                float maxZ=float.MinValue;for(int i=1;i<h.polygonXZ.Length;i+=2)maxZ=Mathf.Max(maxZ,h.polygonXZ[i]);
                if (data.zoneId=="origin" && h.id=="origin_pondbank" && h.swimPolygonXZ?.Length>=6)
                {
                    // The water itself changes when the passage opens, even with the HUD hidden.
                    bool passable=s.FindZone("ocean")?.Unlocked==true;
                    var water=new GameObject("Estuary passage",typeof(MeshFilter),typeof(MeshRenderer));
                    water.transform.SetParent(root.transform,false);
                    var tint=passable?new Color(.14f,.86f,.86f):new Color(.05f,.16f,.25f);
                    water.GetComponent<MeshFilter>().sharedMesh=BuildMesh(h.swimPolygonXZ,y+.02f,tint,.75f,passable?.26f:.64f);
                    water.GetComponent<MeshRenderer>().sharedMaterial=material;
                    HabitatLook.Centroid(h.swimPolygonXZ,out cx,out cz);
                    maxZ=cz;
                    if (passable)
                        for (int i=0;i<4;i++)
                            DrawOval("Estuary stepping stone",cx+(i-1.5f)*.66f,y+.07f,cz+.12f*(i%2),
                                .30f,.22f,new Color(.72f,.79f,.68f),.95f);
                }
                if (data.zoneId=="origin" && h.id=="origin_meadow")
                {
                    // Gather clouds in the arch when sealed, part them to reveal the passage when open.
                    bool clear=s.FindZone("sky")?.Unlocked==true;
                    for (int i=-2;i<=2;i++)
                    {
                        if (clear && i==0)continue;
                        float offset=i*(clear?.84f:.44f);
                        DrawOval("Sky gate cloud",cx+offset,y+1.1f+.09f*(2-Mathf.Abs(i)),maxZ-.3f,
                            .68f,.46f,new Color(.79f,.88f,.98f),clear?.38f:.85f);
                    }
                }
                string decoration=h.id switch
                {
                    "ocean_estuary"=>"crystal_pond",
                    "ocean_reef"=>"ancient_gate",
                    "ocean_cool_pool"=>"glow_mushroom",
                    "sky_low_island"=>"sky_lantern",
                    _=>null
                };
                var buildPoint=new Vector3(cx,y+.03f,cz);
                if(open && decoration!=null && s.FindZone(data.zoneId).ActiveDecorationIds.Contains(decoration))
                    DrawDecoration(decoration,buildPoint);
                plots.Add(new Plot{Anchor=DioramaPresentationConfig.AnchorForZone(data.zoneId),BuildPoint=buildPoint,Decoration=decoration,Id=h.id,NameVi=h.displayNameVi,NameEn=h.displayNameEn,Element=element,Unlocked=open,
                    LabelPoint=new Vector3(cx,y,Mathf.Lerp(cz,maxZ,.7f))});
            }
        }

        /// <summary>Diorama 3D: one plot per mapped habitat, on its Phase1Layout slot, in the parchment/wood/gold palette.</summary>
        void RebuildDiorama(SanctuaryLocationData data,GameState s)
        {
            ClearMeshes();
            plots.Clear();
            if(data==null || s==null)return;
            if(!EnsureMaterial())return;
            root=new GameObject("Habitat plots (Diorama 3D)");
            glows.Clear();
            var anchor=DioramaPresentationConfig.AnchorForZone(data.zoneId);
            var zone=s.FindZone(data.zoneId);
            foreach(var h in data.habitats)
            {
                if(!SectCompoundScene.TryGetHabitatSlot(h.id,out var slot))continue;
                HabitatCatalog.TryGet(h.id,out var profile);
                var overview=Ecosystem.Habitat(s,h.id);
                bool open=overview==null || overview.Unlocked;
                var element=HabitatLook.ElementOf(profile);
                DioramaPresentationConfig.PlotColours(element.ToString(),open,out var rim,out var tint,out float rimAlpha,out float fillAlpha);
                float y=slot.Centre.Y+Lift;
                var outline=DioramaPresentationConfig.Outline(slot);
                var go=new GameObject(h.id,typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(root.transform,false);
                // Border ribbon in antique gold, fill in the element tint (two meshes so rim and fill keep their own hue).
                go.GetComponent<MeshFilter>().sharedMesh=BuildMesh(outline,y,Rgb(rim),rimAlpha,0f,.32f);
                var r=go.GetComponent<MeshRenderer>();
                r.sharedMaterial=material;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
                if(fillAlpha>0f)
                {
                    var fill=new GameObject(h.id+" fill",typeof(MeshFilter),typeof(MeshRenderer));
                    fill.transform.SetParent(go.transform,false);
                    fill.GetComponent<MeshFilter>().sharedMesh=BuildMesh(DioramaPresentationConfig.Outline(slot,.32f),y-.004f,Rgb(tint),0f,fillAlpha,.01f);
                    var fr=fill.GetComponent<MeshRenderer>();
                    fr.sharedMaterial=material;
                    fr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;fr.receiveShadows=false;
                }
                if(open && !DioramaPresentationConfig.PlotHasDecoration(h.id,zone?.ActiveDecorationIds))
                {
                    // Build-mode glow: a wide soft band just outside the rim, #FFE37D on the islands, #3AF2FF in the abyss.
                    var glow=new GameObject(h.id+" build glow",typeof(MeshFilter),typeof(MeshRenderer));
                    glow.transform.SetParent(go.transform,false);
                    glow.GetComponent<MeshFilter>().sharedMesh=BuildMesh(DioramaPresentationConfig.Outline(slot,-.25f),y+.01f,
                        Rgb(DravioPalette.BuildGlowFor(anchor)),1f,.18f,.6f);
                    var gr=glow.GetComponent<MeshRenderer>();
                    gr.sharedMaterial=glowMaterial;
                    gr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;gr.receiveShadows=false;
                    glow.SetActive(BuildGlowOn);
                    glows.Add(glow);
                }
                var centre=new Vector3(slot.Centre.X,y+.03f,slot.Centre.Z);
                plots.Add(new Plot{Id=h.id,NameVi=h.displayNameVi,NameEn=h.displayNameEn,Element=element,Unlocked=open,
                    BuildPoint=centre,LabelPoint=centre+new Vector3(0f,0f,slot.Size*.35f),Decoration=null,DioramaSlot=slot.Id,Anchor=anchor});
            }
        }

        static Color Rgb(DravioPalette.Rgb c)=>new Color(c.R/255f,c.G/255f,c.B/255f);

        bool EnsureMaterial()
        {
            if(material!=null && glowMaterial!=null)return true;
            var shader=Shader.Find("Sprites/Default");
            if(shader==null){Debug.LogWarning("Dravio U6.4: Sprites/Default shader missing; habitat plots off.");enabled=false;return false;}
            if(material==null)material=new Material(shader){renderQueue=3000};
            if(glowMaterial==null)glowMaterial=new Material(shader){renderQueue=3001,name="Habitat plot build glow"};
            return true;
        }

        void UpdateGlow()
        {
            if(glows.Count==0 || glowMaterial==null)return;
            bool on=BuildGlowOn && builtMode==WorldPresentationMode.Diorama3D;
            foreach(var g in glows)if(g!=null && g.activeSelf!=on)g.SetActive(on);
            if(on)glowMaterial.color=new Color(1f,1f,1f,.55f+.45f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*2.4f))); // soft pulse
        }

        void DrawDecoration(string id,Vector3 at)
        {
            float x=at.x,y=at.y,z=at.z;
            if(id=="crystal_pond")
            {
                DrawOval("Crystal basin",x,y,z,.98f,.70f,new Color(.43f,.71f,.69f),1);
                DrawOval("Crystal water",x,y+.05f,z,.80f,.52f,new Color(.22f,.88f,.93f),1);
            }
            else if(id=="ancient_gate")
            {
                for(int side=-1;side<=1;side+=2)
                    for(int i=0;i<5;i++)
                        DrawOval("Reef gate pillar",x+side*.50f,y+i*.17f,z,.23f,.23f,new Color(.55f,.53f,.42f),1);
                DrawOval("Reef gate lintel",x,y+.87f,z,.82f,.25f,new Color(.67f,.65f,.48f),1);
            }
            else if(id=="glow_mushroom")
            {
                for(int i=0;i<3;i++)
                {
                    float dx=x+.35f*i,dz=z+.19f*(i%2);
                    DrawOval("Mushroom stem",dx,y+.09f,dz,.14f,.14f,Color.white,1);
                    DrawOval("Luminous cap",dx,y+.29f,dz,.24f,.22f,new Color(.49f,.98f,.76f),1);
                }
            }
            else
            {
                DrawOval("Lantern shadow",x,y,z,.30f,.20f,Color.gray,.5f);
                DrawOval("Sky lantern",x,y+1.1f,z,.34f,.32f,new Color(1f,.72f,.29f),1);
            }
        }

        void DrawOval(string title,float x,float y,float z,float radiusX,float radiusZ,Color color,float opacity)
        {
            const int sides=12;
            var outline=new float[sides*2];
            for(int i=0;i<sides;i++)
            {
                float angle=i*Mathf.PI*2f/sides;
                outline[2*i]=x+radiusX*Mathf.Cos(angle);
                outline[2*i+1]=z+radiusZ*Mathf.Sin(angle);
            }
            var go=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root.transform,false);
            go.GetComponent<MeshFilter>().sharedMesh=BuildMesh(outline,y,color,opacity,opacity,.05f);
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static float GroundY(SanctuaryLocationData data,SanctuaryLocationData.Habitat h)
        {
            float sum=0;int n=0;
            foreach(var p in data.SpawnPointsIn(h.id)){sum+=p.y;n++;}
            if(n>0)return sum/n;
            HabitatLook.Centroid(h.polygonXZ,out float cx,out float cz);
            return Physics.Raycast(new Vector3(cx,60f,cz),Vector3.down,out var hit,200f)?hit.point.y:0f;
        }

        /// <summary>Fill (ear-clipped) + border ribbon between the outline and its inset, vertex-coloured.</summary>
        static Mesh BuildMesh(float[] xz,float y,Color c,float borderAlpha,float fillAlpha,float borderWidth=Border)
        {
            int n=xz.Length/2;
            var inner=HabitatLook.Inset(xz,borderWidth);
            var verts=new List<Vector3>();var cols=new List<Color>();var tris=new List<int>();
            var edge=c;edge.a=borderAlpha;var soft=c;soft.a=borderAlpha*.5f;
            for(int i=0;i<n;i++){verts.Add(new Vector3(xz[2*i],y,xz[2*i+1]));cols.Add(edge);}
            for(int i=0;i<n;i++){verts.Add(new Vector3(inner[2*i],y,inner[2*i+1]));cols.Add(soft);}
            bool ccw=HabitatLook.SignedArea2(xz)>=0;
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n,a=i,b=j,ia=n+i,ib=n+j;
                // Faces up (+Y) seen from the camera: winding depends on polygon orientation.
                if(ccw){tris.Add(a);tris.Add(ib);tris.Add(b);tris.Add(a);tris.Add(ia);tris.Add(ib);}
                else{tris.Add(a);tris.Add(b);tris.Add(ib);tris.Add(a);tris.Add(ib);tris.Add(ia);}
            }
            if(fillAlpha>0f)
            {
                int start=verts.Count;var fill=c;fill.a=fillAlpha;
                for(int i=0;i<n;i++){verts.Add(new Vector3(inner[2*i],y-.002f,inner[2*i+1]));cols.Add(fill);}
                var t=HabitatLook.Triangulate(inner);
                for(int i=0;i<t.Count;i+=3)
                {
                    // Triangulate returns CCW (x/z) triangles; reverse for an upward-facing Unity triangle.
                    tris.Add(start+t[i]);tris.Add(start+t[i+2]);tris.Add(start+t[i+1]);
                }
            }
            var m=new Mesh{name="Habitat plot"};
            m.SetVertices(verts);m.SetColors(cols);m.SetTriangles(tris,0);m.RecalculateBounds();
            return m;
        }

        void ClearMeshes()
        {
            if(root==null)return;
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
                Destroy(filter.sharedMesh);
            Destroy(root);
        }

        void OnDestroy(){ClearMeshes();if(material!=null)Destroy(material);}
    }
}
