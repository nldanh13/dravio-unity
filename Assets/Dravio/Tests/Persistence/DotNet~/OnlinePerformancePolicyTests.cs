using Dravio.Online;
using NUnit.Framework;
namespace Dravio.Tests
{
    public sealed class OnlinePerformancePolicyTests
    {
        [TestCase(false,true,false,60,30)]
        [TestCase(true,true,false,30,30)]
        [TestCase(true,true,false,60,60)]
        [TestCase(true,true,true,60,30)]
        [TestCase(true,false,false,60,15)]
        [TestCase(false,false,true,30,15)]
        [TestCase(true,true,false,999,30)]
        public void Render_cap_is_independent_of_server_ticks(bool admitted,bool foreground,bool mobile,int preference,int expected)
            =>Assert.That(OnlinePerformancePolicy.TargetFps(admitted,foreground,mobile,preference),Is.EqualTo(expected));
    }
}
