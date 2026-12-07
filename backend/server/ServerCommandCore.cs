using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Security.Cryptography;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Biology;
using Dravio.Domain.Core;
using Dravio.Domain.Economy;
using Dravio.Domain.Progression;
using Dravio.Domain.World;
using Dravio.Persistence;
using Dravio.Persistence.Schema;

namespace Dravio.Server
{
    public enum ServerCommandKind { Refresh, Pet, Rename, SetProduction, BuyFood, BuyUpgrade, ClaimFirstEgg, Collect }
    // Closed command DTO: no payload, client clock, RNG, wallet, rate or generic GameCommand deserialization.
    public sealed record ServerCommand(Guid RequestId,long ExpectedRevision,ServerCommandKind Kind,
        string Target=null,string Name=null,bool Enabled=false,int Packs=0);
    public enum ServerStatus { Applied, Conflict, Invalid, Rejected, NotEnrolled }
    public sealed record ServerReply(ServerStatus Status,long Revision,string Snapshot=null,string Error=null,long AvailableMicro=0,long CollectedMicro=0);
    // Immutable trusted record. Storage must persist state and receipt in ONE atomic CAS transaction.
    public sealed record ServerRecord(long Revision,string Snapshot,ServerCommand LastCommand,ServerReply LastReply,IdleLedger Ledger=null);
    public interface IServerStateStore
    {
        ServerRecord Read(Guid account);
        bool TryCreate(Guid account,ServerRecord record);
        bool CompareExchange(Guid account,ServerRecord expected,ServerRecord next);
    }
    // Local executable reference adapter for tests only; not durable or multi-process.
    public sealed class MemoryServerStateStore : IServerStateStore
    {
        readonly ConcurrentDictionary<Guid,ServerRecord> records=new();
        public ServerRecord Read(Guid account)=>records.TryGetValue(account,out var value)?value:null;
        public bool TryCreate(Guid account,ServerRecord record)=>records.TryAdd(account,record);
        public bool CompareExchange(Guid account,ServerRecord expected,ServerRecord next)=>records.TryUpdate(account,next,expected);
    }
    public sealed class ServerCommandCore
    {
        const long MaxRevision=9007199254740991;
        readonly IServerStateStore store;
        readonly IClock clock;
        public ServerCommandCore(IServerStateStore store,IClock serverClock)
        {this.store=store??throw new ArgumentNullException(nameof(store));clock=serverClock??throw new ArgumentNullException(nameof(serverClock));}
        // account must come from a verified server-side principal, never a body parameter.
        // Only trusted provisioning calls this method; O01 backup is deliberately not an input.
        public ServerReply Enroll(Guid account)
        {
            if(account==Guid.Empty)return new(ServerStatus.Invalid,0);
            var existing=store.Read(account);
            if(existing!=null)return new(ServerStatus.Applied,existing.Revision,existing.Snapshot,AvailableMicro:existing.Ledger?.StoredMicro??0);
            long now=clock.NowMs();
            var seed=BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4),0);
            var state=InitialStateFactory.CreateFirstEgg(Guid.NewGuid().ToString("D"),now,Rng.Create(seed));
            var record=new ServerRecord(state.Revision,SaveSchema.Serialize(state,now),null,null,IdleLedger.Empty);
            if(!store.TryCreate(account,record))record=store.Read(account)??throw new InvalidOperationException("Enrollment race");
            return new(ServerStatus.Applied,record.Revision,record.Snapshot,AvailableMicro:record.Ledger?.StoredMicro??0);
        }
        public ServerReply Read(Guid account)
        {
            if(account==Guid.Empty)return new(ServerStatus.Invalid,0);
            var row=store.Read(account);
            return row==null?new(ServerStatus.NotEnrolled,0):new(ServerStatus.Applied,row.Revision,row.Snapshot,AvailableMicro:row.Ledger?.StoredMicro??0);
        }
        static bool Valid(ServerCommand c)
        {
            if(c==null||c.RequestId==Guid.Empty||c.ExpectedRevision<0||c.ExpectedRevision>=MaxRevision)return false;
            bool target=!string.IsNullOrWhiteSpace(c.Target)&&c.Target.Length<=64;
            bool cleanName=c.Name==null, cleanPacks=c.Packs==0;
            return c.Kind switch
            {
                ServerCommandKind.Refresh or ServerCommandKind.ClaimFirstEgg or ServerCommandKind.Collect=>c.Target==null&&cleanName&&!c.Enabled&&cleanPacks,
                ServerCommandKind.Pet=>target&&cleanName&&!c.Enabled&&cleanPacks,
                ServerCommandKind.Rename=>target&&(c.Name?.Length??0)<=1024&&!c.Enabled&&cleanPacks,
                ServerCommandKind.SetProduction=>target&&cleanName&&cleanPacks,
                ServerCommandKind.BuyFood=>c.Target==null&&cleanName&&!c.Enabled&&(c.Packs==1||c.Packs==5),
                ServerCommandKind.BuyUpgrade=>target&&cleanName&&!c.Enabled&&cleanPacks,
                _=>false
            };
        }
        static GameCommand Map(ServerCommand c)
        {
            string id=c.RequestId.ToString("D");
            return c.Kind switch
            {
                ServerCommandKind.Refresh or ServerCommandKind.Collect=>new AdvanceTimeCommand(id,AdvanceMode.Offline),
                ServerCommandKind.ClaimFirstEgg=>new ClaimPackCommand(id,MoveTarget.Zone("origin","origin_meadow")),
                ServerCommandKind.Pet=>new PetCommand(id,c.Target),
                ServerCommandKind.Rename=>new RenameDragonCommand(id,c.Target,c.Name),
                ServerCommandKind.SetProduction=>new SetProductionSlotCommand(id,c.Target,c.Enabled),
                ServerCommandKind.BuyFood=>new BuyFoodCommand(id,c.Packs),
                ServerCommandKind.BuyUpgrade=>new BuyUpgradeCommand(id,c.Target),
                _=>throw new InvalidOperationException()
            };
        }
        public ServerReply Execute(Guid account,ServerCommand command)
        {
            if(account==Guid.Empty||!Valid(command))return new(ServerStatus.Invalid,0);
            var row=store.Read(account);
            if(row==null)return new(ServerStatus.NotEnrolled,0);
            if(row.LastCommand?.RequestId==command.RequestId)
                return row.LastCommand==command?row.LastReply:new(ServerStatus.Conflict,row.Revision);
            if(row.Revision!=command.ExpectedRevision)return new(ServerStatus.Conflict,row.Revision);
            var parsed=SaveFile.Parse(row.Snapshot);
            if(!parsed.Ok||parsed.Save.MigratedFrom.HasValue||parsed.Save.State.Revision!=row.Revision)
                throw new InvalidOperationException("Trusted state unavailable or incompatible");
            // Legacy bounded request IDs still block an older replay at a NEW revision.
            // Longer-term durable request receipts are required before launch.
            if(parsed.Save.State.ProcessedRequestIds.Contains(command.RequestId.ToString("D")))
                return new(ServerStatus.Conflict,row.Revision);
            long now=Math.Max(clock.NowMs(),parsed.Save.State.Clock.HighWaterAtMs);
            var state=parsed.Save.State;
            if(command.Kind==ServerCommandKind.ClaimFirstEgg&&!InitialStateFactory.HasFirstEgg(state))
                return new(ServerStatus.Rejected,row.Revision,Error:"NoFirstEgg");
            var ledger=IdleLedger.Accrue(row.Ledger??throw new InvalidOperationException("Missing idle ledger"),state,now);
            long collected=0;
            if(command.Kind==ServerCommandKind.Collect)
            {
                collected=ledger.StoredMicro;
                if(state.Player.Gold.Micro>MaxRevision-collected||state.Player.TotalGoldEarned.Micro>MaxRevision-collected)
                    return new(ServerStatus.Rejected,row.Revision,Error:"WalletFull");
                state.Player.Gold=state.Player.Gold+MicroGold.FromMicro(collected);
                state.Player.TotalGoldEarned=state.Player.TotalGoldEarned+MicroGold.FromMicro(collected);
                ledger=new IdleLedger(0,ledger.Remainder,0);
            }
            var result=CommandDispatcher.DispatchWithExternalPassiveGold(state,Map(command),new FixedClock(now));
            if(!result.Ok)return new(ServerStatus.Rejected,row.Revision,Error:result.Error.Code.ToString());
            if(result.Duplicate||result.State.Revision!=row.Revision+1)throw new InvalidOperationException("Unexpected domain revision");
            string payload=SaveSchema.Serialize(result.State,Math.Max(now,result.State.Clock.HighWaterAtMs));
            var reply=new ServerReply(ServerStatus.Applied,result.State.Revision,payload,AvailableMicro:ledger.StoredMicro,CollectedMicro:collected);
            var next=new ServerRecord(reply.Revision,payload,command,reply,ledger);
            if(store.CompareExchange(account,row,next))return reply;
            var latest=store.Read(account)??throw new InvalidOperationException("State disappeared");
            return latest.LastCommand==command?latest.LastReply:new(ServerStatus.Conflict,latest.Revision);
        }
    }

    // Server-side rate snapshot from canonical trusted dragons, not from O01 client save.
    // A snapshot is NOT an integral across growth/job transitions; settle old rate before change.
    public static class ServerProductionRates
    {
        public static IReadOnlyDictionary<string,long> FromTrustedState(GameState state)
        {
            if(state==null)throw new ArgumentNullException(nameof(state));
            var rates=new SortedDictionary<string,long>(StringComparer.Ordinal);
            foreach(var zone in state.Zones)
                if(zone.Unlocked)foreach(var id in zone.UnlockedHabitatIds)rates[id]=0;
            foreach(var dragon in state.Dragons)
            {
                if(!Placement.IsProducing(state,dragon))continue;
                var species=SpeciesCatalog.Get(dragon.SpeciesId);
                var stage=EconomyRates.GrowthStageOf(dragon.XpSec,species);
                long rate=checked(EconomyRates.RateMicroGPerSec(species,stage,dragon.Mutation)*HabitatTiers.GoldPercent(HabitatTiers.TierOf(state,dragon))/100);
                string id=dragon.Location.HabitatId;
                rates[id]=checked(rates[id]+rate);
            }
            return rates;
        }
    }
}
