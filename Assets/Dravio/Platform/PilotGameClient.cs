using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Domain;
using Dravio.Persistence;
using Dravio.Persistence.Json;

namespace Dravio.Platform
{
    public enum PilotStatus { Applied, Conflict, Rejected, NotEnrolled, Invalid }
    public enum PilotAction { Refresh, ClaimFirstEgg, Collect, BuyFood, Pet, Rename, SetProduction, BuyUpgrade }
    public sealed class PilotProtocolException : Exception
    {
        public PilotProtocolException(string message,bool sessionLost=false):base(message){SessionLost=sessionLost;}
        public bool SessionLost{get;}
    }
    public sealed class PilotLease
    {
        internal PilotLease(string status,long generation){Status=status;Generation=generation;}
        public string Status{get;}
        public long Generation{get;}
    }
    public sealed class PilotReply
    {
        internal PilotReply(PilotStatus status,long revision,string snapshot,long available,long collected)
        {Status=status;Revision=revision;Snapshot=snapshot;AvailableMicro=available;CollectedMicro=collected;}
        public PilotStatus Status{get;}
        public long Revision{get;}
        public string Snapshot{get;}
        public long AvailableMicro{get;}
        public long CollectedMicro{get;}
        // Return a new view each time. No authoritative state is stored in GameSession.
        public GameState ReadView()=>Snapshot==null?null:SaveFile.Parse(Snapshot).Save.State;
    }
    public sealed class PilotRequest
    {
        internal PilotRequest(Guid account,long expected,Guid id,PilotAction action,string target,string name,bool enabled,int packs)
        {
            Account=account;Expected=expected;Id=id;Action=action;
            string kind=char.ToLowerInvariant(action.ToString()[0])+action.ToString().Substring(1);
            Body=JsonWriter.Stringify(new JsonObject().Set("requestId",JsonValue.From(id.ToString("D")))
                .Set("expectedRevision",JsonValue.From(expected)).Set("kind",JsonValue.From(kind))
                .Set("target",JsonValue.From(target)).Set("name",JsonValue.From(name))
                .Set("enabled",JsonValue.From(enabled)).Set("packs",JsonValue.From((long)packs)));
        }
        public Guid Account{get;}
        public Guid Id{get;}
        public long Expected{get;}
        public PilotAction Action{get;}
        internal string Body{get;}
    }
    /// <summary>Separate, opt-in pilot transport. Never imports an official state into a local save.</summary>
    public sealed partial class PilotGameClient : IDisposable
    {
        internal const long MaxRevision=9007199254740991L;
        const int MaxResponse=32*1024*1024;
        readonly Uri origin;
        readonly CloudAccount account;
        readonly HttpClient http;
        readonly string playKey=NewPlayKey();
        public Guid InstallationId{get;}
        readonly string platform;
        static string NewPlayKey(){var bytes=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();}
        public PilotGameClient(string endpoint,string authOrigin,CloudAccount account,bool allowLoopback=false,Guid installationId=default,string platform="other")
            :this(endpoint,authOrigin,account,new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false},allowLoopback,installationId,platform){}
        public PilotGameClient(string endpoint,string authOrigin,CloudAccount account,HttpMessageHandler handler,bool allowLoopback=false,Guid installationId=default,string platform="other")
        {
            if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var url)||url.AbsolutePath!="/"||
                url.Query!=""||url.Fragment!=""||url.UserInfo!=""||
                (url.Scheme!="https"&&!(allowLoopback&&url.Scheme=="http"&&url.Host=="127.0.0.1")))
                throw new ArgumentException("Use a trusted HTTPS origin, or explicit local loopback for Editor only");
            if(account==null||account.UserId==Guid.Empty||!Uri.TryCreate(authOrigin,UriKind.Absolute,out var auth)||
                auth.Scheme!="https"||auth!=account.Origin||string.IsNullOrWhiteSpace(account.Token))
                throw new ArgumentException("Wrong Auth project or account");
            origin=url;this.account=account;
            InstallationId=installationId==Guid.Empty?Guid.NewGuid():installationId;
            this.platform=platform;
            http=new HttpClient(handler??throw new ArgumentNullException(nameof(handler)),true);
        }
        public void Dispose()=>http.Dispose();
        static string Str(JsonObject o,string k)=>(o.Get(k) as JsonString)?.Value;
        static long Number(JsonObject o,string k)
        {
            var n=o.Get(k) as JsonNumber;
            if(n==null||double.IsNaN(n.Value)||n.Value<0||n.Value>MaxRevision||Math.Floor(n.Value)!=n.Value)
                throw new PilotProtocolException("Invalid server number");
            return (long)n.Value;
        }
        async Task<PilotReply> Send(HttpMethod method,string route,PilotRequest command,CancellationToken cancel)
        {
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel))
            using(var req=new HttpRequestMessage(method,new Uri(origin,"/pilot/v1/"+route)))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(30));
                req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",account.Token);
                req.Headers.Add("X-Dravio-Play-Key",playKey);
                if(command!=null)req.Content=new StringContent(command.Body,Encoding.UTF8,"application/json");
                try
                {
                    using(var res=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false))
                    {
                        int code=(int)res.StatusCode;
                        if(code==423)throw new PilotProtocolException("Play session lost",true);
                        if(code!=200&&code!=409&&code!=422&&code!=404&&code!=400)
                            throw new PilotProtocolException(code==401||code==403?"Session or pilot permission denied":"Server result not confirmed");
                        if(res.Content.Headers.ContentLength>MaxResponse)throw new PilotProtocolException("Response too large");
                        using(var stream=await res.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using(var bytes=new MemoryStream())
                        {
                            var buffer=new byte[8192];int n;
                            while((n=await stream.ReadAsync(buffer,0,buffer.Length,timeout.Token).ConfigureAwait(false))>0)
                            {
                                if(bytes.Length+n>MaxResponse)throw new PilotProtocolException("Response too large");
                                bytes.Write(buffer,0,n);
                            }
                            if(!JsonParser.TryParse(Encoding.UTF8.GetString(bytes.ToArray()),out var parsed)||!(parsed is JsonObject o))
                                throw new PilotProtocolException("Invalid server response");
                            var status=Str(o,"status");
                            PilotStatus mapped;
                            switch(code)
                            {
                                case 200: if(status!="applied")throw new PilotProtocolException("Unexpected status");mapped=PilotStatus.Applied;break;
                                case 409: if(status!="conflict")throw new PilotProtocolException("Unexpected status");mapped=PilotStatus.Conflict;break;
                                case 422: if(status!="rejected")throw new PilotProtocolException("Unexpected status");mapped=PilotStatus.Rejected;break;
                                case 404: if(status!="notEnrolled")throw new PilotProtocolException("Unexpected status");mapped=PilotStatus.NotEnrolled;break;
                                default: if(status!="invalid")throw new PilotProtocolException("Invalid response");mapped=PilotStatus.Invalid;break;
                            }
                            long rev=Number(o,"revision"),available=Number(o,"availableMicro"),collected=Number(o,"collectedMicro");
                            string snapshot=Str(o,"snapshot");
                            if(mapped==PilotStatus.Applied)
                            {
                                var save=SaveFile.Parse(snapshot);
                                if(!save.Ok||save.Save.MigratedFrom.HasValue||save.Save.State.Revision!=rev||
                                    (command!=null&&rev!=command.Expected+1))
                                    throw new PilotProtocolException("Invalid official snapshot");
                                if(command!=null&&!save.Save.State.ProcessedRequestIds.Contains(command.Id.ToString("D")))
                                    throw new PilotProtocolException("Receipt does not match command");
                                if((command==null||command.Action!=PilotAction.Collect)&&collected!=0)
                                    throw new PilotProtocolException("Unexpected collection");
                            }
                            else if(snapshot!=null||collected!=0)throw new PilotProtocolException("Unexpected failure payload");
                            return new PilotReply(mapped,rev,snapshot,available,collected);
                        }
                    }
                }
                catch(HttpRequestException){throw new PilotProtocolException("Network unavailable; result unknown");}
                catch(IOException){throw new PilotProtocolException("Response interrupted; result unknown");}
            }
        }
        async Task<PilotLease> LeaseAsync(string route,long? generation,CancellationToken cancel)
        {
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel))
            using(var req=new HttpRequestMessage(HttpMethod.Post,new Uri(origin,"/pilot/v1/session/"+route)))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",account.Token);
                req.Headers.Add("X-Dravio-Play-Key",playKey);
                if(route=="acquire"){req.Headers.Add("X-Dravio-Device",InstallationId.ToString("D"));req.Headers.Add("X-Dravio-Platform",platform);}
                if(generation.HasValue)req.Headers.Add("X-Dravio-Takeover",generation.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                using(var res=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false))
                {
                    int code=(int)res.StatusCode;
                    if(code==423)throw new PilotProtocolException("Play session lost",true);
                    if(code!=200&&code!=409)throw new PilotProtocolException("Session result not confirmed");
                    if(res.Content.Headers.ContentLength>8192)throw new PilotProtocolException("Session response too large");
                    using(var stream=await res.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using(var bytes=new MemoryStream())
                    {
                        var buffer=new byte[1024];int n;
                        while((n=await stream.ReadAsync(buffer,0,buffer.Length,timeout.Token).ConfigureAwait(false))>0)
                        {if(bytes.Length+n>8192)throw new PilotProtocolException("Session response too large");bytes.Write(buffer,0,n);}
                        if(!JsonParser.TryParse(Encoding.UTF8.GetString(bytes.ToArray()),out var parsed)||!(parsed is JsonObject o))
                            throw new PilotProtocolException("Invalid session response");
                        string status=Str(o,"status");
                        if(code==409?(route!="acquire"||(status!="occupied"&&status!="deviceLimit")):(status!=(route=="release"?"released":"active")))
                            throw new PilotProtocolException("Unexpected session response");
                        return new PilotLease(status,Number(o,"generation"));
                    }
                }
            }
        }
        public Task<PilotLease> AcquireAsync(long? confirmedGeneration=null,CancellationToken cancel=default)
            =>LeaseAsync("acquire",confirmedGeneration,cancel);
        public Task<PilotLease> HeartbeatAsync(CancellationToken cancel=default)=>LeaseAsync("heartbeat",null,cancel);
        public Task<PilotLease> ReleaseAsync(CancellationToken cancel=default)=>LeaseAsync("release",null,cancel);
        public Task<PilotReply> ReadAsync(CancellationToken cancel=default)=>Send(HttpMethod.Get,"state",null,cancel);
        public Task<PilotReply> EnrollAsync(CancellationToken cancel=default)=>Send(HttpMethod.Post,"enroll",null,cancel);
        public Task<PilotReply> ExecuteAsync(PilotRequest request,CancellationToken cancel=default)
        {
            if(request==null||request.Account!=account.UserId)throw new ArgumentException("Request belongs to another account");
            return Send(HttpMethod.Post,"command",request,cancel);
        }
    }

    /// <summary>Main-thread session state. A pending operation is immutable and blocks new commands.
    /// Only a confirmed response can change displayed official state; network loss is read-only.</summary>
    public sealed class PilotGameFlow
    {
        public CloudAccount Account{get;}
        public PilotReply View{get;private set;}
        public PilotRequest Pending{get;private set;}
        public bool Connected{get;private set;}
        public bool NotEnrolled{get;private set;}
        public PilotGameFlow(CloudAccount account){Account=account??throw new ArgumentNullException(nameof(account));}
        public void Disconnect(){Connected=false;NotEnrolled=false;}
        public void Observe(PilotReply reply)
        {
            if(reply==null)throw new ArgumentNullException(nameof(reply));
            if(reply.Status!=PilotStatus.Applied&&reply.Status!=PilotStatus.NotEnrolled)
                throw new PilotProtocolException("Read not confirmed");
            if(reply.Status==PilotStatus.Applied&&View!=null&&reply.Revision<View.Revision)
                throw new PilotProtocolException("Stale official state");
            View=reply.Status==PilotStatus.Applied?reply:null;
            NotEnrolled=reply.Status==PilotStatus.NotEnrolled;Connected=true;Pending=null;
        }
        public PilotRequest Prepare(PilotAction action,Guid id,string target=null,string name=null,bool enabled=false,int packs=0)
        {
            if(!Connected||View==null||Pending!=null||View.Revision>=PilotGameClient.MaxRevision||id==Guid.Empty||!Enum.IsDefined(typeof(PilotAction),action))
                throw new InvalidOperationException("Read official state before preparing a command");
            bool hasTarget=!string.IsNullOrWhiteSpace(target)&&target.Length<=64;
            bool valid=action switch
            {
                PilotAction.Refresh or PilotAction.ClaimFirstEgg or PilotAction.Collect=>target==null&&name==null&&!enabled&&packs==0,
                PilotAction.Pet or PilotAction.BuyUpgrade=>hasTarget&&name==null&&!enabled&&packs==0,
                PilotAction.Rename=>hasTarget&&(name?.Length??0)<=1024&&!enabled&&packs==0,
                PilotAction.SetProduction=>hasTarget&&name==null&&packs==0,
                PilotAction.BuyFood=>target==null&&name==null&&!enabled&&(packs==1||packs==5),
                _=>false
            };
            if(!valid)throw new ArgumentException("Invalid command");
            return Pending=new PilotRequest(Account.UserId,View.Revision,id,action,target,name,enabled,packs);
        }
        public void Complete(PilotRequest request,PilotReply reply)
        {
            if(!ReferenceEquals(Pending,request)||request==null||reply==null)throw new InvalidOperationException("Stale response");
            if(reply.Status==PilotStatus.Applied)
            {
                if(reply.Revision!=request.Expected+1)throw new PilotProtocolException("Unexpected revision");
                Observe(reply);return;
            }
            // Even a rejection may race another device. Require fresh read, never resubmit at a new revision.
            Pending=null;Disconnect();
        }
    }
}
