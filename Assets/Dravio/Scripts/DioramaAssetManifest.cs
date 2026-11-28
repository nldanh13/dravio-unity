using System;
using System.Collections.Generic;

namespace Dravio
{
    public enum DioramaAssetKind { Landmark=0, Prop=1, Plot=2, Dragon=3 }

    /// <summary>One image-to-3D model from ArtSource/Reference_ImageTo3D/ASSET_MANIFEST.txt.</summary>
    public sealed class DioramaAssetSpec
    {
        public string Name,Folder;
        /// <summary>Footprint in metres: width (X), height (Y), depth (Z). Dragons: X = body length.</summary>
        public float SizeX,SizeY,SizeZ;
        public int TrisMin,TrisMax;
        public bool Rigged;
        public DioramaAssetKind Kind=>Name.StartsWith("SK_",StringComparison.Ordinal)?DioramaAssetKind.Dragon:
            Name.StartsWith("PF_",StringComparison.Ordinal)?DioramaAssetKind.Plot:
            Name.StartsWith("LM_",StringComparison.Ordinal)?DioramaAssetKind.Landmark:DioramaAssetKind.Prop;
        /// <summary>Static props are scaled to their manifest height; dragons to their body length (longest horizontal side).</summary>
        public bool ScaleByLength=>Kind==DioramaAssetKind.Dragon;
        public float TargetMetres=>ScaleByLength?SizeX:SizeY;
        /// <summary>Gets a LODGroup (LOD1 45% beyond 55 m): trees, rock/gate landmarks and large buildings.</summary>
        public bool WantsLod=>Kind==DioramaAssetKind.Landmark || Name.StartsWith("SM_Tree_",StringComparison.Ordinal) || Name=="SM_StoneBridge_Arch";
        /// <summary>Small props that should not cast shadows (spec: flowers, lotus pads, small coral, foam).</summary>
        public bool CastsShadow=>!(Name=="SM_Coral_Cluster" || Name=="SM_GlowMushroom_Cluster" || Kind==DioramaAssetKind.Plot);
    }

    /// <summary>
    /// The 20 reference models (ASSET_MANIFEST.txt) and the import rules of Docs/DRAVIO_IMAGE_TO_3D_IMPORT_PIPELINE.md.
    /// Pure data so the integration tests can check it against the manifest file.
    /// </summary>
    public static class DioramaAssetManifest
    {
        public const string ImportRoot="Assets/Dravio/Art/DioramaAssets";
        public const string NormalizedFolder=ImportRoot+"/Prefabs_Normalized";
        public static readonly string[] Folders={"01_Zone1_Meadow","02_Zone2_AquaticAbyss","03_Zone3_SkyAstral","04_Zone4_RuinedPlateau","05_Dragons_Hero"};
        /// <summary>Suffix of an optional lower-poly model for LOD1 (e.g. LM_SanctuaryCottage_LOD1.fbx, about 45% of the tris).</summary>
        public const string Lod1Suffix="_LOD1";

        static DioramaAssetSpec A(string folder,string name,float x,float y,float z,int min,int max,bool rig=false)=>
            new DioramaAssetSpec{Folder=folder,Name=name,SizeX=x,SizeY=y,SizeZ=z,TrisMin=min,TrisMax=max,Rigged=rig};

        public static readonly IReadOnlyList<DioramaAssetSpec> All=new[]
        {
            A("01_Zone1_Meadow","LM_SanctuaryCottage",9.5f,6.5f,7.5f,3000,4500),
            A("01_Zone1_Meadow","LM_GreenhouseTower",7f,10.5f,7f,3000,4500),
            A("01_Zone1_Meadow","LM_SunArchway",7.5f,8f,2.5f,1800,3500),
            A("01_Zone1_Meadow","LM_DragonNest",4.5f,1.4f,4.5f,800,1500),
            A("01_Zone1_Meadow","SM_Tree_CherryBlossom",10.5f,9.5f,10f,1800,3500),
            A("01_Zone1_Meadow","SM_Tree_Meadow_A",6f,8f,6f,1800,3500),
            A("01_Zone1_Meadow","SM_Prop_MarketStall",4f,3.5f,4f,800,1500),
            A("01_Zone1_Meadow","SM_Prop_PondPierPavilion",6f,4f,5f,1800,2500),
            A("01_Zone1_Meadow","PF_HabitatPlot_Meadow",6.5f,.6f,6.5f,800,1500),
            A("02_Zone2_AquaticAbyss","LM_MangroveDock",6.5f,4.5f,6.5f,1800,3500),
            A("02_Zone2_AquaticAbyss","SM_Coral_Cluster",2.5f,2.2f,2.5f,800,1500),
            A("02_Zone2_AquaticAbyss","LM_CrystalShrine",8f,7.5f,8f,1800,3500),
            A("02_Zone2_AquaticAbyss","SM_GlowMushroom_Cluster",2f,2f,2f,800,1500),
            A("03_Zone3_SkyAstral","SM_Prop_WindmillSail",3.5f,6.5f,3.5f,1500,2500),
            A("03_Zone3_SkyAstral","SM_StoneBridge_Arch",8f,3f,3.5f,1500,2500),
            A("03_Zone3_SkyAstral","LM_AstralPortal",13f,11f,13f,3000,4500),
            A("04_Zone4_RuinedPlateau","LM_RuinedGates",10f,7.5f,10f,1800,3500),
            A("05_Dragons_Hero","SK_Emberling_Red",5.5f,0f,0f,5000,8500,true),
            A("05_Dragons_Hero","SK_Dragon_AzureBaby",2.2f,0f,0f,4500,6500,true),
            A("05_Dragons_Hero","SK_Dragon_WaterAbyss",4f,0f,0f,5000,7500,true),
        };

        public static bool TryGet(string assetName,out DioramaAssetSpec spec)
        {
            if(assetName!=null && assetName.EndsWith(Lod1Suffix,StringComparison.Ordinal))assetName=assetName.Substring(0,assetName.Length-Lod1Suffix.Length);
            foreach(var s in All)if(string.Equals(s.Name,assetName,StringComparison.Ordinal)){spec=s;return true;}
            spec=null;return false;
        }

        /// <summary>Uniform scale that brings a model of the given measured size (metres) to the manifest size.</summary>
        public static float ScaleFor(DioramaAssetSpec spec,float measuredX,float measuredY,float measuredZ)
        {
            float measured=spec.ScaleByLength?Math.Max(measuredX,measuredZ):measuredY;
            return measured>1e-4f?spec.TargetMetres/measured:1f;
        }

        /// <summary>"ok", "over" or "under" against the manifest triangle budget (20% headroom over the max).</summary>
        public static string TriangleVerdict(DioramaAssetSpec spec,int tris)=>tris>spec.TrisMax*1.2f?"over":tris<spec.TrisMin*.5f?"under":"ok";
    }
}
