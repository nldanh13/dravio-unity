using System;
using System.Collections.Generic;

namespace Dravio
{
    /// <summary>Which world presentation is on screen. Exactly one at a time (WorldDiorama README contract).</summary>
    public enum WorldPresentationMode { Legacy2D=0, Diorama3D=1 }

    /// <summary>Auto follows the main camera: perspective =&gt; Diorama3D, orthographic =&gt; Legacy2D.</summary>
    public enum WorldPresentationPreference { Auto=0, ForceLegacy2D=1, ForceDiorama3D=2 }

    /// <summary>
    /// Integration contract between the new 3D diorama and the existing presentation scripts
    /// (<see cref="RealmVista"/>, <see cref="HabitatPlots"/>, <see cref="IslandCamera"/>).
    /// Pure data/policy: no UnityEngine, no Domain change, and the orthographic gameplay path stays the default.
    /// </summary>
    public static class DioramaPresentationConfig
    {
        /// <summary>Diorama plot slot (Phase1Layout.json "plots"): centre, square side and yaw.</summary>
        public readonly struct PlotSlot
        {
            public readonly string Id;
            public readonly int Zone;
            public readonly DioramaPoint Centre;
            public readonly float Size,Yaw;
            public PlotSlot(string id,int zone,float x,float y,float z,float size,float yaw)
            {Id=id;Zone=zone;Centre=new DioramaPoint(x,y,z);Size=size;Yaw=yaw;}
        }

        public static WorldPresentationPreference Preference=WorldPresentationPreference.Auto;

        public static WorldPresentationMode Resolve(WorldPresentationPreference preference,bool cameraIsPerspective)=>preference switch
        {
            WorldPresentationPreference.ForceLegacy2D=>WorldPresentationMode.Legacy2D,
            WorldPresentationPreference.ForceDiorama3D=>WorldPresentationMode.Diorama3D,
            _=>cameraIsPerspective?WorldPresentationMode.Diorama3D:WorldPresentationMode.Legacy2D,
        };

        public static WorldPresentationMode Resolve(bool cameraIsPerspective)=>Resolve(Preference,cameraIsPerspective);

        /// <summary>RealmVista horizon band and painted landmark sprites belong to the 2D presentation only.</summary>
        public static bool ShowRealmVista(WorldPresentationMode mode)=>mode==WorldPresentationMode.Legacy2D;

        /// <summary>2D-only plot extras (estuary water, sky-gate clouds, flat decorations) are real 3D models in the diorama.</summary>
        public static bool DrawLegacyPlotExtras(WorldPresentationMode mode)=>mode==WorldPresentationMode.Legacy2D;

        /// <summary>IslandCamera drives the orthographic SanctuaryCameraFit in 2D and the anchor rig in 3D.</summary>
        public static bool UseAnchorCamera(WorldPresentationMode mode)=>mode==WorldPresentationMode.Diorama3D;

        /// <summary>Diorama zone index used by Phase1Layout.json for a sanctuary zone id.</summary>
        public static int ZoneIndex(string zoneId)=>zoneId switch
        {
            "origin"=>1,
            "ocean"=>2,
            "sky"=>3,
            "ruins"=>4,
            _=>0,
        };

        /// <summary>Camera anchor that frames a sanctuary zone; unknown zones fall back to the overview.</summary>
        public static DioramaAnchor AnchorForZone(string zoneId)=>zoneId switch
        {
            "origin"=>DioramaAnchor.Meadow,
            "ocean"=>DioramaAnchor.AquaticAbyss,
            "sky"=>DioramaAnchor.SkyAstral,
            "ruins"=>DioramaAnchor.RuinedPlateau,
            _=>DioramaAnchor.Overview,
        };

