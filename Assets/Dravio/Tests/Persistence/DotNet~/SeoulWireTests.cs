using System;
using Dravio.Online;
using Dravio.Persistence.Json;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class SeoulWireTests
    {
        const string Fixture=@"{""status"":""ready"",""gold_micro"":50000000,""revision"":1,""habitats"":[{""available"":3076000}],""origin"":{""occupied"":1,""capacity"":5,""producing"":1,""budget"":5,""ember_profile"":true,""thermal_discovered"":true,""aquatic_discovered"":false,""warm_unlocked"":true,""pond_unlocked"":false},""dragons"":[{""id"":""f3412f08-1718-4972-91bd-41de18000701"",""species_id"":""emberling"",""nickname"":null,""habitat_id"":""origin_meadow"",""revision"":2,""growth_sec"":300,""xp_sec"":150,""bond"":1,""bond_daily"":1,""producing"":true,""mutation"":""normal"",""feed_wait_ms"":0,""pet_wait_ms"":30000,""breed_wait_ms"":0,""genotype"":{""pigment"":[""R"",""r""],""pattern"":[""P"",""P""],""eye"":[""b"",""b""]},""parent_ids"":[],""grandparent_ids"":[],""lineage_generation"":1}],""starter_egg"":{""status"":""incubating"",""id"":""f3412f08-1718-4972-91bd-41de18001701"",""wait_ms"":120000},""breed_egg"":null}";
        static JsonObject Fresh()=>SeoulWire.Object(JsonParser.Parse(Fixture));
        [Test]
        public void Server_snapshot_retains_micro_gold_revision_genes_and_timers()
        {
            var w=SeoulWire.ParseWorld(Fresh());
            Assert.That(w.GoldMicro,Is.EqualTo(50000000L));
            Assert.That(w.AvailableMicro,Is.EqualTo(3076000L));
            Assert.That(w.Revision,Is.EqualTo(1L));
            Assert.That(w.Dragons.Count,Is.EqualTo(1));
            Assert.That(w.Dragons[0].Genes["pigment"],Is.EqualTo("Rr"));
            Assert.That(w.Dragons[0].Genes["eye"],Is.EqualTo("bb"));
            Assert.That(w.Dragons[0].PetWait,Is.EqualTo(30000L));
            Assert.That(w.WarmUnlocked,Is.True);
            Assert.That(w.EggStatus,Is.EqualTo("incubating"));
            Assert.That(w.EggWait,Is.EqualTo(120000L));
            Assert.That(w.BreedEggId,Is.Null);
        }
        [Test]
        public void Session_conflict_never_yields_playable_world()
        {
            Assert.That(SeoulWire.ParseWorld(new JsonObject().Set("status",JsonValue.From("session_conflict"))),Is.Null);
        }
        [Test]
        public void Rejects_unsafe_numbers_and_inconsistent_roster()
        {
            foreach(double invalid in new[]{-1d,0.5d,9007199254740992d,double.NaN,double.PositiveInfinity})
            {
                var w=Fresh().Set("gold_micro",JsonValue.From(invalid));
                Assert.Throws<FormatException>(()=>SeoulWire.ParseWorld(w));
            }
            var other=Fresh();
            SeoulWire.Object(other.Get("origin")).Set("occupied",JsonValue.From(2L));
            Assert.Throws<FormatException>(()=>SeoulWire.ParseWorld(other));
        }
        [Test]
        public void Rejects_duplicate_ids_and_hatched_egg_without_dragon()
        {
            var w=Fresh();var dragons=SeoulWire.Array(w.Get("dragons"));dragons.Add(dragons[0]);
            Assert.Throws<FormatException>(()=>SeoulWire.ParseWorld(w));
            var other=Fresh();SeoulWire.Object(other.Get("starter_egg")).Set("status",JsonValue.From("hatched"));
            Assert.Throws<FormatException>(()=>SeoulWire.ParseWorld(other));
        }
        [Test]
        public void Rejects_malformed_genotype_and_private_key()
        {
            var w=Fresh();var d=SeoulWire.Object(SeoulWire.Array(w.Get("dragons"))[0]);
            SeoulWire.Object(d.Get("genotype")).Set("pigment",new JsonArray().Add(JsonValue.From("r")).Add(JsonValue.From("R")));
            Assert.Throws<FormatException>(()=>SeoulWire.ParseWorld(w));
            Assert.That(SeoulWire.ValidKey("sb_secret_test"),Is.False);
            Assert.That(SeoulWire.ValidKey("sb_publishable_mock_only"),Is.False);
            Assert.That(SeoulWire.ValidKey("sb_publishable_abc123"),Is.True);
        }
    }
}
