using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EnvironmentArt.EditorTools
{
    /// <summary>
    /// Island declutter v19 (Docs/ORIGIN_ISLAND_PLAN_V18.md, "v19"): one-time cleanup of what the in-game screenshots
    /// after v18 still showed. Runs from Open Game after v17 on an already migrated scene, so the scene file does not
    /// have to be discarded. It only hides or rescales existing objects; nothing new is created.
    /// 1. Meadow: the dark stone ring around the dragon court and the old v12 stepping-stone trail are hidden
    ///    (the court is an open lawn; the light v15 roads, when present, stay).
    /// 2. Meadow: every wooden fence piece is hidden (they fenced nothing).
    /// 3. Meadow: mossy rock clumps are thinned. None stay in the dragon court; the rest keep 3 m apart and stay only
    ///    near the island rim or the lotus pond.
    /// 4. Meadow: trees whose trunk stands on a plot or in the dragon court, or whose canopy covers the middle of a plot,
    ///    are hidden.
    /// 5. Ruins: the gate in front of the camera is scaled to 0.75 again about its base (0.53 of its authored size).
    /// 6. Aquatic and sky: a sculpted cliff or rock chunk of a higher tier that stands through a plot pad is hidden.
    /// </summary>
    public static partial class TerrainBeautyPass
    {
        const string DeclutterMarkerV19="IslandDeclutter_v19";

        public static bool ApplyIslandDeclutterV19(Scene scene)
        {
            if(!ReadabilitySceneV15(scene) || !SectCompoundScene.IsApplied(scene))return false;
            var meadow=SectCompoundScene.Root(scene,SectCompoundScene.Zones[0]);
            if(meadow==null || meadow.Find(DeclutterMarkerV19)!=null)return false;
            var cap=meadow.Find("Main_Plateau");
            if(cap==null || cap.GetComponent<MeshFilter>()==null)return false;
            var main=new Cap(cap);
            Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Island declutter v19");
            int paths=DeclutterPathsV19(meadow);
            int fences=DeclutterFencesV19(meadow);
            var plots=DeclutterPlotsV19(meadow);
            int clumps=DeclutterClumpsV19(meadow,main);
            int trees=DeclutterTreesV19(meadow,plots);
            bool gate=DeclutterGateV19(SectCompoundScene.Root(scene,SectCompoundScene.Zones[3]));
            int chunks=DeclutterPadChunksV19(SectCompoundScene.Root(scene,SectCompoundScene.Zones[1]))+
                DeclutterPadChunksV19(SectCompoundScene.Root(scene,SectCompoundScene.Zones[2]));
            Group(meadow,DeclutterMarkerV19);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Dravio v19] Island declutter: {paths} stone paths, {fences} fences, {clumps} rock clumps, {trees} trees hidden; "+
                $"ruins gate {(gate?"scaled to 0.75":"not found")}; {chunks} rock chunks through plot pads hidden.");
            return true;
        }

        static void HideAllV19(Transform t)
        {
            foreach(var r in t.GetComponentsInChildren<Renderer>(true))
            {
                HideArt(r);
                if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
        }

        /// <summary>Top-level matches only: a match nested in another match is handled with its parent.</summary>
        static List<Transform> FindTopV19(Transform root,Func<Transform,bool> match)
        {
            var all=root.GetComponentsInChildren<Transform>(true).Where(match).ToList();
            var set=new HashSet<Transform>(all);
            return all.Where(t=>{for(var p=t.parent;p!=null && p!=root;p=p.parent)if(set.Contains(p))return false;return true;}).ToList();
        }

        static int DeclutterPathsV19(Transform meadow)
        {
            string[] names={"OpenDragonCourtBorder","ClosedSteppingStoneNetwork","SunArch_SteppingStones"};
            int count=0;
            foreach(var t in FindTopV19(meadow,x=>Array.IndexOf(names,x.name)>=0))
                if(SectBounds(t,out _,true)){HideAllV19(t);count++;}
            return count;
        }

        static int DeclutterFencesV19(Transform meadow)
        {
            int count=0;
            foreach(var t in FindTopV19(meadow,x=>x.name.IndexOf("Fence",StringComparison.OrdinalIgnoreCase)>=0 && x.name.IndexOf("PLOT_",StringComparison.Ordinal)<0))
                if(SectBounds(t,out _,true)){HideAllV19(t);count++;}
            return count;
        }

        static List<SectFoot> DeclutterPlotsV19(Transform zone)
        {
            var result=new List<SectFoot>();
            var holder=zone.Find("HabitatPlots_PREVIEW_ONLY");if(holder==null)return result;
            foreach(Transform p in holder)
                if(DioramaPresentationConfig.TryGetPlot(p.name,out var slot))
                {
                    var turned=new DioramaPresentationConfig.PlotSlot(slot.Id,slot.Zone,p.position.x,p.position.y,p.position.z,slot.Size,p.eulerAngles.y);
                    result.Add(new SectFoot(p,p.position,SectHalfPlot(turned)));
                }
            return result;
        }

        static bool InYardV19(Vector3 p,float pad)=>p.x>DragonYardV18.xMin-pad && p.x<DragonYardV18.xMax+pad &&
            p.z>DragonYardV18.yMin-pad && p.z<DragonYardV18.yMax+pad;

        static float RimDistanceV19(List<Vector3> rim,Vector3 p)
        {
            float best=float.PositiveInfinity;var q=new Vector2(p.x,p.z);
            for(int i=0;i<rim.Count;i++)
            {
                var a=new Vector2(rim[i].x,rim[i].z);var b=new Vector2(rim[(i+1)%rim.Count].x,rim[(i+1)%rim.Count].z);
                var ab=b-a;float t=ab.sqrMagnitude<1e-6f?0:Mathf.Clamp01(Vector2.Dot(q-a,ab)/ab.sqrMagnitude);
                best=Mathf.Min(best,(a+ab*t-q).magnitude);
            }
            return best;
        }

        static int DeclutterClumpsV19(Transform meadow,Cap main)
        {
            List<Vector3> rim;
            try{rim=SectRim(main);}catch(System.IO.InvalidDataException){return 0;}
            Bounds water=default;
            bool pond=SectBounds(meadow.Find("Landmarks/LM_LotusPond/WaterBasin"),out water);
            var clumps=FindTopV19(meadow,t=>t.name.StartsWith(Models[2],StringComparison.Ordinal))
                .Select(t=>SectBounds(t,out var b,true)?(t,b):(t:(Transform)null,b:default(Bounds))).Where(x=>x.t!=null)
                .Select(x=>(x.t,c:x.b.center,rim:RimDistanceV19(rim,x.b.center),
                    pond:pond?Mathf.Max(Mathf.Abs(x.b.center.x-water.center.x)-water.extents.x,Mathf.Abs(x.b.center.z-water.center.z)-water.extents.z):float.PositiveInfinity))
                .OrderBy(x=>Mathf.Min(x.rim,x.pond)).ToList();
            var kept=new List<Vector3>();int hidden=0;
            foreach(var x in clumps)
            {
                bool keep=!InYardV19(x.c,.5f) && (x.rim<2.6f || x.pond<1.6f) &&
                    !kept.Any(k=>Vector3.ProjectOnPlane(k-x.c,Vector3.up).magnitude<3.0f);
                if(keep){kept.Add(x.c);continue;}
                HideAllV19(x.t);hidden++;
            }
            return hidden;
        }

        static int DeclutterTreesV19(Transform meadow,List<SectFoot> plots)
        {
            int hidden=0;
            var cherry=meadow.Find(CherryMarkerV8);
            foreach(var t in FindTopV19(meadow,PlanTreeV18))
            {
                // The cherry is a planned landmark (v18), not loose dressing.
                if(t.name.StartsWith(CherryIdV8,StringComparison.Ordinal) || (cherry!=null && t.IsChildOf(cherry)) ||
                   !SectBounds(t,out var b,true))continue;
                var trunk=t.position;
                bool onPlot=plots.Any(f=>f.Contains(trunk,1.0f) || f.Intersects(b.center,b.extents*.8f,-f.Half.x*.5f));
                if(!onPlot && !InYardV19(trunk,.4f))continue;
                HideAllV19(t);hidden++;
            }
            return hidden;
        }

        static bool DeclutterGateV19(Transform ruins)
        {
            var gate=ruins!=null?SectVisual(ruins,"LM_RuinedGates"):null;
            if(gate==null || !SectBounds(gate,out var b,true))return false;
            var foot=new Vector3(b.center.x,b.min.y,b.center.z);
            PlanCarryV18(gate,foot,foot,.75f,true);
            SectBounds(gate,out var after,true);
            SectMove(gate,foot-new Vector3(after.center.x,after.min.y,after.center.z));
            return true;
        }

        static int DeclutterPadChunksV19(Transform zone)
        {
            var holder=zone!=null?zone.Find("HabitatPlots_PREVIEW_ONLY"):null;if(holder==null)return 0;
            var pads=DeclutterPlotsV19(zone);
            if(pads.Count==0)return 0;
            int hidden=0;
            foreach(var t in FindTopV19(zone,x=>x.name.StartsWith(Models[0],StringComparison.Ordinal) || x.name.StartsWith(Models[1],StringComparison.Ordinal)))
            {
                if(t.IsChildOf(holder) || !SectBounds(t,out var b,true) || b.size.x>10f || b.size.z>10f)continue;
                // A chunk that rises through the pad: it starts below the pad top and ends well above it.
                bool through=pads.Any(f=>b.min.y<f.Center.y+.1f && b.max.y>f.Center.y+.35f &&
                    f.Intersects(b.center,b.extents*.75f,-.3f));
                if(!through)continue;
                HideAllV19(t);hidden++;
            }
            return hidden;
        }
    }
}