        public static readonly IReadOnlyList<PlotSlot> Plots=new[]
        {
            new PlotSlot("PLOT_M01",1,-14f,1f,.5f,6.5f,12f),
            new PlotSlot("PLOT_M02",1,-19.5f,1.8f,7f,6f,18f),
            new PlotSlot("PLOT_M03",1,20.5f,.2f,-3f,6.5f,-10f),
            new PlotSlot("PLOT_M04",1,13.5f,.2f,1f,6f,-8f),
            new PlotSlot("PLOT_A01",2,-21.5f,-3f,-7.5f,6f,20f),
            new PlotSlot("PLOT_A02",2,-29.5f,-7.8f,-11.5f,6.5f,15f),
            new PlotSlot("PLOT_A03",2,-36.5f,-9.2f,-16.5f,6f,22f),
            new PlotSlot("PLOT_A04",2,-22.5f,-15.2f,-21.5f,6.5f,-12f),
            new PlotSlot("PLOT_S01",3,19f,11.7f,20f,6.5f,-25f),
            new PlotSlot("PLOT_S02",3,27.5f,16.8f,27.5f,6f,-20f),
            new PlotSlot("PLOT_S03",3,36.5f,16.8f,29f,6f,-15f),
            new PlotSlot("PLOT_S04",3,46.5f,24.6f,36.5f,6.5f,-30f),
        };

        /// <summary>
        /// Sanctuary microhabitat id (SanctuaryLocationData) -&gt; diorama plot slot. Each habitat gets its own slot in
        /// its own zone; spare slots stay free for later habitats.
        /// </summary>
        public static readonly IReadOnlyDictionary<string,string> HabitatPlot=new Dictionary<string,string>(StringComparer.Ordinal)
        {
            ["origin_meadow"]="PLOT_M01",
            ["origin_pondbank"]="PLOT_M04",
            ["origin_warm_rocks"]="PLOT_M03",
            ["ocean_estuary"]="PLOT_A01",
            ["ocean_reef"]="PLOT_A02",
            ["ocean_cool_pool"]="PLOT_A03",
            ["sky_low_island"]="PLOT_S01",
        };

        public static bool TryGetPlot(string plotId,out PlotSlot slot)
        {
            foreach(var p in Plots)if(p.Id==plotId){slot=p;return true;}
            slot=default;return false;
        }

        public static bool TryGetHabitatSlot(string habitatId,out PlotSlot slot)
        {
            slot=default;
            return habitatId!=null && HabitatPlot.TryGetValue(habitatId,out var id) && TryGetPlot(id,out slot);
        }

        /// <summary>Square outline (x,z pairs, CCW seen from above) of a plot slot, inset by <paramref name="inset"/>.</summary>
        /// <summary>Decoration a habitat plot can hold (same table as the 2D plots), or null.</summary>
        public static string DecorationFor(string habitatId)=>habitatId switch
        {
            "ocean_estuary"=>"crystal_pond",
            "ocean_reef"=>"ancient_gate",
            "ocean_cool_pool"=>"glow_mushroom",
            "sky_low_island"=>"sky_lantern",
            _=>null
        };

        /// <summary>True when the plot's decoration is already built, so it is not "empty" for the build-mode glow.</summary>
        public static bool PlotHasDecoration(string habitatId,System.Collections.Generic.ICollection<string> activeDecorations)
        {
            var d=DecorationFor(habitatId);
            return d!=null && activeDecorations!=null && activeDecorations.Contains(d);
        }

        public static float[] Outline(PlotSlot slot,float inset=0f)
        {
            float h=Math.Max(.1f,slot.Size*.5f-inset);
            double a=slot.Yaw*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
            var corners=new[]{(-h,-h),(h,-h),(h,h),(-h,h)};
            var xz=new float[8];
            for(int i=0;i<4;i++)
            {
                var (u,v)=corners[i];
                // Unity yaw rotates +Z toward +X: x' = u cos + v sin, z' = -u sin + v cos.
                xz[2*i]=(float)(slot.Centre.X+u*c+v*s);
                xz[2*i+1]=(float)(slot.Centre.Z-u*s+v*c);
            }
            return xz;
        }

        /// <summary>Plot look in the diorama: antique-gold rim, element tint pulled toward parchment, grey when locked.</summary>
        public static void PlotColours(string element,bool unlocked,out DravioPalette.Rgb border,out DravioPalette.Rgb fill,out float borderAlpha,out float fillAlpha)
        {
            if(!unlocked){border=DravioPalette.Slate;fill=DravioPalette.ParchmentShadow;borderAlpha=.6f;fillAlpha=0f;return;}
            border=DravioPalette.Gold;fill=DravioPalette.ElementTint(element);borderAlpha=1f;fillAlpha=.22f;
        }
    }
}
