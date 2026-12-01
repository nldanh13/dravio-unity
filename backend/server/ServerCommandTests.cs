using System;
using System.Linq;
using System.Threading.Tasks;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Persistence;
using NUnit.Framework;

namespace Dravio.Server
{
    public sealed class ServerCommandTests
    {
        const long T0=1760000000000;
        static GameState State(ServerReply reply)
        {
            var r=SaveFile.Parse(reply.Snapshot);
            Assert.That(r.Ok,Is.True,r.ToString());
            return r.Save.State;
        }
        [Test]
        public void EnrollmentIsAccountScopedAndNeverAcceptsClientSave()
        {
            var core=new ServerCommandCore(new MemoryServerStateStore(),new FixedClock(T0));
            var a=Guid.NewGuid();var b=Guid.NewGuid();
            Assert.That(core.Read(a).Status,Is.EqualTo(ServerStatus.NotEnrolled));
            var first=core.Enroll(a);var second=core.Enroll(a);
            Assert.That(second.Snapshot,Is.EqualTo(first.Snapshot));
            Assert.That(State(first).Player.Gold,Is.EqualTo(InitialStateFactory.StartingGold));
            Assert.That(State(core.Enroll(b)).SaveId,Is.Not.EqualTo(State(first).SaveId));
            Assert.That(core.Execute(Guid.Empty,new(Guid.NewGuid(),0,ServerCommandKind.Refresh)).Status,Is.EqualTo(ServerStatus.Invalid));
        }
        [Test]
        public void ExternalPassiveGoldPreservesBiologyButDoesNotCreditLegacyWallet()
        {
            var initial=InitialStateFactory.Create("pilot",T0,Rng.Create(7));
            var clock=new FixedClock(T0+3600000);
            var old=CommandDispatcher.Dispatch(initial,new AdvanceTimeCommand("legacy",AdvanceMode.Offline),clock);
            var pilot=CommandDispatcher.DispatchWithExternalPassiveGold(initial,new AdvanceTimeCommand("pilot",AdvanceMode.Offline),clock);
            Assert.That(old.Ok&&pilot.Ok,Is.True);
            Assert.That(old.State.Player.Gold.Micro,Is.GreaterThan(initial.Player.Gold.Micro));
            Assert.That(pilot.State.Player.TotalGoldEarned.Micro,Is.EqualTo(initial.Player.TotalGoldEarned.Micro));
            Assert.That(pilot.State.Player.GoldRemainder,Is.EqualTo(initial.Player.GoldRemainder));
            Assert.That(pilot.Events.OfType<TimeAdvanced>().Sum(e=>e.GoldMicro),Is.Zero);
            Assert.That(old.Events.OfType<TimeAdvanced>().Sum(e=>e.GoldMicro),Is.GreaterThan(0));
            // Tutorial/achievement rewards are legitimate and need not equal starting balance.
            Assert.That(pilot.State.Player.Gold.Micro,Is.GreaterThanOrEqualTo(initial.Player.Gold.Micro));
            Assert.That(pilot.State.Dragons[0].XpSec,Is.EqualTo(old.State.Dragons[0].XpSec));
            Assert.That(pilot.State.OfflineReceipt.GoldMicro,Is.Zero);
            var again=CommandDispatcher.Dispatch(initial,new AdvanceTimeCommand("again",AdvanceMode.Offline),clock);
            Assert.That(again.State.Player.Gold.Micro,Is.EqualTo(old.State.Player.Gold.Micro));
        }
        [Test]
        public async Task ConcurrentCommandsOnlyOneMutationAndRetryReturnsSameReceipt()
        {
            var store=new MemoryServerStateStore();
            var core=new ServerCommandCore(store,new FixedClock(T0));
            var account=Guid.NewGuid();var initial=core.Enroll(account);
            var a=new ServerCommand(Guid.NewGuid(),initial.Revision,ServerCommandKind.Refresh);
            var b=a with {RequestId=Guid.NewGuid()};
            var replies=await Task.WhenAll(Task.Run(()=>core.Execute(account,a)),Task.Run(()=>core.Execute(account,b)));
            Assert.That(replies.Count(x=>x.Status==ServerStatus.Applied),Is.EqualTo(1));
            Assert.That(replies.Count(x=>x.Status==ServerStatus.Conflict),Is.EqualTo(1));
            var winner=replies[0].Status==ServerStatus.Applied?a:b;
            var receipt=replies.Single(x=>x.Status==ServerStatus.Applied);
            Assert.That(core.Execute(account,winner),Is.EqualTo(receipt));
            Assert.That(core.Execute(account,winner with {ExpectedRevision=receipt.Revision}).Status,Is.EqualTo(ServerStatus.Conflict));
            Assert.That(core.Read(account).Revision,Is.EqualTo(initial.Revision+1));
        }
        [Test]
        public void InvalidAndRejectedCommandsDoNotMutateTrustedState()
        {
            var core=new ServerCommandCore(new MemoryServerStateStore(),new FixedClock(T0));
            var account=Guid.NewGuid();var initial=core.Enroll(account);
            Assert.That(core.Execute(account,new(Guid.NewGuid(),initial.Revision,(ServerCommandKind)999)).Status,Is.EqualTo(ServerStatus.Invalid));
            Assert.That(core.Execute(account,new(Guid.NewGuid(),initial.Revision,ServerCommandKind.BuyFood,Packs:1000)).Status,Is.EqualTo(ServerStatus.Invalid));
            Assert.That(core.Execute(account,new(Guid.NewGuid(),initial.Revision,ServerCommandKind.Pet,"missing")).Status,Is.EqualTo(ServerStatus.Rejected));
            Assert.That(core.Read(account).Snapshot,Is.EqualTo(initial.Snapshot));
        }
        [Test]
        public void RateDerivationUsesCanonicalProductionEligibility()
        {
            var state=InitialStateFactory.Create("rates",T0,Rng.Create(7));
            var rates=ServerProductionRates.FromTrustedState(state);
            Assert.That(rates["origin_meadow"],Is.GreaterThan(0));
            state.ProductionDragonIds.Clear();
            Assert.That(ServerProductionRates.FromTrustedState(state)["origin_meadow"],Is.Zero);
        }
    }
}
