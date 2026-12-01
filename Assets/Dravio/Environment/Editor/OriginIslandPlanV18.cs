using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EnvironmentArt.EditorTools
{
    /// <summary>
    /// Origin island plan v18 (Docs/ORIGIN_ISLAND_PLAN_V18.md). Replaces the v12 "compact meadow" step inside
    /// ApplySectCompoundV12: the main plateau keeps its size, every building is scaled to 0.7 of its authored size and
    /// moved to a fixed spot around the rim, the four meadow plots are squared up (yaw 0) on their own spots, and the
    /// central dragon court (OriginSanctuaryLocations.json flatRectXZ, where dragons spawn and wander) is kept as an
    /// open lawn. Small loose props left in the court or under a new footprint are hidden, never deleted.
    /// The lotus pond, its waterfall chain and the court gameplay data stay where they are.
    /// </summary>
    public static partial class TerrainBeautyPass
    {
        const float PlanScaleV18=.70f,PlanCherryScaleV18=.55f;

        /// <summary>Dragon court = flatRectXZ of Environment/Data/OriginSanctuaryLocations.json (x -8.6..8.6, z -7..7.4).</summary>
        static readonly Rect DragonYardV18=Rect.MinMaxRect(-8.6f,-7f,8.6f,7.4f);

        /// <summary>Plot centres (x,z). M04 is the pondbank habitat, so it sits beside the lotus pond.</summary>
        static readonly (string id,Vector2 xz)[] PlanPlotsV18={
            ("PLOT_M01",new Vector2(-15f,-.75f)),("PLOT_M02",new Vector2(-6.5f,12f)),
            ("PLOT_M03",new Vector2(5.75f,12.5f)),("PLOT_M04",new Vector2(15f,.25f))};

        /// <summary>Building footprint centres (x,z) after the 0.7 scale. Measured offline against the Main_Plateau cap.</summary>
        static readonly (string id,string anchor,string light,Vector2 xz)[] PlanBuildingsV18={
            ("LM_SanctuaryCottage","LM_SanctuaryCottage","Light_Cottage",new Vector2(14.75f,7f)),
            ("LM_GreenhouseTower","LM_GreenhouseTower","Light_Greenhouse",new Vector2(-16f,5.75f)),
            ("LM_DragonNest","LM_DragonNest","",new Vector2(-13f,-7f)),
            (CherryIdV8,"LM_CherryBlossom","",new Vector2(-13f,11f)),
            ("LM_SunArchway","LM_SunArchway","Light_SunArch",new Vector2(-3f,-11f)),
            ("SM_Prop_MarketStall","SM_Prop_MarketStall","",new Vector2(0f,13f))};

        /// <summary>The Astral portal towered over the 0.7 buildings and one pillar hung past its island: scale it to 0.7 about its base.</summary>
        static void PlanSkyPortalV18(Transform sky)
        {
            var portal=SectVisual(sky,"LM_AstralPortal");
            if(portal==null || !SectBounds(portal,out var b,true)){Debug.LogWarning("[Dravio v18] Astral portal not found; size unchanged.");return;}
            var foot=new Vector3(b.center.x,b.min.y,b.center.z);
            PlanCarryV18(portal,foot,foot,PlanScaleV18,true);
            SectBounds(portal,out var after,true);
            SectMove(portal,foot-new Vector3(after.center.x,after.min.y,after.center.z));
        }

        /// <summary>The ruins gate is a landmark like the meadow buildings: scale it to 0.7 about its base.</summary>
        static void PlanRuinsGateV18(Transform ruins)
        {
            var gate=SectVisual(ruins,"LM_RuinedGates");
            if(gate==null || !SectBounds(gate,out var b,true)){Debug.LogWarning("[Dravio v18] Ruins gate not found; size unchanged.");return;}
            var foot=new Vector3(b.center.x,b.min.y,b.center.z);
            PlanCarryV18(gate,foot,foot,PlanScaleV18,true);
            SectBounds(gate,out var after,true);
            SectMove(gate,foot-new Vector3(after.center.x,after.min.y,after.center.z));
        }

        /// <summary>
        /// Aquatic and sky tiers: a landmark or prop standing on a plot (the windmill covered a corner of PLOT_S01) is slid
        /// across its own tier until it clears every plot of the zone by 0.5 m. Kept where it is when no spot within 8 m
        /// stays on a tier at the same height.
        /// </summary>
        static int PlanClearTierPlotsV18(Transform zone,string[] tierNames)
        {
            var caps=tierNames.Select(n=>zone.Find(n)).Where(t=>t!=null && t.GetComponent<MeshFilter>()!=null).Select(t=>new Cap(t)).ToArray();
            var plots=new List<SectFoot>();
            var holder=zone.Find("HabitatPlots_PREVIEW_ONLY");
            if(holder==null || caps.Length==0)return 0;
            foreach(Transform p in holder)
                if(DioramaPresentationConfig.TryGetPlot(p.name,out var slot))
                {
                    var rotated=new DioramaPresentationConfig.PlotSlot(slot.Id,slot.Zone,p.position.x,p.position.y,p.position.z,slot.Size,p.eulerAngles.y);
                    plots.Add(new SectFoot(p,p.position,SectHalfPlot(rotated)));
                }
            var items=zone.Cast<Transform>().Concat(zone.Find("Landmarks")?.Cast<Transform>()??Enumerable.Empty<Transform>())
                .Where(t=>(t.name.StartsWith("LM_",StringComparison.Ordinal) || t.name.StartsWith("SM_Prop_",StringComparison.Ordinal)) &&
                    t.name.IndexOf("PLOT_",StringComparison.Ordinal)<0).ToArray();
            int moved=0;
            foreach(var t in items)
            {
                if(!SectBounds(t,out var b,true) || b.size.x>12f || b.size.z>12f)continue;
                var half=new Vector3(b.extents.x*.8f,0,b.extents.z*.8f);
                var hit=plots.FirstOrDefault(f=>f.Intersects(b.center,half,.5f));
                if(hit==null)continue;
                var dir=Vector3.ProjectOnPlane(b.center-hit.Center,Vector3.up);
                if(dir.sqrMagnitude<.01f)dir=Vector3.right;dir.Normalize();
                bool done=false;
                for(float d=.5f;d<=8f && !done;d+=.5f)
                for(int a=0;a<7 && !done;a++)
                {
                    var turn=Quaternion.Euler(0,(a%2==0?1:-1)*((a+1)/2)*25f,0);
                    var c=b.center+turn*dir*d;
                    if(plots.Any(f=>f.Intersects(c,half,.5f)))continue;
                    float best=float.NaN;
                    foreach(var cap in caps)
                        if(cap.Height(new Vector2(c.x,c.z),out float h) && Mathf.Abs(h-b.min.y)<.8f){best=h;break;}
                    if(float.IsNaN(best))continue;
                    SectMove(t,new Vector3(c.x-b.center.x,best-b.min.y,c.z-b.center.z));
                    moved++;done=true;
                }
                if(!done)Debug.LogWarning("[Dravio v18] "+t.name+" overlaps "+hit.Owner.name+" and no clear spot was found; kept.");
            }
            return moved;
        }

        /// <summary>
        /// The v3 warm-rock backing around the island tops has a white top tint, so its upward-facing rim read as a flat beige
        /// band between the grass and the cliffs. Give the meadow and aquatic shells a moss top like the sculpted cliffs.
        /// </summary>
        static int PlanShellTopV18(Transform[] zones,List<string> created)
        {
            var source=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/M_V3_WarmRock.mat");
            if(source==null)return 0;
            var moss=SectMaterial("ShellMossTopV18",source,created);
            ColorV4(moss,"_TopColor",Hex("#788A51"));SetV4(moss,"_MossCoverage",.12f);EditorUtility.SetDirty(moss);
            int count=0;
            foreach(var zone in zones)
            {
                var art=zone!=null?zone.Find("TerrainBeautyArt_v3"):null;if(art==null)continue;
                foreach(Transform t in art)
                {
                    var r=t.GetComponent<MeshRenderer>();
                    if(r==null || !r.enabled || !t.name.StartsWith("V3_Shell_",StringComparison.Ordinal))continue;
                    var mats=r.sharedMaterials;bool changed=false;
                    for(int i=0;i<mats.Length;i++)if(mats[i]==source){mats[i]=moss;changed=true;}
                    if(changed){AssignV4(r,mats);count++;}
                }
            }
            return count;
        }

        /// <summary>
        /// Aquatic plots that sit wholly on a dry tier top (PLOT_A01 on the sand terrace): the support disc only drew a
        /// curved ledge through the plot. Set the plot on the tier and hide the disc. Water tiers keep their sand islands.
        /// </summary>
        static int PlanFlattenTierPlotsV18(Transform zone,string[] tierNames)
        {
            var caps=tierNames.Select(n=>zone.Find(n)).Where(t=>t!=null && t.GetComponent<MeshFilter>()!=null && t.GetComponent<MeshRenderer>()!=null)
                .Where(t=>{var r=t.GetComponent<MeshRenderer>();var m=r.sharedMaterials.Length>0?r.sharedMaterials[0]:null;
                    return r.enabled && m!=null && m.name.IndexOf("Water",StringComparison.OrdinalIgnoreCase)<0 && m.name.IndexOf("Pool",StringComparison.OrdinalIgnoreCase)<0;})
                .Select(t=>new Cap(t)).ToArray();
            var holder=zone.Find("HabitatPlots_PREVIEW_ONLY");
            if(holder==null || caps.Length==0)return 0;
            int count=0;
            foreach(Transform plot in holder)
            {
                if(!DioramaPresentationConfig.TryGetPlot(plot.name,out var slot))continue;
                var support=zone.Find(plot.name+"_Support");if(support==null)continue;
                float h=slot.Size*.5f*1.42f;var c=plot.position;
                foreach(var cap in caps)
                {
                    var samples=new[]{new Vector2(c.x,c.z),new Vector2(c.x-h,c.z-h),new Vector2(c.x+h,c.z-h),new Vector2(c.x-h,c.z+h),new Vector2(c.x+h,c.z+h)};
                    var heights=new List<float>();
                    foreach(var q in samples)if(cap.Height(q,out float y))heights.Add(y);
                    if(heights.Count<samples.Length || heights.Max()-heights.Min()>.3f)continue;
                    var delta=Vector3.up*(heights[0]+.12f-c.y);
                    var named=zone.GetComponentsInChildren<Transform>(true).Where(x=>x!=plot && !x.IsChildOf(plot) &&
                        x.name.IndexOf(plot.name,StringComparison.Ordinal)>=0).ToArray();
                    var set=new HashSet<Transform>(named);
                    foreach(var t in named)
                    {
                        bool nested=false;for(var p=t.parent;p!=null && p!=zone;p=p.parent)if(set.Contains(p)){nested=true;break;}
                        if(nested)continue;
                        foreach(var r in t.GetComponentsInChildren<Renderer>(true))HideArt(r);
                    }
                    SectMove(plot,delta);count++;
                    break;
                }
            }
            return count;
        }

        /// <summary>Sculpted floating-rock chunks that now stand inside the ruins plaza (they read as placeholders): hide them.</summary>
        static int PlanRuinsChunksV18(Transform ruins)
        {
            var plateau=ruins.Find("Ruined_Plateau");if(plateau==null || plateau.GetComponent<MeshFilter>()==null)return 0;
            var cap=new Cap(plateau);int count=0;
            foreach(var t in ruins.GetComponentsInChildren<Transform>(true))
            {
                if(!t.name.StartsWith(Models[0],StringComparison.Ordinal) || !SectBounds(t,out var b,true))continue;
                if(t.parent!=null && t.parent.name.StartsWith(Models[0],StringComparison.Ordinal))continue;
                if(!cap.Height(new Vector2(b.center.x,b.center.z),out float y) || b.min.y>y+.4f || b.max.y<y-.2f)continue;
                foreach(var r in t.GetComponentsInChildren<Renderer>(true))HideArt(r);
                count++;
            }
            return count;
        }

        /// <summary>
        /// Slides a plot's pad (the gameplay slot, not its support) across its own support top, up to 3 m, until
        /// <paramref name="blocked"/> no longer holds for the pad square. The pad must stay wholly on the support top.
        /// </summary>
        static int PlanSlidePlotsV18(Transform zone,Func<Transform,Vector3,float,Vector3?> blocked)
        {
            var holder=zone.Find("HabitatPlots_PREVIEW_ONLY");if(holder==null)return 0;
            int moved=0;
            foreach(Transform plot in holder)
            {
                var support=zone.Find(plot.name+"_Support");
                if(support==null || support.GetComponent<MeshFilter>()==null || support.GetComponent<MeshRenderer>()==null ||
                   !DioramaPresentationConfig.TryGetPlot(plot.name,out var slot))continue;
                var cap=new Cap(support);
                float half=slot.Size*.5f*(Mathf.Abs(Mathf.Cos(plot.eulerAngles.y*Mathf.Deg2Rad))+Mathf.Abs(Mathf.Sin(plot.eulerAngles.y*Mathf.Deg2Rad)));
                var from=blocked(plot,plot.position,half);if(from==null)continue;
                var dir=Vector3.ProjectOnPlane(plot.position-from.Value,Vector3.up);
                if(dir.sqrMagnitude<.01f)dir=Vector3.ProjectOnPlane(cap.Bounds.center-plot.position,Vector3.up);
                if(dir.sqrMagnitude<.01f)continue;dir.Normalize();
                bool done=false;
                for(float d=.25f;d<=3f && !done;d+=.25f)
                for(int a=0;a<5 && !done;a++)
                {
                    var c=plot.position+Quaternion.Euler(0,(a%2==0?1:-1)*((a+1)/2)*30f,0)*dir*d;
                    bool on=true;float h0=0;
                    foreach(var q in new[]{new Vector2(c.x,c.z),new Vector2(c.x-half,c.z-half),new Vector2(c.x+half,c.z-half),
                        new Vector2(c.x-half,c.z+half),new Vector2(c.x+half,c.z+half)})
                    {
                        if(!cap.Height(q,out float y) || (q.x==c.x && q.y==c.z?false:Mathf.Abs(y-h0)>.3f)){on=false;break;}
                        if(q.x==c.x && q.y==c.z)h0=y;
                    }
                    if(!on || blocked(plot,c,half)!=null)continue;
                    SectMove(plot,new Vector3(c.x-plot.position.x,0,c.z-plot.position.z));
                    moved++;done=true;
                }
                if(!done)Debug.LogWarning("[Dravio v18] "+plot.name+": no clear spot on its support; pad kept.");
            }
            return moved;
        }

        /// <summary>Aquatic pads that touch the cliff of a higher tier (within 0.8 m of its top outline) move away from it.</summary>
        static int PlanAquaticPadsV18(Transform ocean,string[] tierNames)
        {
            var caps=tierNames.Select(n=>ocean.Find(n)).Where(t=>t!=null && t.GetComponent<MeshFilter>()!=null && t.GetComponent<MeshRenderer>()!=null)
                .Select(t=>new Cap(t)).ToArray();
            Vector3? Higher(Transform plot,Vector3 c,float half)
            {
                float r=half+.8f;
                foreach(var cap in caps)
                {
                    if(cap.Vertices[cap.Triangles[0]].y<c.y+.5f)continue;
                    for(int i=0;i<16;i++)
                    {
                        float a=i*Mathf.PI/8;var q=new Vector2(c.x+Mathf.Cos(a)*r,c.z+Mathf.Sin(a)*r);
                        if(cap.Height(q,out _))return new Vector3(q.x,c.y,q.y);
                    }
                }
                return null;
            }
            return PlanSlidePlotsV18(ocean,Higher);
        }

        /// <summary>Sky pads that the v12 stone bridge lands on move back from the bridge.</summary>
        static int PlanSkyPadsV18(Transform sky,Transform group)
        {
            var bridges=group.GetComponentsInChildren<Transform>(true).Where(t=>t.parent==group &&
                t.name.StartsWith("SM_StoneBridge_Arch",StringComparison.Ordinal)).Select(t=>SectBounds(t,out var b,true)?b:(Bounds?)null)
                .Where(b=>b.HasValue).Select(b=>b.Value).ToArray();
            if(bridges.Length==0)return 0;
            Vector3? OnBridge(Transform plot,Vector3 c,float half)
            {
                foreach(var b in bridges)
                    if(Mathf.Abs(c.x-b.center.x)<half+b.extents.x+.3f && Mathf.Abs(c.z-b.center.z)<half+b.extents.z+.3f)return b.center;
                return null;
            }
            return PlanSlidePlotsV18(sky,OnBridge);
        }

        /// <summary>
        /// Sky island tops are their plot supports, whose sides were plain greybox. Wrap each rim with the same sculpted
        /// cliff model the main island uses, tops tucked just under the grass.
        /// </summary>
        static int PlanSkyCliffsV18(Scene scene,Transform sky,Transform group,GameObject cliff,Material rock)
        {
            if(cliff==null || rock==null)return 0;
            int placed=0;
            foreach(Transform t in sky)
            {
                if(!t.name.StartsWith("PLOT_S",StringComparison.Ordinal) || !t.name.EndsWith("_Support",StringComparison.Ordinal) ||
                   t.GetComponent<MeshFilter>()==null || t.GetComponent<MeshRenderer>()==null || !t.GetComponent<MeshRenderer>().enabled)continue;
                var cap=new Cap(t);List<Vector3> rim;
                try{rim=SectRim(cap);}catch(System.IO.InvalidDataException){continue;}
                float top=cap.Vertices[cap.Triangles[0]].y;var centre=cap.Bounds.center;
                var last=new Vector3(float.NaN,0,0);
                for(int i=0;i<rim.Count;i++)
                {
                    var p=rim[i];
                    if(!float.IsNaN(last.x) && Vector3.ProjectOnPlane(p-last,Vector3.up).magnitude<2.4f)continue;
                    var dir=Vector3.ProjectOnPlane(p-centre,Vector3.up);if(dir.sqrMagnitude<.01f)continue;dir.Normalize();
                    var at=new Vector3(p.x,top-.07f,p.z)+dir*.05f;
                    PlaceRockV4(scene,cliff,group,at,new Vector3(3.1f,2.6f+.3f*(placed%3),1.5f),Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg+90f,rock,true);
                    last=p;placed++;
                }
            }
            return placed;
        }

        static SectFoot DragonYardFootV18(Transform owner)=>new SectFoot(owner,
            new Vector3(DragonYardV18.center.x,0,DragonYardV18.center.y),new Vector3(DragonYardV18.width*.5f,0,DragonYardV18.height*.5f));

        /// <summary>Movable pieces of the meadow (same unit rule as SectMoveTiers), minus terrain, plots and landmark proxies.</summary>
        static List<Transform> PlanUnitsV18(Transform meadow)
        {
            var list=new List<Transform>();
            void Visit(Transform t)
            {
                if(t.name=="Main_Plateau" || t.name=="Landmarks" || t.name=="HabitatPlots_PREVIEW_ONLY" ||
                   t.name.IndexOf("PLOT_",StringComparison.Ordinal)>=0)return;
                bool unit=t.GetComponent<Renderer>()!=null || t.GetComponent<Light>()!=null || PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) ||
                    t.name.StartsWith("LM_",StringComparison.Ordinal) || t.name.StartsWith("SM_",StringComparison.Ordinal) ||
                    t.name.StartsWith("SK_",StringComparison.Ordinal);
                if(unit){list.Add(t);return;}
                foreach(Transform c in t)Visit(c);
            }
            foreach(Transform t in meadow)Visit(t);
            return list;
        }

        static bool PlanTreeV18(Transform t)=>t.name.IndexOf("Tree",StringComparison.OrdinalIgnoreCase)>=0 ||
            t.name.StartsWith("ScenicGreen_",StringComparison.Ordinal) || t.name.IndexOf("Canopy",StringComparison.OrdinalIgnoreCase)>=0 ||
            t.name.StartsWith("RimTrunk",StringComparison.Ordinal);

        static bool PlanWaterV18(Transform t)=>t.GetComponentsInChildren<Renderer>(true).Any(r=>r.sharedMaterial!=null && r.sharedMaterial.shader!=null &&
            r.sharedMaterial.shader.name.IndexOf("Water",StringComparison.OrdinalIgnoreCase)>=0);

        /// <summary>World-space scale about a base point: p' = to + (p - from) * k; localScale *= k when scaled.</summary>
        static void PlanCarryV18(Transform t,Vector3 from,Vector3 to,float k,bool scale)
        {
            Undo.RecordObject(t,"Origin island plan v18");
            t.position=to+(t.position-from)*k;
            if(scale)t.localScale*=k;
            if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }

        static int SectPlanMeadowV18(Scene scene,Transform meadow,Cap main)
        {
            int moved=0;
            var basin=meadow.Find("Landmarks/LM_LotusPond/WaterBasin");
            Bounds? lotus=SectBounds(basin,out var lb)?lb:(Bounds?)null;
            bool NearLotus(Vector3 p)=>lotus.HasValue && Mathf.Abs(p.x-lotus.Value.center.x)<lotus.Value.extents.x+1.5f &&
                Mathf.Abs(p.z-lotus.Value.center.z)<lotus.Value.extents.z+1.5f;
            var claimed=new HashSet<Transform>();
            var newFeet=new List<SectFoot>();

            // 1. Plots: same spot rule as the v12 compaction (support + every object named for the plot), then square them up.
            foreach(var (id,xz) in PlanPlotsV18)
            {
                var plot=meadow.Find("HabitatPlots_PREVIEW_ONLY/"+id);
                var support=meadow.Find(id+"_Support");
                if(plot==null || support==null)throw new System.IO.InvalidDataException("Missing plot/support "+id);
                if(!main.Height(xz,out float ground)){Debug.LogWarning("[Dravio v18] "+id+" target is off the plateau; kept.");continue;}
                var target=new Vector3(xz.x,ground+.12f,xz.y);
                float half0=DioramaPresentationConfig.TryGetPlot(id,out var slot0)?slot0.Size*.5f:3.25f;
                var delta=target-plot.position;
                var named=meadow.GetComponentsInChildren<Transform>(true).Where(x=>x!=plot && !x.IsChildOf(plot) &&
                    x.name.IndexOf(id,StringComparison.Ordinal)>=0).ToArray();
                var set=new HashSet<Transform>(named);
                var tops=named.Where(x=>{for(var q=x.parent;q!=null && q!=meadow;q=q.parent)if(set.Contains(q))return false;return true;}).ToList();
                tops.Add(plot);
                float yaw=Mathf.DeltaAngle(0,plot.eulerAngles.y);
                foreach(var t in tops)
                {
                    SectMove(t,delta);
                    if(Mathf.Abs(yaw)<.01f)continue;
                    Undo.RecordObject(t,"Square plot v18");t.RotateAround(target,Vector3.up,-yaw);
                    if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                foreach(var t in tops)claimed.Add(t);
                // The plot now stands on the flat main plateau: its raised support disc (and the shells named for it)
                // only drew seam lines across the lawn. Hide them; the plot pad and its collider stay.
                if(main.Height(new Vector2(target.x-half0,target.z-half0),out _) && main.Height(new Vector2(target.x+half0,target.z+half0),out _) &&
                   main.Height(new Vector2(target.x-half0,target.z+half0),out _) && main.Height(new Vector2(target.x+half0,target.z-half0),out _))
                    foreach(var t in tops)if(t!=plot)foreach(var r in t.GetComponentsInChildren<Renderer>(true))HideArt(r);
                float half=half0;
                newFeet.Add(new SectFoot(plot,target,new Vector3(half,0,half)));
                moved++;
            }

            // 2. Buildings: scale to 0.7 about their base and move to their planned spot. Small pieces that stood on the old
            //    footprint (lanterns, stones, the landmark proxy, the retired FBX cherry) travel and shrink with them.
            var units=PlanUnitsV18(meadow);
            foreach(var item in PlanBuildingsV18)
            {
                var t=SectVisual(meadow,item.id);
                if(t==null){var proxyOnly=meadow.Find("Landmarks/"+item.anchor);if(SectBounds(proxyOnly,out _,true))t=proxyOnly;}
                if(t==null || !SectBounds(t,out var b,true)){Debug.LogWarning("[Dravio v18] Missing "+item.id);continue;}
                if(!main.Height(item.xz,out float ground)){Debug.LogWarning("[Dravio v18] "+item.id+" target is off the plateau; kept.");continue;}
                var from=new Vector3(b.center.x,b.min.y,b.center.z);
                var to=new Vector3(item.xz.x,ground+.03f,item.xz.y);
                var companions=new List<Transform>();
                var proxy=meadow.Find("Landmarks/"+item.anchor);
                if(proxy!=null && proxy!=t && !t.IsChildOf(proxy) && !proxy.IsChildOf(t))companions.Add(proxy);
                if(item.id==CherryIdV8)
                    companions.AddRange(meadow.Cast<Transform>().Where(x=>x!=t && (x.name==CherryIdV8 || x.name.StartsWith(CherryIdV8+" (",StringComparison.Ordinal)) &&
                        Vector3.ProjectOnPlane(x.position-from,Vector3.up).magnitude<7f));
                foreach(var u in units)
                {
                    if(u==t || u.IsChildOf(t) || t.IsChildOf(u) || claimed.Contains(u) || companions.Contains(u) || PlanWaterV18(u))continue;
                    bool seen=SectBounds(u,out var ub,true);
                    var centre=seen?ub.center:u.position;
                    bool small=!seen || (ub.size.x<=b.size.x+1f && ub.size.z<=b.size.z+1f);
                    if(small && !NearLotus(centre) && Mathf.Abs(centre.x-b.center.x)<b.extents.x+.6f && Mathf.Abs(centre.z-b.center.z)<b.extents.z+.6f)companions.Add(u);
                }
                // The cherry canopy is far wider than its trunk: shrink it further so it does not cover the north lawn.
                float k=item.id==CherryIdV8?PlanCherryScaleV18:PlanScaleV18;
                Undo.RecordObject(t,"Origin island plan v18");
                t.localScale*=k;
                SectBounds(t,out var after,true);
                t.position+=to-new Vector3(after.center.x,after.min.y,after.center.z);
                if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                foreach(var c in companions)PlanCarryV18(c,from,to,k,c.GetComponent<Light>()==null);
                if(!string.IsNullOrEmpty(item.light))
                    foreach(var root in scene.GetRootGameObjects())
                    foreach(var l in root.GetComponentsInChildren<Light>(true))
                        if(l.name==item.light && !l.transform.IsChildOf(t) && !companions.Any(x=>l.transform.IsChildOf(x)))PlanCarryV18(l.transform,from,to,k,false);
                claimed.Add(t);foreach(var c in companions)claimed.Add(c);
                SectBounds(t,out after,true);
                newFeet.Add(new SectFoot(t,after.center,new Vector3(after.extents.x,0,after.extents.z)));
                moved++;
            }

            // 3. Keep the dragon court and the new footprints clear: hide small loose props left there.
            var yard=DragonYardFootV18(meadow);int hidden=0;
            foreach(var u in PlanUnitsV18(meadow))
            {
                if(claimed.Contains(u) || u.GetComponent<Light>()!=null || PlanWaterV18(u) || !SectBounds(u,out var ub,true))continue;
                bool fence=u.name.IndexOf("Fence",StringComparison.OrdinalIgnoreCase)>=0;
                bool hanging=(u.name.IndexOf("Pavilion",StringComparison.Ordinal)>=0 || u.name.IndexOf("ShoreDeck",StringComparison.Ordinal)>=0) &&
                    !main.Height(new Vector2(ub.center.x,ub.center.z),out _);
                if(fence || hanging)
                {
                    // Lone fence pieces fenced nothing; the pier pavilion hung over the cliff edge.
                    foreach(var r in u.GetComponentsInChildren<Renderer>(true))HideArt(r);
                    hidden++;continue;
                }
                if(NearLotus(ub.center))continue;
                if(PlanTreeV18(u))
                {
                    // Trees: the trunk sits near the bounds centre; keep whole canopies off the court, plots and buildings.
                    if(ub.size.x>12f || ub.size.z>12f)continue;
                    if(!yard.Contains(ub.center) && !newFeet.Any(f=>f.Contains(ub.center,1.6f)))continue;
                }
                else
                {
                    if(ub.size.x>4f || ub.size.z>4f || ub.size.y>8f)continue;
                    if(!yard.Contains(ub.center) && !newFeet.Any(f=>f.Contains(ub.center,.3f)))continue;
                }
                foreach(var r in u.GetComponentsInChildren<Renderer>(true))HideArt(r);
                hidden++;
            }
            // 4. Trees that stay are scaled with the buildings (about their base) so the 0.7 houses are not dwarfed.
            int trees=0;
            foreach(var u in PlanUnitsV18(meadow))
            {
                if(claimed.Contains(u) || !PlanTreeV18(u) || !SectBounds(u,out var ub,true))continue;
                var foot=new Vector3(ub.center.x,ub.min.y,ub.center.z);
                PlanCarryV18(u,foot,foot,PlanScaleV18,true);trees++;
            }
            Debug.Log($"[Dravio v18] Origin island plan: {moved} plots/buildings placed (buildings x{PlanScaleV18}), {hidden} loose props hidden from the dragon court and footprints, {trees} trees scaled x{PlanScaleV18}.");
            return moved;
        }
    }
}
