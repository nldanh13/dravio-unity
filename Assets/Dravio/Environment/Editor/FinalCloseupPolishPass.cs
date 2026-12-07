using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Dravio.EnvironmentArt.EditorTools
{
    public static partial class TerrainBeautyPass
    {
        const string CloseupV13="FinalCloseupPolish_v13";

        static float RandV13(System.Random r,float lo,float hi)=>Mathf.Lerp(lo,hi,(float)r.NextDouble());
        static float FlatDistanceV13(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;

        static Transform[] FoliageV13(Transform meadow)
        {
            return meadow.GetComponentsInChildren<Transform>(true)
                .Where(t=>t.name.StartsWith("SM_Foliage_EdgeClump",StringComparison.Ordinal)
                    && !t.GetComponentsInParent<Transform>(true).Skip(1).Any(p=>p.name.StartsWith("SM_Foliage_EdgeClump",StringComparison.Ordinal))
                    && SectBounds(t,out _,true)).ToArray();
        }

        static Vector3[] PathPointsV13(Transform meadow)
        {
            var path=meadow.Find(SectCompoundScene.Marker+"/ClosedSteppingStoneNetwork");
            var f=path?.GetComponent<MeshFilter>();
            return f!=null && f.sharedMesh!=null && f.sharedMesh.isReadable?
                f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v)).ToArray():Array.Empty<Vector3>();
        }

        static bool LeftFoliageV13(Transform meadow,Cap main)
        {
            var rot=Quaternion.Euler(0,DioramaCameraMath.Yaw,0);
            var right=rot*Vector3.right;var forward=rot*Vector3.forward;
            var center=main.Bounds.center;
            var feet=SectMeadowFeet(meadow);
            var path=PathPointsV13(meadow);
            var all=FoliageV13(meadow);
            var candidates=all.Where(t=>
            {
                SectBounds(t,out var b,true);var d=b.center-center;
                return Vector3.Dot(d,right)<0 && Vector3.Dot(d,forward)<0;
            }).OrderBy(t=>
            {
                SectBounds(t,out var b,true);return Vector3.Dot(b.center-center,right)+Vector3.Dot(b.center-center,forward);
            }).Take(5).OrderBy(t=>Vector3.Dot(t.position,right)).ToArray();
            if(candidates.Length==0)return false;
            var other=all.Where(t=>!candidates.Contains(t)).Select(t=>{SectBounds(t,out var b,true);return b.center;}).ToList();
            var random=new System.Random(13017);
            int moved=0;
            // Two irregular clusters: first two, then the next three. Keep the old feet
            // if a route, plot, or steep edge would make the clustered position unsafe.
            for(int begin=0;begin<candidates.Length;begin+=begin==0?2:3)
            {
                var set=candidates.Skip(begin).Take(begin==0?2:3).ToArray();
                var anchor=set.Select(t=>{SectBounds(t,out var b,true);return b.center;}).Aggregate(Vector3.zero,(a,b)=>a+b)/set.Length;
                for(int i=0;i<set.Length;i++)
                {
                    var t=set[i];if(!SectBounds(t,out var b,true))continue;
                    var old=new Vector3(b.center.x,b.min.y,b.center.z);
                    var factor=RandV13(random,.75f,1.35f);
                    var yaw=RandV13(random,0,360);
                    var aim=Vector3.MoveTowards(old,new Vector3(anchor.x,old.y,anchor.z),1.45f);
                    aim+=right*RandV13(random,-.28f,.28f)+forward*RandV13(random,-.22f,.22f);
                    float radius=Mathf.Max(b.extents.x,b.extents.z)*factor;
                    bool Safe(Vector3 p,out float y)
                    {
                        y=0;
                        return main.Height(new Vector2(p.x,p.z),out y) &&
                            !feet.Any(x=>x.Contains(p,radius*.55f)) &&
                            !path.Any(x=>FlatDistanceV13(x,p)<radius*.65f+.20f) &&
                            !other.Any(x=>FlatDistanceV13(x,p)<Mathf.Max(.55f,radius*.82f));
                    }
                    Vector3 target=old;
                    if(Safe(aim,out float h)){target=new Vector3(aim.x,h-.025f,aim.z);moved++;}
                    else if(Safe(old,out h))target.y=h-.025f;
                    else factor=Mathf.Min(1f,factor);
                    Undo.RecordObject(t,"V13 natural foliage variation");
                    t.localScale*=factor;
                    t.rotation=Quaternion.Euler(0,yaw,0);
                    SectBounds(t,out var after,true);
                    t.position+=target-new Vector3(after.center.x,after.min.y,after.center.z);
                    if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                    other.Add(target);
                }
            }
            Debug.Log($"[Dravio v13] Varied {candidates.Length}/5 left-edge clumps; {moved} safe clustered moves.");
            return true;
        }

        static bool PondFoliageV13(Scene scene,Transform meadow,Transform group,Cap main)
        {
            var pond=meadow.Find("Landmarks/LM_LotusPond");var basin=pond?.Find("WaterBasin");
            if(!SectBounds(basin,out var water))return false;
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+Models[2]+".obj");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_"+Models[2]+".mat");
            if(model==null || mat==null)return false;
            var rims=pond.Cast<Transform>().Where(t=>t.name.StartsWith("Rim_",StringComparison.Ordinal));
            var pebbles=meadow.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("PondPebble_",StringComparison.Ordinal)
                && FlatDistanceV13(t.position,water.center)<Mathf.Max(water.extents.x,water.extents.z)+2.5f);
            var old=rims.Concat(pebbles).Where(t=>SectBounds(t,out _,true)).ToArray();
            if(old.Length==0)return false;
            var feet=SectMeadowFeet(meadow).Where(f=>f.Owner!=basin).ToArray();
            var paths=PathPointsV13(meadow);
            var falls=meadow.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled &&
                r.name.IndexOf("Lotus",StringComparison.OrdinalIgnoreCase)>=0 &&
                r.sharedMaterial!=null && r.sharedMaterial.shader.name.IndexOf("Waterfall",StringComparison.OrdinalIgnoreCase)>=0).Select(r=>r.bounds).ToArray();
            var used=new List<Vector3>();var random=new System.Random(13031);
            int replaced=0,retired=0;
            foreach(var t in old)
            {
                SectBounds(t,out var b,true);
                var radial=Vector3.ProjectOnPlane(b.center-water.center,Vector3.up).normalized;
                if(radial.sqrMagnitude<.001f)continue;
                var tangent=Vector3.Cross(Vector3.up,radial);
                float scale=RandV13(random,.80f,1.25f),yaw=RandV13(random,0,360);
                var basePoint=b.center;var target=basePoint;bool found=false;
                for(int i=0;i<20;i++)
                {
                    var p=basePoint+radial*(.08f+.20f*(i/5))+tangent*((i%5-2)*.23f);
                    float ex=Mathf.Max(.1f,water.extents.x),ez=Mathf.Max(.1f,water.extents.z);
                    var d=p-water.center;
                    if(d.x*d.x/(ex*ex)+d.z*d.z/(ez*ez)<1.03f)continue;
                    if(!main.Height(new Vector2(p.x,p.z),out float y))continue;
                    p.y=y;
                    if(feet.Any(x=>x.Contains(p,.38f)) || paths.Any(x=>FlatDistanceV13(x,p)<.53f) ||
                        falls.Any(x=>p.x>x.min.x-.38f && p.x<x.max.x+.38f && p.z>x.min.z-.38f && p.z<x.max.z+.38f))continue;
                    target=p;found=true;break;
                }
                // Retire obsolete decorative rim spheres even at a waterfall/path landing,
                // but only create replacement foliage where it can actually sit on the bank.
                if(found && !used.Any(p=>FlatDistanceV13(p,target)<.72f))
                {
                    PlaceRockV4(scene,model,group,target-Vector3.up*.025f,new Vector3(1.10f,.58f,.95f)*scale,yaw,mat,false);
                    used.Add(target);replaced++;
                }
                foreach(var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    HideArt(r);
                    if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                // These specifically named old spheres are decorative, not the pond/terrain collider.
                foreach(var c in t.GetComponentsInChildren<Collider>(true))
                {
                    if(!c.enabled)continue;Undo.RecordObject(c,"Retire decorative pond rock");c.enabled=false;
                    if(PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);
                }
                retired++;
            }
            Debug.Log($"[Dravio v13] Retired {retired} smooth pond stones; planted {replaced} grounded foliage clumps.");
            return retired>0;
        }

        static Material EggMaterialV13(string name,Shader shader,Color color,Texture2D texture,List<string> created)
        {
            string path=Folder+"/M_V13_"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m!=null)return m;
            m=new Material(shader){name="M_V13_"+name};
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Smoothness",.26f);m.SetFloat("_Metallic",0);
            if(texture!=null)m.SetTexture("_BaseMap",texture);
            AssetDatabase.CreateAsset(m,path);created.Add(path);
            return m;
        }

        static Texture2D SpecklesV13(List<string> created)
        {
            string path=Folder+"/T_V13_EggSpeckles.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(existing!=null)return existing;
            const int n=128;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,false){name="T_V13_EggSpeckles",wrapMode=TextureWrapMode.Repeat,
                filterMode=FilterMode.Trilinear,anisoLevel=2};
            var colors=Enumerable.Repeat(Color.white,n*n).ToArray();
            var random=new System.Random(13049);
            for(int i=0;i<62;i++)
            {
                int x=random.Next(n),y=random.Next(n);float radius=RandV13(random,1.2f,3.2f);
                float opacity=RandV13(random,.14f,.34f);
                for(int dx=-4;dx<=4;dx++)for(int dy=-4;dy<=4;dy++)
                {
                    float d=Mathf.Sqrt(dx*dx+dy*dy);
                    float alpha=opacity*Mathf.Clamp01(radius+.5f-d);
                    int k=((x+dx+n)%n)+n*((y+dy+n)%n);
                    colors[k]=Color.Lerp(colors[k],new Color(.54f,.43f,.36f,1),alpha);
                }
            }
            tex.SetPixels(colors);tex.Apply(true,false);
            AssetDatabase.CreateAsset(tex,path);created.Add(path);return tex;
        }

        // The shipped FBX contains the eggs and the nest as one mostly connected
        // mesh (not five independent egg objects). Preserve its outside silhouette
        // and UV atlas; lower only the inner upper mound into a shallow straw bed.
        // No edits to the source FBX or gameplay collider.
        static bool NestEggsV13(Transform meadow,Transform marker,List<string> created)
        {
            var nest=SectVisual(meadow,"LM_DragonNest");if(nest==null)return false;
            var filter=nest.GetComponentsInChildren<MeshFilter>(true)
                .Where(m=>m.sharedMesh!=null && m.sharedMesh.isReadable && m.GetComponent<MeshRenderer>()!=null &&
                    m.GetComponent<MeshRenderer>().enabled)
                .OrderByDescending(m=>m.sharedMesh.vertexCount).FirstOrDefault();
            if(filter==null)return false;
            var renderer=filter.GetComponent<MeshRenderer>();var original=filter.sharedMesh;
            if(original.subMeshCount<1 || renderer.sharedMaterials.Length!=original.subMeshCount)return false;
            var local=original.vertices.Select(v=>nest.InverseTransformPoint(filter.transform.TransformPoint(v))).ToArray();
            if(local.Length<100)return false;
            var b=new Bounds(local[0],Vector3.zero);foreach(var p in local)b.Encapsulate(p);
            if(b.size.y<.1f || b.size.x<.1f || b.size.z<.1f)return false;
            // Match the inspected, normalized 3.42 x 1.40 x 3.34 nest proportions.
            // Refuse a different model rather than risk changing unrelated art.
            if(b.size.y/Mathf.Max(b.size.x,b.size.z)<.25f || b.size.y/Mathf.Max(b.size.x,b.size.z)>.60f)return false;
            float Radius(Vector3 p)=>Mathf.Sqrt(Mathf.Pow((p.x-b.center.x)/b.extents.x,2)+Mathf.Pow((p.z-b.center.z)/b.extents.z,2));
            float Floor(float r)=>b.min.y+b.size.y*(.33f+.22f*Mathf.Min(1,r)*Mathf.Min(1,r));
            var vertices=(Vector3[])local.Clone();int lowered=0;
            for(int i=0;i<vertices.Length;i++)
            {
                var p=local[i];float r=Radius(p);
                if(r>=.88f || p.y<=Floor(r))continue;
                float weight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.66f,.88f,r));
                p.y=Mathf.Lerp(p.y,Floor(r),weight);vertices[i]=p;
                if(weight>.5f)lowered++;
            }
            if(lowered<8)return false;
            var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)return false;
            var straw=EggMaterialV13("NestStrawBed",shader,Hex("#9A7046"),null,created);
            var shell=Object.Instantiate(original);shell.name="V13_DragonNest_WithoutSharpEggs";
            shell.vertices=vertices.Select(p=>filter.transform.InverseTransformPoint(nest.TransformPoint(p))).ToArray();
            var inside=new List<int>();
            shell.subMeshCount=original.subMeshCount+1;
            for(int s=0;s<original.subMeshCount;s++)
            {
                var tri=original.GetTriangles(s);var keep=new List<int>();
                for(int i=0;i<tri.Length;i+=3)
                {
                    var a=local[tri[i]];var c=local[tri[i+1]];var d=local[tri[i+2]];
                    var center=(a+c+d)/3f;
                    bool bed=Radius(center)<.72f && Radius(a)<.88f && Radius(c)<.88f && Radius(d)<.88f &&
                        center.y>b.min.y+b.size.y*.26f;
                    (bed?inside:keep).AddRange(new[]{tri[i],tri[i+1],tri[i+2]});
                }
                shell.SetTriangles(keep,s,false);
            }
            if(inside.Count<9){Object.DestroyImmediate(shell);return false;}
            shell.SetTriangles(inside,original.subMeshCount,false);
            shell.RecalculateNormals();shell.RecalculateBounds();
            string meshPath=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+shell.name+".asset");
            AssetDatabase.CreateAsset(shell,meshPath);created.Add(meshPath);
            Undo.RecordObject(filter,"Smooth nest interior");filter.sharedMesh=shell;
            AssignV4(renderer,renderer.sharedMaterials.Concat(new[]{straw}).ToArray());
            if(PrefabUtility.IsPartOfPrefabInstance(filter))PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            if(PrefabUtility.IsPartOfPrefabInstance(renderer))PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            var speckles=SpecklesV13(created);
            var palette=new[]{"#F7D6AB","#EFB4B9","#C1E6D5","#C6D9F1","#E8D6F1"};
            var eggs=Group(nest,"V13_PastelEggs");
            var newRenderers=new List<Renderer>();
            var random=new System.Random(13057);
            // Five small, smooth ovals clustered around the nest centre.
            for(int i=0;i<5;i++)
            {
                float angle=(i*72f+17f)*Mathf.Deg2Rad;
                float x=Mathf.Cos(angle)*b.extents.x*.35f,z=Mathf.Sin(angle)*b.extents.z*.35f;
                float width=b.size.x*RandV13(random,.135f,.165f);
                float height=b.size.y*RandV13(random,.48f,.57f);
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SceneManager.MoveGameObjectToScene(go,nest.gameObject.scene);
                Undo.RegisterCreatedObjectUndo(go,"Smooth speckled nest egg");
                go.name="PastelEgg_"+(i+1);go.transform.SetParent(eggs,false);
                var c=go.GetComponent<Collider>();if(c!=null)Undo.DestroyObjectImmediate(c);
                go.transform.localPosition=new Vector3(b.center.x+x,Floor(.35f)+height*.45f,b.center.z+z);
                go.transform.localScale=new Vector3(width,height,width*.92f);
                go.transform.localRotation=Quaternion.Euler(RandV13(random,-7,7),RandV13(random,0,360),RandV13(random,-8,8));
                var r=go.GetComponent<MeshRenderer>();
                r.sharedMaterial=EggMaterialV13("Egg_"+i,shader,Hex(palette[i]),speckles,created);
                newRenderers.Add(r);
            }
            // Retain the existing nest LOD thresholds and keep eggs in the same LOD.
            foreach(var lod in nest.GetComponentsInChildren<LODGroup>(true))
            {
                var levels=lod.GetLODs();bool used=false;
                for(int i=0;i<levels.Length;i++)if(levels[i].renderers.Contains(renderer))
                {
                    var l=levels[i];l.renderers=l.renderers.Concat(newRenderers).Distinct().ToArray();levels[i]=l;used=true;
                }
                if(used)
                {
                    Undo.RecordObject(lod,"Bind smooth eggs to nest LOD");lod.SetLODs(levels);lod.RecalculateBounds();
                    if(PrefabUtility.IsPartOfPrefabInstance(lod))PrefabUtility.RecordPrefabInstancePropertyModifications(lod);
                }
            }
            Debug.Log($"[Dravio v13] Five smooth pastel eggs; {lowered} interior vertices softened. Source FBX and collider preserved.");
            return true;
        }

        public static bool ApplyFinalCloseupV13(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || !SectCompoundScene.IsApplied(scene) ||
                EditorApplication.isPlayingOrWillChangePlaymode)return false;
            var meadow=SectCompoundScene.Root(scene,SectCompoundScene.Zones[0]);
            var cap=meadow?.Find("Main_Plateau");if(cap==null)return false;
            var main=new Cap(cap);
            bool changed=false;
            bool Run(string name,Func<Transform,List<string>,bool> step)
            {
                var holder=meadow.Find(CloseupV13);
                if(holder!=null && holder.Find(name)!=null)return false;
                Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();
                var created=new List<string>();
                try
                {
                    if(holder==null)holder=Group(meadow,CloseupV13);
                    var group=Group(holder,name);
                    if(!step(group,created))
                    {
                        Undo.RevertAllDownToGroup(undo);
                        foreach(var p in created)AssetDatabase.DeleteAsset(p);
                        Debug.LogWarning("[Dravio v13] "+name+" could not be safely applied; retained previous art.");
                        return false;
                    }
                    Undo.CollapseUndoOperations(undo);return true;
                }
                catch(Exception e)
                {
                    Undo.RevertAllDownToGroup(undo);
                    foreach(var p in created)AssetDatabase.DeleteAsset(p);
                    Debug.LogWarning("[Dravio v13] "+name+" rolled back: "+e.Message);
                    return false;
                }
            }
            changed=Run("LeftEdgeClumps",(g,c)=>LeftFoliageV13(meadow,main))||changed;
            changed=Run("NestEggs",(g,c)=>NestEggsV13(meadow,g,c))||changed;
            changed=Run("PondBorder",(g,c)=>PondFoliageV13(scene,meadow,g,main))||changed;
            if(changed){AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);}
            return changed;
        }
    }
}
