using NUnit.Framework;
using Dravio.Online;
namespace Dravio.Tests
{
    public sealed class OnlineHudPolicyTests
    {
        [TestCase(5000L,0L,5L)]
        [TestCase(5000L,4001L,1L)]
        [TestCase(5000L,5000L,0L)]
        [TestCase(5000L,5001L,0L)]
        [TestCase(1L,-1L,1L)]
        public void Countdown_is_clamped_and_rounded_up(long wait,long age,long expected)
        {
            Assert.That(OnlineHudPolicy.RemainingSeconds(wait,age),Is.EqualTo(expected));
            Assert.That(OnlineHudPolicy.TimerReady(wait,age),Is.EqualTo(expected==0));
        }
        [TestCase("cared",true)]
        [TestCase("cooldown",false)]
        [TestCase("conflict",false)]
        [TestCase("session_conflict",false)]
        [TestCase(null,false)]
        public void Care_animation_requires_success(string result,bool accepted)
        {
            const string id="00000000-0000-0000-0000-000000000001";
            var receipt=OnlineHudPolicy.CareFromResult(id,true,result);
            Assert.That(receipt!=null,Is.EqualTo(accepted));
            if(accepted){Assert.That(receipt.DragonId,Is.EqualTo(id));Assert.That(receipt.Pet,Is.True);}
            Assert.That(OnlineHudPolicy.CareFromResult("not-a-uuid",true,result),Is.Null);
        }
        [Test]public void No_raw_rpc_status_in_player_feedback()
        {
            Assert.That(OnlineHudPolicy.Feedback("online_collect: collected"),Is.EqualTo("Đã nhận vàng."));
            Assert.That(OnlineHudPolicy.Feedback("unknown: unknown"),Does.Not.Contain("unknown"));
            Assert.That(OnlineHudPolicy.Feedback("Đang gửi dragon_care"),Is.Empty);
        }
    }
}
