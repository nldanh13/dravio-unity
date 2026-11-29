using System.Collections.Generic;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.LivingWorld;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Living World spec §3 (light weather) and §4 (seven dragon states).</summary>
    public sealed class LivingWorldBehaviorTests
    {
        const long Now = 1795000000000;

        [Test] public void WeatherOddsMatchSpec()
        {
            Assert.That(SanctuaryWeatherPolicy.All.Sum(s => SanctuaryWeatherPolicy.Weight(s, true)), Is.EqualTo(100));
            Assert.That(SanctuaryWeatherPolicy.Weight(WeatherState.CloudMistEvent, false), Is.Zero);
            var counts = new Dictionary<WeatherState, int>();
            for (int w = 0; w < 20000; w++)
            {
                var s = SanctuaryWeatherPolicy.Roll(7, w, true);
                counts[s] = counts.TryGetValue(s, out int c) ? c + 1 : 1;
            }
            Assert.That(counts[WeatherState.SunnyMeadow] / 20000.0, Is.EqualTo(.55).Within(.02));
            Assert.That(counts[WeatherState.PetalBreeze] / 20000.0, Is.EqualTo(.20).Within(.02));
            Assert.That(counts[WeatherState.CozySunshower] / 20000.0, Is.EqualTo(.15).Within(.02));
            Assert.That(counts[WeatherState.CloudMistEvent] / 20000.0, Is.EqualTo(.10).Within(.02));
            for (int w = 0; w < 2000; w++) Assert.That(SanctuaryWeatherPolicy.Roll(7, w, false), Is.Not.EqualTo(WeatherState.CloudMistEvent));
            Assert.That(SanctuaryWeatherPolicy.Roll(7, 42, true), Is.EqualTo(SanctuaryWeatherPolicy.Roll(7, 42, true)), "deterministic");
        }

        [Test] public void WeatherStaysBrightAndBlendsInTwelveToFifteenSeconds()
        {
            foreach (var s in SanctuaryWeatherPolicy.All)
            {
                var l = SanctuaryWeatherPolicy.Look(s);
                Assert.That(l.LightIntensity, Is.GreaterThanOrEqualTo(SanctuaryWeatherPolicy.MinLightIntensity), s.ToString());
                Assert.That(System.Math.Min(l.LightR, System.Math.Min(l.LightG, l.LightB)), Is.GreaterThan(.75f), s + " never dark");
            }
            var sun = SanctuaryWeatherPolicy.Look(WeatherState.SunnyMeadow);
            Assert.That((sun.LightR, sun.LightG, sun.LightB), Is.EqualTo((1f, 241f / 255f, 204f / 255f)), "#FFF1CC");
            Assert.That(SanctuaryWeatherPolicy.Look(WeatherState.PetalBreeze).WindSpeed, Is.EqualTo(1.5f));
            for (int w = 0; w < 500; w++)
                Assert.That(SanctuaryWeatherPolicy.TransitionSeconds(3, w), Is.InRange(12f, 15f));
            var dusk = SanctuaryWeatherPolicy.ApplyLighting(sun, SanctuaryLightingMode.SoftDusk);
            Assert.That(dusk.LightB, Is.LessThan(sun.LightB)); Assert.That(dusk.LightIntensity, Is.EqualTo(sun.LightIntensity));
            Assert.That(SanctuaryWeatherPolicy.ApplyLighting(sun, SanctuaryLightingMode.FixedDay).LightB, Is.EqualTo(sun.LightB));
        }

        [Test] public void GameplayModifiersAreReportedNotApplied()
        {
            Assert.That(SanctuaryWeatherPolicy.ProposedExpeditionTimeMultiplier(WeatherState.PetalBreeze), Is.EqualTo(.9f));
            Assert.That(SanctuaryWeatherPolicy.ProposedHarvestMultiplier(WeatherState.CozySunshower, "origin"), Is.EqualTo(1.1f));
            Assert.That(SanctuaryWeatherPolicy.ProposedHarvestMultiplier(WeatherState.CozySunshower, "sky"), Is.EqualTo(1f));
            Assert.That(SanctuaryWeatherPolicy.ProposedHarvestMultiplier(WeatherState.SunnyMeadow, "origin"), Is.EqualTo(1f));
        }

        [Test] public void DebugMistShowsCareThenReturnsToSun()
        {
            // Acceptance 4.
            var dir = new SanctuaryWeatherDirector(5);
            var care = new MistCarePrompts();
            dir.Force(WeatherState.CloudMistEvent);
            care.Begin(null, new[] { "b", "a", "c" }, 3);
            Assert.That(care.Prompts.Count, Is.InRange(1, 2));
            for (int i = 0; i < 20; i++) dir.Step(1f, true, care.Outstanding, false);
            Assert.That(dir.Current, Is.EqualTo(WeatherState.CloudMistEvent));
            Assert.That(dir.Look.Mist, Is.EqualTo(1f));
            for (int i = 0; i < 600; i++) dir.Step(1f, true, care.Outstanding, false);
            Assert.That(dir.Current, Is.EqualTo(WeatherState.CloudMistEvent), "mist waits for care");
            foreach (var uid in care.Prompts.ToList()) Assert.That(care.Resolve(uid), Is.True);
            Assert.That(care.ResolvedThisSession, Is.InRange(1, 2));
            dir.Step(1f, true, care.Outstanding, false);
            Assert.That(dir.Current, Is.EqualTo(WeatherState.SunnyMeadow));
            Assert.That(dir.Transitioning, Is.True);
            for (int i = 0; i < 16; i++) dir.Step(1f, true, false, false);
            Assert.That(dir.Transitioning, Is.False);
        }

        [Test] public void DomainHazardHoldsMistAndRealCasesComeFirst()
        {
            var s = InitialStateFactory.Create("w", Now, Rng.Create(5));
            Assert.That(SanctuaryWeatherPolicy.DomainHazardOpen(s), Is.False);
            Assert.That(SanctuaryWeatherPolicy.MistAllowed(s), Is.False, "fresh save has only the meadow");
            s.Disasters.Add(new DisasterState { Id = "dis_x", ZoneId = "origin", Phase = DisasterPhase.Forecast });
            s.HealthCases.Add(new HealthCase { CaseId = "c1", DragonId = "d9", Status = CaseStatus.Active });
            Assert.That(SanctuaryWeatherPolicy.DomainHazardOpen(s), Is.True);
            var open = new List<string>();
            SanctuaryWeatherPolicy.OpenCareDragons(s, open);
            Assert.That(open, Is.EqualTo(new[] { "d9" }));

            var dir = new SanctuaryWeatherDirector(1);
            dir.Step(1f, false, false, true);
            Assert.That(dir.Current, Is.EqualTo(WeatherState.CloudMistEvent));
            var care = new MistCarePrompts();
            care.Begin(open, new[] { "d1", "d2" }, 1);
            Assert.That(care.Prompts, Is.EqualTo(new[] { "d9" }));
            Assert.That(care.IsCosmetic("d9"), Is.False);
            care.Sync(new List<string>());
            Assert.That(care.Outstanding, Is.False, "closing the Domain case clears the icon");
        }

        [Test] public void SevenStatesClassifyByPriority()
        {
            var q = DragonLifeInput.Quiet;
            Assert.That(DragonLifeRules.Classify(q).State, Is.EqualTo(DragonLifeState.IdleLookAround));
            Assert.That(DragonLifeRules.Classify(q).LookAtCamera, Is.False);
            var near = q; near.CameraDistance = 20;
            Assert.That(DragonLifeRules.Classify(near).LookAtCamera, Is.True, "Dist < 34 m turns the head");
            var walk = q; walk.Walking = true;
            Assert.That(DragonLifeRules.Classify(walk).State, Is.EqualTo(DragonLifeState.CozyWander));
            var nap = q; nap.Sleeping = true;
            Assert.That(DragonLifeRules.Classify(nap).ShowZzz, Is.True);
            var play = q; play.Playing = true;
            Assert.That(DragonLifeRules.Classify(play).State, Is.EqualTo(DragonLifeState.PlayWithProp));
            var greet = nap; greet.SocialInteracting = true;
            Assert.That(DragonLifeRules.Classify(greet).State, Is.EqualTo(DragonLifeState.DragonSocialGreet));
            var pet = greet; pet.SincePet = .5f;
            var pv = DragonLifeRules.Classify(pet);
            Assert.That(pv.State, Is.EqualTo(DragonLifeState.PlayerPetReaction)); Assert.That(pv.ShowHearts, Is.True);
            var lvl = pet; lvl.SinceLevelUp = 1f;
            var lv = DragonLifeRules.Classify(lvl);
            Assert.That(lv.State, Is.EqualTo(DragonLifeState.FeedAndLevelUpReaction)); Assert.That(lv.LevelUpSpin, Is.True);
            var fed = q; fed.SinceFed = 1f;
            Assert.That(DragonLifeRules.Classify(fed).State, Is.EqualTo(DragonLifeState.FeedAndLevelUpReaction));
        }

        [Test] public void SpeciesPickTheirPropPlay()
        {
            Assert.That(DragonLifeRules.PropFor("emberling"), Is.EqualTo(PropPlay.SniffFlowersEmber));
            Assert.That(DragonLifeRules.PropFor("droplet"), Is.EqualTo(PropPlay.SplashLeap));
            Assert.That(DragonLifeRules.PropFor("zephyr"), Is.EqualTo(PropPlay.ChaseButterfly));
            Assert.That(DragonLifeRules.PropSfx(PropPlay.SniffFlowersEmber), Is.EqualTo(Audio.SanctuarySfxCatalog.EmberPuff));
            Assert.That(DragonLifeRules.PropFor(null), Is.EqualTo(PropPlay.None));
            for (int b = 0; b < 100; b++)
            {
                Assert.That(DragonLifeRules.IdleSeconds("d1", b), Is.InRange(4f, 8f));
                Assert.That(DragonLifeRules.WanderGapSeconds("d1", b), Is.InRange(8f, 15f));
            }
            var spots = new List<(float, float)> { (-4.5f, -4f), (-5.5f, 10.5f) };
            Assert.That(DragonLifeRules.NearNapSpot(-3f, -3f, spots), Is.True);
            Assert.That(DragonLifeRules.NearNapSpot(10f, 0f, spots), Is.False);
        }

        static KeyValuePair<string, (float, float)> D(string id, float x, float z) => new KeyValuePair<string, (float, float)>(id, (x, z));

        [Test] public void CloseDragonsGreetOnceThenCoolDown()
        {
            var g = new DragonGreetPairing();
            var dragons = new[] { D("a", 0, 0), D("b", 3, 0), D("c", 10, 0) };
            var started = g.Step(0, dragons, null);
            Assert.That(started, Is.EqualTo(new[] { ("a", "b") }));
            Assert.That(g.IsGreeting("a"), Is.True); Assert.That(g.IsGreeting("c"), Is.False);
            Assert.That(g.Step(1, dragons, null), Is.Empty, "already greeting");
            Assert.That(g.Step(3, dragons, null), Is.Empty, "cooldown");
            Assert.That(g.IsGreeting("a"), Is.False, "2.5 s greet is over");
            Assert.That(g.Step(50, dragons, null).Count, Is.EqualTo(1));
            Assert.That(g.Step(200, dragons, uid => uid != "a"), Is.Empty, "busy dragon (Domain social lease) is skipped");
            Assert.That(g.Step(300, new[] { D("a", 0, 0), D("b", 3.5f, 0) }, null), Is.Empty, "3.5 m is not < 3.5 m");
        }

        [Test] public void LivelinessMeterCountsDistinctLivelyStates()
        {
            var m = new LivelinessMeter();
            m.Observe(0, DragonLifeState.IdleLookAround);
            m.Observe(10, DragonLifeState.CozyWander);
            m.Observe(20, DragonLifeState.CozyWander);
            m.Observe(40, DragonLifeState.CurledNap);
            Assert.That(m.CurrentCount, Is.EqualTo(2));
            m.Observe(61, DragonLifeState.IdleLookAround);
            Assert.That(m.LastWindowCount, Is.EqualTo(2), "acceptance 3: at least two lively behaviours per minute");
        }
    }
}
