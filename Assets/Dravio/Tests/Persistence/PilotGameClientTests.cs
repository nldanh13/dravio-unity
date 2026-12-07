using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Persistence.Json;
using Dravio.Persistence.Schema;
using Dravio.Persistence.Tests.Support;
using Dravio.Platform;
using NUnit.Framework;

namespace Dravio.Persistence.Tests
{
    public sealed class PilotGameClientTests
    {
        const string Auth="https://auth.example/";
        const string Api="https://game.example/";
        sealed class Handler:HttpMessageHandler
        {
            public Func<HttpRequestMessage,Task<HttpResponseMessage>> Next;
            public int Calls;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token){Calls++;return Next(req);}
        }
        static async Task<CloudAccount> Account()
        {
            var h=new Handler();
            h.Next=_=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(
                "{\"access_token\":\"test-token\",\"user\":{\"id\":\""+Guid.NewGuid().ToString("D")+"\"}}",Encoding.UTF8,"application/json")});
            using var auth=new CloudBackupClient(Auth,"sb_publishable_fake",h);
            return await auth.SignInAsync("test@example.com","test-password");
        }
        static HttpResponseMessage Response(string status,long rev,Guid? request=null,long collected=0,HttpStatusCode code=HttpStatusCode.OK)
        {
            string snapshot=null;
            if(status=="applied")
            {
                var s=PFix.Fresh();s.Revision=rev;
                if(request.HasValue)s.ProcessedRequestIds.Add(request.Value.ToString("D"));
                snapshot=SaveSchema.Serialize(s,PFix.T0);
            }
            var o=new JsonObject().Set("status",JsonValue.From(status)).Set("revision",JsonValue.From(rev))
                .Set("snapshot",JsonValue.From(snapshot)).Set("availableMicro",JsonValue.From(100L))
                .Set("collectedMicro",JsonValue.From(collected));
            return new HttpResponseMessage(code){Content=new StringContent(JsonWriter.Stringify(o),Encoding.UTF8,"application/json")};
        }
        [Test]
        public async Task OnlyTrustedOriginAndSameAuthProjectAllowed()
        {
            var a=await Account();var h=new Handler();
            Assert.Throws<ArgumentException>(()=>new PilotGameClient("http://game.example/",Auth,a,h,true));
            Assert.Throws<ArgumentException>(()=>new PilotGameClient("http://127.0.0.1:5080/",Auth,a,h));
            Assert.Throws<ArgumentException>(()=>new PilotGameClient(Api,"https://other.example/",a,h));
            using var local=new PilotGameClient("http://127.0.0.1:5080/",Auth,a,h,true);
        }
        [Test]
        public async Task LostResponseRetainsExactCommandAndDisablesNewMutations()
        {
            var a=await Account();var h=new Handler();using var c=new PilotGameClient(Api,Auth,a,h);var f=new PilotGameFlow(a);
            Assert.Throws<InvalidOperationException>(()=>f.Prepare(PilotAction.Collect,Guid.NewGuid()));
            h.Next=req=>{
                Assert.That(req.RequestUri.AbsolutePath,Is.EqualTo("/pilot/v1/state"));
                Assert.That(req.Headers.Authorization.Parameter,Is.EqualTo("test-token"));
                Assert.That(req.Content,Is.Null);
                return Task.FromResult(Response("applied",0));
            };
            f.Observe(await c.ReadAsync());
            var request=f.Prepare(PilotAction.Collect,Guid.NewGuid());
            string first=null;
            h.Next=async req=>{
                first=await req.Content.ReadAsStringAsync();
                var body=(JsonObject)JsonParser.Parse(first);
                Assert.That(body.Count,Is.EqualTo(7));
                Assert.That(((JsonString)body.Get("kind")).Value,Is.EqualTo("collect"));
                Assert.That(body.Get("userId"),Is.Null);
                Assert.That(body.Get("gold"),Is.Null);
                Assert.That(body.Get("time"),Is.Null);
                throw new HttpRequestException();
            };
            Assert.ThrowsAsync<PilotProtocolException>(async()=>await c.ExecuteAsync(request));
            f.Disconnect();
            Assert.That(f.Pending,Is.SameAs(request));Assert.That(f.View.Revision,Is.Zero);
            Assert.Throws<InvalidOperationException>(()=>f.Prepare(PilotAction.BuyFood,Guid.NewGuid(),packs:1));
            h.Next=async req=>{
                Assert.That(await req.Content.ReadAsStringAsync(),Is.EqualTo(first));
                return Response("applied",1,request.Id,100);
            };
            f.Complete(request,await c.ExecuteAsync(request));
            Assert.That(f.Connected,Is.True);Assert.That(f.Pending,Is.Null);Assert.That(f.View.Revision,Is.EqualTo(1));
            Assert.That(f.View.CollectedMicro,Is.EqualTo(100));
        }
        [Test]
        public async Task ConflictForcesReadAndDoesNotReplayAtNewRevision()
        {
            var a=await Account();var h=new Handler();using var c=new PilotGameClient(Api,Auth,a,h);var f=new PilotGameFlow(a);
            h.Next=_=>Task.FromResult(Response("applied",0));f.Observe(await c.ReadAsync());
            var request=f.Prepare(PilotAction.Refresh,Guid.NewGuid());
            h.Next=_=>Task.FromResult(Response("conflict",2,code:HttpStatusCode.Conflict));
            f.Complete(request,await c.ExecuteAsync(request));
            Assert.That(f.Pending,Is.Null);Assert.That(f.Connected,Is.False);Assert.That(f.View.Revision,Is.Zero);
            Assert.Throws<InvalidOperationException>(()=>f.Prepare(PilotAction.Refresh,Guid.NewGuid()));
            h.Next=_=>Task.FromResult(Response("applied",2));f.Observe(await c.ReadAsync());
            Assert.That(f.View.Revision,Is.EqualTo(2));
            Assert.That(h.Calls,Is.EqualTo(3));
        }
        [Test]
        public async Task InvalidReceiptsAndCrossAccountRequestsFailClosed()
        {
            var a=await Account();var h=new Handler();using var c=new PilotGameClient(Api,Auth,a,h);var f=new PilotGameFlow(a);
            h.Next=_=>Task.FromResult(Response("applied",0));f.Observe(await c.ReadAsync());
            var pending=f.Prepare(PilotAction.Refresh,Guid.NewGuid());
            h.Next=_=>Task.FromResult(Response("applied",1,Guid.NewGuid()));
            Assert.ThrowsAsync<PilotProtocolException>(async()=>await c.ExecuteAsync(pending));
            Assert.That(f.Pending,Is.SameAs(pending));
            using var other=new PilotGameClient(Api,Auth,await Account(),new Handler());
            Assert.Throws<ArgumentException>(()=>other.ExecuteAsync(pending));
            h.Next=_=>Task.FromResult(Response("applied",3,pending.Id));
            Assert.ThrowsAsync<PilotProtocolException>(async()=>await c.ExecuteAsync(pending));
        }
        [Test]
        public async Task SessionAcquisitionRequiresExplicitGenerationAndUsesStablePrivateKey()
        {
            var account=await Account();var h=new Handler();using var c=new PilotGameClient(Api,Auth,account,h);
            string key=null;
            h.Next=req=>{
                key=req.Headers.GetValues("X-Dravio-Play-Key").Single();
                Assert.That(key.Length,Is.EqualTo(64));
                Assert.That(req.Headers.Contains("X-Dravio-Takeover"),Is.False);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict){Content=new StringContent("{\"status\":\"occupied\",\"generation\":7}")});
            };
            var occupied=await c.AcquireAsync();Assert.That(occupied.Status,Is.EqualTo("occupied"));
            h.Next=req=>{
                Assert.That(req.Headers.GetValues("X-Dravio-Play-Key").Single(),Is.EqualTo(key));
                Assert.That(req.Headers.GetValues("X-Dravio-Takeover").Single(),Is.EqualTo("7"));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"status\":\"active\",\"generation\":8}")});
            };
            Assert.That((await c.AcquireAsync(occupied.Generation)).Generation,Is.EqualTo(8));
            h.Next=req=>Task.FromResult(new HttpResponseMessage((HttpStatusCode)423){Content=new StringContent("{}")});
            var e=Assert.ThrowsAsync<PilotProtocolException>(async()=>await c.ReadAsync());
            Assert.That(e.SessionLost,Is.True);
        }
        [Test]
        public async Task DeviceListUsesAccountAuthAndValidatesBoundedMetadata()
        {
            var account=await Account();var h=new Handler();var id=Guid.NewGuid();
            using var c=new PilotGameClient(Api,Auth,account,h,installationId:id,platform:"editor");
            h.Next=req=>{
                Assert.That(req.RequestUri.AbsolutePath,Is.EqualTo("/pilot/v1/session/acquire"));
                Assert.That(req.Headers.GetValues("X-Dravio-Device").Single(),Is.EqualTo(id.ToString("D")));
                Assert.That(req.Headers.GetValues("X-Dravio-Platform").Single(),Is.EqualTo("editor"));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict){Content=new StringContent("{\"status\":\"deviceLimit\",\"generation\":4}")});
            };
            Assert.That((await c.AcquireAsync()).Status,Is.EqualTo("deviceLimit"));
            string device="{\"deviceId\":\""+id.ToString("D")+"\",\"platform\":\"editor\",\"lastSeenMs\":1760000000000,\"active\":false}";
            h.Next=req=>{
                Assert.That(req.Method,Is.EqualTo(HttpMethod.Get));
                Assert.That(req.RequestUri.AbsolutePath,Is.EqualTo("/pilot/v1/devices"));
                Assert.That(req.Headers.Authorization.Parameter,Is.EqualTo("test-token"));
                Assert.That(req.Headers.Contains("X-Dravio-Play-Key"),Is.False);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"devices\":["+device+"],\"events\":[]}")});
            };
            var list=await c.DevicesAsync();Assert.That(list.Devices.Single().Id,Is.EqualTo(id));
            h.Next=req=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"devices\":["+device+","+device+"],\"events\":[]}")});
            Assert.ThrowsAsync<PilotProtocolException>(async()=>await c.DevicesAsync());
            h.Next=req=>{
                Assert.That(req.Method,Is.EqualTo(HttpMethod.Delete));
                Assert.That(req.RequestUri.AbsolutePath,Is.EqualTo("/pilot/v1/devices/"+id.ToString("D")));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"status\":\"removed\"}")});
            };
            await c.RemoveDeviceAsync(id);
        }
        [Test]
        public async Task MissingStateIsExplicitAndEnrollmentSendsNoSave()
        {
            var a=await Account();var h=new Handler();using var c=new PilotGameClient(Api,Auth,a,h);var f=new PilotGameFlow(a);
            h.Next=_=>Task.FromResult(Response("notEnrolled",0,code:HttpStatusCode.NotFound));f.Observe(await c.ReadAsync());
            Assert.That(f.NotEnrolled,Is.True);
            h.Next=req=>{
                Assert.That(req.RequestUri.AbsolutePath,Is.EqualTo("/pilot/v1/enroll"));
                Assert.That(req.Content,Is.Null);return Task.FromResult(Response("applied",0));
            };
            f.Observe(await c.EnrollAsync());Assert.That(f.NotEnrolled,Is.False);Assert.That(f.View.Revision,Is.Zero);
        }
    }
}
