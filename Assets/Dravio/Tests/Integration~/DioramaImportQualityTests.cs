using System;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class DioramaImportQualityTests
    {
        // Lines of ArtSource/Reference_ImageTo3D/ASSET_MANIFEST.txt (the 20 reference models).
        static readonly string[] ManifestLines=
        {
            "- 01_Zone1_Meadow/LM_SanctuaryCottage.jpg  -->  9.5x6.5x7.5m | ~4,000 tris",
            "- 01_Zone1_Meadow/LM_GreenhouseTower.jpg  -->  7.0x10.5x7.0m | ~4,500 tris",
            "- 01_Zone1_Meadow/LM_SunArchway.jpg  -->  7.5x8.0x2.5m | ~2,500 tris",
            "- 01_Zone1_Meadow/LM_DragonNest.jpg  -->  4.5x1.4x4.5m | ~1,500 tris",
            "- 01_Zone1_Meadow/SM_Tree_CherryBlossom.jpg  -->  10.5x9.5x10.0m | ~3,500 tris",
            "- 01_Zone1_Meadow/SM_Tree_Meadow_A.jpg  -->  6.0x8.0x6.0m | ~2,800 tris",
            "- 01_Zone1_Meadow/SM_Prop_MarketStall.jpg  -->  4.0x3.5x4.0m | ~1,500 tris",
            "- 01_Zone1_Meadow/SM_Prop_PondPierPavilion.jpg  -->  6.0x4.0x5.0m | ~2,000 tris",
            "- 01_Zone1_Meadow/PF_HabitatPlot_Meadow.jpg  -->  6.5x0.6x6.5m | ~800 tris",
            "- 02_Zone2_AquaticAbyss/LM_MangroveDock.jpg  -->  6.5x4.5x6.5m | ~2,800 tris",
            "- 02_Zone2_AquaticAbyss/SM_Coral_Cluster.jpg  -->  2.5x2.2x2.5m | ~1,200 tris",
            "- 02_Zone2_AquaticAbyss/LM_CrystalShrine.jpg  -->  8.0x7.5x8.0m | ~2,500 tris",
            "- 02_Zone2_AquaticAbyss/SM_GlowMushroom_Cluster.jpg  -->  2.0x2.0x2.0m | ~1,000 tris",
            "- 03_Zone3_SkyAstral/SM_Prop_WindmillSail.jpg  -->  3.5x6.5x3.5m | ~1,800 tris",
            "- 03_Zone3_SkyAstral/SM_StoneBridge_Arch.jpg  -->  8.0x3.0x3.5m | ~1,800 tris",
            "- 03_Zone3_SkyAstral/LM_AstralPortal.jpg  -->  13.0x11.0x13.0m | ~4,000 tris",
            "- 04_Zone4_RuinedPlateau/LM_RuinedGates.jpg  -->  10.0x7.5x10.0m | ~2,800 tris",
            "- 05_Dragons_Hero/SK_Emberling_Red.jpg  -->  5.5m length | ~6,000-8,500 tris (Rigged)",
            "- 05_Dragons_Hero/SK_Dragon_AzureBaby.jpg  -->  2.2m length | ~4,500-6,500 tris (Rigged)",
            "- 05_Dragons_Hero/SK_Dragon_WaterAbyss.jpg  -->  4.0m length | ~5,500-7,500 tris (Rigged)",
        };

        static readonly Regex Line=new Regex(@"^- (?<folder>[^/]+)/(?<name>[A-Za-z_]+)\.jpg\s+-->\s+(?:(?<x>[\d.]+)x(?<y>[\d.]+)x(?<z>[\d.]+)m|(?<len>[\d.]+)m length) \| ~(?<t1>[\d,]+)(?:-(?<t2>[\d,]+))? tris");

        static float F(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
        static int I(string s)=>int.Parse(s.Replace(",",""),CultureInfo.InvariantCulture);

        [Test]
        public void ManifestMatchesTheReferenceFile()
        {
            Assert.That(DioramaAssetManifest.All.Count,Is.EqualTo(ManifestLines.Length));
            foreach(var l in ManifestLines)
            {
                var m=Line.Match(l);
                Assert.That(m.Success,Is.True,l);
                string name=m.Groups["name"].Value;
                Assert.That(DioramaAssetManifest.TryGet(name,out var s),Is.True,name);
                Assert.That(s.Folder,Is.EqualTo(m.Groups["folder"].Value),name);
                if(m.Groups["len"].Success)
                {
                    Assert.That(s.Kind,Is.EqualTo(DioramaAssetKind.Dragon),name);
                    Assert.That(s.TargetMetres,Is.EqualTo(F(m.Groups["len"].Value)).Within(1e-4),name);
                    Assert.That(s.Rigged,Is.True,name);
                }
                else
                {
                    Assert.That(s.SizeX,Is.EqualTo(F(m.Groups["x"].Value)).Within(1e-4),name);
                    Assert.That(s.SizeY,Is.EqualTo(F(m.Groups["y"].Value)).Within(1e-4),name);
                    Assert.That(s.SizeZ,Is.EqualTo(F(m.Groups["z"].Value)).Within(1e-4),name);
                    Assert.That(s.TargetMetres,Is.EqualTo(s.SizeY),name);
                }
                int t1=I(m.Groups["t1"].Value);
                int t2=m.Groups["t2"].Success?I(m.Groups["t2"].Value):t1;
                Assert.That(t1,Is.InRange(s.TrisMin,s.TrisMax),name);
                Assert.That(t2,Is.InRange(s.TrisMin,s.TrisMax),name);
            }
        }

        [Test]
        public void NamesAreUniqueAndLod1SuffixResolves()
        {
            Assert.That(DioramaAssetManifest.All,Has.Count.EqualTo(20));
            CollectionAssert.AllItemsAreUnique(Array.ConvertAll(System.Linq.Enumerable.ToArray(DioramaAssetManifest.All),s=>s.Name));
            Assert.That(DioramaAssetManifest.TryGet("LM_SunArchway_LOD1",out var s),Is.True);
            Assert.That(s.Name,Is.EqualTo("LM_SunArchway"));
            Assert.That(DioramaAssetManifest.TryGet("LM_Unknown",out _),Is.False);
            foreach(var a in DioramaAssetManifest.All)Assert.That(DioramaAssetManifest.Folders,Does.Contain(a.Folder));
        }

        [Test]
        public void ScaleUsesHeightForPropsAndLengthForDragons()
        {
            DioramaAssetManifest.TryGet("LM_SunArchway",out var arch);
            Assert.That(DioramaAssetManifest.ScaleFor(arch,1f,2f,1f),Is.EqualTo(4f).Within(1e-5)); // 8 m tall from 2 m
            DioramaAssetManifest.TryGet("SK_Emberling_Red",out var ember);
            Assert.That(DioramaAssetManifest.ScaleFor(ember,1f,3f,2.75f),Is.EqualTo(2f).Within(1e-5)); // 5.5 m long from 2.75 m
            Assert.That(DioramaAssetManifest.ScaleFor(arch,1f,0f,1f),Is.EqualTo(1f));
        }

        [Test]
        public void LodShadowAndTriangleRules()
        {
            DioramaAssetManifest.TryGet("SM_Tree_CherryBlossom",out var tree);
            DioramaAssetManifest.TryGet("SM_Prop_MarketStall",out var stall);
            DioramaAssetManifest.TryGet("SM_Coral_Cluster",out var coral);
            DioramaAssetManifest.TryGet("PF_HabitatPlot_Meadow",out var plot);
            DioramaAssetManifest.TryGet("LM_AstralPortal",out var portal);
            Assert.That(tree.WantsLod && portal.WantsLod,Is.True);
            Assert.That(stall.WantsLod || coral.WantsLod,Is.False);
            Assert.That(coral.CastsShadow || plot.CastsShadow,Is.False);
            Assert.That(tree.CastsShadow && stall.CastsShadow,Is.True);
            Assert.That(DioramaAssetManifest.TriangleVerdict(stall,1200),Is.EqualTo("ok"));
            Assert.That(DioramaAssetManifest.TriangleVerdict(stall,1801),Is.EqualTo("over"));
            Assert.That(DioramaAssetManifest.TriangleVerdict(stall,399),Is.EqualTo("under"));
        }

        [Test]
        public void TierTableMatchesSpec()
        {
            var l=DravioQualityTiers.Low;var m=DravioQualityTiers.Medium;var h=DravioQualityTiers.High;
            Assert.That(new[]{l.RenderScale,m.RenderScale,h.RenderScale},Is.EqualTo(new[]{.85f,1f,1f}));
            Assert.That(new[]{l.Msaa,m.Msaa,h.Msaa},Is.EqualTo(new[]{1,2,4}));
            Assert.That(new[]{l.ShadowResolution,m.ShadowResolution,h.ShadowResolution},Is.EqualTo(new[]{1024,2048,4096}));
            Assert.That(new[]{l.ShadowDistance,m.ShadowDistance,h.ShadowDistance},Is.EqualTo(new[]{85f,120f,150f}));
            Assert.That(new[]{l.Density,m.Density,h.Density},Is.EqualTo(new[]{.5f,.75f,1f}));
            Assert.That(new[]{l.TargetFps,m.TargetFps,h.TargetFps},Is.EqualTo(new[]{30,60,60}));
            Assert.That(new[]{l.MaxBatches,m.MaxBatches,h.MaxBatches},Is.EqualTo(new[]{100,130,150}));
            Assert.That(h.BloomHighQuality && !m.BloomHighQuality && !l.BloomHighQuality,Is.True);
            Assert.That(DravioQualityTiers.Of(DravioQualityTier.Low).Tier,Is.EqualTo(DravioQualityTier.Low));
            Assert.That(DravioQualityTiers.AssetName(DravioQualityTier.Medium),Is.EqualTo("URP_Dravio_Medium"));
        }

        [Test]
        public void KeepSpreadsEvenly()
        {
            Assert.That(DravioQualityTiers.Keep(0,.5f),Is.EqualTo(0));
            Assert.That(DravioQualityTiers.Keep(1,0f),Is.EqualTo(1));
            Assert.That(DravioQualityTiers.Keep(10,.5f),Is.EqualTo(5));
            Assert.That(DravioQualityTiers.Keep(10,.75f),Is.EqualTo(8));
            foreach(var n in new[]{1,3,7,10,24})
                foreach(var d in new[]{.5f,.75f,1f})
                {
                    int kept=0;
                    for(int i=0;i<n;i++)if(DravioQualityTiers.KeepIndex(i,n,d))kept++;
                    Assert.That(kept,Is.EqualTo(DravioQualityTiers.Keep(n,d)),$"n={n} d={d}");
                }
        }

        [Test]
        public void Lod1SwitchesAt55Metres()
        {
            float h=DravioQualityTiers.Lod1Threshold(8f);
            Assert.That(h,Is.EqualTo(DravioQualityTiers.ScreenRelativeHeight(8f,55f,DioramaCameraMath.Fov)).Within(1e-6));
            Assert.That(DravioQualityTiers.ScreenRelativeHeight(8f,40f,28f),Is.GreaterThan(h)); // closer = bigger on screen = LOD0
            Assert.That(DravioQualityTiers.ScreenRelativeHeight(8f,70f,28f),Is.LessThan(h));
            Assert.That(h,Is.GreaterThan(DravioQualityTiers.CullThreshold));
            Assert.That(DravioQualityTiers.ScreenRelativeHeight(1f,0f,28f),Is.EqualTo(1f));
        }
    }
}
