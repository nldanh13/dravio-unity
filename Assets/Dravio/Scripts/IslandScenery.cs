using System.Collections.Generic;
using Dravio.EnvironmentArt;
using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// U6.5 — turns the Origin sanctuary into an island in the sea and puts the system buildings on it.
    /// U6.7 — the island is an open diamond build map (Clash-of-Clans style) with the habitats in its back corner.
    /// Presentation only, added at runtime by <see cref="IslandHud"/>; the scene file is not changed.
    /// While the Origin world is in view it:
    ///  * shows Resources/IslandScenery/SM_ISLAND_Origin (open grass diamond, a few tree clumps, sandy beach; built by
    ///    scripts/art/environment/build_island_base.py on the same kit materials) and a vertex-coloured sea;
    ///  * hides the old ground sheet and edge cover renderers, every environment prop outside the habitat corner and the
    ///    props a building replaces (renderers only: colliders, navigation and gameplay data are untouched);
    ///  * places <see cref="IslandBuildings.Items"/> (Resources/IslandBuildings) at their spots;
    ///  * U6.7d: animates foam lines (small waves) running up the beach.
    /// Leaving the Origin world restores every hidden renderer. Sky and fog stay with EnvironmentTimeOfDay.
    /// </summary>
    public sealed class IslandScenery : MonoBehaviour
    {
        public LivingSanctuaryPresentation living;

        /// <summary>World point above each placed building, for its name chip (same order as the items).</summary>
        public readonly List<(IslandBuilding item,Vector3 top)> Placed=new List<(IslandBuilding,Vector3)>();

        static readonly Color Deep=new Color(.12f,.42f,.70f),Mid=new Color(.20f,.62f,.82f),Shallow=new Color(.48f,.84f,.86f),Foam=new Color(.86f,.96f,.95f);
        readonly List<Renderer> hidden=new List<Renderer>();
        readonly List<Renderer> hiddenByBuildings=new List<Renderer>();
        readonly Dictionary<string,GameObject> buildings=new Dictionary<string,GameObject>();
        readonly HashSet<string> unplaced=new HashSet<string>();
        GameObject root;
        SanctuaryLocationData builtFor;
        string layoutPrefKey;
        const string LayoutKey="dravio.island.layout.v3"; // v3: U6.7d defaults on the open grid, fixed corner
        const int PickLayer=2; // Ignore Raycast: the sanctuary's own ground/dragon raycasts never hit buildings

        /// <summary>U6.6: where each building stands (saved on this device).</summary>
        public IslandLayout Layout{get;private set;}
        public bool Ready=>root!=null && Layout!=null;

        void LateUpdate()
        {
            var data=living!=null && living.ViewActive?living.Locations:null;
            if(data!=null && data.zoneId!="origin")data=null; // the island mesh is the Origin world's
            if(data==builtFor){UpdateSurf();RefreshHybridVisibility();return;}
            Restore();
            builtFor=data;
            if(data!=null)Apply();
        }

        // Diorama 3D: the diorama already has the island, the sea and real buildings. The building plates point at
        // its landmarks (Phase1Layout.json positions; LM_* objects when found) and nothing of the 2D island is built.
        static readonly (string id,string landmark,float x,float y,float z,float height)[] DioramaHomes=
        {
            ("hatchery","LM_DragonNest",-4.5f,0f,-4f,1.4f),
            ("research","LM_GreenhouseTower",-14.5f,2.2f,7.5f,10.5f),
            ("store","LM_SanctuaryCottage",16.5f,.4f,6f,6.5f),
            ("codex","LM_SunArchway",4f,.2f,11f,8f),
        };
        bool diorama;

        void ApplyDiorama()
        {
            diorama=true;
            root=new GameObject("Island scenery (3D landmarks)");
            Layout=IslandLayout.Default();
            var all=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            foreach(var home in DioramaHomes)
            {
                var b=IslandLayout.Item(home.id);
                if(b==null)continue;
                var p=new Vector3(home.x,home.y,home.z);
                foreach(var t in all)if(t!=null && t.name==home.landmark){p=t.position;break;}
                var go=new GameObject("Building "+b.Id);
                go.transform.SetParent(root.transform,false);
                go.transform.position=p;
                buildings[b.Id]=go;
                Placed.Add((b,p+Vector3.up*(home.height+.25f)));
            }
        }

        void Apply()
        {
            if(DioramaPresentationConfig.UseAnchorCamera(IslandCamera.ModeFor(Camera.main))){ApplyDiorama();return;}
            diorama=false;
            root=new GameObject("Island scenery (U6.5)");
            var island=Resources.Load<GameObject>("IslandScenery/SM_ISLAND_Origin");
            if(island!=null)Instantiate(island,Vector3.zero,Quaternion.identity,root.transform).name="SM_ISLAND_Origin";
            else Debug.LogWarning("Dravio U6.5: Resources/IslandScenery/SM_ISLAND_Origin missing; island base off.");
            var seaMat=Resources.Load<Material>("IslandScenery/M_ISLAND_Sea");
            if(seaMat!=null)
            {
                var sea=new GameObject("Sea",typeof(MeshFilter),typeof(MeshRenderer));
                sea.transform.SetParent(root.transform,false);
                sea.GetComponent<MeshFilter>().sharedMesh=SeaMesh();
                var r=sea.GetComponent<MeshRenderer>();r.sharedMaterial=seaMat;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var cliff=new GameObject("Floating rock terrace",typeof(MeshFilter),typeof(MeshRenderer));
                cliff.transform.SetParent(root.transform,false);
                cliff.GetComponent<MeshFilter>().sharedMesh=CliffMesh();
                cliff.GetComponent<MeshRenderer>().sharedMaterial=seaMat;
            }
            BuildSurf();
            layoutPrefKey=Hybrid25DWorld.Active?Hybrid25DWorld.Current.LayoutKey:LayoutKey;
            Layout=IslandLayout.Parse(LoadLayout());
            // A saved spot that is no longer valid (data changed) falls back to the default one.
            foreach(var b in IslandBuildings.Items)
                if(!Layout.CanPlace(b,Layout.Of(b),Blocked))
                {
                    var preferred=IslandLayout.Snap(b,b.X,b.Z);
                    if(Hybrid25DWorld.Active)
                    {
                        if(Layout.TryFindPlacement(b,preferred,Blocked,out var valid))Layout.Set(b,valid);
                        else{unplaced.Add(b.Id);Debug.LogWarning("[Hybrid] No valid building footprint: "+b.Id);}
                    }
                    else Layout.Set(b,preferred);
                }
            PlaceBuildings();
            HideReplaced();
            RefreshBuildingProps();
        }

        string LoadLayout(){try{return PlayerPrefs.GetString(layoutPrefKey,"");}catch{return "";}}

        /// <summary>Keeps the new spot, moves the building there, saves the layout on this device.</summary>
        public void Commit(IslandBuilding b,(int x,int z) cell)
        {
            if(Layout==null || !Layout.CanPlace(b,cell,Blocked)){if(Layout!=null)Preview(b,Layout.Of(b),0f);return;}
            Layout.Set(b,cell);
            Preview(b,cell,0f);
            try{PlayerPrefs.SetString(layoutPrefKey??LayoutKey,Layout.Serialize());PlayerPrefs.Save();}catch{}
            RefreshBuildingProps();
        }

        /// <summary>Shows the building at a cell (lift &gt; 0 while it is being dragged); the layout is unchanged.</summary>
        public void Preview(IslandBuilding b,(int x,int z) cell,float lift)
        {
            if(diorama)return;
            if(!buildings.TryGetValue(b.Id,out var go) || go==null)return;
            IslandLayout.Centre(b,cell,out float x,out float z);
            go.transform.position=new Vector3(x,Ground(x,z)+lift,z);
            UpdatePlaced();
        }

        /// <summary>The building under a screen ray, if any.</summary>
        public IslandBuilding Pick(Ray ray)
        {
            if(diorama)return null; // diorama buildings are part of the world: they do not move
            if(!Physics.Raycast(ray,out var hit,500f,1<<PickLayer,QueryTriggerInteraction.Collide))return null;
            foreach(var kv in buildings)
                if(kv.Value!=null && hit.transform.IsChildOf(kv.Value.transform))
                {
                    var b=IslandLayout.Item(kv.Key);
                    return b!=null && !b.Fixed?b:null; // the hatchery stays in the fixed corner
                }
            return null;
        }

        /// <summary>Not buildable: inside a habitat (with a small margin) of the world in view.</summary>
        public bool Blocked(float x,float z)
        {
            if(builtFor==null)return false;
            const float m=.35f;
            if(Hybrid25DWorld.Active && (builtFor.InWater(new Vector3(x,0,z)) || builtFor.Blocked(new Vector3(x,0,z),m)))return true;
            foreach(var h in builtFor.habitats)
            {
                if(h.polygonXZ==null || h.polygonXZ.Length<6)continue;
                if(SanctuaryLocationData.Contains(h.polygonXZ,x,z) || SanctuaryLocationData.Contains(h.polygonXZ,x+m,z) ||
                   SanctuaryLocationData.Contains(h.polygonXZ,x-m,z) || SanctuaryLocationData.Contains(h.polygonXZ,x,z+m) ||
                   SanctuaryLocationData.Contains(h.polygonXZ,x,z-m))return true;
            }
            return false;
        }

        void Restore()
        {
            foreach(var r in hidden)if(r!=null)r.enabled=true;
            hidden.Clear();
            foreach(var r in hiddenByBuildings)if(r!=null)r.enabled=true;
            hiddenByBuildings.Clear();
            buildings.Clear();unplaced.Clear();
            Placed.Clear();
            Layout=null;
            if(root!=null)
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
                    if(filter.sharedMesh==surfMesh || filter.name=="Sea" || filter.name=="Floating rock terrace")Destroy(filter.sharedMesh);
            surfMesh=null;
            if(root!=null)Destroy(root);
            root=null;
        }

        void OnDestroy()=>Restore();

        // ---------- hide what the island replaces ----------
        void HideReplaced()
        {
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if(!r.enabled || r.transform.IsChildOf(root.transform))continue;
                if(living!=null && r.transform.IsChildOf(living.transform))continue; // dragons, food
                string prop=PropName(r.transform);
                if(prop==null)continue;
                bool hide;
                if(prop.StartsWith("SM_ENV_Ground_Sanctuary") || prop.StartsWith("SM_ENV_Cover_Edges"))hide=true;
                else if(prop.StartsWith("SM_ENV_Cover_"))hide=false; // habitat ground cover stays
                else
                {
                    // U6.7: the build map is open grass; only the habitat corner keeps its old props.
                    var c=r.bounds.center;
                    hide=!IslandShape.InHabitatCorner(c.x,c.z,.3f);
                }
                if(hide){r.enabled=false;hidden.Add(r);}
            }
        }

        /// <summary>Name of the environment prop instance this renderer belongs to (SM_ENV_* / SM_SANC_*), or null.</summary>
        static string PropName(Transform t)
        {
            for(;t!=null;t=t.parent)
                if(t.name.StartsWith("SM_ENV_") || t.name.StartsWith("SM_SANC_"))return t.name;
            return null;
        }

        /// <summary>Props a building stands on are hidden (the building replaces them); re-run after every move.</summary>
        void RefreshBuildingProps()
        {
            if(diorama)return;
            foreach(var r in hiddenByBuildings)if(r!=null)r.enabled=true;
            hiddenByBuildings.Clear();
            if(root==null)return;
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if(!r.enabled || r.transform.IsChildOf(root.transform))continue;
                if(living!=null && r.transform.IsChildOf(living.transform))continue;
                string prop=PropName(r.transform);
                if(prop==null || prop.StartsWith("SM_ENV_Cover_") || prop.StartsWith("SM_ENV_Ground_"))continue;
                if(NearBuilding(r.bounds.center)){r.enabled=false;hiddenByBuildings.Add(r);}
            }
        }

        bool NearBuilding(Vector3 p)
        {
            foreach(var b in IslandBuildings.Items)
            {
                IslandLayout.Centre(b,Layout.Of(b),out float x,out float z);
                IslandShape.ToGrid(p.x,p.z,out float pu,out float pv);IslandShape.ToGrid(x,z,out float u,out float v);
                float half=Mathf.Max(b.W,b.D)*IslandLayout.Cell*.5f+.4f;
                if(Mathf.Abs(pu-u)<half && Mathf.Abs(pv-v)<half)return true;
            }
            return false;
        }

        void UpdatePlaced()
        {
            Placed.Clear();
            foreach(var b in IslandBuildings.Items)
            {
                if(!buildings.TryGetValue(b.Id,out var go) || go==null || !go.activeSelf)continue;
                var p=go.transform.position;float top=p.y+2f;
                foreach(var r in go.GetComponentsInChildren<Renderer>())top=Mathf.Max(top,r.bounds.max.y);
                Placed.Add((b,new Vector3(p.x,top+.25f,p.z)));
            }
        }

        // ---------- buildings ----------
        void PlaceBuildings()
        {
            foreach(var b in IslandBuildings.Items)
            {
                GameObject go=null;
                if(!string.IsNullOrEmpty(b.Model))
                {
                    var model=Resources.Load<GameObject>("IslandBuildings/"+b.Model);
                    var mat=Resources.Load<Material>("IslandBuildings/M_"+b.Model);
                    if(model!=null)
                    {
                        go=Instantiate(model,root.transform);
                        if(mat!=null)foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterial=mat;
                    }
                    else Debug.LogWarning("Dravio U6.5: building model "+b.Model+" missing; using the placeholder.");
                }
                if(go==null)go=Placeholder(root.transform);
                go.name="Building "+b.Id;
                go.transform.rotation=Quaternion.Euler(0f,b.Yaw,0f);
                buildings[b.Id]=go;
                // Pick collider (U6.6 build mode) on a layer the sanctuary's raycasts ignore.
                var bounds=new Bounds(go.transform.position,Vector3.zero);bool any=false;
                foreach(var r in go.GetComponentsInChildren<Renderer>()){if(any)bounds.Encapsulate(r.bounds);else{bounds=r.bounds;any=true;}}
                var box=go.AddComponent<BoxCollider>();
                box.center=go.transform.InverseTransformPoint(bounds.center);box.size=bounds.size;box.isTrigger=true;
                go.layer=PickLayer;
                // Hybrid uses the exact imported art, preserving the original pick bounds and grid.
                if(Hybrid25DWorld.Active)
                {
                    var world=Hybrid25DWorld.Current;
                    var sprite=world.BuildingArt(b.Id);
                    float width=Mathf.Max(1.4f,Mathf.Max(bounds.size.x,bounds.size.z));
                    if(b.Id=="hatchery")world.ReplaceNest(go,width);
                    else if(sprite!=null)world.ReplaceBuilding(go,sprite,width);
                    go.SetActive(!unplaced.Contains(b.Id) && world.Visible(b.Id));
                }
                Preview(b,Layout.Of(b),0f);
            }
        }

        void RefreshHybridVisibility()
        {
            if(!Hybrid25DWorld.Active || root==null || diorama)return;
            bool changed=false;
            foreach(var pair in buildings)
            {
                if(pair.Value==null)continue;
                bool show=!unplaced.Contains(pair.Key) && Hybrid25DWorld.Current.Visible(pair.Key);
                if(pair.Value.activeSelf!=show){pair.Value.SetActive(show);changed=true;}
                if(pair.Key=="codex")
                {
                    var face=pair.Value.GetComponentInChildren<Hybrid25DFacade>(true);
                    if(face!=null&&face.SetArt(Hybrid25DWorld.Current.HallArt))changed=true;
                }
            }
            if(changed)UpdatePlaced();
        }

        // U6.7: the whole build grid is flat grass at y = 0 (and so is the flat rect under the habitats).
        static float Ground(float x,float z)=>0f;

        /// <summary>Storehouse placeholder until a model exists: timber walls, plank door, red roof (vertex colours).</summary>
        static GameObject Placeholder(Transform parent)
        {
            var go=new GameObject("Placeholder",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            Box(v,c,t,new Vector3(0,.12f,0),new Vector3(1.45f,.24f,1.2f),new Color(.58f,.56f,.52f));          // stone footing
            Box(v,c,t,new Vector3(0,.82f,0),new Vector3(1.25f,1.16f,1.0f),new Color(.72f,.52f,.32f));          // walls
            Box(v,c,t,new Vector3(0,.62f,-.51f),new Vector3(.42f,.76f,.04f),new Color(.40f,.26f,.15f));        // door
            Box(v,c,t,new Vector3(-.62f,.58f,-.56f),new Vector3(.16f,.16f,.16f),new Color(.82f,.66f,.38f));    // crate
            Roof(v,c,t,1.40f,1.0f+.28f,.9f,1.62f,new Color(.74f,.30f,.22f));
            var m=new Mesh{name="Storehouse placeholder"};
            m.SetVertices(v);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();
            go.GetComponent<MeshFilter>().sharedMesh=m;
            var mat=Resources.Load<Material>("IslandBuildings/M_BLD_Store");
            if(mat!=null)go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            return go;
        }

        static void Box(List<Vector3> v,List<Color> c,List<int> t,Vector3 centre,Vector3 size,Color col)
        {
            var h=size*.5f;
            Vector3[] n={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            foreach(var f in n)
            {
                var u=Mathf.Abs(f.y)>.5f?Vector3.right:Vector3.up;var w=Vector3.Cross(f,u);
                int s=v.Count;
                var fc=centre+Vector3.Scale(f,h);
                var a=Vector3.Scale(u,h);var b=Vector3.Scale(w,h);
                v.Add(fc-a-b);v.Add(fc+a-b);v.Add(fc+a+b);v.Add(fc-a+b);
                float shade=f.y>.5f?1f:(f.y<-.5f?.6f:.85f);
                for(int i=0;i<4;i++)c.Add(new Color(col.r*shade,col.g*shade,col.b*shade,0f));
                t.Add(s);t.Add(s+1);t.Add(s+2);t.Add(s);t.Add(s+2);t.Add(s+3); // a×b = f: faces out
            }
        }

        /// <summary>Gable roof over x (width) and z (depth), eaves at y0, ridge at y1.</summary>
        static void Roof(List<Vector3> v,List<Color> c,List<int> t,float width,float depth,float y0,float y1,Color col)
        {
            float hx=width*.5f+.08f,hz=depth*.5f;
            var ridgeA=new Vector3(-hx,y1,0);var ridgeB=new Vector3(hx,y1,0);
            void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,float shade)
            {
                int s=v.Count;v.Add(a);v.Add(b);v.Add(d);v.Add(e);
                for(int i=0;i<4;i++)c.Add(new Color(col.r*shade,col.g*shade,col.b*shade,0f));
                t.Add(s);t.Add(s+1);t.Add(s+2);t.Add(s);t.Add(s+2);t.Add(s+3);
                t.Add(s);t.Add(s+2);t.Add(s+1);t.Add(s);t.Add(s+3);t.Add(s+2); // two-sided
            }
            Quad(new Vector3(-hx,y0,-hz),ridgeA,ridgeB,new Vector3(hx,y0,-hz),1f);
            Quad(new Vector3(hx,y0,hz),ridgeB,ridgeA,new Vector3(-hx,y0,hz),.8f);
            var wall=new Color(.72f,.52f,.32f);
            foreach(float sx in new[]{-1f,1f})
            {
                int s=v.Count;float x=sx*(width*.5f-.06f);
                v.Add(new Vector3(x,y0,-hz+.12f));v.Add(new Vector3(x,y1-.05f,0));v.Add(new Vector3(x,y0,hz-.12f));
                for(int i=0;i<3;i++)c.Add(new Color(wall.r*.85f,wall.g*.85f,wall.b*.85f,0f));
                t.Add(s);t.Add(s+1);t.Add(s+2);t.Add(s);t.Add(s+2);t.Add(s+1);
            }
        }

        // ---------- surf (U6.7d) ----------
        // Two foam lines run up the beach and fade, out of step along the shore, like small waves breaking.
        const int SurfSeg=160,Waves=2;
        const float SurfPeriod=4.2f;
        Mesh surfMesh;
        Vector3[] surfEdge,surfOut,surfV;
        float[] surfPhase;
        Color[] surfC;
        static Material surfMaterial;

        /// <summary>Beach height at d metres out from the grass edge (build_island_base.py shore bands).</summary>
        static float BeachY(float d)
        {
            float[] bd={0f,.45f,1.7f,3f,3.9f,6.5f},by={0f,-.03f,-.22f,-.48f,-.78f,-1.9f};
            if(d<=0f)return 0f;
            for(int i=1;i<bd.Length;i++)if(d<=bd[i])return Mathf.Lerp(by[i-1],by[i],(d-bd[i-1])/(bd[i]-bd[i-1]));
            return by[by.Length-1];
        }

        void BuildSurf()
        {
            if(surfMaterial==null)
            {
                var shader=Shader.Find("Sprites/Default");
                if(shader==null)return;
                surfMaterial=new Material(shader){name="Island surf",renderQueue=3050};
            }
            surfEdge=new Vector3[SurfSeg];surfOut=new Vector3[SurfSeg];surfPhase=new float[SurfSeg];
            for(int i=0;i<SurfSeg;i++)
            {
                double a=2*Mathf.PI*i/SurfSeg,da=2*Mathf.PI/SurfSeg*.5;
                IslandShape.Edge(a,out float x,out float z);
                IslandShape.Edge(a-da,out float x0,out float z0);IslandShape.Edge(a+da,out float x1,out float z1);
                var n=new Vector3(z1-z0,0f,-(x1-x0)).normalized;           // tangent turned outwards
                if(Vector3.Dot(n,new Vector3(x-IslandShape.Cx,0f,z-IslandShape.Cz))<0f)n=-n;
                surfEdge[i]=new Vector3(x,0f,z);surfOut[i]=n;
                surfPhase[i]=.14f*Mathf.Sin(3f*(float)a)+.06f*Mathf.Sin(7f*(float)a+1f);
            }
            int rows=Waves*2;
            surfV=new Vector3[SurfSeg*rows];surfC=new Color[SurfSeg*rows];
            var t=new List<int>();
            for(int w=0;w<Waves;w++)
                for(int i=0;i<SurfSeg;i++)
                {
                    int j=(i+1)%SurfSeg,a=(w*2)*SurfSeg+i,b=(w*2)*SurfSeg+j,c=(w*2+1)*SurfSeg+i,e=(w*2+1)*SurfSeg+j;
                    t.Add(a);t.Add(c);t.Add(e);t.Add(a);t.Add(e);t.Add(b);
                }
            surfMesh=new Mesh{name="Island surf"};
            surfMesh.MarkDynamic();
            surfMesh.vertices=surfV;surfMesh.colors=surfC;surfMesh.SetTriangles(t,0);
            surfMesh.bounds=new Bounds(new Vector3(IslandShape.Cx,0f,IslandShape.Cz),new Vector3(120f,4f,120f));
            var go=new GameObject("Surf",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root.transform,false);
            go.GetComponent<MeshFilter>().sharedMesh=surfMesh;
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=surfMaterial;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            UpdateSurf();
        }

        void UpdateSurf()
        {
            if(surfMesh==null)return;
            float now=Time.time/SurfPeriod;
            for(int w=0;w<Waves;w++)
                for(int i=0;i<SurfSeg;i++)
                {
                    float p=Mathf.Repeat(now+w*.5f+surfPhase[i],1f);
                    float run=Mathf.Sin(p*Mathf.PI*.5f);                 // fast in, slowing as it climbs the sand
                    float alpha=Mathf.Sin(p*Mathf.PI)*.8f;
                    float dIn=3.6f-1.2f*run,dOut=dIn+.3f+.35f*p;
                    int a=(w*2)*SurfSeg+i,c=(w*2+1)*SurfSeg+i;
                    surfV[a]=surfEdge[i]+surfOut[i]*dIn;surfV[a].y=Mathf.Max(BeachY(dIn),IslandShape.SeaY)+.05f;
                    surfV[c]=surfEdge[i]+surfOut[i]*dOut;surfV[c].y=Mathf.Max(BeachY(dOut),IslandShape.SeaY)+.05f;
                    surfC[a]=new Color(1f,1f,1f,alpha);surfC[c]=new Color(1f,1f,1f,alpha*.15f);
                }
            surfMesh.vertices=surfV;surfMesh.colors=surfC;
        }

        // ---------- sea ----------
        /// <summary>Rings from just inside the shore out to the horizon; colour from foam to deep water by distance.</summary>
        static Mesh CliffMesh()
        {
            const int segments=120;
            var vertices=new List<Vector3>();var colors=new List<Color>();var triangles=new List<int>();
            for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments;
                IslandShape.Edge(a,out float x,out float z);
                var radial=new Vector3(x-IslandShape.Cx,0,z-IslandShape.Cz).normalized;
                var lip=new Vector3(x,IslandShape.SeaY-.04f,z)+radial*5.98f;
                float seam=Mathf.Sin(a*17)+.6f*Mathf.Sin(a*29+.4f);
                vertices.Add(lip);
                vertices.Add(lip-radial*(.4f+.2f*seam)-Vector3.up*(2+.4f*seam));
                vertices.Add(lip-radial*(2.3f+.6f*seam)-Vector3.up*(5+seam));
                colors.Add(new Color(.60f,.62f,.52f,0));
                colors.Add(Color.Lerp(new Color(.26f,.32f,.40f,0),new Color(.59f,.55f,.50f,0),.5f+.28f*seam));
                colors.Add(new Color(.23f,.32f,.43f,0));
            }
            for(int i=0;i<segments;i++)
                for(int j=0;j<2;j++)
                {
                    int a=3*i+j,b=3*((i+1)%segments)+j;
                    // Orient each exposed face away from the island centre.
                    var outward=vertices[a]-new Vector3(IslandShape.Cx,vertices[a].y,IslandShape.Cz);
                    if(Vector3.Dot(Vector3.Cross(vertices[b]-vertices[a],vertices[a+1]-vertices[a]),outward)<0)
                    {triangles.Add(a);triangles.Add(a+1);triangles.Add(b);triangles.Add(b);triangles.Add(a+1);triangles.Add(b+1);}
                    else{triangles.Add(a);triangles.Add(b);triangles.Add(a+1);triangles.Add(b);triangles.Add(b+1);triangles.Add(a+1);}
                }
            var mesh=new Mesh{name="Origin cliff strata"};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh SeaMesh()
        {
            const int Seg=120;
            // U6.7c: offsets from the grass edge; the beach meets the water about 3.8 m out, so foam starts under it.
            // Continue the sea beyond the shore so a panned view does not end at a narrow ring.
            float[] d={3f,3.9f,4.7f,6f,8.5f,12f,24f,48f,64f};
            var v=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
            for(int r=0;r<d.Length;r++)
                for(int i=0;i<Seg;i++)
                {
                    double a=2*Mathf.PI*i/Seg;
                    IslandShape.Edge(a,out float ex,out float ez);
                    float nx=ex-IslandShape.Cx,nz=ez-IslandShape.Cz,len=Mathf.Sqrt(nx*nx+nz*nz);
                    v.Add(new Vector3(ex+nx/len*d[r],IslandShape.SeaY,ez+nz/len*d[r]));
                    Color col=d[r]<=3.9f?Foam:d[r]<=4.7f?Color.Lerp(Foam,Shallow,.7f):d[r]<=6f?Shallow:d[r]<=8.5f?Color.Lerp(Shallow,Mid,.6f):d[r]<=12f?Mid:Deep;
                    col.a=0f;c.Add(col);
                }
            for(int r=0;r<d.Length-1;r++)
                for(int i=0;i<Seg;i++)
                {
                    int j=(i+1)%Seg,a=r*Seg+i,b=r*Seg+j,e=(r+1)*Seg+i,f=(r+1)*Seg+j;
                    t.Add(a);t.Add(b);t.Add(f);t.Add(a);t.Add(f);t.Add(e);
                }
            var m=new Mesh{name="Island sea"};
            m.SetVertices(v);m.SetColors(c);m.SetTriangles(t,0);
            var normals=new Vector3[v.Count];for(int i=0;i<normals.Length;i++)normals[i]=Vector3.up;m.normals=normals;
            m.RecalculateBounds();
            // Winding: make every triangle face up.
            var tris=m.triangles;
            for(int i=0;i<tris.Length;i+=3)
                if(Vector3.Cross(v[tris[i+1]]-v[tris[i]],v[tris[i+2]]-v[tris[i]]).y<0){int k=tris[i+1];tris[i+1]=tris[i+2];tris[i+2]=k;}
            m.triangles=tris;
            return m;
        }
    }
}
