using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Wave 2 of the UI/UX spec: locked-veil checklist (3.5) and dragon passport (3.4 level 2).</summary>
    public sealed class ModalPolicyTests
    {
        const long T0=1_793_520_000_000;
        static GameState Fresh()=>InitialStateFactory.Create("modal",T0,Rng.Create(9));

        [Test]
        public void Sanctuary_level_now_comes_from_the_player_level()
        {
            var s=Fresh();
            Assert.That(SanctuaryProgressSource.FromState(s).SanctuaryLevel,Is.EqualTo(1));
            s.PlayerProgress.TotalXp=PlayerLevels.TotalXpForLevel(4);
            Assert.That(SanctuaryProgressSource.FromState(s).SanctuaryLevel,Is.EqualTo(4));
            Assert.That(SanctuaryProgressSource.Untracked,Does.Not.Contain("SanctuaryLevel"));
        }

        [Test]
        public void Veil_card_lists_the_next_stage_with_numbers_and_go_tos()
        {
            var b=new SanctuaryProgressSnapshot.Builder{SanctuaryLevel=3,TotalDragons=1};
            var card=VeilChecklistPolicy.For(b.Build(),SanctuaryStage.Act1B_Greenhouse,"Veil_Zone2_Upper",true);
            Assert.That(card.Stage,Is.EqualTo(SanctuaryStage.Act2A_CoastalMangrove));
            Assert.That(card.Title,Is.EqualTo("Bờ Cát & Rừng Đước"));
            Assert.That(card.Rows.Select(r=>r.Text),Is.EqualTo(new[]{"[ ] Cấp khu bảo tồn: 3 / 4","[ ] Hoàn thành nghiên cứu: Dòng Chảy Cổ Đại"}));
            Assert.That(card.Rows.Select(r=>r.GoTo),Is.EqualTo(new[]{ChecklistGoTo.Guide,ChecklistGoTo.Research}));
            Assert.That((card.Footer,card.FooterText),Is.EqualTo((VeilChecklistPolicy.Footer.Locked,"Hoàn thành các điều kiện trên để khai mở")));
            Assert.That(card.Note,Is.Null);
            Assert.That(VeilChecklistPolicy.ZoneOf(card.Stage),Is.EqualTo("ocean"));
        }

        [Test]
        public void Veil_card_turns_gold_when_ready_and_notes_a_later_veil()
        {
            var ready=new SanctuaryProgressSnapshot.Builder{SanctuaryLevel=4,CompletedResearchIds=new[]{SanctuaryStageEvaluator.ResearchAncientStream}}.Build();
            var card=VeilChecklistPolicy.For(ready,SanctuaryStage.Act1B_Greenhouse,"Veil_Zone2_Upper",false);
            Assert.That(card.Rows.All(r=>r.Met && r.GoTo==ChecklistGoTo.None),Is.True);
            Assert.That((card.Footer,card.FooterText),Is.EqualTo((VeilChecklistPolicy.Footer.Ready,"Clear the clouds & open the realm")));
            var later=VeilChecklistPolicy.For(ready,SanctuaryStage.Act1B_Greenhouse,"Veil_Zone4_Ruins",true);
            Assert.That(later.Note,Does.Contain("Cao Nguyên Phế Tích"));
            var self=VeilChecklistPolicy.For(new SanctuaryProgressSnapshot.Builder{SanctuaryLevel=2,TotalDragons=2,BuiltPlotIds=new[]{"PLOT_M01","PLOT_M02"}}.Build(),
                SanctuaryStage.Act0B_FirstHome,null,true);
            Assert.That(self.Footer,Is.EqualTo(VeilChecklistPolicy.Footer.OpensByItself),"Act1A has no gate");
            Assert.That(VeilChecklistPolicy.For(ready,SanctuaryStage.Act6_RuinsAndFullView,null,true).Footer,Is.EqualTo(VeilChecklistPolicy.Footer.AllOpen));
        }

        [Test]
        public void Go_to_targets_cover_every_requirement_kind()
        {
            Assert.That(new[]{"level","built:PLOT_A01","meadow_plots","research:R_SUN_GATE","feed","health","water","species","adult_elements"}.Select(VeilChecklistPolicy.GoToOf),
                Is.EqualTo(new[]{ChecklistGoTo.Guide,ChecklistGoTo.Build,ChecklistGoTo.Build,ChecklistGoTo.Research,ChecklistGoTo.Care,ChecklistGoTo.Care,ChecklistGoTo.Eggs,ChecklistGoTo.Eggs,ChecklistGoTo.Eggs}));
        }

        [Test]
        public void Passport_pages_show_profile_genes_and_lineage()
        {
            var s=Fresh();
            var d=s.Dragons[0];
            var p=PassportPolicy.For(s,d,true);
            Assert.That(p.Name,Is.EqualTo("Emberling"));
            Assert.That(p.Species,Is.EqualTo("Emberling · Thường"));
            Assert.That(p.Elements,Is.EqualTo("Lửa"));
            Assert.That(p.Stamp,Is.EqualTo("Đồng Cỏ Khởi Nguyên"));
            Assert.That(p.Profile,Does.StartWith("Cấp 1 · Rồng non").And.Contain("Gắn bó: 0/100").And.Contain("Ngày nở: "));
            Assert.That(p.Genes,Does.Contain("Sắc tố: ").And.Contain("Màu mắt: "));
            Assert.That(p.Lineage,Does.StartWith("Cha mẹ: không rõ"));

            // A bred child: parents named, grandparents listed when known.
            var a=s.Dragons[0];a.Nickname="Ember";
            var child=a.Clone();child.Uid="kid";child.SpeciesId="sprout";child.Nickname=null;
            child.ParentIds=new[]{a.Uid,"gone"};
            s.Dragons.Add(child);
            Assert.That(PassportPolicy.Lineage(s,child,false),Is.EqualTo("Parent A: Ember (Emberling)\nParent B: no longer here"));
            var uids=PassportPolicy.Browsable(s);
            Assert.That(PassportPolicy.Step(uids,a.Uid,1),Is.EqualTo("kid"));
            Assert.That(PassportPolicy.Step(uids,a.Uid,-1),Is.EqualTo("kid"),"wraps around");
        }

        [Test]
        public void Greenhouse_research_feeds_the_stage_chain()
        {
            var s=Fresh();
            Assert.That(SanctuaryProgressSource.FromState(s).HasResearch(SanctuaryStageEvaluator.ResearchAncientStream),Is.False);
            s.PlayerProgress.ResearchDone.Add("R_ANCIENT_STREAM");
            Assert.That(SanctuaryProgressSource.FromState(s).HasResearch(SanctuaryStageEvaluator.ResearchAncientStream),Is.True);
            Assert.That(SanctuaryProgressSource.Untracked,Does.Not.Contain("CompletedResearchIds"));
            Assert.That(ResearchCatalog.All.Select(r=>r.Id),Is.EqualTo(new[]{SanctuaryStageEvaluator.ResearchAncientStream,SanctuaryStageEvaluator.ResearchSunGate,SanctuaryStageEvaluator.ResearchAstralChart}),
                "catalog ids are the ones the progression script asks for");
        }

        [Test]
        public void Growth_stage_reads_the_same_on_the_island_bubble_the_care_bar_and_the_passport()
        {
            var s=Fresh();
            var d=s.Dragons[0];
            var sp=Dravio.Domain.Catalog.SpeciesCatalog.Get(d.SpeciesId);
            foreach(double share in new[]{.1,.6,1.0})
            {
                d.XpSec=sp.GrowthTimeSec*share;
                string label=CornerHudPolicy.GrowthLabel(s,d,true);
                var bubble=IslandBubble.For(s,d.Uid,null);
                Assert.That(bubble.Stage(true),Does.StartWith(label),"island bubble");
                Assert.That(CornerHudPolicy.Title(s,d,true),Does.EndWith(label),"quick care bar");
                Assert.That(PassportPolicy.For(s,d,true).Profile,Does.Contain("Cấp 1 · "+label),"passport");
            }
            Assert.That(CornerHudPolicy.GrowthLabel(s,d,true),Is.EqualTo("Trưởng thành"));
            s.PlayerProgress.Dragons[d.Uid]=new Dravio.Domain.Progression.DragonLevelState{Level=20};
            Assert.That(CornerHudPolicy.GrowthLabel(s,d,true),Is.EqualTo("Lão luyện"));
        }

        [Test]
        public void Passport_lists_six_stats_and_four_skill_slots()
        {
            var s=Fresh();
            var d=s.Dragons[0];
            var p=PassportPolicy.For(s,d,true);
            Assert.That(p.Stats.ConvertAll(x=>x.label),Is.EqualTo(new[]{"HP","ATK","DEF","SPD","HARVEST","BOND"}));
            Assert.That(p.Skills.Count,Is.EqualTo(4));
            Assert.That((p.Skills[0].Open,p.Skills[0].Slot),Is.EqualTo((true,"Cơ bản")));
            Assert.That(p.Skills[0].Name,Is.Not.Empty.And.Not.EqualTo("ember_spark"),"Vietnamese skill name");
            Assert.That((p.Skills[3].Open,p.Skills[3].Detail),Is.EqualTo((false,"Mở ở Lv 15")));
        }
    }
}
