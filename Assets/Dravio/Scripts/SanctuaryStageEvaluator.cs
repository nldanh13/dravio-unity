using System;
using System.Collections.Generic;

namespace Dravio
{
    /// <summary>
    /// Visual progression stages from Docs/DRAVIO_PROGRESSION_AND_STORY_SCRIPT.md. Unlocking is prerequisite driven, never
    /// time driven. Presentation layer only: the Domain still decides which worlds are open, and
    /// <see cref="SanctuaryStageEvaluator.ClampToWorld"/> keeps the visuals in line with it.
    /// </summary>
    public enum SanctuaryStage
    {
        Act0_FirstEgg=0, Act0B_FirstHome=1, Act1A_MeadowCompanion=2, Act1B_Greenhouse=3,
        Act2A_CoastalMangrove=4, Act2B_CoralReef=5, Act3_AbyssCrystal=6,
        Act4A_SunGateWindmill=7, Act4B_TwinSkyIslands=8, Act5_AstralPortal=9, Act6_RuinsAndFullView=10,
    }

    /// <summary>Everything the stage chain reads (script section 5.1). Pure data, built from GameState by <see cref="SanctuaryProgressSource"/>.</summary>
    public readonly struct SanctuaryProgressSnapshot
    {
        public readonly int SanctuaryLevel,HatchedDragons,TotalDragons,AdultDragons,UniqueSpeciesCount,WaterDragons,SkyDragons,
            RareOrHybridDragons,AdultElementVariety,FeedActions,ResolvedHealthEvents,BuiltMeadowPlots,BuiltAquaticPlots,BuiltSkyPlots,TotalBuiltPlots;
        public readonly IReadOnlyCollection<string> BuiltPlotIds,CompletedResearchIds,ClearedGateIds;

        public SanctuaryProgressSnapshot(Builder b)
        {
            SanctuaryLevel=b.SanctuaryLevel;HatchedDragons=b.HatchedDragons;TotalDragons=b.TotalDragons;AdultDragons=b.AdultDragons;
            UniqueSpeciesCount=b.UniqueSpeciesCount;WaterDragons=b.WaterDragons;SkyDragons=b.SkyDragons;RareOrHybridDragons=b.RareOrHybridDragons;
            AdultElementVariety=b.AdultElementVariety;FeedActions=b.FeedActions;ResolvedHealthEvents=b.ResolvedHealthEvents;
            var built=new HashSet<string>(b.BuiltPlotIds??Array.Empty<string>(),StringComparer.Ordinal);
            BuiltPlotIds=built;
            CompletedResearchIds=new HashSet<string>(b.CompletedResearchIds??Array.Empty<string>(),StringComparer.Ordinal);
            ClearedGateIds=new HashSet<string>(b.ClearedGateIds??Array.Empty<string>(),StringComparer.Ordinal);
            int m=0,a=0,s=0;
            foreach(var id in built){if(id.StartsWith("PLOT_M",StringComparison.Ordinal))m++;else if(id.StartsWith("PLOT_A",StringComparison.Ordinal))a++;else if(id.StartsWith("PLOT_S",StringComparison.Ordinal))s++;}
            BuiltMeadowPlots=m;BuiltAquaticPlots=a;BuiltSkyPlots=s;TotalBuiltPlots=built.Count;
        }

        public bool HasBuilt(string plotId)=>BuiltPlotIds!=null && ((HashSet<string>)BuiltPlotIds).Contains(plotId);
        public bool HasResearch(string id)=>CompletedResearchIds!=null && ((HashSet<string>)CompletedResearchIds).Contains(id);
        public bool HasClearedGate(string id)=>ClearedGateIds!=null && ((HashSet<string>)ClearedGateIds).Contains(id);

        /// <summary>Mutable input; plot counters are derived from <see cref="BuiltPlotIds"/>.</summary>
        public sealed class Builder
        {
            public int SanctuaryLevel=1,HatchedDragons,TotalDragons,AdultDragons,UniqueSpeciesCount,WaterDragons,SkyDragons,RareOrHybridDragons,
                AdultElementVariety,FeedActions,ResolvedHealthEvents;
            public IEnumerable<string> BuiltPlotIds,CompletedResearchIds,ClearedGateIds;
            public SanctuaryProgressSnapshot Build()=>new SanctuaryProgressSnapshot(this);
        }
    }

