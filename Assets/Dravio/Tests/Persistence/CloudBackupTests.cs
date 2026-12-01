using System;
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
    public sealed class CloudBackupTests
    {
        static readonly Guid User=Guid.Parse("00000000-0000-4000-8000-000000000001");
        const string Origin="https://dravio-test.example/";
        const string Key="sb_publishable_fake_test_key";
        sealed class Handler : HttpMessageHandler
        {
            public int Calls;
            public Func<HttpRequestMessage,Task<HttpResponseMessage>> Next;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
            {Calls++;return Next(request);}
        }
        static HttpResponseMessage Reply(string body,HttpStatusCode status=HttpStatusCode.OK)
            =>new HttpResponseMessage(status){Content=new StringContent(body,Encoding.UTF8,"application/json")};
        static string Payload()=>SaveSchema.Serialize(PFix.Fresh(),PFix.T0);
        static async Task<CloudAccount> Login(CloudBackupClient client,Handler h)
        {
            h.Next=async req=>{
                Assert.That(req.RequestUri.AbsolutePath,Is.EqualTo("/auth/v1/token"));
                Assert.That(req.RequestUri.Query,Is.EqualTo("?grant_type=password"));
                Assert.That(req.Headers.Authorization,Is.Null);
                var data=(JsonObject)JsonParser.Parse(await req.Content.ReadAsStringAsync());
                Assert.That(((JsonString)data.Get("email")).Value,Is.EqualTo("test@example.com"));
                return Reply("{\"access_token\":\"fake-token\",\"user\":{\"id\":\""+User+"\"}}");
            };
            return await client.SignInAsync("test@example.com","fake-password");
        }
        [Test]
        public void RejectsNonHttpsAndPrivilegedKeys()
        {
            Assert.Throws<ArgumentException>(()=>new CloudBackupClient("http://example.com",Key));
            Assert.Throws<ArgumentException>(()=>new CloudBackupClient(Origin,"sb_secret_fake"));
            Assert.Throws<ArgumentException>(()=>new CloudBackupClient(Origin+"api/",Key));
        }
        [Test]
        public async Task RegistrationDoesNotCreateLocalSessionOrUploadSave()
        {
            var h=new Handler();using var c=new CloudBackupClient(Origin,Key,h);
            h.Next=async req=>{
                Assert.That(req.RequestUri.AbsolutePath,Is.EqualTo("/auth/v1/signup"));
                Assert.That(req.Headers.Authorization,Is.Null);
                var data=(JsonObject)JsonParser.Parse(await req.Content.ReadAsStringAsync());
                Assert.That(((JsonString)data.Get("email")).Value,Is.EqualTo("test@example.com"));
                return Reply("{\"id\":\""+User+"\"}");
            };
            await c.RequestRegistrationAsync("test@example.com","fake-password");
            Assert.That(h.Calls,Is.EqualTo(1));
        }
        [Test]
        public async Task FlowRequiresReadAndPreservesExactUploadAfterAmbiguousFailure()
        {
            var h=new Handler();using var c=new CloudBackupClient(Origin,Key,h);
            var account=await Login(c,h);var flow=new CloudBackupFlow(account);
            string payload=Payload();Guid operation=Guid.NewGuid();
            Assert.Throws<InvalidOperationException>(()=>flow.Prepare(payload,operation));
            h.Next=_=>Task.FromResult(Reply("[]"));
            flow.Observe(await c.ReadAsync(account));
            var pending=flow.Prepare(payload,operation);
            Assert.That(pending.Expected,Is.Zero);Assert.That(pending.UserId,Is.EqualTo(User));
            Assert.Throws<InvalidOperationException>(()=>flow.Prepare(payload,Guid.NewGuid()));
            string first=null;
            h.Next=async req=>{
                first=await req.Content.ReadAsStringAsync();
                throw new HttpRequestException();
            };
            Assert.ThrowsAsync<CloudBackupException>(async()=>await c.WriteAsync(account,pending.Expected,pending.RequestId,pending.Payload));
            Assert.That(flow.Pending,Is.SameAs(pending));
            h.Next=async req=>{
                Assert.That(await req.Content.ReadAsStringAsync(),Is.EqualTo(first));
                return Reply("{\"status\":\"saved\",\"revision\":1}");
            };
            flow.Complete(pending,await c.WriteAsync(account,pending.Expected,pending.RequestId,pending.Payload));
            Assert.That(flow.Pending,Is.Null);Assert.That(flow.Snapshot.Revision,Is.EqualTo(1));
            Assert.That(flow.Snapshot.Payload,Is.EqualTo(payload));
        }
        [Test]
        public async Task ConflictRequiresFreshReadAndNewExplicitConfirmation()
        {
            var h=new Handler();using var c=new CloudBackupClient(Origin,Key,h);
            var account=await Login(c,h);var flow=new CloudBackupFlow(account);
            h.Next=_=>Task.FromResult(Reply("[]"));flow.Observe(await c.ReadAsync(account));
            var pending=flow.Prepare(Payload(),Guid.NewGuid());
            h.Next=_=>Task.FromResult(Reply("{\"status\":\"conflict\",\"revision\":4}"));
            var result=await c.WriteAsync(account,pending.Expected,pending.RequestId,pending.Payload);
            flow.Complete(pending,result);
            Assert.That(flow.HasRead,Is.False);Assert.That(flow.Pending,Is.Null);Assert.That(flow.Snapshot,Is.Null);
            Assert.Throws<InvalidOperationException>(()=>flow.Prepare(Payload(),Guid.NewGuid()));
            Assert.Throws<InvalidOperationException>(()=>flow.Complete(pending,result));
        }
        [Test]
        public async Task ReadOnlyOwnRowAndPreserveExactSaveText()
        {
            var h=new Handler();using var c=new CloudBackupClient(Origin,Key,h);
            var account=await Login(c,h);string payload=Payload();
            h.Next=req=>{
                Assert.That(req.Headers.Authorization.Parameter,Is.EqualTo("fake-token"));
                Assert.That(req.RequestUri.Query,Does.Contain(User.ToString()));
                return Task.FromResult(Reply(JsonWriter.Stringify(new JsonArray().Add(new JsonObject()
                    .Set("user_id",JsonValue.From(User.ToString())).Set("revision",JsonValue.From(4L)).Set("payload",JsonValue.From(payload))))));
            };
            var snapshot=await c.ReadAsync(account);
            Assert.That(snapshot.Payload,Is.EqualTo(payload));Assert.That(snapshot.Revision,Is.EqualTo(4));
        }
        [Test]
        public async Task ConflictIsExplicitAndDoesNotRetryOrOverwrite()
        {
            var h=new Handler();using var c=new CloudBackupClient(Origin,Key,h);
            var account=await Login(c,h);string payload=Payload();Guid operation=Guid.NewGuid();
            h.Next=async req=>{
                Assert.That(req.RequestUri.AbsolutePath,Is.EqualTo("/rest/v1/rpc/dravio_write_backup"));
                var data=(JsonObject)JsonParser.Parse(await req.Content.ReadAsStringAsync());
                Assert.That(((JsonNumber)data.Get("p_expected")).Value,Is.EqualTo(3));
                Assert.That(((JsonString)data.Get("p_request")).Value,Is.EqualTo(operation.ToString()));
                Assert.That(((JsonString)data.Get("p_payload")).Value,Is.EqualTo(payload));
                return Reply("{\"status\":\"conflict\",\"revision\":4}");
            };
            var result=await c.WriteAsync(account,3,operation,payload);
            Assert.That(result.Status,Is.EqualTo(CloudWriteStatus.Conflict));Assert.That(result.Revision,Is.EqualTo(4));
            Assert.That(h.Calls,Is.EqualTo(2));
        }
        [Test]
        public async Task InvalidPayloadNeverSentAndFailureIsNotEmpty()
        {
            var h=new Handler();using var c=new CloudBackupClient(Origin,Key,h);var account=await Login(c,h);
            Assert.ThrowsAsync<CloudBackupException>(async()=>await c.WriteAsync(account,0,Guid.NewGuid(),"{}"));
            Assert.That(h.Calls,Is.EqualTo(1));
            h.Next=_=>Task.FromResult(Reply("[]",HttpStatusCode.Unauthorized));
            Assert.ThrowsAsync<CloudBackupException>(async()=>await c.ReadAsync(account));
            h.Next=_=>Task.FromResult(Reply("[]"));
            Assert.That(await c.ReadAsync(account),Is.Null);
        }
        [Test]
        public async Task AccountAndServerRevisionMustMatch()
        {
            var h=new Handler();using var c=new CloudBackupClient(Origin,Key,h);var account=await Login(c,h);
            using var other=new CloudBackupClient("https://other.example/",Key,new Handler());
            Assert.ThrowsAsync<CloudBackupException>(async()=>await other.ReadAsync(account));
            h.Next=_=>Task.FromResult(Reply("{\"status\":\"saved\",\"revision\":3}"));
            Assert.ThrowsAsync<CloudBackupException>(async()=>await c.WriteAsync(account,0,Guid.NewGuid(),Payload()));
            h.Next=_=>Task.FromResult(Reply("{\"status\":\"saved\",\"revision\":1}"));
            Assert.That((await c.WriteAsync(account,0,Guid.NewGuid(),Payload())).Status,Is.EqualTo(CloudWriteStatus.Saved));
        }
    }
}
