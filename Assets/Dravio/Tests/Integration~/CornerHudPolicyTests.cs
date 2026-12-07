using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Four-corner HUD rules (Docs/DRAVIO_UI_UX_DESIGN_SPEC.md 1.1, 3.1, 3.4).</summary>
    public sealed class CornerHudPolicyTests
    {
        [TestCase(true, 0, true, "Đến ăn")]
        [TestCase(true, 3, false, "Heading to food")]
        [TestCase(false, 3, true, "Vừa ăn · 3s")]
        [TestCase(false, 3, false, "Just ate · 3s")]
        [TestCase(false, 0, true, null)]
        public void MealBubbleShowsApproachOrOnlyAnActiveCooldown(bool approaching, int waitSeconds, bool vi, string expected)
        {
            Assert.That(SanctuaryFeedback.MealBubbleText(approaching, waitSeconds, vi), Is.EqualTo(expected));
        }

        const long T0=1_793_520_000_000;
        static GameState Fresh()=>InitialStateFactory.Create("corner",T0,Rng.Create(5));

        [Test]
        public void Buttons_appear_only_when_their_feature_is_unlocked()
        {
            Assert.That(new[]{CornerHudPolicy.ShowPassport(SanctuaryStage.Act0_FirstEgg),CornerHudPolicy.ShowGreenhouse(SanctuaryStage.Act0_FirstEgg),
                CornerHudPolicy.ShowRealmBar(SanctuaryStage.Act0_FirstEgg),CornerHudPolicy.ShowExpedition(SanctuaryStage.Act0_FirstEgg)},Is.All.False,"Act 0: minimal HUD");
            Assert.That(CornerHudPolicy.ShowPassport(SanctuaryStage.Act1A_MeadowCompanion),Is.True);
            Assert.That(CornerHudPolicy.ShowGreenhouse(SanctuaryStage.Act1A_MeadowCompanion),Is.False);
            Assert.That(CornerHudPolicy.ShowGreenhouse(SanctuaryStage.Act1B_Greenhouse),Is.True);
            Assert.That(CornerHudPolicy.ShowRealmBar(SanctuaryStage.Act1B_Greenhouse),Is.False,"realm bar hidden in Act 0-1");
            Assert.That(CornerHudPolicy.ShowRealmBar(SanctuaryStage.Act2A_CoastalMangrove),Is.True);
            Assert.That(CornerHudPolicy.ShowExpedition(SanctuaryStage.Act5_AstralPortal),Is.False);
            Assert.That(new[]{CornerHudPolicy.ShowPassport(SanctuaryStage.Act6_RuinsAndFullView),CornerHudPolicy.ShowGreenhouse(SanctuaryStage.Act6_RuinsAndFullView),
                CornerHudPolicy.ShowRealmBar(SanctuaryStage.Act6_RuinsAndFullView),CornerHudPolicy.ShowExpedition(SanctuaryStage.Act6_RuinsAndFullView)},Is.All.True,"Act 6: everything");
        }

        [Test]
        public void Realm_pills_follow_the_spec_order_and_the_camera_unlocks()
        {
            Assert.That(CornerHudPolicy.Realms.Select(r=>r.vi),Is.EqualTo(new[]{"Toàn cảnh","Đồng Cỏ","Thủy Vực","Đảo Gió","Phế Tích"}));
            Assert.That(CornerHudPolicy.RealmOpen(DioramaAnchor.Meadow,SanctuaryStage.Act0_FirstEgg),Is.True);
            foreach(var r in CornerHudPolicy.Realms)
                Assert.That(CornerHudPolicy.RealmOpen(r.anchor,SanctuaryStage.Act6_RuinsAndFullView),Is.True,r.en);
        }

        [Test]
        public void Resource_numbers_are_short_whole_values()
        {
            Assert.That(new[]{CornerHudPolicy.Compact(0),CornerHudPolicy.Compact(125),CornerHudPolicy.Compact(999),CornerHudPolicy.Compact(1450),
                CornerHudPolicy.Compact(12_890),CornerHudPolicy.Compact(3_085),CornerHudPolicy.Compact(3_160_000)},
                Is.EqualTo(new[]{"0","125","999","1.4K","12.8K","3K","3.1M"}),"rounded down, never more than the player has");
            var s=Fresh();
            Assert.That((CornerHudPolicy.Gold(s),CornerHudPolicy.Food(s)),Is.EqualTo(("150","60")));
            Assert.That(CornerHudPolicy.Dragons(s),Is.EqualTo((1,5)),"Emberling in the meadow, origin zone room 5");
            Assert.That(CornerHudPolicy.Dragons(null),Is.EqualTo((0,0)));
        }

        [Test]
        public void Level_badge_reads_player_level_and_progress()
        {
            var s=Fresh();
            Assert.That((CornerHudPolicy.Level(s),CornerHudPolicy.LevelProgress(s)),Is.EqualTo((1,0f)));
            s.PlayerProgress.TotalXp=PlayerLevels.TotalXpForLevel(3)+PlayerLevels.XpToNext(3)/2;
            Assert.That(CornerHudPolicy.Level(s),Is.EqualTo(3));
            Assert.That(CornerHudPolicy.LevelProgress(s),Is.EqualTo(.5f).Within(.01f));
        }

        [Test]
        public void Quick_care_bar_shows_name_level_stage_and_three_vitals()
        {
            var s=Fresh();
            var d=s.Dragons[0];
            Assert.That(CornerHudPolicy.Title(s,d,true),Is.EqualTo("Emberling · Lv 1 · Nhỏ"));
            s.PlayerProgress.Dragons[d.Uid]=new DragonLevelState{Level=10};
            d.Nickname="Ember";
            Assert.That(CornerHudPolicy.Title(s,d,false),Is.EqualTo("Ember · Lv 10 · Adult"),"evolution table: Lv 10 = Adult");
            d.Vitals.Energy=40;d.Vitals.Health=100;d.Vitals.Comfort=75;
            var bars=CornerHudPolicy.Bars(d);
            Assert.That(bars.Select(b=>b.vi),Is.EqualTo(new[]{"Năng lượng","Vui vẻ","Sức khỏe"}));
            Assert.That(bars.Select(b=>b.value),Is.EqualTo(new[]{.4f,.75f,1f}));
            Assert.That(CornerHudPolicy.FeedLabel(s,true),Is.EqualTo("Cho ăn · 60"));
        }

        [Test]
        public void Spec_text_colours_are_readable_on_parchment()
        {
            double L(DravioPalette.Rgb c)
            {
                double Ch(byte v){double x=v/255.0;return x<=.03928?x/12.92:System.Math.Pow((x+.055)/1.055,2.4);}
                return .2126*Ch(c.R)+.7152*Ch(c.G)+.0722*Ch(c.B);
            }
            double Ratio(DravioPalette.Rgb a,DravioPalette.Rgb b){double x=L(a),y=L(b);return (System.Math.Max(x,y)+.05)/(System.Math.Min(x,y)+.05);}
            Assert.That(Ratio(DravioUiTokens.TextInkPrimary,DravioUiTokens.SurfaceParchment),Is.GreaterThanOrEqualTo(7),"primary ink: AAA");
            Assert.That(Ratio(DravioUiTokens.TextInkSecondary,DravioUiTokens.SurfaceParchment),Is.GreaterThanOrEqualTo(4.5),"secondary ink: AA");
            Assert.That(Ratio(DravioUiTokens.SurfaceParchment,DravioUiTokens.BorderWoodDark),Is.GreaterThanOrEqualTo(4.5),"parchment text on wood pills");
            Assert.That(DravioUiTokens.MinTouch,Is.GreaterThanOrEqualTo(52f));
        }
    }
}