    /// <summary>One line of the locked-veil checklist (script section 4): "[✓] Sanctuary level 4 / 4".</summary>
    public readonly struct StageRequirement
    {
        public readonly string Id,LabelVi,LabelEn;
        public readonly int Current,Required;
        public bool Met=>Current>=Required;
        public StageRequirement(string id,string vi,string en,int current,int required){Id=id;LabelVi=vi;LabelEn=en;Current=current;Required=required;}
        public string Label(bool vi)=>vi?LabelVi:LabelEn;
        public override string ToString()=>$"[{(Met?"x":" ")}] {LabelEn} {Current}/{Required}";
    }

    /// <summary>Camera limits for a stage (script section 2 "Camera &amp; Mây" and 5.2).</summary>
    public readonly struct DioramaStageLimits
    {
        public readonly float MinX,MaxX,MinZ,MaxZ,MaxDistance,DefaultDistance;
        readonly float overviewMaxDistance,ruinsMaxDistance;
        public DioramaStageLimits(float minX,float maxX,float minZ,float maxZ,float maxDistance,float defaultDistance,float? overviewMaxDistance=null,float? ruinsMaxDistance=null)
        {MinX=minX;MaxX=maxX;MinZ=minZ;MaxZ=maxZ;MaxDistance=maxDistance;DefaultDistance=defaultDistance;this.overviewMaxDistance=overviewMaxDistance??maxDistance;this.ruinsMaxDistance=ruinsMaxDistance??maxDistance;}
        /// <summary>No stage limits: the section 4 bounds and distances.</summary>
        public static DioramaStageLimits Full=>new DioramaStageLimits(DioramaCameraMath.BoundsMinX,DioramaCameraMath.BoundsMaxX,
            DioramaCameraMath.BoundsMinZ,DioramaCameraMath.BoundsMaxZ,DioramaCameraMath.MaxDistance,DioramaCameraMath.DefaultDistance,DioramaCameraMath.OverviewMaxDistance,DioramaCameraMath.RuinsMaxDistance);
        public DioramaPoint Clamp(DioramaPoint p)=>new DioramaPoint(p.X<MinX?MinX:p.X>MaxX?MaxX:p.X,p.Y,p.Z<MinZ?MinZ:p.Z>MaxZ?MaxZ:p.Z);
        public float ClampDistance(float d,DioramaAnchor anchor=DioramaAnchor.Meadow)
        {
            float cap=anchor==DioramaAnchor.Overview?overviewMaxDistance:anchor==DioramaAnchor.RuinedPlateau?ruinsMaxDistance:MaxDistance;
            float max=Math.Max(cap,DioramaCameraMath.MinDistance);
            return d<DioramaCameraMath.MinDistance?DioramaCameraMath.MinDistance:d>max?max:d;
        }
    }

    public static class SanctuaryStageEvaluator
    {
        public const SanctuaryStage First=SanctuaryStage.Act0_FirstEgg,Last=SanctuaryStage.Act6_RuinsAndFullView;
        public const string ResearchAncientStream="R_ANCIENT_STREAM",ResearchSunGate="R_SUN_GATE",ResearchAstralChart="R_ASTRAL_CHART";
        /// <summary>Seconds of the veil reveal (slide ±8 m + fade, EaseInOutCubic).</summary>
        public const float VeilRevealSeconds=2.2f,VeilSlideMetres=8f;

        public static readonly SanctuaryStage[] All=(SanctuaryStage[])Enum.GetValues(typeof(SanctuaryStage));

