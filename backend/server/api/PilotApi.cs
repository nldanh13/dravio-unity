using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Dravio.Server.Api;

public sealed class WireCommand
{
    public required Guid RequestId{get;init;}
    public required long ExpectedRevision{get;init;}
    public required ServerCommandKind Kind{get;init;}
    public string Target{get;init;}
    public string Name{get;init;}
    public bool Enabled{get;init;}
    public int Packs{get;init;}
    public ServerCommand ToCommand()=>new(RequestId,ExpectedRevision,Kind,Target,Name,Enabled,Packs);
}

public static class PilotApi
{
    public const int MaxBodyBytes=16384;
    static readonly JsonSerializerOptions Wire=new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
        NumberHandling=JsonNumberHandling.Strict,
        Converters={new JsonStringEnumConverter(JsonNamingPolicy.CamelCase,allowIntegerValues:false)}
    };
    public static void Configure(WebApplicationBuilder b)
    {
        b.WebHost.ConfigureKestrel(o=>o.Limits.MaxRequestBodySize=MaxBodyBytes);
        b.Services.AddRateLimiter(o=>{
            o.RejectionStatusCode=429;
            o.GlobalLimiter=PartitionedRateLimiter.Create<HttpContext,string>(_=>
                RateLimitPartition.GetConcurrencyLimiter("pilot",_=>new ConcurrencyLimiterOptions{PermitLimit=16,QueueLimit=0}));
            o.AddPolicy("pilot-ip",ctx=>RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString()??"unknown",
                _=>new FixedWindowRateLimiterOptions{PermitLimit=60,Window=TimeSpan.FromMinutes(1),QueueLimit=0,AutoReplenishment=true}));
        });
    }
    static IResult Error(int code,string error)=>Results.Json(new{error},statusCode:code);
    static IResult Reply(ServerReply r)=>Results.Json(r,Wire,statusCode:r.Status switch
    {
        ServerStatus.Applied=>200,ServerStatus.Conflict=>409,ServerStatus.Invalid=>400,
        ServerStatus.Rejected=>422,ServerStatus.NotEnrolled=>404,_=>503
    });
    public static void Map(WebApplication app,PlaySessions sessions,IPilotIdentity identity,IEnumerable<Guid> allowed)
    {
        // No wildcard enrollment, no client-supplied UID or save import.
        var allowlist=allowed.Where(id=>id!=Guid.Empty).ToHashSet();
        app.UseRateLimiter();
        var group=app.MapGroup("/pilot/v1").RequireRateLimiting("pilot-ip");
        async Task<IResult> Authorized(HttpContext ctx,Func<Guid,Task<IResult>> execute)
        {
            ctx.Response.Headers.CacheControl="no-store";
            if(ctx.Request.Headers.Authorization.Count!=1||
                !AuthenticationHeaderValue.TryParse(ctx.Request.Headers.Authorization.ToString(),out var auth)||
                !string.Equals(auth.Scheme,"Bearer",StringComparison.OrdinalIgnoreCase)||string.IsNullOrEmpty(auth.Parameter))
                return Error(401,"authentication_required");
            try
            {
                var user=await identity.Verify(auth.Parameter,ctx.RequestAborted);
                if(user.Status==IdentityStatus.Unavailable)return Error(503,"auth_unavailable");
                if(user.Status!=IdentityStatus.Verified||user.Account==Guid.Empty)return Error(401,"invalid_session");
                if(!allowlist.Contains(user.Account))return Error(403,"pilot_not_allowed");
                return await execute(user.Account);
            }
            catch(PlaySessionLost){return Error(423,"play_session_lost");}
            catch(OperationCanceledException) when(ctx.RequestAborted.IsCancellationRequested){throw;}
            catch(Exception)
            {
                // Never log request bodies, bearer tokens, database secrets or raw save snapshots.
                return Error(503,"result_not_confirmed");
            }
        }
        string Key(HttpContext ctx)=>ctx.Request.Headers["X-Dravio-Play-Key"].Count==1
            ?PlaySessions.Hash(ctx.Request.Headers["X-Dravio-Play-Key"].ToString()):null;
        IResult WithPlay(HttpContext ctx,Guid uid,Func<ServerCommandCore,ServerReply> run)
        {
            var hash=Key(ctx);if(hash==null)return Error(423,"play_session_required");
            return Reply(sessions.WithLease(uid,hash,run));
        }
        IResult Lease(PlayLease lease)=>Results.Json(lease,Wire,statusCode:lease.Status=="occupied"||lease.Status=="deviceLimit"?409:200);
        group.MapPost("/session/acquire",(Func<HttpContext,Task<IResult>>)(ctx=>Authorized(ctx,id=>{
            var hash=Key(ctx);if(hash==null)return Task.FromResult(Error(400,"invalid_play_key"));
            if(ctx.Request.ContentLength is >0||ctx.Request.Headers.TransferEncoding.Count>0)
                return Task.FromResult(Error(400,"unexpected_body"));
            long? generation=null;
            if(ctx.Request.Headers.TryGetValue("X-Dravio-Takeover",out var raw))
            {
                if(raw.Count!=1||!long.TryParse(raw.ToString(),out long g)||g<0||g>9007199254740991L)
                    return Task.FromResult(Error(400,"invalid_generation"));
                generation=g;
            }
            if(ctx.Request.Headers["X-Dravio-Device"].Count!=1||!Guid.TryParse(ctx.Request.Headers["X-Dravio-Device"].ToString(),out var device)||device==Guid.Empty||
                ctx.Request.Headers["X-Dravio-Platform"].Count!=1||!PlaySessions.ValidPlatform(ctx.Request.Headers["X-Dravio-Platform"].ToString()))
                return Task.FromResult(Error(400,"invalid_device"));
            return Task.FromResult(Lease(sessions.Acquire(id,hash,generation,device,ctx.Request.Headers["X-Dravio-Platform"].ToString())));
        })));
        group.MapPost("/session/heartbeat",(Func<HttpContext,Task<IResult>>)(ctx=>Authorized(ctx,id=>{
            var hash=Key(ctx);return Task.FromResult(hash==null?Error(423,"play_session_required"):Lease(sessions.Heartbeat(id,hash)));
        })));
        group.MapPost("/session/release",(Func<HttpContext,Task<IResult>>)(ctx=>Authorized(ctx,id=>{
            var hash=Key(ctx);return Task.FromResult(hash==null?Error(423,"play_session_required"):Lease(sessions.Release(id,hash)));
        })));
        group.MapGet("/devices",(Func<HttpContext,Task<IResult>>)(ctx=>Authorized(ctx,id=>Task.FromResult(Results.Json(sessions.Devices(id),Wire)))));
        group.MapDelete("/devices/{device:guid}",(Func<HttpContext,Guid,Task<IResult>>)((ctx,device)=>Authorized(ctx,id=>{
            if(device==Guid.Empty)return Task.FromResult(Error(400,"invalid_device"));
            string status=sessions.RemoveDevice(id,device);
            return Task.FromResult(Results.Json(new{status},Wire,statusCode:status=="removed"?200:status=="activeDevice"?409:404));
        })));
        group.MapGet("/state",(Func<HttpContext,Task<IResult>>)(ctx=>Authorized(ctx,id=>Task.FromResult(WithPlay(ctx,id,core=>core.Read(id))))));
        group.MapPost("/enroll",(Func<HttpContext,Task<IResult>>)(ctx=>Authorized(ctx,id=>{
            if(ctx.Request.ContentLength is >0||ctx.Request.Headers.TransferEncoding.Count>0)
                return Task.FromResult(Error(400,"unexpected_body"));
            return Task.FromResult(WithPlay(ctx,id,core=>core.Enroll(id)));
        })));
        group.MapPost("/command",(Func<HttpContext,Task<IResult>>)(ctx=>Authorized(ctx,async id=>{
            if(!ctx.Request.HasJsonContentType())return Error(415,"json_required");
            if(ctx.Request.ContentLength>MaxBodyBytes)return Error(413,"body_too_large");
            WireCommand wire;
            try{wire=await ctx.Request.ReadFromJsonAsync<WireCommand>(Wire,ctx.RequestAborted);}
            catch(JsonException){return Error(400,"invalid_command");}
            catch(BadHttpRequestException e){return Error(e.StatusCode==413?413:400,"invalid_body");}
            if(wire==null)return Error(400,"invalid_command");
            return WithPlay(ctx,id,core=>core.Execute(id,wire.ToCommand()));
        })));
    }
}
