using System;
using System.Diagnostics;
using System.Text;
using Dravio.Persistence.Json;
using UnityEngine.Networking;

namespace Dravio.Online
{
    public enum OnlinePhase { Preflight, Login, ServerSelect, Checking, Occupied, Ready, Reconnecting, SessionEnded }

    /// <summary>Unity main-thread pump. No disk save, domain tick or optimistic mutation.
    /// A lost lease is sticky until a new explicit takeover. One in-flight HTTP call at a time.</summary>
    public sealed class SeoulSession : IDisposable
    {
        readonly string key;
        readonly Stopwatch clock=Stopwatch.StartNew();
        UnityWebRequest request;
        UnityWebRequestAsyncOperation operation;
        Action<JsonValue> onSuccess;
        string access,refresh;
        long expires,nextCheck,delay=2000,generation,observed;
        long? initialClaim;
        bool startup,lost,disposed,signingOut,reachable=true,uncertain,healthChecked,entered;
        long probeStarted;
        public long? HealthRoundTripMs { get; private set; }
        public bool Reachable=>reachable;
        public bool CanProbe=>!disposed&&reachable&&!Busy&&Phase==OnlinePhase.Preflight&&Now>=nextCheck;
        public bool CanSignIn=>!disposed&&reachable&&!Busy&&healthChecked&&Phase==OnlinePhase.Login&&Now>=nextCheck;
        public bool CanEnterServer=>!disposed&&reachable&&!Busy&&access!=null&&!entered&&Phase==OnlinePhase.ServerSelect&&Now>=nextCheck;
        public bool CanTakeover=>!disposed&&entered&&reachable&&!Busy&&access!=null&&Now>=nextCheck&&(Phase==OnlinePhase.Occupied||Phase==OnlinePhase.SessionEnded);
        long received,manualCheckAt;
        public string LastAction { get; private set; }="";
        CareReceipt confirmedCare;
        // A receipt is presentation-only, consumed exactly once. Never persisted or used to change game state.
        public CareReceipt TakeCareReceipt(){var value=confirmedCare;confirmedCare=null;return value;}
        public long SnapshotAgeMs=>Math.Max(0,Now-received);
        public bool CanAct=>entered&&!disposed&&reachable&&!Busy&&!lost&&Phase==OnlinePhase.Ready&&World!=null&&expires>Now+60000;
        public OnlinePhase Phase { get; private set; }=OnlinePhase.Preflight;
        public ServerWorld World { get; private set; }
        public string Message { get; private set; }="";
        public bool Busy => request!=null;
        public long Generation => generation;
        long Now=>clock.ElapsedMilliseconds;
        public SeoulSession(string publishableKey)
        {
            if(!SeoulWire.ValidKey(publishableKey)) throw new ArgumentException("A Seoul publishable key is required");
            key=publishableKey;
        }
        static JsonObject Body()=>new JsonObject();
        static JsonObject Expected(long n)=>Body().Set("p_expected",JsonValue.From(n));
        static JsonObject GenerationBody(long n)=>Body().Set("p_generation",JsonValue.From(n));