        static StageRequirement R(string id,string vi,string en,int cur,int req)=>new StageRequirement(id,vi,en,cur,req);
        static StageRequirement Flag(string id,string vi,string en,bool met)=>new StageRequirement(id,vi,en,met?1:0,1);
        static StageRequirement Level(SanctuaryProgressSnapshot s,int n)=>R("level","Cấp khu bảo tồn","Sanctuary level",s.SanctuaryLevel,n);
        static StageRequirement Built(SanctuaryProgressSnapshot s,string plot)=>Flag("built:"+plot,"Đã xây "+plot,"Built "+plot,s.HasBuilt(plot));
        static StageRequirement Research(SanctuaryProgressSnapshot s,string id,string vi,string en)=>Flag("research:"+id,"Hoàn thành nghiên cứu: "+vi,"Research complete: "+en,s.HasResearch(id));

        /// <summary>Hard prerequisites of one stage (script section 2), in checklist order. Act0 has none.</summary>
        public static IReadOnlyList<StageRequirement> Requirements(SanctuaryStage stage,SanctuaryProgressSnapshot s)
        {
            switch(stage)
            {
                case SanctuaryStage.Act0B_FirstHome: return new[]{
                    R("hatched","Rồng đã nở","Dragons hatched",s.HatchedDragons,1), Built(s,"PLOT_M01"), R("feed","Lần cho ăn","Feeding actions",s.FeedActions,1)};
                case SanctuaryStage.Act1A_MeadowCompanion: return new[]{
                    Level(s,2), R("meadow_plots","Ô Đồng Cỏ đã xây","Meadow plots built",s.BuiltMeadowPlots,2), R("dragons","Số rồng","Dragons",s.TotalDragons,2)};
                case SanctuaryStage.Act1B_Greenhouse: return new[]{
                    Level(s,3), R("adults","Rồng trưởng thành","Adult dragons",s.AdultDragons,2), R("meadow_plots","Ô Đồng Cỏ đã xây","Meadow plots built",s.BuiltMeadowPlots,3)};
                case SanctuaryStage.Act2A_CoastalMangrove: return new[]{
                    Level(s,4), Research(s,ResearchAncientStream,"Dòng Chảy Cổ Đại","Ancient Stream")};
                case SanctuaryStage.Act2B_CoralReef: return new[]{
                    Level(s,5), Built(s,"PLOT_A01"), R("water","Rồng hệ Thủy","Water dragons",s.WaterDragons,1)};
                case SanctuaryStage.Act3_AbyssCrystal: return new[]{
                    Level(s,7), R("aquatic_plots","Ô Thủy đã xây (A01–A03)","Aquatic plots built (A01–A03)",s.BuiltAquaticPlots,3),
                    R("water","Rồng hệ Thủy","Water dragons",s.WaterDragons,2), R("health","Sự kiện sức khỏe đã xử lý","Health events resolved",s.ResolvedHealthEvents,1)};
                case SanctuaryStage.Act4A_SunGateWindmill: return new[]{
                    Level(s,9), Built(s,"PLOT_A04"), R("species","Loài rồng khác nhau","Different species",s.UniqueSpeciesCount,4),
                    Research(s,ResearchSunGate,"Cộng Hưởng Cổng Mặt Trời","Sun Gate Resonance")};
                case SanctuaryStage.Act4B_TwinSkyIslands: return new[]{
                    Level(s,11), Built(s,"PLOT_S01"), R("sky","Rồng hệ Gió","Sky dragons",s.SkyDragons,1)};
                case SanctuaryStage.Act5_AstralPortal: return new[]{
                    Level(s,13), R("sky_plots","Ô Gió đã xây (S01–S03)","Sky plots built (S01–S03)",s.BuiltSkyPlots,3),
                    R("sky","Rồng hệ Gió","Sky dragons",s.SkyDragons,2), R("rare","Rồng Hiếm/Đa nguyên tố","Rare or hybrid dragons",s.RareOrHybridDragons,1),
                    Research(s,ResearchAstralChart,"Bản Đồ Tinh Tú","Astral Chart")};
                case SanctuaryStage.Act6_RuinsAndFullView: return new[]{
                    Level(s,15), R("total_plots","Tổng ô đã xây","Plots built in total",s.TotalBuiltPlots,10),
                    R("adult_elements","Rồng trưởng thành khác nguyên tố","Adult dragons of different elements",s.AdultElementVariety,3)};
                default: return Array.Empty<StageRequirement>();
            }
        }

