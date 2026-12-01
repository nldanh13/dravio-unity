using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Persistence;
using Dravio.Persistence.Json;
using Dravio.Persistence.Schema;

namespace Dravio.Platform
{
    public enum CloudWriteStatus { Saved, Conflict, Invalid }
    public sealed class CloudBackupException : Exception
    {
        public CloudBackupException(string message):base(message){}
    }
    public sealed class CloudAccount
    {
        internal CloudAccount(Guid userId,string token,Uri origin){UserId=userId;Token=token;Origin=origin;}
        public Guid UserId{get;}
        internal string Token{get;}
        internal Uri Origin{get;}
    }
    public sealed class CloudSnapshot
    {
        internal CloudSnapshot(long revision,string payload){Revision=revision;Payload=payload;}
        public long Revision{get;}
        public string Payload{get;}
    }
    public readonly struct CloudWriteResult
    {
        internal CloudWriteResult(CloudWriteStatus status,long revision){Status=status;Revision=revision;}
        public CloudWriteStatus Status{get;}
        public long Revision{get;}
    }

    /// <summary>Opt-in personal backup transport, NOT authoritative online progression.
    /// No local save changes, retries, persistent tokens, or implicit account linking.</summary>
    public sealed class CloudBackupClient : IDisposable
    {
        const long MaxRevision=9007199254740991L;
        // JSON-encoded envelope can expand; enforce a separate bounded wire size.
        const int MaxResponse=32*1024*1024;
        readonly Uri origin;
        readonly string publishableKey;
        readonly HttpClient http;
        public CloudBackupClient(string projectUrl,string key):this(projectUrl,key,new HttpClientHandler{AllowAutoRedirect=false}){}
        public CloudBackupClient(string projectUrl,string key,HttpMessageHandler handler)
        {
            if(!Uri.TryCreate(projectUrl,UriKind.Absolute,out var url)||url.Scheme!=Uri.UriSchemeHttps||
                !string.IsNullOrEmpty(url.UserInfo)||url.AbsolutePath!="/"||url.Query!=""||url.Fragment!="")
                throw new ArgumentException("HTTPS project origin required",nameof(projectUrl));
            if(string.IsNullOrEmpty(key)||!key.StartsWith("sb_publishable_",StringComparison.Ordinal)||key.IndexOfAny(new[]{'\r','\n',' '})>=0)
                throw new ArgumentException("Use a Supabase publishable key only",nameof(key));
            origin=url;publishableKey=key;
            http=new HttpClient(handler??throw new ArgumentNullException(nameof(handler)),true);
        }
        public void Dispose()=>http.Dispose();
        static string Str(JsonObject o,string key)=>(o?.Get(key) as JsonString)?.Value;
        static long Revision(JsonObject o)
        {
            var n=o?.Get("revision") as JsonNumber;
            if(n==null||double.IsNaN(n.Value)||n.Value<0||n.Value>MaxRevision||Math.Floor(n.Value)!=n.Value)
                throw new CloudBackupException("Invalid cloud revision");
            return (long)n.Value;
        }
        static JsonObject Object(JsonValue v)=>v as JsonObject??throw new CloudBackupException("Invalid cloud response");
        static void CheckPayload(string payload)
        {
            var parsed=SaveFile.Parse(payload);
            if(!parsed.Ok||parsed.Save.MigratedFrom.HasValue)
                throw new CloudBackupException("Save is invalid or requires local migration/update");
        }
        void CheckAccount(CloudAccount account)
        {
            if(account==null||account.Origin!=origin||account.UserId==Guid.Empty||string.IsNullOrWhiteSpace(account.Token))
                throw new CloudBackupException("Sign in to this project first");
        }
        async Task<JsonValue> Send(HttpMethod method,string path,JsonObject data,CloudAccount account,CancellationToken cancel)
        {
            using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(cancel))
            using(var req=new HttpRequestMessage(method,new Uri(origin,path)))
            {
                deadline.CancelAfter(TimeSpan.FromSeconds(30));
                req.Headers.TryAddWithoutValidation("apikey",publishableKey);
                if(account!=null)req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",account.Token);
                if(data!=null)req.Content=new StringContent(JsonWriter.Stringify(data),Encoding.UTF8,"application/json");
                try
                {
                    using(var res=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,deadline.Token).ConfigureAwait(false))
                    {
                        if(!res.IsSuccessStatusCode)
                            throw new CloudBackupException(res.StatusCode==HttpStatusCode.Unauthorized||res.StatusCode==HttpStatusCode.Forbidden
                                ?"Cloud authentication or permission denied":"Cloud request failed ("+(int)res.StatusCode+")");
                        if(res.Content.Headers.ContentLength>MaxResponse)throw new CloudBackupException("Cloud response too large");
                        using(var stream=await res.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using(var bytes=new MemoryStream())
                        {
                            var buffer=new byte[8192];int read;
                            while((read=await stream.ReadAsync(buffer,0,buffer.Length,deadline.Token).ConfigureAwait(false))>0)
                            {
                                if(bytes.Length+read>MaxResponse)throw new CloudBackupException("Cloud response too large");
                                bytes.Write(buffer,0,read);
                            }
                            if(!JsonParser.TryParse(Encoding.UTF8.GetString(bytes.ToArray()),out var parsed))
                                throw new CloudBackupException("Invalid cloud response");
                            return parsed;
                        }
                    }
                }
                catch(HttpRequestException){throw new CloudBackupException("Cloud network request failed");}
                catch(IOException){throw new CloudBackupException("Cloud response interrupted");}
            }
        }
        // Signup may return an obfuscated existing-user response. Never treat it as login.
        public async Task RequestRegistrationAsync(string email,string password,CancellationToken cancel=default)
        {
            if(string.IsNullOrWhiteSpace(email)||string.IsNullOrEmpty(password))throw new ArgumentException("Credentials required");
            var data=new JsonObject().Set("email",JsonValue.From(email.Trim())).Set("password",JsonValue.From(password));
            Object(await Send(HttpMethod.Post,"/auth/v1/signup",data,null,cancel).ConfigureAwait(false));
        }
        // Auth account must already exist and satisfy project email-confirmation policy.
        // Password is never stored by this client. Session is in-memory and may expire.
        public async Task<CloudAccount> SignInAsync(string email,string password,CancellationToken cancel=default)
        {
            if(string.IsNullOrWhiteSpace(email)||string.IsNullOrEmpty(password))throw new ArgumentException("Credentials required");
            var data=new JsonObject().Set("email",JsonValue.From(email)).Set("password",JsonValue.From(password));
            var result=Object(await Send(HttpMethod.Post,"/auth/v1/token?grant_type=password",data,null,cancel).ConfigureAwait(false));
            var token=Str(result,"access_token");var user=result.Get("user") as JsonObject;
            if(!Guid.TryParse(Str(user,"id"),out var id)||id==Guid.Empty||string.IsNullOrWhiteSpace(token)||token.IndexOfAny(new[]{'\r','\n',' '})>=0)
                throw new CloudBackupException("Invalid account response");
            return new CloudAccount(id,token,origin);
        }
        // Null means no cloud row; failures are exceptions, never interpreted as an empty account.
        public async Task<CloudSnapshot> ReadAsync(CloudAccount account,CancellationToken cancel=default)
        {
            CheckAccount(account);
            var result=await Send(HttpMethod.Get,"/rest/v1/dravio_cloud_backups?select=user_id,revision,payload&user_id=eq."+account.UserId.ToString("D"),null,account,cancel).ConfigureAwait(false);
            if(!(result is JsonArray rows)||rows.Count>1)throw new CloudBackupException("Invalid backup response");
            if(rows.Count==0)return null;
            var row=Object(rows[0]);var payload=Str(row,"payload");long revision=Revision(row);
            if(!Guid.TryParse(Str(row,"user_id"),out var owner)||owner!=account.UserId||revision==0)
                throw new CloudBackupException("Cloud owner or revision mismatch");
            CheckPayload(payload);return new CloudSnapshot(revision,payload);
        }
        // Explicit expected revision, exact immutable payload, caller-generated operation ID.
        // After lost response retry ONLY the same revision, ID and payload. On conflict read
        // and show both copies to the player; never silently overwrite using the new revision.
        public async Task<CloudWriteResult> WriteAsync(CloudAccount account,long expected,Guid requestId,string payload,CancellationToken cancel=default)
        {
            CheckAccount(account);
            if(expected<0||expected>=MaxRevision||requestId==Guid.Empty)throw new ArgumentException("Invalid write request");
            CheckPayload(payload);
            var data=new JsonObject().Set("p_expected",JsonValue.From(expected)).Set("p_request",JsonValue.From(requestId.ToString("D"))).Set("p_payload",JsonValue.From(payload));
            var result=Object(await Send(HttpMethod.Post,"/rest/v1/rpc/dravio_write_backup",data,account,cancel).ConfigureAwait(false));
            long revision=Revision(result);
            switch(Str(result,"status"))
            {
                case "saved":
                    if(revision!=expected+1)throw new CloudBackupException("Unexpected saved revision");
                    return new CloudWriteResult(CloudWriteStatus.Saved,revision);
                case "conflict":return new CloudWriteResult(CloudWriteStatus.Conflict,revision);
                case "invalid":return new CloudWriteResult(CloudWriteStatus.Invalid,revision);
                default:throw new CloudBackupException("Invalid write response");
            }
        }
    }
}
