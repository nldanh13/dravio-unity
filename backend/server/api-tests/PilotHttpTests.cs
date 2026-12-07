using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Dravio.Domain.Core;
using Dravio.Persistence;
using Dravio.Server;
using Dravio.Server.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using NUnit.Framework;

namespace Dravio.Server.ApiTests;

public sealed class PilotHttpTests
{
    const long T0=1760000000000;
    static readonly Guid A=Guid.Parse("00000000-0000-4000-8000-000000000051");
    static readonly Guid B=Guid.Parse("00000000-0000-4000-8000-000000000052");
    static readonly Guid C=Guid.Parse("00000000-0000-4000-8000-000000000053");
    sealed class AuthHandler:HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token)
        {
            Assert.That(req.RequestUri.ToString(),Is.EqualTo("https://pilot-test.supabase.co/auth/v1/user"));
            Assert.That(req.Headers.GetValues("apikey").Single(),Is.EqualTo("sb_publishable_fake"));
            string bearer=req.Headers.Authorization?.Parameter;
            var uid=bearer switch{"a"=>A,"a2"=>A,"a3"=>A,"a4"=>A,"a5"=>A,"a6"=>A,"b"=>B,"c"=>C,"anonymous"=>A,"unconfirmed"=>A,_=>Guid.Empty};
            var status=bearer=="down"?HttpStatusCode.ServiceUnavailable:uid==Guid.Empty?HttpStatusCode.Unauthorized:HttpStatusCode.OK;
            return Task.FromResult(new HttpResponseMessage(status){Content=new StringContent(JsonSerializer.Serialize(new
            {
                id=uid,role="authenticated",email_confirmed_at=bearer=="unconfirmed"?null:"2026-01-01T00:00:00Z",is_anonymous=bearer=="anonymous",
                user_metadata=new{uid=B}
            }),Encoding.UTF8,"application/json")});
        }
    }
    static Guid Device(string token)=>Guid.Parse("00000000-0000-4000-8000-0000000000"+(token switch{"a"=> "61","a2"=>"62","a3"=>"63","a4"=>"64","a5"=>"65","a6"=>"66","b"=>"67",_=>"68"}));
    static async Task<(HttpStatusCode Status,JsonElement Body)> Send(HttpClient client,HttpMethod method,string route,string token=null,object body=null,long? takeover=null,bool omitKey=false)
    {
        using var req=new HttpRequestMessage(method,"/pilot/v1/"+route);
        if(token!=null)req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        if(!omitKey&&token!=null)req.Headers.Add("X-Dravio-Play-Key",new string(token=="a2"?'2':token=="a3"?'3':token=="a4"?'4':token=="a5"?'5':token=="a6"?'6':token=="b"?'b':'a',64));
        if(token!=null){req.Headers.Add("X-Dravio-Device",Device(token).ToString("D"));req.Headers.Add("X-Dravio-Platform","editor");}
        if(takeover.HasValue)req.Headers.Add("X-Dravio-Takeover",takeover.Value.ToString());
        if(body!=null)req.Content=JsonContent.Create(body);
        using var response=await client.SendAsync(req);
        Assert.That(response.Headers.CacheControl?.NoStore,Is.True);
        using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return(response.StatusCode,json.RootElement.Clone());
    }
    static long Revision(JsonElement r)=>r.GetProperty("revision").GetInt64();
    static Dravio.Domain.GameState State(JsonElement r)
    {
        var parsed=SaveFile.Parse(r.GetProperty("snapshot").GetString());
        Assert.That(parsed.Ok,Is.True);return parsed.Save.State;
    }
    [Test]
    public async Task AuthenticatedHttpRoundTripWithRealRestrictedPostgresStore()
    {
        // CI-only local PostgreSQL. No hosted project, no real tokens.
        string conn=Environment.GetEnvironmentVariable("DRAVIO_CI_DB")??throw new InvalidOperationException("CI DB required");
        using var data=NpgsqlDataSource.Create(conn);
        var store=new PostgresServerStateStore(()=>data.CreateConnection());
        var clock=new FixedClock(T0);var core=new ServerCommandCore(store,clock);
        using var authHttp=new HttpClient(new AuthHandler());
        var identity=new SupabaseIdentity(authHttp,"https://pilot-test.supabase.co","sb_publishable_fake");
        var builder=WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        PilotApi.Configure(builder);
        await using var app=builder.Build();
        PilotApi.Map(app,new PlaySessions(data,clock),identity,new[]{A,B});
        await app.StartAsync();
        try
        {
            using var client=new HttpClient{BaseAddress=new Uri(app.Urls.Single())};
            Assert.That((await Send(client,HttpMethod.Get,"state")).Status,Is.EqualTo(HttpStatusCode.Unauthorized));
            foreach(var bad in new[]{"bad","anonymous","unconfirmed"})
                Assert.That((await Send(client,HttpMethod.Post,"enroll",bad)).Status,Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await Send(client,HttpMethod.Post,"enroll","c")).Status,Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That((await Send(client,HttpMethod.Post,"enroll","down")).Status,Is.EqualTo(HttpStatusCode.ServiceUnavailable));
            Assert.That((int)(await Send(client,HttpMethod.Get,"state","a")).Status,Is.EqualTo(423));
            Assert.That((await Send(client,HttpMethod.Post,"session/acquire","a")).Status,Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await Send(client,HttpMethod.Post,"session/acquire","b")).Status,Is.EqualTo(HttpStatusCode.OK));
            var occupied=await Send(client,HttpMethod.Post,"session/acquire","a2");
            Assert.That(occupied.Status,Is.EqualTo(HttpStatusCode.Conflict));
            long generation=occupied.Body.GetProperty("generation").GetInt64();
            Assert.That((int)(await Send(client,HttpMethod.Post,"enroll","a2")).Status,Is.EqualTo(423));
            Assert.That((int)(await Send(client,HttpMethod.Get,"state","a",omitKey:true)).Status,Is.EqualTo(423));
            Assert.That((await Send(client,HttpMethod.Get,"state","a")).Status,Is.EqualTo(HttpStatusCode.NotFound));
            var first=await Send(client,HttpMethod.Post,"enroll","a");
            Assert.That(first.Status,Is.EqualTo(HttpStatusCode.OK));
            var second=await Send(client,HttpMethod.Post,"enroll","b");
            Assert.That(second.Status,Is.EqualTo(HttpStatusCode.OK));
            Assert.That(State(first.Body).SaveId,Is.Not.EqualTo(State(second.Body).SaveId));
            Assert.That((await Send(client,HttpMethod.Post,"enroll","a")).Body.GetProperty("snapshot").GetString(),Is.EqualTo(first.Body.GetProperty("snapshot").GetString()));
            var forged=await Send(client,HttpMethod.Post,"command","a",new{requestId=Guid.NewGuid(),expectedRevision=0,kind="refresh",userId=B,gold=9000});
            Assert.That(forged.Status,Is.EqualTo(HttpStatusCode.BadRequest));
            var egg=await Send(client,HttpMethod.Post,"command","a",new{requestId=Guid.NewGuid(),expectedRevision=0,kind="claimFirstEgg"});
            Assert.That(egg.Status,Is.EqualTo(HttpStatusCode.OK));
            Assert.That(State(egg.Body).Dragons.Count,Is.EqualTo(1));
            clock.Advance(3600000);
            var refresh=await Send(client,HttpMethod.Post,"command","a",new{requestId=Guid.NewGuid(),expectedRevision=1,kind="refresh"});
            Assert.That(refresh.Status,Is.EqualTo(HttpStatusCode.OK));
            Assert.That(refresh.Body.GetProperty("availableMicro").GetInt64(),Is.GreaterThan(0));
            var command=new{requestId=Guid.NewGuid(),expectedRevision=2,kind="collect"};
            var competing=new{requestId=Guid.NewGuid(),expectedRevision=2,kind="collect"};
            var outcomes=await Task.WhenAll(Send(client,HttpMethod.Post,"command","a",command),Send(client,HttpMethod.Post,"command","a",competing));
            Assert.That(outcomes.Count(x=>x.Status==HttpStatusCode.OK),Is.EqualTo(1));
            Assert.That(outcomes.Count(x=>x.Status==HttpStatusCode.Conflict),Is.EqualTo(1));
            var winner=outcomes[0].Status==HttpStatusCode.OK?command:competing;
            var receipt=outcomes.Single(x=>x.Status==HttpStatusCode.OK).Body;
            var retry=await Send(client,HttpMethod.Post,"command","a",winner);
            Assert.That(retry.Body.GetRawText(),Is.EqualTo(receipt.GetRawText()));
            Assert.That(receipt.GetProperty("collectedMicro").GetInt64(),Is.EqualTo(refresh.Body.GetProperty("availableMicro").GetInt64()));
            var bought=await Send(client,HttpMethod.Post,"command","a",new{requestId=Guid.NewGuid(),expectedRevision=3,kind="buyFood",packs=1});
            Assert.That(bought.Status,Is.EqualTo(HttpStatusCode.OK));
            Assert.That(State(bought.Body).Player.Gold.Micro,Is.LessThan(State(receipt).Player.Gold.Micro));
            var restarted=new ServerCommandCore(new PostgresServerStateStore(()=>data.CreateConnection()),clock);
            Assert.That(restarted.Read(A).Revision,Is.EqualTo(4));
            Assert.That(restarted.Read(A).Snapshot,Is.EqualTo(bought.Body.GetProperty("snapshot").GetString()));
            Assert.That(restarted.Read(B).Revision,Is.Zero);
            Assert.That((await Send(client,HttpMethod.Get,"state","b")).Body.GetProperty("snapshot").GetString(),Is.EqualTo(second.Body.GetProperty("snapshot").GetString()));
            Assert.That(Revision((await Send(client,HttpMethod.Get,"state","a")).Body),Is.EqualTo(4));
            var moved=await Send(client,HttpMethod.Post,"session/acquire","a2",takeover:generation);
            Assert.That(moved.Status,Is.EqualTo(HttpStatusCode.OK));
            Assert.That((int)(await Send(client,HttpMethod.Post,"command","a",new{requestId=Guid.NewGuid(),expectedRevision=4,kind="collect"})).Status,Is.EqualTo(423));
            Assert.That((int)(await Send(client,HttpMethod.Post,"session/heartbeat","a")).Status,Is.EqualTo(423));
            Assert.That((await Send(client,HttpMethod.Post,"session/acquire","a3",takeover:generation)).Status,Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(Revision((await Send(client,HttpMethod.Get,"state","a2")).Body),Is.EqualTo(4));
            Assert.That((await Send(client,HttpMethod.Post,"session/release","a2")).Status,Is.EqualTo(HttpStatusCode.OK));
            Assert.That((int)(await Send(client,HttpMethod.Get,"state","a2")).Status,Is.EqualTo(423));
            Assert.That((await Send(client,HttpMethod.Post,"session/acquire","a3")).Status,Is.EqualTo(HttpStatusCode.OK));
            var current=await Send(client,HttpMethod.Post,"session/heartbeat","a3");
            long currentGen=current.Body.GetProperty("generation").GetInt64();
            var race=await Task.WhenAll(Send(client,HttpMethod.Post,"session/acquire","a",takeover:currentGen),
                Send(client,HttpMethod.Post,"session/acquire","a2",takeover:currentGen));
            Assert.That(race.Count(x=>x.Status==HttpStatusCode.OK),Is.EqualTo(1));
            Assert.That(race.Count(x=>x.Status==HttpStatusCode.Conflict),Is.EqualTo(1));
            string winnerKey=race[0].Status==HttpStatusCode.OK?"a":"a2";
            string loserKey=winnerKey=="a"?"a2":"a";
            Assert.That((int)(await Send(client,HttpMethod.Get,"state",loserKey)).Status,Is.EqualTo(423));
            Assert.That(Revision((await Send(client,HttpMethod.Get,"state",winnerKey)).Body),Is.EqualTo(4));
            using(var expiryDb=data.OpenConnection())
            using(var expiry=new NpgsqlCommand("update dravio_private.play_session set expires_at=clock_timestamp()-interval '1 second' where user_id=@uid",expiryDb))
            {expiry.Parameters.AddWithValue("uid",A);expiry.ExecuteNonQuery();}
            Assert.That((int)(await Send(client,HttpMethod.Post,"session/heartbeat",winnerKey)).Status,Is.EqualTo(423));
            Assert.That((await Send(client,HttpMethod.Post,"session/acquire","a3")).Status,Is.EqualTo(HttpStatusCode.OK));
            TestContext.Progress.WriteLine("A01_SESSION: transfer, competing confirmations, release, expiry and old key fencing passed");

            var overview=await Send(client,HttpMethod.Get,"devices","a");
            Assert.That(overview.Body.GetProperty("devices").GetArrayLength(),Is.EqualTo(3));
            Assert.That(overview.Body.GetProperty("devices").EnumerateArray().Count(x=>x.GetProperty("active").GetBoolean()),Is.EqualTo(1));
            Assert.That((await Send(client,HttpMethod.Get,"devices","b")).Body.GetProperty("devices").GetArrayLength(),Is.EqualTo(1));
            Assert.That((await Send(client,HttpMethod.Delete,"devices/"+Device("b"),"a")).Status,Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That((await Send(client,HttpMethod.Delete,"devices/"+Device("a3"),"a")).Status,Is.EqualTo(HttpStatusCode.Conflict));
            long g=(await Send(client,HttpMethod.Post,"session/heartbeat","a3")).Body.GetProperty("generation").GetInt64();
            var fourth=await Send(client,HttpMethod.Post,"session/acquire","a4",takeover:g);
            var fifth=await Send(client,HttpMethod.Post,"session/acquire","a5",takeover:fourth.Body.GetProperty("generation").GetInt64());
            Assert.That(fifth.Status,Is.EqualTo(HttpStatusCode.OK));
            var capped=await Send(client,HttpMethod.Post,"session/acquire","a6",takeover:fifth.Body.GetProperty("generation").GetInt64());
            Assert.That(capped.Body.GetProperty("status").GetString(),Is.EqualTo("deviceLimit"));
            Assert.That((await Send(client,HttpMethod.Delete,"devices/"+Device("a2"),"a6")).Status,Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await Send(client,HttpMethod.Post,"session/acquire","a6",takeover:fifth.Body.GetProperty("generation").GetInt64())).Status,Is.EqualTo(HttpStatusCode.OK));
            var list=(await Send(client,HttpMethod.Get,"devices","a6")).Body;
            Assert.That(list.GetProperty("devices").GetArrayLength(),Is.EqualTo(5));
            Assert.That(list.GetProperty("events").EnumerateArray().Any(x=>x.GetProperty("kind").GetString()=="removed"),Is.True);
            Assert.That(list.GetProperty("events").GetArrayLength(),Is.LessThanOrEqualTo(20));
            TestContext.Progress.WriteLine("A03_DEVICES: cap, account isolation, active protection and security events passed");
            // The worker credential may not read the old cloud backup or auth table.
            using var db=data.OpenConnection();
            using var cmd=db.CreateCommand();cmd.CommandText="select count(*) from public.dravio_cloud_backups";
            Assert.Throws<PostgresException>(()=>cmd.ExecuteScalar());
            cmd.CommandText="select count(*) from auth.users";
            Assert.Throws<PostgresException>(()=>cmd.ExecuteScalar());
            TestContext.Progress.WriteLine("O02C_HTTP_POSTGRES: authenticated HTTP, isolated accounts, same-revision race, exact retry, spend and durable restart passed");
        }
        finally{await app.StopAsync();}
    }
}
