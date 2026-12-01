using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Dravio.EnvironmentArt.EditorTools
{
    public static partial class TerrainBeautyPass
    {
        const string TropicalMarkerV21="OriginTropicalReference_v21";

        // Render-only migration, once per canonical scene. The actual cap, collision,
        // habitat slots, plot positions, buildings, existing lotus basin and other realms are retained.
        public static bool ApplyTropicalReferenceV21(Scene scene)
        {
            if(!ReadabilitySceneV15(scene)||!SectCompoundScene.IsApplied(scene))return false;
            var meadow=SectCompoundScene.Root(scene,SectCompoundScene.Zones[0]);
            if(meadow==null||meadow.Find(TropicalMarkerV21)!=null||meadow.Find("IslandPolish_v20")==null)return false;
            var cap=meadow.Find("Main_Plateau");
            if(cap==null||cap.GetComponent<MeshFilter>()==null||cap.GetComponent<MeshRenderer>()==null)return false;
            var waterShader=Shader.Find("Dravio/Diorama/TropicalShoreV21");
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            if(waterShader==null||lit==null)throw new InvalidDataException("Tropical v21 shaders missing");
            var main=new Cap(cap);
            var rim=SectRim(main);
            if(rim.Count<8)throw new InvalidDataException("Tropical v21: incomplete plateau outline");
            var centre=main.Bounds.center;
            var others=new List<Bounds>();
            foreach(var zoneName in SectCompoundScene.Zones.Skip(1))
            {
                var zone=SectCompoundScene.Root(scene,zoneName);
                if(zone==null)continue;
                foreach(var childName in new[]{"Coastal_Terrace","Reef_Terrace","Crystal_Abyss","Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island","Ruined_Plateau"})
                {
                    var t=zone.Find(childName);
                    if(t!=null&&t.TryGetComponent<MeshRenderer>(out var r))others.Add(r.bounds);
                }
            }
            bool Clear(Vector3 p,float pad)=>!others.Any(b=>p.x>=b.min.x-pad&&p.x<=b.max.x+pad&&p.z>=b.min.z-pad&&p.z<=b.max.z+pad);
            Vector3 Out(Vector3 p)=>Vector3.ProjectOnPlane(p-centre,Vector3.up).normalized;
            var right=Quaternion.Euler(0,DioramaCameraMath.Yaw,0)*Vector3.right;
            var front=-(Quaternion.Euler(0,DioramaCameraMath.Yaw,0)*Vector3.forward);
            float seaY=SurfaceTopV14(main)-3.6f;
            var sand=new SectMesh();var sea=new SectMesh();var stones=new SectMesh();
            for(int i=0;i<rim.Count;i++)
            {
                var a=rim[i];var b=rim[(i+1)%rim.Count];
                var oa=Out(a);var ob=Out(b);var mid=(a+b)*.5f;var dir=Out(mid);
                if((a-b).sqrMagnitude<.0001f||oa.sqrMagnitude<.5f||ob.sqrMagnitude<.5f)continue;
                // Wider sand on the camera-left/front side; on the right keep the original cliffs.
                bool beach=Vector3.Dot(dir,right)<-.12f||Vector3.Dot(dir,front)>.25f;
                float width=beach?2.5f:1.05f;
                var ai=a+oa*.18f;var bi=b+ob*.18f;
                var ae=a+oa*width;var be=b+ob*width;
                ai.y=bi.y=seaY+.55f;ae.y=be.y=seaY+.04f;
                if(!Clear(ai,.7f)||!Clear(bi,.7f)||!Clear(ae,.7f)||!Clear(be,.7f))continue;
                if(beach)
                {
                    TropicalQuadV21(sand,ai,bi,be,ae);
                    if(i%3==0&&(a-b).magnitude>.28f)
                    {
                        var rock=Vector3.Lerp(ai,ae,.45f);
                        stones.Stone(rock,.27f+.12f*Mathf.Abs(Mathf.Sin(i*2.2f)),.16f,i*137.5f);
                    }
                }
                var sa=beach?ae:a+oa*.8f;var sb=beach?be:b+ob*.8f;
                sa.y=sb.y=seaY;
                // Build only the free coastal segments. Stop before any existing realm cap.
                float reach=10f;
                while(reach>=2f&&(!Clear(sa+oa*reach,1f)||!Clear(sb+ob*reach,1f)||
                    !Clear(sa+oa*reach*.5f,1f)||!Clear(sb+ob*reach*.5f,1f)))reach-=1f;
                if(reach<2f)continue;
                int k=sea.Add(sa),l=sea.Add(sb),m=sea.Add(sb+ob*reach),n=sea.Add(sa+oa*reach);
                sea.UV[k]=new Vector2(0,0);sea.UV[l]=new Vector2(1,0);sea.UV[m]=new Vector2(1,1);sea.UV[n]=new Vector2(0,1);
                sea.Quad(k,l,m,n);
            }
            if(sand.I.Count==0||sea.I.Count==0)throw new InvalidDataException("Tropical v21: no safe free shore segments");
            // Select four palm candidates in camera-facing sectors, avoiding real plots and
            // structures, dragon yard and the existing pond; do not move gameplay anchors.
            var feet=SectMeadowFeet(meadow);
            feet.Add(DragonYardFootV18(meadow));
            var trunks=new SectMesh();var leaves=new SectMesh();var palmBases=new List<Vector3>();
            foreach(var desired in new[]{-right-front*.55f,-right+front*.25f,-right+front*.9f,front+right*.45f})
            {
                foreach(var edge in rim.OrderByDescending(p=>Vector3.Dot(Out(p),desired.normalized)))
                {
                    var p=edge-Out(edge)*1.25f;
                    if(Vector3.Dot(Out(edge),desired.normalized)<.58f||!Clear(p,2f)||feet.Any(f=>f.Contains(p,2.2f))||
                        palmBases.Any(q=>Vector3.ProjectOnPlane(p-q,Vector3.up).magnitude<4f)||
                        !main.Height(new Vector2(p.x,p.z),out float h))continue;
                    p.y=h;
                    TropicalPalmV21(trunks,leaves,p,Out(edge),2.8f+.35f*palmBases.Count);
                    palmBases.Add(p);break;
                }
            }
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Origin tropical reference v21");
            var created=new List<string>();
            try
            {
                var root=Group(meadow,TropicalMarkerV21);
                Material Mat(string name,Color color,Shader shader)
                {
                    var path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/M_TropicalV21_"+name+".mat");
                    var m=new Material(shader){name="TropicalV21_"+name};
                    if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
                    if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.13f);
                    if(m.HasProperty("_Cull"))m.SetFloat("_Cull",0);
                    AssetDatabase.CreateAsset(m,path);created.Add(path);return m;
                }
                void Save(string name,SectMesh data,Material m,bool shadow=false)
                {
                    if(data.I.Count==0)return;
                    var r=SectSave(root,name,data,m,created);
                    if(r==null)throw new InvalidDataException("Tropical mesh failed: "+name);
                    r.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
                    r.receiveShadows=name!="LagoonAndFoam";
                    if(name!="LagoonAndFoam")GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.BatchingStatic);
                }
                Save("GoldenBeach",sand,Mat("Sand",Hex("#E6BF79"),lit));
                Save("ShorePebbles",stones,Mat("Pebbles",Hex("#B0A28D"),lit));
                Save("LagoonAndFoam",sea,Mat("Sea",Color.white,waterShader));
                Save("PalmTrunks",trunks,Mat("Bark",Hex("#936137"),lit),true);
                Save("PalmCanopies",leaves,Mat("PalmGreen",Hex("#78AC35"),lit),true);
                // Keep the authored grass texture and shader; copy the material instead of editing a shared asset.
                var materials=main.Renderer.sharedMaterials;
                if(materials.Length>0&&materials[0]!=null&&materials[0].HasProperty("_BaseColor"))
                {
                    var grass=new Material(materials[0]){name="TropicalV21_Lawn"};
                    grass.SetColor("_BaseColor",new Color(.94f,1f,.79f,1f));
                    if(grass.HasProperty("_TopColor"))grass.SetColor("_TopColor",Hex("#8DBA42"));
                    var path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/M_TropicalV21_Lawn.mat");
                    AssetDatabase.CreateAsset(grass,path);created.Add(path);materials[0]=grass;
                    AssignV4(main.Renderer,materials);
                }
                // Remove only explicitly identified decorative meshes. Never disable an object or collider.
                var retire=new[]{"PrimaryCourtyardRoad","SecondaryFootpaths","OpenDragonCourtBorder","ClosedSteppingStoneNetwork","SunArch_SteppingStones"};
                int hidden=0;
                foreach(var t in FindTopV19(meadow,x=>retire.Contains(x.name)||x.name=="Decor_Plaza_v1"))
                {
                    if(t.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled&&c.gameObject.activeInHierarchy))continue;
                    foreach(var r in t.GetComponentsInChildren<Renderer>(true))
                        if(r.enabled){HideArt(r);if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);hidden++;}
                }
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(undo);
                Debug.Log("[Dravio Tropical v21] New coastline, lawn tint, "+palmBases.Count+" palms, "+hidden+
                    " decorative renderers hidden. Existing pond, cliffs, plot/gameplay anchors and other realms retained. Review visually before release.");
                return true;
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                foreach(var p in created)AssetDatabase.DeleteAsset(p);
                throw;
            }
        }

        static void TropicalQuadV21(SectMesh mesh,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int k=mesh.Add(a),l=mesh.Add(b),m=mesh.Add(c),n=mesh.Add(d);
            if(Vector3.Cross(b-a,c-a).y>=0)mesh.Quad(k,l,m,n);else mesh.Quad(k,n,m,l);
        }

        static void TropicalPalmV21(SectMesh trunk,SectMesh leaf,Vector3 foot,Vector3 lean,float height)
        {
            const int sides=8,rings=6;
            int start=trunk.V.Count;
            Vector3 Top(float t)=>foot+Vector3.up*(height*t)+lean*(.64f*t*t);
            for(int j=0;j<rings;j++)
            {
                float t=j/(float)(rings-1);var p=Top(t);float radius=Mathf.Lerp(.18f,.095f,t);
                for(int i=0;i<sides;i++)
                {
                    float angle=i*Mathf.PI*2/sides;
                    trunk.Add(p+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius));
                }
                if(j==0)continue;
                for(int i=0;i<sides;i++)
                {
                    int n=(i+1)%sides,a=start+(j-1)*sides;
                    trunk.Quad(a+i,a+i+sides,a+n+sides,a+n);
                }
            }
            for(int k=0;k<8;k++)
            {
                float a=k*Mathf.PI/4+.25f;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=Vector3.Cross(Vector3.up,dir);
                const int segments=7;
                int first=leaf.V.Count;
                for(int j=0;j<=segments;j++)
                {
                    float t=j/(float)segments;
                    var p=Top(1)+dir*(1.35f*t)+Vector3.up*(.53f*Mathf.Sin(t*Mathf.PI)-.46f*t*t);
                    float w=(.025f+.29f*Mathf.Sin(t*Mathf.PI))*(j%2==0?1f:.78f);
                    leaf.Add(p-side*w-Vector3.up*.075f);leaf.Add(p);leaf.Add(p+side*w-Vector3.up*.075f);
                    if(j==0)continue;
                    int i=first+(j-1)*3;
                    leaf.Quad(i,i+3,i+4,i+1);leaf.Quad(i+1,i+4,i+5,i+2);
                }
            }
        }
    }
}