        /// <summary>Big zone openings wait for the player to press "clear the veil" (script 5.1); the id is saved once pressed.</summary>
        public static bool RequiresGate(SanctuaryStage stage)=>stage==SanctuaryStage.Act2A_CoastalMangrove || stage==SanctuaryStage.Act3_AbyssCrystal
            || stage==SanctuaryStage.Act4A_SunGateWindmill || stage==SanctuaryStage.Act5_AstralPortal || stage==SanctuaryStage.Act6_RuinsAndFullView;
        public static string GateId(SanctuaryStage stage)=>RequiresGate(stage)?"gate_"+stage:null;

        public static bool PrerequisitesMet(SanctuaryStage stage,SanctuaryProgressSnapshot s)
        {
            foreach(var r in Requirements(stage,s))if(!r.Met)return false;
            return true;
        }

        /// <summary>Strict chain from Act0 upward: stops at N-1 as soon as stage N misses a prerequisite or its gate is not cleared.</summary>
        public static SanctuaryStage EvaluateHighestUnlockedStage(SanctuaryProgressSnapshot s)
        {
            var reached=First;
            for(int i=1;i<All.Length;i++)
            {
                var next=All[i];
                if(!PrerequisitesMet(next,s))break;
                if(RequiresGate(next) && !s.HasClearedGate(GateId(next)))break;
                reached=next;
            }
            return reached;
        }

        /// <summary>True when the next stage's prerequisites are met but its gate still waits for the player's tap.</summary>
        public static bool CanUnlockNext(SanctuaryProgressSnapshot s,out SanctuaryStage next)
        {
            var current=EvaluateHighestUnlockedStage(s);
            next=current==Last?Last:current+1;
            return current!=Last && RequiresGate(next) && PrerequisitesMet(next,s);
        }

        /// <summary>
        /// Keeps the visuals in line with the Domain's world unlocks: the ocean is never shown open before the Domain
        /// opened it (stage capped at Act1B) and is always shown once it is (stage at least Act2A); the same for the sky
        /// with Act3 / Act4A. The Domain stays the single source of truth for what the player may enter.
        /// </summary>
        public static SanctuaryStage ClampToWorld(SanctuaryStage stage,bool oceanUnlocked,bool skyUnlocked)
        {
            if(!oceanUnlocked && stage>SanctuaryStage.Act1B_Greenhouse)stage=SanctuaryStage.Act1B_Greenhouse;
            if(!skyUnlocked && stage>SanctuaryStage.Act3_AbyssCrystal)stage=SanctuaryStage.Act3_AbyssCrystal;
            if(oceanUnlocked && stage<SanctuaryStage.Act2A_CoastalMangrove)stage=SanctuaryStage.Act2A_CoastalMangrove;
            if(skyUnlocked && stage<SanctuaryStage.Act4A_SunGateWindmill)stage=SanctuaryStage.Act4A_SunGateWindmill;
            return stage;
        }

        // ---------- What each stage shows ----------

        /// <summary>Camera limits per stage (script section 2). Unlisted values carry over from the previous stage.</summary>
        public static DioramaStageLimits Limits(SanctuaryStage stage)=>stage switch
        {
            SanctuaryStage.Act0_FirstEgg=>new DioramaStageLimits(-10f,10f,-9f,11f,28f,28f),            // Meadow_Intro, pan ±10 m
            SanctuaryStage.Act0B_FirstHome=>new DioramaStageLimits(-14f,14f,-13f,15f,34f,30f),          // ±14 m
            SanctuaryStage.Act1A_MeadowCompanion=>new DioramaStageLimits(-18f,18f,-17f,19f,38f,36f),    // whole main island ±18 m
            SanctuaryStage.Act1B_Greenhouse=>new DioramaStageLimits(-18f,18f,-17f,19f,38f,36f),
            SanctuaryStage.Act2A_CoastalMangrove=>new DioramaStageLimits(-28f,18f,-17f,19f,44f,40f),
            SanctuaryStage.Act2B_CoralReef=>new DioramaStageLimits(-36f,18f,-20f,19f,48f,42f),
            SanctuaryStage.Act3_AbyssCrystal=>new DioramaStageLimits(-36f,18f,-26f,19f,52f,46f),
            SanctuaryStage.Act4A_SunGateWindmill=>new DioramaStageLimits(-36f,28f,-26f,24f,56f,50f),
            SanctuaryStage.Act4B_TwinSkyIslands=>new DioramaStageLimits(-36f,38f,-26f,32f,60f,54f),
            SanctuaryStage.Act5_AstralPortal=>new DioramaStageLimits(-36f,44f,-26f,36f,64f,58f),
            _=>new DioramaStageLimits(-38f,44f,-26f,36f,70f,64f,DioramaCameraMath.OverviewMaxDistance,DioramaCameraMath.RuinsMaxDistance),                                       // full Overview
        };

