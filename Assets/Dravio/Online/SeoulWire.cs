using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Dravio.Persistence.Json;

namespace Dravio.Online
{
    /// <summary>Read-only Seoul pilot contract. This is NOT the Unity local GameState.</summary>
    public sealed class ServerDragon
    {
        public string Id { get; internal set; }
        public string Species { get; internal set; }
        public string Nickname { get; internal set; }
        public string Habitat { get; internal set; }
        public long Revision { get; internal set; }
        public long Growth { get; internal set; }
        public long Xp { get; internal set; }
        public long Bond { get; internal set; }
        public bool Producing { get; internal set; }
        public string Mutation { get; internal set; }
        public long FeedWait { get; internal set; }
        public long PetWait { get; internal set; }
        public long BreedWait { get; internal set; }
        public IReadOnlyDictionary<string,string> Genes { get; internal set; }
        public IReadOnlyList<string> Parents { get; internal set; }
        public IReadOnlyList<string> Grandparents { get; internal set; }
        public long Lineage { get; internal set; }
    }

    public sealed class ServerWorld
    {
        public long GoldMicro { get; internal set; }
        public long AvailableMicro { get; internal set; }
        public long Revision { get; internal set; }
        public long Occupied { get; internal set; }
        public long Capacity { get; internal set; }
        public bool WarmUnlocked { get; internal set; }
        public bool PondUnlocked { get; internal set; }
        public bool EmberProfile { get; internal set; }
        public bool ThermalDiscovered { get; internal set; }
        public bool AquaticDiscovered { get; internal set; }
        public string EggStatus { get; internal set; }
        public string EggId { get; internal set; }
        public long EggWait { get; internal set; }
        public string BreedEggId { get; internal set; }
        public string BreedSpecies { get; internal set; }
        public long BreedWait { get; internal set; }
        public IReadOnlyList<ServerDragon> Dragons { get; internal set; }
    }

