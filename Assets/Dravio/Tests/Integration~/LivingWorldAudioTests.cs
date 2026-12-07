using System.Collections.Generic;
using System.Linq;
using Dravio.Audio;
using Dravio.Domain;
using Dravio.Domain.Core;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Living World spec §1–2: mixer buses, adaptive 4-stem music, 3D ambience, 24 SFX.</summary>
    public sealed class LivingWorldAudioTests
    {
        [Test] public void FiveBusesUnderMasterWithSpecNames()
        {
            Assert.That(DravioAudioBuses.All.Select(DravioAudioBuses.GroupName),
                Is.EqualTo(new[] { "Master", "Music", "Ambience", "SFX_Dragons", "SFX_Gameplay", "SFX_UI" }));
            Assert.That(DravioAudioBuses.All.Select(DravioAudioBuses.VolumeParameter).Distinct().Count(), Is.EqualTo(6));
            Assert.That(DravioAudioBuses.LinearToDb(1f), Is.EqualTo(0f));
            Assert.That(DravioAudioBuses.LinearToDb(0f), Is.EqualTo(DravioAudioBuses.SilentDb));
            Assert.That(DravioAudioBuses.LinearToDb(.5f), Is.EqualTo(-6.02f).Within(.01f));
            Assert.That(DravioAudioBuses.DbToLinear(DravioAudioBuses.LinearToDb(.3f)), Is.EqualTo(.3f).Within(1e-4f));
        }

        [Test] public void DuckingDropsThreeDbHoldsAndReturns()
        {
            var d = new MusicDucker();
            d.Trigger();
            float t = 0;
            for (; t < MusicDucker.AttackSeconds + .01f; t += .01f) d.Step(.01f);
            Assert.That(d.CurrentDb, Is.EqualTo(-3f).Within(1e-3f));
            for (; t < MusicDucker.HoldSeconds - .05f; t += .01f) d.Step(.01f);
            Assert.That(d.CurrentDb, Is.EqualTo(-3f).Within(1e-3f), "held for 1.5 s");
            for (int i = 0; i < 300; i++) d.Step(.01f);
            Assert.That(d.CurrentDb, Is.EqualTo(0f)); Assert.That(d.Active, Is.False);
            d.Trigger(); d.Trigger(); d.Step(1f);
            Assert.That(d.CurrentDb, Is.GreaterThanOrEqualTo(-3f), "retrigger never stacks below -3 dB");
        }

        static float[] At(float x, float z) { var t = new float[4]; AdaptiveMusicMix.Targets(x, z, t); return t; }

        [Test] public void StemsFollowDioramaAnchors()
        {
            var meadow = At(0, 1);
            Assert.That(meadow, Is.EqualTo(new[] { 1f, 0f, 0f, 0f }));
            Assert.That(At(2, 2)[0], Is.EqualTo(1f), "overview = meadow");
            var aqua = At(-28, -14);
            Assert.That(aqua[1], Is.EqualTo(1f)); Assert.That(aqua[0], Is.EqualTo(AdaptiveMusicMix.MeadowBed).Within(1e-5f));
            var sky = At(32, 27);
            Assert.That(sky[2], Is.EqualTo(1f)); Assert.That(sky[0], Is.EqualTo(.35f).Within(1e-5f));
            var ruin = At(28, -20);
            Assert.That(ruin[3], Is.EqualTo(.85f).Within(1e-5f)); Assert.That(ruin[0], Is.EqualTo(.35f).Within(1e-5f));
            Assert.That(AdaptiveMusicMix.Dominant(-28, -14), Is.EqualTo(MusicStem.AquaticAbyss));
            Assert.That(AdaptiveMusicMix.Dominant(32, 27), Is.EqualTo(MusicStem.SkyAstral));
            Assert.That(AdaptiveMusicMix.Dominant(28, -20), Is.EqualTo(MusicStem.RuinedPlateau));
            Assert.That(At(float.NaN, 3), Is.EqualTo(meadow), "bad input falls back to meadow");
        }

        [Test] public void PanAcrossIslandNeverSnaps()
        {
            // Acceptance 1: main island -> crystal abyss -> star island. Targets move continuously and the fader is rate-limited.
            var path = new List<(float x, float z)>();
            for (float s = 0; s <= 1; s += .005f) path.Add((-28 * s, -14 * s));
            for (float s = 0; s <= 1; s += .005f) path.Add((-28 + 60 * s, -14 + 41 * s));
            var prev = At(path[0].x, path[0].z);
            foreach (var p in path)
            {
                var cur = At(p.x, p.z);
                for (int i = 0; i < 4; i++) Assert.That(System.Math.Abs(cur[i] - prev[i]), Is.LessThan(.12f), "target jump at " + p);
                prev = cur;
            }
            var fader = new StemCrossfader();
            fader.Snap(0, 1);
            fader.Step(-28, -14, .9f);
            Assert.That(fader[MusicStem.AquaticAbyss], Is.EqualTo(.5f).Within(1e-4f), "half of the 1.8 s crossfade");
            fader.Step(-28, -14, 1f);
            Assert.That(fader[MusicStem.AquaticAbyss], Is.EqualTo(1f));
        }

        [Test] public void BreathsAreFourToSixSecondsOnBarEight()
        {
            var b = new MusicBreathSchedule();
            double halfBar = AdaptiveMusicMix.SecondsPerBar / 2;
            var seen = new HashSet<double>();
            for (int n = 0; n < 200; n++)
            {
                double g = b.BreathAfter(n);
                Assert.That(g, Is.InRange(4.0, 6.0));
                Assert.That(g / halfBar, Is.EqualTo(System.Math.Round(g / halfBar)).Within(1e-9));
                seen.Add(g);
            }
            Assert.That(seen.Count, Is.GreaterThan(1), "gaps vary");
            Assert.That(b.Level(1), Is.EqualTo(1f));
            for (long loop = 0; loop < 50; loop++)
            {
                double start = MusicBreathSchedule.WindowStart(loop), gap = b.BreathAfter(loop);
                Assert.That(start, Is.EqualTo((loop + 1) * AdaptiveMusicMix.PhraseSeconds - AdaptiveMusicMix.SecondsPerBar).Within(1e-9), "starts on bar 8");
                Assert.That(b.Level(start + gap / 2), Is.EqualTo(MusicBreathSchedule.BreathLevel).Within(1e-4f), "deep in breath " + loop);
                Assert.That(b.Level(start + gap + .01), Is.EqualTo(1f), "music back after the breath " + loop);
                Assert.That(b.Level(start - .01), Is.EqualTo(1f));
            }
            // Smooth: no step larger than the fade allows at 60 fps.
            float prev = b.Level(0);
            for (double t = 0; t < 200; t += 1 / 60.0)
            {
                float cur = b.Level(t);
                Assert.That(System.Math.Abs(cur - prev), Is.LessThan(.02f), "at " + t);
                prev = cur;
            }
        }

        [Test] public void FiveSpatialAmbiencesSitOnRealLandmarks()
        {
            var layout = System.IO.File.ReadAllText(System.IO.Path.Combine(TestContext.CurrentContext.TestDirectory, "LabMaps", "Phase1Layout.json"));
            Assert.That(SpatialAmbienceLayout.All.Length, Is.EqualTo(5));
            foreach (var a in SpatialAmbienceLayout.All) Assert.That(layout, Does.Contain("\"" + a.Landmark + "\""), a.Id);
            Assert.That(SpatialAmbienceLayout.Attenuation(3), Is.EqualTo(1f));
            Assert.That(SpatialAmbienceLayout.Attenuation(12), Is.EqualTo(.5f));
            Assert.That(SpatialAmbienceLayout.Attenuation(33), Is.EqualTo(0f));
        }

        [Test] public void TwentyFourSfxWithBusesAndVariants()
        {
            var all = SanctuarySfxCatalog.All;
            Assert.That(all.Length, Is.EqualTo(24));
            Assert.That(all.Select(s => s.Id).Distinct().Count(), Is.EqualTo(24));
            Assert.That(all.Count(s => s.Group == SfxGroup.Dragon), Is.EqualTo(8));
            Assert.That(all.Count(s => s.Group == SfxGroup.Island), Is.EqualTo(6));
            Assert.That(all.Count(s => s.Group == SfxGroup.Combat), Is.EqualTo(4));
            Assert.That(all.Count(s => s.Group == SfxGroup.Ui), Is.EqualTo(6));
            Assert.That(SanctuarySfxCatalog.Find(SanctuarySfxCatalog.PetPurr).Bus, Is.EqualTo(AudioBus.SfxDragons));
            Assert.That(SanctuarySfxCatalog.Find(SanctuarySfxCatalog.UiWoodClick).Bus, Is.EqualTo(AudioBus.SfxUi));
            Assert.That(SanctuarySfxCatalog.Find(SanctuarySfxCatalog.SkillShield).Bus, Is.EqualTo(AudioBus.SfxGameplay));
            Assert.That(SanctuarySfxCatalog.Find(SanctuarySfxCatalog.UiPlayerLevelUp).Ducks, Is.True);
            foreach (var id in new[] { SanctuarySfxCatalog.HarvestPop, SanctuarySfxCatalog.Eat, SanctuarySfxCatalog.UiWoodClick, SanctuarySfxCatalog.PetPurr })
                Assert.That(SanctuarySfxCatalog.Find(id).Variants, Is.InRange(3, 4), id + " is spammable");
            Assert.That(SanctuarySfxCatalog.Find(SanctuarySfxCatalog.Eat).VariantClipName(2), Is.EqualTo("SFX_Dragon_Eat_C"));
            Assert.That(SanctuarySfxCatalog.Find("nope"), Is.Null);
        }

        [Test] public void RapidTapsVaryAndRespectCooldown()
        {
            // Acceptance 2: five quick harvests / feeds sound natural, never machine-gun.
            var pick = new SfxVariationPicker(1);
            var eat = SanctuarySfxCatalog.Find(SanctuarySfxCatalog.Eat);
            Assert.That(pick.TryPick(eat, 4, 0, out int v0, out float p0), Is.True);
            Assert.That(pick.TryPick(eat, 4, .05, out _, out _), Is.False, "0.08 s cooldown");
            int last = v0; var pitches = new List<float> { p0 };
            for (int i = 1; i <= 5; i++)
            {
                Assert.That(pick.TryPick(eat, 4, i * .3, out int v, out float p), Is.True);
                Assert.That(v, Is.Not.EqualTo(last), "no immediate repeat"); last = v;
                Assert.That(p, Is.InRange(SanctuarySfxCatalog.PitchMin, SanctuarySfxCatalog.PitchMax));
                pitches.Add(p);
            }
            Assert.That(pitches.Distinct().Count(), Is.GreaterThan(3));

            var harvest = SanctuarySfxCatalog.Find(SanctuarySfxCatalog.HarvestPop);
            var chain = new List<float>();
            for (int i = 0; i < 5; i++) { pick.TryPick(harvest, 4, 10 + i * .15, out _, out float p); chain.Add(p); }
            Assert.That(chain[4] - chain[0], Is.GreaterThan(.12f - (SanctuarySfxCatalog.PitchMax - SanctuarySfxCatalog.PitchMin)), "chain climbs");
            Assert.That(pick.TryPick(harvest, 4, 20, out _, out float reset), Is.True);
            Assert.That(reset, Is.LessThanOrEqualTo(SanctuarySfxCatalog.PitchMax), "chain resets after a pause");
        }

        static string AudioRoot([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
            System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(here), "..", "..", "Audio", "LivingWorld"));

        [Test] public void MainTheme_RestsThreeSecondsBetweenPlayThroughs()
        {
            Assert.That(AdaptiveMusicMix.MainThemeClip, Is.EqualTo("Music_Main"));
            // 40 bars at 84 BPM ≈ 114.3 s (the 1:45–2:15 sweet spot), then 3 s of negative space.
            double clip = 40 * AdaptiveMusicMix.BeatsPerBar * 60.0 / AdaptiveMusicMix.Bpm;
            Assert.That(AdaptiveMusicMix.NextMainThemeStart(10.0, clip), Is.EqualTo(10.0 + clip + 3.0).Within(1e-9));
        }

        [Test] public void EveryCatalogClipHasAFileUnderTheBankName()
        {
            string root = AudioRoot();
            bool Has(string sub, string name) => System.IO.File.Exists(System.IO.Path.Combine(root, sub, name + ".wav"));
            foreach (var s in AdaptiveMusicMix.All) Assert.That(Has("Music", AdaptiveMusicMix.ClipName(s)), AdaptiveMusicMix.ClipName(s));
            foreach (var a in SpatialAmbienceLayout.All) Assert.That(Has("Ambience", a.Id), a.Id);
            Assert.That(Has("Weather", "AMB_Weather_Sunshower") && Has("Weather", "AMB_Weather_PetalBreeze"));
            foreach (var spec in SanctuarySfxCatalog.All)
                for (int i = 0; i < spec.Variants; i++) Assert.That(Has("SFX", spec.VariantClipName(i)), spec.VariantClipName(i));
            // 16-bit mono 22.05 kHz: SFX stay under 2 s (Decompress On Load + ADPCM budget, spec §5).
            foreach (var f in System.IO.Directory.GetFiles(System.IO.Path.Combine(root, "SFX"), "*.wav"))
                Assert.That((new System.IO.FileInfo(f).Length - 44) / (22050.0 * 2), Is.LessThan(2.0), f);
        }

        [Test] public void DomainEventsMapToSfxWithoutTouchingState()
        {
            var events = new List<DomainEvent>
            {
                new DragonPetted("d1"), new FoodConsumed("f", "d1", 30), new ZoneUnlocked("ocean"),
                new AchievementUnlocked("a", 0), new AchievementUnlocked("b", 0), new DragonRenamed("d1", "Bé"),
            };
            var cues = new List<AudioCue>();
            LivingWorldAudioCues.FromEvents(events, cues);
            Assert.That(cues.Select(c => c.ToString()), Is.EqualTo(new[]
                { "SFX_Dragon_PetPurr@d1", "SFX_Dragon_Eat@d1", "SFX_Veil_Dissolve", "SFX_UI_QuestClaim" }));
            foreach (var c in cues) Assert.That(SanctuarySfxCatalog.Find(c.SfxId), Is.Not.Null);
            LivingWorldAudioCues.FromEvents(null, cues);
            Assert.That(cues, Is.Empty);
        }
    }
}