        void Send(string path,JsonObject body,string bearer,Action<JsonValue> success,string method="POST")
        {
            if(!reachable)throw new InvalidOperationException("Network unavailable");
            if(disposed||Busy) throw new InvalidOperationException("Request already active or disposed");
            var r=new UnityWebRequest(SeoulWire.Url+path,method);
            try
            {
                if(body!=null)r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonWriter.Stringify(body)));
                r.downloadHandler=new DownloadHandlerBuffer();
                if(body!=null)r.SetRequestHeader("Content-Type","application/json");
                r.SetRequestHeader("apikey",key);
                if(!string.IsNullOrEmpty(bearer)) r.SetRequestHeader("Authorization","Bearer "+bearer);
                r.timeout=12;r.redirectLimit=0;
                operation=r.SendWebRequest();request=r;onSuccess=success;
            }
            catch{r.Dispose();throw;}
        }
        void Rpc(string name,JsonObject body,Action<JsonValue> success)=>Send("/rest/v1/rpc/dravio_"+name,body,access,success);
        void Reset(string message)
        {
            access=refresh=null;expires=0;generation=observed=0;startup=lost=false;initialClaim=null;World=null;
            confirmedCare=null;
            entered=false;Phase=healthChecked?OnlinePhase.Login:OnlinePhase.Preflight;Message=message;nextCheck=0;delay=2000;uncertain=false;LastAction="";
        }
        void Retry(string message,long wait=0)
        {
            Message=message;
            if(signingOut){signingOut=false;Reset("Đã thoát cục bộ; chưa xác nhận thu hồi phiên trên máy chủ.");return;}
            if(access==null){Reset(message);nextCheck=Now+wait;return;}
            Phase=!entered?OnlinePhase.ServerSelect:lost?OnlinePhase.SessionEnded:OnlinePhase.Reconnecting;
            nextCheck=Now+Math.Max(wait,delay);delay=Math.Min(30000,delay*2);
        }
        public void SetReachable(bool online)
        {
            if(disposed||reachable==online)return;
            reachable=online;
            if(!online)
            {
                if(Busy)
                {
                    try{request.Abort();}finally{request.Dispose();}
                    request=null;operation=null;onSuccess=null;
                }
                Retry("Mất mạng. Không gửi lệnh gameplay.");
            }
            else if(access!=null&&!lost){Phase=entered?OnlinePhase.Reconnecting:OnlinePhase.ServerSelect;nextCheck=Math.Max(nextCheck,Now);}
        }
        public void Tick(bool visible=true)
        {
            if(disposed||!reachable)return;
            if(Busy)
            {
                if(!operation.isDone)return;
                var r=request;var done=onSuccess;
                request=null;operation=null;onSuccess=null;
                long code=r.responseCode;var result=r.result;
                bool healthRequest=r.url==SeoulWire.Url+"/auth/v1/health";
                bool authRequest=r.url.StartsWith(SeoulWire.Url+"/auth/v1/token",StringComparison.Ordinal);
                long retryWait=10000;
                if(code==429&&long.TryParse(r.GetResponseHeader("Retry-After"),out long seconds))retryWait=Math.Max(10000,Math.Min(300,Math.Max(0,seconds))*1000);
                string response=r.downloadHandler?.text;
                r.Dispose();
                try
                {
                    if(result!=UnityWebRequest.Result.Success)
                    {
                        if(signingOut){Retry("Đăng xuất chưa xác nhận");return;}
                        if(healthRequest){HealthRoundTripMs=null;healthChecked=false;Reset(code==401||code==403?"Cấu hình kết nối không được chấp nhận.":"Chưa kết nối được dịch vụ xác thực Seoul.");nextCheck=Now+(code==429?retryWait:2000);return;}
                        if(code==401||code==403||(authRequest&&(code==400||code==422))){Reset("Xác thực không thành công. Đăng nhập lại.");return;}
                        Retry(code==429?"Máy chủ giới hạn yêu cầu.":"Không kết nối được với máy chủ.",code==429?retryWait:0);return;
                    }
                    done(healthRequest||code==204||string.IsNullOrEmpty(response)?JsonValue.Null:JsonParser.Parse(response));
                }
                catch { Retry("Phản hồi máy chủ không hợp lệ."); }
                return;
            }
            if(visible && entered && access!=null && !lost && (Phase==OnlinePhase.Ready||Phase==OnlinePhase.Reconnecting||Phase==OnlinePhase.Checking) && Now>=nextCheck)
                Safe(Check);
        }
        void Safe(Action action)
        {
            try{action();}catch{Retry("Không thể hoàn thành yêu cầu.");}
        }
        void SetTokens(JsonValue value)
        {
            var o=SeoulWire.Object(value);
            string a=SeoulWire.Text(o,"access_token"),r=SeoulWire.Text(o,"refresh_token");
            long ttl=SeoulWire.Int(o,"expires_in");
            if(string.IsNullOrWhiteSpace(a)||string.IsNullOrWhiteSpace(r)||ttl==0||ttl>86400)throw new FormatException();
            access=a;refresh=r;expires=Now+ttl*1000;
        }
        public void Probe()
        {
            if(!CanProbe)return;
            probeStarted=Now;HealthRoundTripMs=null;Message="Đang kiểm tra dịch vụ xác thực Seoul…";
            Safe(()=>Send("/auth/v1/health",null,null,_=>{
                healthChecked=true;HealthRoundTripMs=Math.Max(0,Now-probeStarted);
                Phase=OnlinePhase.Login;Message="Kết nối xác thực khả dụng.";delay=2000;nextCheck=0;
            },"GET"));
        }
        public void SignIn(string email,string password)
        {
            if(!CanSignIn)return;
            if(string.IsNullOrWhiteSpace(email)||string.IsNullOrEmpty(password)){Message="Nhập email và mật khẩu.";return;}
            startup=false;initialClaim=null;Message="Đang xác thực";Phase=OnlinePhase.Checking;
            Safe(()=>Send("/auth/v1/token?grant_type=password",Body().Set("email",JsonValue.From(email.Trim())).Set("password",JsonValue.From(password)),null,v=>{SetTokens(v);Phase=OnlinePhase.ServerSelect;Message="Chọn máy chủ để vào thế giới.";nextCheck=0;}));
        }
        public void EnterServer(string id)
        {
            if(!CanEnterServer||!OnlineEntryPolicy.IsServer(id))return;
            entered=true;startup=true;initialClaim=null;Phase=OnlinePhase.Checking;Message="Đang xác thực quyền chơi…";
            Safe(Check);
        }
        void Check()
        {
            if(!entered)throw new InvalidOperationException("Select the server first");
            if(expires<=Now+60000)
            {
                Send("/auth/v1/token?grant_type=refresh_token",Body().Set("refresh_token",JsonValue.From(refresh)),null,v=>{SetTokens(v);Status();});
            }
            else Status();
        }
        void Status()=>Rpc("play_status",Body(),v=>
        {
            var o=SeoulWire.Object(v);string s=SeoulWire.Text(o,"status");long g=SeoulWire.Int(o,"generation");
            observed=g;
            if(s=="active")
            {
                if(lost||(!startup&&generation!=0&&generation!=g)){End(g);return;}
                startup=false;initialClaim=null;generation=g;Load();
            }
            else if(s=="available"||s=="occupied")
            {
                if(startup&&s=="available"&&(!initialClaim.HasValue||initialClaim.Value==g)){initialClaim=g;Claim(g);return;}
                if(startup){startup=false;lost=true;initialClaim=null;World=null;Phase=OnlinePhase.Occupied;Message="Xác nhận quyền chơi trên thiết bị này.";return;}
                End(g);
            }
            else throw new FormatException();
        });
        void Claim(long expected)=>Rpc("play_claim",Expected(expected),v=>
        {
            var o=SeoulWire.Object(v);string s=SeoulWire.Text(o,"status");long g=SeoulWire.Int(o,"generation");
            observed=g;startup=false;initialClaim=null;
            if(s=="active"){generation=g;lost=false;Load();}
            else if(s=="conflict"){End(g);}
            else throw new FormatException();
        });
        void End(long current)
        {
            confirmedCare=null;observed=current;lost=true;startup=false;initialClaim=null;World=null;Phase=OnlinePhase.SessionEnded;
            Message="Phiên chơi không còn thuộc thiết bị này.";
        }
        public void Takeover()
        {
            if(!CanTakeover)return;
            Phase=OnlinePhase.Checking;Message="Đang chuyển quyền chơi";
            // Never auto-reclaim after an uncertain explicit claim; require another explicit action.
            lost=true;startup=false;initialClaim=null;
            Safe(()=>{
                if(expires<=Now+60000)
                    Send("/auth/v1/token?grant_type=refresh_token",Body().Set("refresh_token",JsonValue.From(refresh)),null,v=>{SetTokens(v);Claim(observed);});
                else Claim(observed);
            });
        }
        void Load(Action afterConfirmed=null)
        {
            if(!entered)throw new InvalidOperationException("Select the server first");
            Message="Đang tải tiến trình từ máy chủ…";
            Rpc("world_open_v5",GenerationBody(generation),v=>
        {
            var world=SeoulWire.ParseWorld(v);
            if(world==null){End(generation);return;}
            World=world;received=Now;Phase=OnlinePhase.Ready;Message=uncertain?"Đã đồng bộ lại. Kiểm tra kết quả lệnh trước khi thử lại.":"Đã kết nối · dữ liệu máy chủ";
            uncertain=false;delay=2000;nextCheck=Now+30000;
            afterConfirmed?.Invoke();
            });
        }
        public void Resume()
        {
            if(disposed||!entered||lost||access==null)return;
            if(Phase==OnlinePhase.Ready)
            {
                Phase=OnlinePhase.Reconnecting;Message="Đang xác minh lại phiên chơi…";
                // Respect existing throttling if the last manual check was very recent.
                nextCheck=Math.Max(Now,manualCheckAt);
            }
        }
        public void Refresh()
        {
            if(disposed||!entered||!reachable||Busy||access==null||Now<nextCheck&&Phase==OnlinePhase.Reconnecting)return;
            if((Phase==OnlinePhase.Ready||Phase==OnlinePhase.Reconnecting)&&Now>=manualCheckAt){manualCheckAt=Now+2000;Safe(Check);}
        }
        public void SignOut(bool allDevices=false)
        {
            if(disposed||Busy)return;
            if(access==null){Reset("");return;}
            var token=access;
            Reset("Đang đăng xuất");signingOut=true;
            if(!reachable){signingOut=false;Reset("Đã thoát cục bộ; chưa xác nhận thu hồi phiên trên máy chủ.");return;}
            Safe(()=>Send("/auth/v1/logout?scope="+(allDevices?"global":"local"),Body(),token,_=>{signingOut=false;Reset(allDevices?"Đã đăng xuất mọi thiết bị.":"Đã đăng xuất thiết bị này.");}));
        }
        static JsonObject Arg(JsonObject b,string key,string value)=>b.Set(key,JsonValue.From(value));
        JsonObject Command(long revision)=>GenerationBody(generation).Set("p_expected",JsonValue.From(revision)).Set("p_request",JsonValue.From(Guid.NewGuid().ToString("D")));
        JsonObject Receipt()=>GenerationBody(generation).Set("p_request",JsonValue.From(Guid.NewGuid().ToString("D")));
        ServerDragon Find(string id)
        {
            if(World!=null)foreach(var d in World.Dragons)if(d.Id==id)return d;
            return null;
        }
        void Act(string rpc,JsonObject body,Action<string> afterConfirmed=null)
        {
            if(!CanAct)return;
            uncertain=true;LastAction="Đang gửi "+rpc;
            Safe(()=>Rpc(rpc,body,v=>{
                string s=SeoulWire.Text(SeoulWire.Object(v),"status");
                if(s=="session_conflict"){uncertain=false;End(generation);return;}
                // Never automatically replay an uncertain mutation. Read authoritative state first.
                uncertain=false;Load(()=>{LastAction=rpc+": "+s;afterConfirmed?.Invoke(s);});
            }));
        }
        public void Collect(){if(CanAct&&World.AvailableMicro>0)Act("online_collect",Command(World.Revision));}
        public void Care(string id,bool pet)
        {
            if(!CanAct)return;var d=Find(id);if(d==null)return;
            if((pet?d.PetWait:d.FeedWait)>SnapshotAgeMs)return;
            Act("dragon_care",Arg(Arg(Command(d.Revision),"p_dragon",id),"p_action",pet?"pet":"feed"),status=>{
                confirmedCare=OnlineHudPolicy.CareFromResult(id,pet,status);
            });
        }
        public void Rename(string id,string name)
        {
            if(!CanAct)return;var d=Find(id);if(d==null)return;
            Act("dragon_rename",Arg(Arg(Command(d.Revision),"p_dragon",id),"p_name",string.IsNullOrWhiteSpace(name)?null:name.Trim()));
        }
        public void Place(string id,string habitat,bool producing)
        {
            if(!CanAct)return;var d=Find(id);if(d==null||habitat==null&&producing)return;
            Act("dragon_place",Arg(Arg(Command(d.Revision),"p_dragon",id),"p_habitat",habitat).Set("p_producing",JsonValue.From(producing)));
        }
        public void Discover(string habitat,string action)
        {
            if(!CanAct||(habitat!="origin_warm_rocks"&&habitat!="origin_pondbank")||(action!="profile"&&action!="survey"&&action!="unlock"))return;
            Act("origin_action",Arg(Arg(GenerationBody(generation),"p_habitat",habitat),"p_action",action));
        }
        public void BuyStarter(){if(CanAct&&World.EggStatus=="available")Act("starter_egg_buy",Command(World.Revision));}
        public void HatchStarter(string habitat)
        {
            if(!CanAct||World.EggStatus!="incubating"||World.EggWait>SnapshotAgeMs)return;
            Act("starter_egg_claim",Arg(Arg(Receipt(),"p_egg",World.EggId),"p_habitat",habitat));
        }
        public void Breed(string a,string b)
        {
            if(!CanAct||a==b||Find(a)==null||Find(b)==null||World.BreedEggId!=null)return;
            Act("breed_start",Arg(Arg(Command(World.Revision),"p_a",a),"p_b",b));
        }
        public void HatchBreed(string habitat)
        {
            if(!CanAct||World.BreedEggId==null||World.BreedWait>SnapshotAgeMs)return;
            Act("breed_claim",Arg(Arg(Receipt(),"p_egg",World.BreedEggId),"p_habitat",habitat));
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            if(request!=null){try{request.Abort();}finally{request.Dispose();}}
            request=null;operation=null;onSuccess=null;access=refresh=null;World=null;
        }
    }
}
