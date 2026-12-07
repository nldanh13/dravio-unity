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
            var ocean=SectCompoundScene.Root(scene,SectCompoundScene.Zones[1]);
            var discs=new List<string>();
            int supports=DeclutterMeadowPlotsV19(meadow,main,discs);
            int coastal=DeclutterCoastalPlotV19(ocean,discs);
            int raised=DeclutterSunkPadsV19(ocean);
            bool dock=DeclutterDockBaseV19(ocean);
            Group(meadow,DeclutterMarkerV19);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Dravio v19] Island declutter: {paths} stone paths, {fences} fences, {clumps} rock clumps, {trees} trees hidden; "+
                $"ruins gate {(gate?"scaled to 0.75":"not found")}; {chunks} rock chunks through plot pads hidden; "+
                $"{supports} meadow plot discs, {coastal} sand-terrace discs hidden, {raised} sunken pads raised, mangrove base {(dock?"sunk":"not found")}.");
            if(discs.Count>0)Debug.Log("[Dravio v19] Plot discs hidden: "+string.Join(", ",discs));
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

        /// <summary>
        /// A visible disc or ring around a plot (its old raised support, a shell or lip named for it, or any flat piece of
        /// about the plot's size centred on it): hide it, so the pad lies on the lawn with only its own frame.
        /// </summary>
        static bool PlotDiscV19(Transform zone,Transform holder,Transform plot,DioramaPresentationConfig.PlotSlot slot,float ground,
            Func<Transform,bool> keep,float maxRatio,List<string> log)
        {
            bool any=false;
            foreach(var t in FindTopV19(zone,x=>x!=plot && !x.IsChildOf(plot) && x.name.IndexOf(plot.name,StringComparison.Ordinal)>=0))
                if(SectBounds(t,out _,true)){HideAllV19(t);log.Add(t.name);any=true;}
            foreach(var r in zone.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!r.enabled || !r.gameObject.activeInHierarchy || r.transform.IsChildOf(holder) || keep(r.transform))continue;
                var b=r.bounds;float size=Mathf.Max(b.size.x,b.size.z);
                if(Vector2.Distance(new Vector2(b.center.x,b.center.z),new Vector2(plot.position.x,plot.position.z))>2.5f ||
                   size<slot.Size*.9f || size>slot.Size*maxRatio || b.size.y>6f || b.max.y<ground-.3f || b.max.y>ground+.6f)continue;
                HideArt(r);log.Add(r.name);any=true;
            }
            return any;
        }

        static bool KeepMeadowV19(Transform t)
        {
            for(var p=t;p!=null;p=p.parent)
            {
                string n=p.name;
                if(n=="Main_Plateau" || n=="Landmarks" || n.StartsWith("LM_",StringComparison.Ordinal) || n.StartsWith("SM_",StringComparison.Ordinal) ||
                   n.StartsWith("Diorama_",StringComparison.Ordinal) || PlanTreeV18(p) || n.IndexOf("Water",StringComparison.OrdinalIgnoreCase)>=0)return true;
            }
            return false;
        }

        static int DeclutterMeadowPlotsV19(Transform meadow,Cap main,List<string> log)
        {
            var holder=meadow.Find("HabitatPlots_PREVIEW_ONLY");if(holder==null)return 0;
            int count=0;
            foreach(Transform plot in holder)
            {
                if(!DioramaPresentationConfig.TryGetPlot(plot.name,out var slot))continue;
                var c=plot.position;float h=slot.Size*.5f;
                if(!main.Height(new Vector2(c.x,c.z),out float ground))continue;
                // Only where the whole pad is on the plateau: there the lawn carries it.
                if(!main.Height(new Vector2(c.x-h,c.z-h),out _) || !main.Height(new Vector2(c.x+h,c.z-h),out _) ||
                   !main.Height(new Vector2(c.x-h,c.z+h),out _) || !main.Height(new Vector2(c.x+h,c.z+h),out _))continue;
                if(PlotDiscV19(meadow,holder,plot,slot,ground,KeepMeadowV19,2.6f,log))count++;
                SectMove(plot,Vector3.up*(ground+.12f-c.y));
            }
            foreach(var t in FindTopV19(meadow,x=>x.name=="GroundedPlotShoulders"))HideAllV19(t);
            return count;
        }

        /// <summary>The plot on the dry upper sand terrace keeps a raised sand disc under it: hide it and set the pad on the terrace.</summary>
        static int DeclutterCoastalPlotV19(Transform ocean,List<string> log)
        {
            var holder=ocean!=null?ocean.Find("HabitatPlots_PREVIEW_ONLY"):null;
            var terrace=ocean!=null?ocean.Find("Coastal_Terrace"):null;
            if(holder==null || terrace==null || terrace.GetComponent<MeshFilter>()==null)return 0;
            var cap=new Cap(terrace);int count=0;
            string[] tiers={"Coastal_Terrace","Reef_Terrace","Crystal_Abyss"};
            bool Keep(Transform t)
            {
                for(var p=t;p!=null && p!=ocean;p=p.parent)
                {
                    string n=p.name;
                    if(tiers.Any(x=>n.IndexOf(x,StringComparison.Ordinal)>=0) || n=="Landmarks" || n.StartsWith("LM_",StringComparison.Ordinal) ||
                       n.StartsWith("SM_",StringComparison.Ordinal) || n.IndexOf("Water",StringComparison.OrdinalIgnoreCase)>=0 ||
                       n.IndexOf("Cascade",StringComparison.OrdinalIgnoreCase)>=0 || n.IndexOf("Shoulder",StringComparison.OrdinalIgnoreCase)>=0)return true;
                }
                return false;
            }
            foreach(Transform plot in holder)
            {
                if(!DioramaPresentationConfig.TryGetPlot(plot.name,out var slot))continue;
                var c=plot.position;float h=slot.Size*.5f;
                var samples=new[]{new Vector2(c.x,c.z),new Vector2(c.x-h,c.z-h),new Vector2(c.x+h,c.z-h),new Vector2(c.x-h,c.z+h),new Vector2(c.x+h,c.z+h)};
                var heights=new List<float>();
                foreach(var q in samples)if(cap.Height(q,out float y))heights.Add(y);
                if(heights.Count<samples.Length || heights.Max()-heights.Min()>.3f)continue;
                if(PlotDiscV19(ocean,holder,plot,slot,heights[0],Keep,1.9f,log))count++;
                SectMove(plot,Vector3.up*(heights[0]+.12f-c.y));
            }
            return count;
        }

        /// <summary>
        /// A plot pad that lies under a water surface read as a ghost square in the pool: lift the pad and everything named
        /// for it (its sand island) until the pad sits 0.18 m above the water.
        /// </summary>
        static int DeclutterSunkPadsV19(Transform ocean)
        {
            var holder=ocean!=null?ocean.Find("HabitatPlots_PREVIEW_ONLY"):null;if(holder==null)return 0;
            var water=ocean.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled && r.gameObject.activeInHierarchy &&
                r.sharedMaterial!=null && r.sharedMaterial.shader!=null &&
                r.sharedMaterial.shader.name.IndexOf("Water",StringComparison.OrdinalIgnoreCase)>=0 &&
                r.sharedMaterial.shader.name.IndexOf("Waterfall",StringComparison.OrdinalIgnoreCase)<0 && r.bounds.size.y<1.5f).ToArray();
            int count=0;
            foreach(Transform plot in holder)
            {
                var c=plot.position;float top=float.NegativeInfinity;
                foreach(var r in water)
                {
                    var b=r.bounds;
                    if(c.x>b.min.x && c.x<b.max.x && c.z>b.min.z && c.z<b.max.z && b.max.y>c.y+.05f && b.max.y<c.y+1.0f)top=Mathf.Max(top,b.max.y);
                }
                if(float.IsNegativeInfinity(top))continue;
                var delta=Vector3.up*(top+.18f-c.y);
                foreach(var t in FindTopV19(ocean,x=>x!=plot && !x.IsChildOf(plot) && x.name.IndexOf(plot.name,StringComparison.Ordinal)>=0))SectMove(t,delta);
                SectMove(plot,delta);count++;
            }
            return count;
        }

        /// <summary>The mangrove dock model stands on a flat hexagon of baked ground (its lowest ~7%): sink that plate into the sand.</summary>
        static bool DeclutterDockBaseV19(Transform ocean)
        {
            var dock=ocean!=null?SectVisual(ocean,"LM_MangroveDock"):null;
            if(dock==null){var proxy=ocean?.Find("Landmarks/LM_MangroveDock");if(SectBounds(proxy,out _,true))dock=proxy;}
            if(dock==null || !SectBounds(dock,out var b,true) || b.size.y<1f)return false;
            SectMove(dock,Vector3.down*(b.size.y*.08f));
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
