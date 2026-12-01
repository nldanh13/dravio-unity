using Dravio.Online;
using NUnit.Framework;
namespace Dravio.Tests
{
    public sealed class OnlineWorldInteractionPolicyTests
    {
        [TestCase(true,true,true,true,25f,8f,true)]
        [TestCase(true,true,true,true,100f,8f,false)]
        [TestCase(false,true,true,true,0f,8f,false)]
        [TestCase(true,false,true,true,0f,8f,false)]
        [TestCase(true,true,false,true,0f,8f,false)]
        [TestCase(true,true,true,false,0f,8f,false)]
        public void Tap_does_not_conflict_with_ui_drag_or_pinch(bool start,bool end,bool same,bool single,float d,float slop,bool expected)
            =>Assert.That(OnlineWorldInteractionPolicy.AcceptTap(start,end,same,single,d,slop),Is.EqualTo(expected));
        [TestCase(true,true,false,true,true)]
        [TestCase(false,true,false,true,false)]
        [TestCase(true,false,false,true,false)]
        [TestCase(true,true,true,true,false)]
        [TestCase(true,true,false,false,false)]
        public void Movement_is_only_cosmetic_in_safe_ready_state(bool ready,bool live,bool interacting,bool safe,bool expected)
            =>Assert.That(OnlineWorldInteractionPolicy.CanWander(ready,live,interacting,safe),Is.EqualTo(expected));
        [TestCase("origin_meadow","origin_meadow",true,true)]
        [TestCase("origin_meadow","origin_warm_rocks",true,false)]
        [TestCase("origin_meadow",null,true,false)]
        [TestCase("origin_meadow","origin_meadow",false,false)]
        public void Spawn_is_retained_only_for_same_valid_habitat(string previous,string confirmed,bool valid,bool expected)
            =>Assert.That(OnlineWorldInteractionPolicy.RetainSpawn(previous,confirmed,valid),Is.EqualTo(expected));
    }
}
