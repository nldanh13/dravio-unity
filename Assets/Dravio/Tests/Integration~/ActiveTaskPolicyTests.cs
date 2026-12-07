using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Corner "running tasks" list: only timers the save holds, finished first, then soonest.</summary>
    public sealed class ActiveTaskPolicyTests
    {
        const long Now=1795000000000;
        static GameState New()=>InitialStateFactory.Create("active-tasks",Now,Rng.Create(3));

        [Test]
        public void A_new_save_has_no_running_task()
        {
            Assert.That(ActiveTaskPolicy.Rows(New(),Now,true),Is.Empty);
            Assert.That(ActiveTaskPolicy.Rows(null,Now,true),Is.Empty);
        }

        [Test]
        public void Real_expedition_shows_countdown_then_claim()
        {
            var s=New();
            s.Dragons[0].XpSec=SpeciesCatalog.Get(s.Dragons[0].SpeciesId).GrowthTimeSec;
            var uid=s.Dragons[0].Uid;
            var r=CommandDispatcher.Dispatch(s,new StartExpeditionCommand("go","origin_forest",uid),new FixedClock(Now));
            Assert.That(r.Ok,Is.True,r.Error?.ToString());
            var job=r.State.Expedition;

            var row=ActiveTaskPolicy.Rows(r.State,Now,true).Single();
            Assert.That((row.Kind,row.Id,row.FocusUid,row.Ready),Is.EqualTo((ActiveTaskPolicy.Kind.Expedition,job.Id,uid,false)));
            Assert.That(row.Title,Is.EqualTo("Thám hiểm · Rừng Khởi Nguyên"));
            Assert.That(row.RemainingMs,Is.EqualTo(job.FinishAtMs-Now));
            Assert.That(row.Status,Does.StartWith("Còn "));
            Assert.That(row.Progress,Is.EqualTo(0f));

            long half=Now+(job.FinishAtMs-Now)/2;
            Assert.That(ActiveTaskPolicy.Rows(r.State,half,false).Single().Progress,Is.EqualTo(.5f).Within(.01f));

            var done=ActiveTaskPolicy.Rows(r.State,job.FinishAtMs,false).Single();
            Assert.That((done.Ready,done.RemainingMs,done.Progress,done.Status),Is.EqualTo((true,0L,1f,"Back · claim reward")));
            Assert.That(r.State.Expedition.Status,Is.EqualTo(ExpeditionStatus.InProgress),"reading the list never mutates the save");
        }

        [Test]
        public void Finished_first_then_soonest_and_capped()
        {
            var s=New();
            var uid=s.Dragons[0].Uid;
            s.Expedition=new ExpeditionJob{Id="exp",RouteId="origin_forest",DragonUid=uid,StartedAtMs=Now,FinishAtMs=Now+900_000,Status=ExpeditionStatus.InProgress};
            s.BreedingNest=new BreedingEgg{Id="egg",SpeciesId=s.Dragons[0].SpeciesId,CreatedAtMs=Now-60_000,DurationMs=60_000,FinishAtMs=Now,Status=EggStatus.Incubating};
            s.HealthCases.Add(new HealthCase{CaseId="c1",DragonId=uid,Status=CaseStatus.Active,StartedAtMs=Now,DurationMs=120_000,FinishAtMs=Now+120_000});
            s.HealthCases.Add(new HealthCase{CaseId="queued",DragonId=uid,Status=CaseStatus.Queued});

            var rows=ActiveTaskPolicy.Rows(s,Now,true);
            Assert.That(rows.Select(x=>x.Id),Is.EqualTo(new[]{"egg","c1","exp"}),"ready egg first, then 2 min care, then 15 min expedition; queued case has no timer");
            Assert.That(rows[0].Status,Is.EqualTo("Sẵn sàng nở"));
            Assert.That(rows[0].FocusUid,Is.Null);
            Assert.That(rows[1].Title,Does.StartWith("Chăm sóc · "));
            Assert.That(ActiveTaskPolicy.Header(rows,true),Is.EqualTo("3 việc đang chạy · 1 xong"));
            Assert.That(ActiveTaskPolicy.Header(rows.Skip(1).Take(1).ToList(),false),Is.EqualTo("1 task"));

            for(int i=0;i<5;i++)
                s.HealthCases.Add(new HealthCase{CaseId="x"+i,DragonId=uid,Status=CaseStatus.Active,StartedAtMs=Now,DurationMs=60_000,FinishAtMs=Now+60_000});
            Assert.That(ActiveTaskPolicy.Rows(s,Now,true).Count,Is.EqualTo(ActiveTaskPolicy.MaxRows));
        }
    }
}
