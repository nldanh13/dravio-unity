using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio
{
    // Only the migrated 3D scene uses these real-world positions. The authored legacy layout,
    // domain plot IDs, saved habitat assignments and 2D presentation are unchanged.
    public static class SectCompoundScene
    {
        public const string Marker="SectCompoundLayout_v12";
        public const string FusionMarker="TerrainFusion_v14";
        public const string ReadabilityMarker="WorldReadability_v15";
        public const string LivingCourtMarker="LivingCourt_v16";
        public static readonly string[] Zones={"03_Zone1_OriginMeadow","04_Zone2_AquaticAbyss","05_Zone3_SkyAstral","06_Zone4_RuinedPlateau"};
        public static Transform Root(Scene scene,string name)=>scene.IsValid() && scene.isLoaded?
            scene.GetRootGameObjects().FirstOrDefault(g=>g.name==name)?.transform:null;
        public static bool IsApplied(Scene scene)=>Root(scene,Zones[0])?.Find(Marker)!=null;

        public static bool TryGetHabitatSlot(string habitatId,out DioramaPresentationConfig.PlotSlot slot)
        {
            if(!DioramaPresentationConfig.TryGetHabitatSlot(habitatId,out slot))return false;
            var cam=Camera.main;
            if(cam==null || cam.orthographic || !IsApplied(cam.gameObject.scene))return true;
            var zone=Root(cam.gameObject.scene,Zones[slot.Zone-1]);
            var plot=zone?.Find("HabitatPlots_PREVIEW_ONLY/"+slot.Id);
            if(plot==null)return false;
            var p=plot.position;
            slot=new DioramaPresentationConfig.PlotSlot(slot.Id,slot.Zone,p.x,p.y,p.z,slot.Size,plot.eulerAngles.y);
            return true;
        }

        public static bool TryFrame(Camera cam,DioramaAnchor anchor,DioramaStageLimits limits,SanctuaryStage stage,
            out DioramaPoint target,out float distance,out float fov,out float pitch)
        {
            target=default;distance=0;fov=34;pitch=anchor==DioramaAnchor.Overview?26f:DioramaCameraMath.Pitch;
            if(cam==null || cam.orthographic || !IsApplied(cam.gameObject.scene))return false;
            // Keep the introductory dragon/egg close-up until the whole Meadow has opened.
            if(anchor==DioramaAnchor.Meadow && stage<SanctuaryStage.Act1A_MeadowCompanion)return false;
            string[][] names={
                new[]{"Main_Plateau"},
                new[]{"Coastal_Terrace","Reef_Terrace","Crystal_Abyss"},
                new[]{"Windmill_Island","Twin_Island_Left","Twin_Island_Right","Astral_Island"},
                new[]{"Ruined_Plateau"}};
            bool fusion=Root(cam.gameObject.scene,Zones[0])?.Find(FusionMarker)!=null;
            bool tight=anchor==DioramaAnchor.Overview && fusion;
            bool readable=Root(cam.gameObject.scene,Zones[0])?.Find(ReadabilityMarker)!=null;
            if(readable && anchor!=DioramaAnchor.Overview)
                pitch=anchor==DioramaAnchor.AquaticAbyss?38f:36f;
            bool tropical=Root(cam.gameObject.scene,Zones[0])?.Find("OriginTropicalReference_v21")!=null;
            if(tropical && anchor==DioramaAnchor.Meadow)pitch=44f;
            var points=new List<Vector3>();
            void Add(Bounds b)
            {
                if(b.size.sqrMagnitude<.001f)return;
                var lo=b.min;var hi=b.max;
                for(int i=0;i<8;i++)points.Add(new Vector3((i&1)==0?lo.x:hi.x,(i&2)==0?lo.y:hi.y,(i&4)==0?lo.z:hi.z));
            }
            void Renderers(Transform t,bool visible)
            {
                if(t==null)return;
                foreach(var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if(r is LineRenderer || r is ParticleSystemRenderer || (visible && (!r.enabled || !r.gameObject.activeInHierarchy)))continue;
                    // World AABB corners include empty air around sloped tiers. For the new
                    // Overview use readable terrain vertices, or transformed local bounds for imported art.
                    if(tight && r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh!=null)
                    {
                        var mesh=filter.sharedMesh;
                        if(mesh.isReadable && mesh.vertexCount<=25000)
                        {
                            foreach(var v in mesh.vertices)points.Add(filter.transform.TransformPoint(v));
                        }
                        else
                        {
                            var b=mesh.bounds;var lo=b.min;var hi=b.max;
                            for(int i=0;i<8;i++)points.Add(filter.transform.TransformPoint(new Vector3(
                                (i&1)==0?lo.x:hi.x,(i&2)==0?lo.y:hi.y,(i&4)==0?lo.z:hi.z)));
                        }
                    }
                    else Add(r.bounds);
                }
            }
            for(int z=0;z<Zones.Length;z++)
            {
                if(anchor!=DioramaAnchor.Overview && (int)anchor!=z+1)continue;
                var zone=Root(cam.gameObject.scene,Zones[z]);if(zone==null)continue;
                int count=names[z].Length;
                if(anchor!=DioramaAnchor.Overview && z==1)
                    count=stage>=SanctuaryStage.Act3_AbyssCrystal?3:stage>=SanctuaryStage.Act2B_CoralReef?2:1;
                if(anchor!=DioramaAnchor.Overview && z==2)
                    count=stage>=SanctuaryStage.Act5_AstralPortal?4:stage>=SanctuaryStage.Act4B_TwinSkyIslands?3:1;
                var caps=names[z].Select(n=>zone.Find(n)).Where(t=>t!=null).ToArray();
                foreach(var cap in caps.Take(count))
                {
                    Renderers(cap,false);
                    Renderers(zone.Find("TerrainBeautySeams_v5/V5_Closed_"+cap.name),true);
                }
                foreach(Transform t in zone)
                {
                    if(!t.name.StartsWith("LM_",StringComparison.Ordinal) && !t.name.StartsWith("SM_Tree",StringComparison.Ordinal)
                        && !t.name.StartsWith("SM_Prop",StringComparison.Ordinal) && t.name!="CherrySourceGLB_v8")continue;
                    if(count<caps.Length)
                    {
                        var nearest=caps.OrderBy(c=>(c.position-t.position).sqrMagnitude).FirstOrDefault();
                        if(!caps.Take(count).Contains(nearest))continue;
                    }
                    Renderers(t,true);
                }
                if(z==0)
                {
                    foreach(Transform t in zone)if(t.name.StartsWith("PLOT_M",StringComparison.Ordinal))Renderers(t,false);
                    Renderers(zone.Find("HabitatPlots_PREVIEW_ONLY"),true);
                    var coast=zone.Find("OriginTropicalReference_v21");
                    if(coast!=null)foreach(Transform child in coast)
                        if(child.name!="LagoonAndFoam")Renderers(child,true);
                }
                if(tight || (readable && anchor==DioramaAnchor.Meadow))
                {
                    // Include the new visible rock spines, connected stairs and dressing, not
                    // the transparent seam clouds or hidden obsolete geometry.
                    var added=zone.Find(FusionMarker);
                    if(added!=null)foreach(Transform child in added)
                        if(child.name!="RuinsSeamMist" && child.name!="LotusFlow")Renderers(child,true);
                    if(tight)Renderers(zone.Find(ReadabilityMarker),true);
                    if(z==0)
                    {
                        var v12=zone.Find(Marker);
                        if(v12!=null)foreach(Transform child in v12)
                            if(child.name.StartsWith("SM_Tree",StringComparison.Ordinal))Renderers(child,true);
                    }
                }
            }
            if(points.Count==0)return false;
            var rot=Quaternion.Euler(pitch,DioramaCameraMath.Yaw,0);
            var right=rot*Vector3.right;var up=rot*Vector3.up;var forward=rot*Vector3.forward;
            Vector3 center=Vector3.zero;
            foreach(var axis in new[]{right,up,forward})
                center+=axis*((points.Min(v=>Vector3.Dot(v,axis))+points.Max(v=>Vector3.Dot(v,axis)))*.5f);
            // A small downward target bias raises the compound within the image.
            // Fit again after bias, so no gate or plateau can be cropped merely to hit a zoom percentage.
            if(tight)center-=up*.55f;
            // In play, preserve more free viewport for the resource and action HUD.
            // Photo and Zen keep the scenic overview rather than forcing the steeper local pitch.
            target=limits.Clamp(new DioramaPoint(center.x,center.y,center.z));
            float aspect=Mathf.Max(.1f,cam.aspect);
            fov=anchor==DioramaAnchor.Overview?34f:28f;
            float w=tight?.89f:anchor==DioramaAnchor.Overview?.88f:.84f,h=tight?.84f:anchor==DioramaAnchor.Overview?.80f:.72f;
            var corners=points.Select(v=>new DioramaPoint(v.x,v.y,v.z)).ToArray();
            distance=DioramaCameraMath.FitScenePoints(corners,target,aspect,pitch,fov,w,h);
            if(distance>limits.ClampDistance(distance,anchor)+.01f && fov<34f)
            {fov=34f;distance=DioramaCameraMath.FitScenePoints(corners,target,aspect,pitch,fov,w,h);}
            return true;
        }
    }
}
