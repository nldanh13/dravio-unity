using System;
using System.Diagnostics;
using System.Text;
using Dravio.Persistence.Json;
using UnityEngine.Networking;

namespace Dravio.Online
{
    public enum OnlinePhase { Login, Checking, Occupied, Ready, Reconnecting, SessionEnded }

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
        bool startup,lost,disposed,signingOut;
        public OnlinePhase Phase { get; private set; }=OnlinePhase.Login;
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

        void Send(string path,JsonObject body,string bearer,Action<JsonValue> success)
        {
            if(disposed||Busy) throw new InvalidOperationException("Request already active or disposed");
            var r=new UnityWebRequest(SeoulWire.Url+path,"POST");
            try
            {
                r.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonWriter.Stringify(body)));
                r.downloadHandler=new DownloadHandlerBuffer();
                r.SetRequestHeader("Content-Type","application/json");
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
            Phase=OnlinePhase.Login;Message=message;nextCheck=0;delay=2000;
        }
        void Retry(string message,long wait=0)
        {
            Message=message;
            if(signingOut){signingOut=false;Reset("Đã thoát cục bộ; chưa xác nhận thu hồi phiên trên máy chủ.");return;}
            if(access==null){Reset(message);nextCheck=Now+wait;return;}
            Phase=lost?OnlinePhase.SessionEnded:OnlinePhase.Reconnecting;
            nextCheck=Now+Math.Max(wait,delay);delay=Math.Min(30000,delay*2);
        }
        public void Tick(bool visible=true)
        {
            if(disposed)return;
            if(Busy)
            {
                if(!operation.isDone)return;
                var r=request;var done=onSuccess;
                request=null;operation=null;onSuccess=null;
                long code=r.responseCode;var result=r.result;
                string response=r.downloadHandler?.text;
                r.Dispose();
                try
                {
                    if(result!=UnityWebRequest.Result.Success)
                    {
                        if(signingOut){Retry("Đăng xuất chưa xác nhận");return;}
                        if(code==401||code==403||(code==400&&(startup||Phase==OnlinePhase.Checking))){Reset("Xác thực không thành công. Đăng nhập lại.");return;}
                        Retry(code==429?"Máy chủ giới hạn yêu cầu.":"Không kết nối được với máy chủ.",code==429?10000:0);return;
                    }
                    done(code==204||string.IsNullOrEmpty(response)?JsonValue.Null:JsonParser.Parse(response));
                }
                catch { Retry("Phản hồi máy chủ không hợp lệ."); }
                return;
            }
            if(visible && access!=null && !lost && (Phase==OnlinePhase.Ready||Phase==OnlinePhase.Reconnecting||Phase==OnlinePhase.Checking) && Now>=nextCheck)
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
        public void SignIn(string email,string password)
        {
            if(disposed||Busy||Phase!=OnlinePhase.Login||Now<nextCheck)return;
            if(string.IsNullOrWhiteSpace(email)||string.IsNullOrEmpty(password)){Message="Nhập email và mật khẩu.";return;}
            startup=true;initialClaim=null;Message="Đang xác thực";Phase=OnlinePhase.Checking;
            Safe(()=>Send("/auth/v1/token?grant_type=password",Body().Set("email",JsonValue.From(email.Trim())).Set("password",JsonValue.From(password)),null,v=>{SetTokens(v);Check();}));
        }
        void Check()
        {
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
                if(startup){startup=false;initialClaim=null;World=null;Phase=OnlinePhase.Occupied;Message="Xác nhận quyền chơi trên thiết bị này.";return;}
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
            observed=current;lost=true;startup=false;initialClaim=null;World=null;Phase=OnlinePhase.SessionEnded;
            Message="Phiên chơi không còn thuộc thiết bị này.";
        }
        public void Takeover()
        {
            if(disposed||Busy||access==null||Now<nextCheck||(Phase!=OnlinePhase.Occupied&&Phase!=OnlinePhase.SessionEnded))return;
            Phase=OnlinePhase.Checking;Message="Đang chuyển quyền chơi";
            // Never auto-reclaim after an uncertain explicit claim; require another explicit action.
            lost=true;startup=false;initialClaim=null;
            Safe(()=>{
                if(expires<=Now+60000)
                    Send("/auth/v1/token?grant_type=refresh_token",Body().Set("refresh_token",JsonValue.From(refresh)),null,v=>{SetTokens(v);Claim(observed);});
                else Claim(observed);
            });
        }
        void Load()=>Rpc("world_open_v5",GenerationBody(generation),v=>
        {
            var world=SeoulWire.ParseWorld(v);
            if(world==null){End(generation);return;}
            World=world;Phase=OnlinePhase.Ready;Message="Đã kết nối · dữ liệu máy chủ";delay=2000;nextCheck=Now+30000;
        });
        public void Refresh()
        {
            if(disposed||Busy||access==null||Now<nextCheck&&Phase==OnlinePhase.Reconnecting)return;
            if(Phase==OnlinePhase.Ready||Phase==OnlinePhase.Reconnecting)Safe(Check);
        }
        public void SignOut()
        {
            if(disposed||Busy)return;
            if(access==null){Reset("");return;}
            var token=access;
            Reset("Đang đăng xuất");signingOut=true;
            Safe(()=>Send("/auth/v1/logout?scope=local",Body(),token,_=>{signingOut=false;Reset("Đã đăng xuất thiết bị này.");}));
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