    public static class SeoulWire
    {
        public const string Url = "https://ecyszmbcymvuftfdwiyk.supabase.co";
        const long MaxSafe = 9007199254740991L;
        public static bool ValidKey(string key) => key != null && Regex.IsMatch(key, @"\Asb_publishable_[A-Za-z0-9_-]+\z") &&
            key.IndexOf("mock", StringComparison.OrdinalIgnoreCase) < 0 && key.IndexOf("placeholder", StringComparison.OrdinalIgnoreCase) < 0 && key.IndexOf("example", StringComparison.OrdinalIgnoreCase) < 0;
        public static JsonObject Object(JsonValue value) => value as JsonObject ?? throw new FormatException("Invalid server object");
        public static JsonArray Array(JsonValue value) => value as JsonArray ?? throw new FormatException("Invalid server array");
        public static string Text(JsonObject o, string name) => o.Get(name) is JsonString s ? s.Value : throw new FormatException("Invalid server string");
        public static string NullableText(JsonObject o, string name) => o.Get(name) is JsonNull ? null : Text(o,name);
        public static long Int(JsonObject o, string name)
        {
            if (!(o.Get(name) is JsonNumber n) || double.IsNaN(n.Value) || n.Value < 0 || n.Value > MaxSafe || Math.Floor(n.Value) != n.Value)
                throw new FormatException("Invalid server integer");
            return (long)n.Value;
        }
        public static bool Bool(JsonObject o, string name) => o.Get(name) is JsonBool b ? b.Value : throw new FormatException("Invalid server boolean");
        static string Uid(JsonObject o,string key)
        {
            string id=Text(o,key);
            if(!Guid.TryParseExact(id,"D",out _))throw new FormatException("Invalid UUID");
            return id;
        }
        static IReadOnlyList<string> Ids(JsonObject o,string key,int max)
        {
            var arr=Array(o.Get(key));var list=new List<string>();var unique=new HashSet<Guid>();
            if(arr.Count>max)throw new FormatException("Invalid ancestry count");
            foreach(var item in arr)
            {
                if(!(item is JsonString s)||!Guid.TryParseExact(s.Value,"D",out var id)||!unique.Add(id))throw new FormatException("Invalid ancestry");
                list.Add(s.Value);
            }
            return list.AsReadOnly();
        }
        static IReadOnlyDictionary<string,string> Genes(JsonValue value)
        {
            var o=Object(value);var result=new Dictionary<string,string>();
            foreach(var locus in new[]{"pigment","pattern","eye"})
            {
                string dom=locus=="pigment"?"R":locus=="pattern"?"P":"B",rec=dom.ToLowerInvariant();
                var a=Array(o.Get(locus));
                if(a.Count!=2||!(a[0] is JsonString x)||!(a[1] is JsonString y)||
                    (x.Value!=dom&&x.Value!=rec)||(y.Value!=dom&&y.Value!=rec)||(x.Value==rec&&y.Value==dom))
                    throw new FormatException("Invalid genes");
                result.Add(locus,x.Value+y.Value);
            }
            if(o.Count!=3)throw new FormatException("Invalid loci");
            return new System.Collections.ObjectModel.ReadOnlyDictionary<string,string>(result);
        }
        static bool Species(string s)=>s=="emberling"||s=="sprout"||s=="magma"||s=="amberhorn";
        public static ServerWorld ParseWorld(JsonValue value)
        {
            var w=Object(value);
            if(Text(w,"status")=="session_conflict") return null;
            if(Text(w,"status")!="ready") throw new FormatException("Invalid world status");
            var origin=Object(w.Get("origin"));
            long occupied=Int(origin,"occupied"), capacity=Int(origin,"capacity"), producing=Int(origin,"producing"), budget=Int(origin,"budget");
            if(capacity!=5 || budget!=5 || occupied>capacity || producing>occupied || producing>budget) throw new FormatException("Invalid capacity");
            long available=0;
            foreach(var h in Array(w.Get("habitats")))
            {
                long amount=Int(Object(h),"available");
                if(amount>MaxSafe-available) throw new FormatException("Invalid available gold");
                available+=amount;
            }
            var dragons=new List<ServerDragon>();
            var ids=new HashSet<Guid>();
            int placed=0, active=0;
            foreach(var d in Array(w.Get("dragons")))
            {
                var x=Object(d);
                string id=Text(x,"id"), species=Text(x,"species_id"), habitat=NullableText(x,"habitat_id");
                if(!Guid.TryParseExact(id,"D",out var uid)||!ids.Add(uid)) throw new FormatException("Invalid dragon identity");
                if(species!="emberling"&&species!="sprout"&&species!="magma"&&species!="amberhorn") throw new FormatException("Unsupported pilot species");
                if(habitat!=null&&habitat!="origin_meadow"&&habitat!="origin_warm_rocks"&&habitat!="origin_pondbank") throw new FormatException("Invalid habitat");
                long growth=Int(x,"growth_sec"), xp=Int(x,"xp_sec"), bond=Int(x,"bond");
                bool prod=Bool(x,"producing");
                if(growth==0||xp>growth||bond>100||(prod&&habitat==null)) throw new FormatException("Invalid dragon progress");
                if(habitat!=null) placed++;
                if(prod) active++;
                string mutation=Text(x,"mutation");
                if(mutation!="normal"&&mutation!="crystal"&&mutation!="golden"&&mutation!="prismatic")throw new FormatException("Invalid mutation");
                var parents=Ids(x,"parent_ids",2);var grandparents=Ids(x,"grandparent_ids",4);long lineage=Int(x,"lineage_generation");
                if((parents.Count!=0&&parents.Count!=2)||lineage==0||Int(x,"bond_daily")>10)throw new FormatException("Invalid lineage/care");
                dragons.Add(new ServerDragon{Id=id,Species=species,Nickname=NullableText(x,"nickname"),Habitat=habitat,Revision=Int(x,"revision"),Growth=growth,Xp=xp,Bond=bond,Producing=prod,
                    Mutation=mutation,FeedWait=Int(x,"feed_wait_ms"),PetWait=Int(x,"pet_wait_ms"),BreedWait=Int(x,"breed_wait_ms"),
                    Genes=Genes(x.Get("genotype")),Parents=parents,Grandparents=grandparents,Lineage=lineage});
            }
            if(placed!=occupied||active!=producing) throw new FormatException("Inconsistent roster");
            var egg=Object(w.Get("starter_egg"));
            string eggStatus=Text(egg,"status");
            if(eggStatus!="available"&&eggStatus!="incubating"&&eggStatus!="hatched") throw new FormatException("Invalid egg status");
            string eggId=eggStatus=="available"?null:Uid(egg,"id");
            if(eggStatus=="hatched"&&!dragons.Exists(d=>d.Id==eggId&&d.Species=="sprout"))throw new FormatException("Missing starter dragon");
            var breed=w.Get("breed_egg");string breedId=null,breedSpecies=null;long breedWait=0;
            if(!(breed is JsonNull))
            {
                var b=Object(breed);breedId=Uid(b,"id");breedSpecies=Text(b,"species_id");breedWait=Int(b,"wait_ms");
                if(!Species(breedSpecies))throw new FormatException("Invalid breed species");
            }
            bool warm=Bool(origin,"warm_unlocked"),pond=Bool(origin,"pond_unlocked"),thermal=Bool(origin,"thermal_discovered"),aquatic=Bool(origin,"aquatic_discovered");
            if((warm&&!thermal)||(pond&&!aquatic))throw new FormatException("Invalid discovery");
            return new ServerWorld{GoldMicro=Int(w,"gold_micro"),AvailableMicro=available,Revision=Int(w,"revision"),Occupied=occupied,Capacity=capacity,
                WarmUnlocked=warm,PondUnlocked=pond,EmberProfile=Bool(origin,"ember_profile"),ThermalDiscovered=thermal,AquaticDiscovered=aquatic,
                EggStatus=eggStatus,EggId=eggId,EggWait=eggStatus=="incubating"?Int(egg,"wait_ms"):0,
                BreedEggId=breedId,BreedSpecies=breedSpecies,BreedWait=breedWait,Dragons=dragons.AsReadOnly()};
        }
    }
}
