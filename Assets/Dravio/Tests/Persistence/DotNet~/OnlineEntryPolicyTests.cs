using Dravio.Online;
using NUnit.Framework;
namespace Dravio.Tests
{
    public sealed class OnlineEntryPolicyTests
    {
        [TestCase("S01",true)]
        [TestCase("S02",false)]
        [TestCase("s01",false)]
        [TestCase("",false)]
        [TestCase(null,false)]
        public void Only_real_world_is_selectable(string id,bool valid)=>Assert.That(OnlineEntryPolicy.IsServer(id),Is.EqualTo(valid));
        [TestCase(false,false,false,false,false)]
        [TestCase(false,true,false,false,false)]
        [TestCase(false,false,true,false,false)]
        [TestCase(false,false,true,true,false)]
        [TestCase(false,true,true,false,true)]
        [TestCase(true,false,true,true,true)]
        [TestCase(true,false,false,true,false)]
        [TestCase(true,false,true,false,false)]
        public void World_is_gated_by_verified_snapshot(bool prior,bool ready,bool snapshot,bool reconnecting,bool show)
            =>Assert.That(OnlineEntryPolicy.ShowWorld(prior,ready,snapshot,reconnecting),Is.EqualTo(show));
    }
}