        /// <summary>Camera anchors the player may jump to at a stage. Overview opens last (Act6).</summary>
        public static bool AnchorUnlocked(DioramaAnchor anchor,SanctuaryStage stage)=>anchor switch
        {
            DioramaAnchor.Meadow=>true,
            DioramaAnchor.AquaticAbyss=>stage>=SanctuaryStage.Act2A_CoastalMangrove,
            DioramaAnchor.SkyAstral=>stage>=SanctuaryStage.Act4A_SunGateWindmill,
            _=>stage>=SanctuaryStage.Act6_RuinsAndFullView,
        };

        /// <summary>Habitat plots open (buildable) at a stage. A03 opens with Act2B once A02 is built.</summary>
        public static IReadOnlyList<string> OpenPlots(SanctuaryStage stage,SanctuaryProgressSnapshot s)
        {
            var list=new List<string>{"PLOT_M01"};
            if(stage>=SanctuaryStage.Act0B_FirstHome)list.Add("PLOT_M02");
            if(stage>=SanctuaryStage.Act1A_MeadowCompanion)list.Add("PLOT_M03");
            if(stage>=SanctuaryStage.Act1B_Greenhouse)list.Add("PLOT_M04");
            if(stage>=SanctuaryStage.Act2A_CoastalMangrove)list.Add("PLOT_A01");
            if(stage>=SanctuaryStage.Act2B_CoralReef){list.Add("PLOT_A02");if(s.HasBuilt("PLOT_A02") || stage>=SanctuaryStage.Act3_AbyssCrystal)list.Add("PLOT_A03");}
            if(stage>=SanctuaryStage.Act3_AbyssCrystal)list.Add("PLOT_A04");
            if(stage>=SanctuaryStage.Act4A_SunGateWindmill)list.Add("PLOT_S01");
            if(stage>=SanctuaryStage.Act4B_TwinSkyIslands){list.Add("PLOT_S02");list.Add("PLOT_S03");}
            if(stage>=SanctuaryStage.Act5_AstralPortal)list.Add("PLOT_S04");
            return list;
        }

        public static readonly string[] Veils={"Veil_Zone2_Upper","Veil_Zone2_Abyss","Veil_Zone3_Sky","Veil_Zone4_Ruins"};

        /// <summary>How much of a veil still covers its zone: 1 = closed, 0 = cleared (script section 2, "Camera &amp; Mây").</summary>
        public static float VeilCoverage(string veilId,SanctuaryStage stage)=>veilId switch
        {
            "Veil_Zone2_Upper"=>stage>=SanctuaryStage.Act2A_CoastalMangrove?0f:stage>=SanctuaryStage.Act1B_Greenhouse?.7f:1f, // thins 30% at Act1B
            "Veil_Zone2_Abyss"=>stage>=SanctuaryStage.Act3_AbyssCrystal?0f:1f,
            "Veil_Zone3_Sky"=>stage>=SanctuaryStage.Act4B_TwinSkyIslands?0f:stage>=SanctuaryStage.Act4A_SunGateWindmill?.5f:1f, // lower half first
            "Veil_Zone4_Ruins"=>stage>=SanctuaryStage.Act6_RuinsAndFullView?0f:1f,
            _=>1f,
        };

        /// <summary>Skybox astral night mask (_AstralMask) per stage.</summary>
        public static float AstralMask(SanctuaryStage stage)=>stage>=SanctuaryStage.Act5_AstralPortal?1f:stage>=SanctuaryStage.Act4B_TwinSkyIslands?.35f:stage>=SanctuaryStage.Act4A_SunGateWindmill?.15f:0f;

        /// <summary>Veil id that the next stage's gate clears (the cloud the "clear the veil" button sits on), or null.</summary>
        public static string VeilOfGate(SanctuaryStage stage)=>stage switch
        {
            SanctuaryStage.Act2A_CoastalMangrove=>"Veil_Zone2_Upper",
            SanctuaryStage.Act3_AbyssCrystal=>"Veil_Zone2_Abyss",
            SanctuaryStage.Act4A_SunGateWindmill=>"Veil_Zone3_Sky",
            SanctuaryStage.Act5_AstralPortal=>"Veil_Zone3_Sky",
            SanctuaryStage.Act6_RuinsAndFullView=>"Veil_Zone4_Ruins",
            _=>null,
        };

        public static float EaseInOutCubic(float t)
        {
            t=t<0?0:t>1?1:t;
            return t<.5f?4f*t*t*t:1f-(float)Math.Pow(-2f*t+2f,3)/2f;
        }

        /// <summary>Veil reveal at time t (seconds): slide distance outward (0..8 m) and alpha multiplier (1..0).</summary>
        public static void VeilReveal(float seconds,out float slide,out float alpha)
        {
            float e=EaseInOutCubic(seconds/VeilRevealSeconds);
            slide=VeilSlideMetres*e;alpha=1f-e;
        }

        public static string NameVi(SanctuaryStage s)=>s switch
        {
            SanctuaryStage.Act0_FirstEgg=>"Quả trứng đầu tiên",SanctuaryStage.Act0B_FirstHome=>"Mái nhà đầu tiên",
            SanctuaryStage.Act1A_MeadowCompanion=>"Bạn đồng hành Đồng Cỏ",SanctuaryStage.Act1B_Greenhouse=>"Nhà kính",
            SanctuaryStage.Act2A_CoastalMangrove=>"Bờ Cát & Rừng Đước",SanctuaryStage.Act2B_CoralReef=>"Đầm San Hô",
            SanctuaryStage.Act3_AbyssCrystal=>"Vực Sâu Pha Lê",SanctuaryStage.Act4A_SunGateWindmill=>"Cổng Mặt Trời & Đảo Cối Xay",
            SanctuaryStage.Act4B_TwinSkyIslands=>"Cụm Đảo Đôi",SanctuaryStage.Act5_AstralPortal=>"Cổng Tinh Tú",
            _=>"Cao Nguyên Phế Tích & Toàn cảnh",
        };
    }

    /// <summary>
    /// The stage the diorama shows right now. <see cref="SanctuaryStageDirector"/> sets <see cref="Current"/> from the
    /// session; the Editor menu Dravio &gt; Công cụ &gt; Visual Stage sets <see cref="DebugOverride"/>. With neither (preview scenes)
    /// it shows everything (Act6), so existing scenes look unchanged.
    /// </summary>
    public static class SanctuaryVisualStage
    {
        static SanctuaryStage current=SanctuaryStageEvaluator.Last;
        static SanctuaryStage? debugOverride;
        public static event Action<SanctuaryStage> Changed;

        public static SanctuaryStage Current
        {
            get=>current;
            set{var before=Effective;current=value;if(Effective!=before)Changed?.Invoke(Effective);}
        }
        public static SanctuaryStage? DebugOverride
        {
            get=>debugOverride;
            set{var before=Effective;debugOverride=value;if(Effective!=before)Changed?.Invoke(Effective);}
        }
        public static SanctuaryStage Effective=>debugOverride??current;

        /// <summary>
        /// Gates the player has cleared ("Khơi thông / Vén mây"). Session only for now: the save has no field for it and
        /// this PR does not touch Domain or Persistence (see the PR notes).
        /// </summary>
        public static readonly HashSet<string> ClearedGates=new HashSet<string>(StringComparer.Ordinal);
    }
}
