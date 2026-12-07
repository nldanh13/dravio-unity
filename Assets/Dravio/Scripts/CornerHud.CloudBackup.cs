using System;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Platform;
using Dravio.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    public sealed partial class CornerHud
    {
        RectTransform cloudPanel;
        InputField cloudEmail,cloudPassword;
        bool cloudRedraw,cloudBusy,cloudRetry,cloudRestore;
        CloudBackupClient cloudClient;
        CloudBackupFlow cloudFlow;
        CancellationTokenSource cloudLifetime;
        GameSession cloudSession;
        string cloudNotice="",cloudRestoreSaveId;

        void ResetCloudBackup()
        {
            if(cloudPassword!=null)cloudPassword.text="";
            if(cloudEmail!=null)cloudEmail.text="";
            cloudEmail=cloudPassword=null;
            cloudLifetime?.Cancel();cloudLifetime?.Dispose();cloudLifetime=null;
            ResetPilotGame();
            cloudClient?.Dispose();cloudClient=null;cloudFlow=null;cloudSession=null;
            cloudPanel=null;cloudBusy=cloudRetry=cloudRestore=false;cloudNotice="";cloudRestoreSaveId=null;
        }
        void OpenCloudBackup()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            CloseModal(true);ResetCloudBackup();
            if(host?.Session==null||host.Session.State==null)return;
            cloudSession=host.Session;cloudLifetime=new CancellationTokenSource();
            cloudClient=new CloudBackupClient(CloudProjectUrl,CloudPublishableKey);
            DrawCloudBackup();
#endif
        }
        bool CloudAlive(CancellationTokenSource life)
            =>this!=null&&life!=null&&cloudLifetime==life&&!life.IsCancellationRequested&&cloudSession!=null&&host!=null&&host.Session==cloudSession;
        string CloudText(string vi,string en)=>ui.Vietnamese?vi:en;
        void CloudStatus(string vi,string en)=>cloudNotice=CloudText(vi,en);

        // Rebuild only the same modal. A closed modal or destroyed HUD never receives callbacks.
        async void RunCloud(Func<CancellationToken,Task<Action>> operation)
        {
            if(cloudBusy||cloudLifetime==null||!CloudAlive(cloudLifetime))return;
            var life=cloudLifetime;cloudBusy=true;CloudStatus("Đang kết nối…","Connecting…");DrawCloudBackup();
            try
            {
                var apply=await operation(life.Token);
                if(CloudAlive(life))apply?.Invoke();
            }
            catch(Exception ex)
            {
                if(CloudAlive(life))
                {
                    if(pilotMode){pilotFlow?.Disconnect();if(ex is PilotProtocolException p&&p.SessionLost){pilotLeaseActive=false;pilotOccupiedGeneration=null;}}
                    if(cloudFlow?.Pending!=null)cloudRetry=true;
                    CloudStatus("Không xác nhận được kết quả. Kiểm tra mạng hoặc đăng nhập lại. Bản sao trên máy không đổi.",
                        "Result not confirmed. Check network or sign in again. Local save unchanged.");
                }
            }
            finally
            {
                if(CloudAlive(life)){cloudBusy=false;DrawCloudBackup();}
            }
        }
        InputField CloudInput(RectTransform p,string placeholder,float y,bool password)
        {
            var r=Panel(password?"Password":"Email",p,Color.white);Pin(r,new Vector2(0,1),new Vector2(24,y),new Vector2(752,56));
            var field=r.gameObject.AddComponent<InputField>();
            field.targetGraphic=r.GetComponent<Image>();
            var t=Write(r,"",20,Ink,FontStyle.Normal,TextAnchor.MiddleLeft,Vector2.zero,Vector2.one,new Vector2(12,4),new Vector2(-12,-4));
            var hint=Write(r,placeholder,19,Ink2,FontStyle.Italic,TextAnchor.MiddleLeft,Vector2.zero,Vector2.one,new Vector2(12,4),new Vector2(-12,-4));
            t.supportRichText=false;hint.supportRichText=false;t.raycastTarget=false;hint.raycastTarget=false;
            field.textComponent=t;field.placeholder=hint;field.lineType=InputField.LineType.SingleLine;
            field.contentType=password?InputField.ContentType.Password:InputField.ContentType.EmailAddress;
            field.characterLimit=password?128:254;
            return field;
        }
        void CloudCredentials(bool register)
        {
            if(cloudEmail==null||cloudPassword==null)return;
            string email=cloudEmail.text.Trim(),password=cloudPassword.text;cloudPassword.text="";
            if(string.IsNullOrWhiteSpace(email)||string.IsNullOrEmpty(password))
            {CloudStatus("Nhập email và mật khẩu.","Enter email and password.");DrawCloudBackup();return;}
            var client=cloudClient;
            RunCloud(async token=>{
                if(register)
                {
                    await client.RequestRegistrationAsync(email,password,token);
                    return ()=>CloudStatus("Yêu cầu đăng ký đã gửi. Kiểm tra email xác nhận rồi đăng nhập.",
                        "Registration request sent. Check confirmation email, then sign in.");
                }
                var account=await client.SignInAsync(email,password,token);
                return ()=>{cloudFlow=new CloudBackupFlow(account);CloudStatus("Đã đăng nhập. Đọc bản sao cloud trước khi ghi.","Signed in. Read cloud backup before writing.");};
            });
        }
        static string CloudDescription(string payload,bool vi)
        {
            var parsed=SaveFile.Parse(payload);
            if(!parsed.Ok)return vi?"Bản sao không hợp lệ":"Invalid backup";
            var s=parsed.Save;var preview=SaveFile.PreviewOf(s.State,s.SavedAtMs,s.MigratedFrom,s.Warnings);
            return (vi?"Rồng: ":"Dragons: ")+preview.DragonCount+" · "+(vi?"Tiến trình: ":"Game revision: ")+s.State.Revision+
                " · "+(vi?"Lưu: ":"Saved: ")+DateTimeOffset.FromUnixTimeMilliseconds(Math.Max(-62135596800000L,Math.Min(253402300799999L,s.SavedAtMs))).UtcDateTime.ToString("yyyy-MM-dd HH:mm")+" UTC";
        }
        void CloudRead()
        {
            var client=cloudClient;var flow=cloudFlow;if(flow==null)return;
            RunCloud(async token=>{
                var snapshot=await client.ReadAsync(flow.Account,token);
                return ()=>{flow.Observe(snapshot);cloudRetry=cloudRestore=false;
                    if(snapshot==null)CloudStatus("Chưa có bản sao cloud.","No cloud backup yet.");
                    else CloudStatus("Đã đọc bản sao. Hãy so sánh trước khi ghi hoặc khôi phục.","Backup loaded. Compare before upload or restore.");};
            });
        }
        void CloudPrepareUpload()
        {
            if(cloudFlow==null||!cloudFlow.HasRead||cloudSession.Status!=SessionStatus.Ready)return;
            cloudRestore=false;cloudRetry=false;
            try
            {
                cloudFlow.Prepare(cloudSession.ExportText(),Guid.NewGuid());
                CloudStatus("Xác nhận gửi bản sao trên máy vào tài khoản này. Bản cloud cũ sẽ được thay thế.",
                    "Confirm uploading this device's copy to this account. Existing cloud backup will be replaced.");
            }
            catch(Exception){CloudStatus("Không thể chuẩn bị bản sao.","Cannot prepare backup.");}
            DrawCloudBackup();
        }
        void CloudSendPrepared()
        {
            var client=cloudClient;var flow=cloudFlow;var pending=flow?.Pending;
            if(pending==null||cloudSession.Status!=SessionStatus.Ready||cloudSession.State?.SaveId!=pending.SaveId)
            {CloudStatus("Tiến trình đã đổi. Đọc lại cloud trước khi tiếp tục.","Save changed. Read cloud again before continuing.");DrawCloudBackup();return;}
            RunCloud(async token=>{
                var result=await client.WriteAsync(flow.Account,pending.Expected,pending.RequestId,pending.Payload,token);
                return ()=>{
                    flow.Complete(pending,result);cloudRetry=false;
                    if(result.Status==CloudWriteStatus.Saved)CloudStatus("Sao lưu thành công.","Backup saved.");
                    else if(result.Status==CloudWriteStatus.Conflict)CloudStatus("Thiết bị khác đã ghi. Đọc lại cloud và so sánh; không ghi đè tự động.","Another device wrote. Read again and compare; no automatic overwrite.");
                    else CloudStatus("Máy chủ từ chối bản sao. Đọc lại trước khi thử.","Server rejected backup. Read again before retrying.");
                };
            });
        }
        void CloudPrepareRestore()
        {
            if(cloudFlow?.Snapshot==null||cloudSession.Status!=SessionStatus.Ready||!cloudSession.Persistent)return;
            cloudRestore=true;cloudRestoreSaveId=cloudSession.State.SaveId;
            CloudStatus("Khôi phục sẽ thay tiến trình trên máy. Bản sao cục bộ cũ được lưu theo quy trình nhập file hiện có.",
                "Restore replaces local progress. The previous local copy is retained by the existing import process.");
            DrawCloudBackup();
        }
        void CloudConfirmRestore()
        {
            var snapshot=cloudFlow?.Snapshot;
            if(!cloudRestore||snapshot==null||!cloudSession.Persistent||cloudSession.Status!=SessionStatus.Ready||cloudSession.State?.SaveId!=cloudRestoreSaveId)
            {cloudRestore=false;CloudStatus("Tiến trình đã đổi; hãy xem lại.","Save changed; review again.");DrawCloudBackup();return;}
            cloudRestore=false;var session=cloudSession;
            try
            {
                session.PrepareImport(snapshot.Payload);
                if(session.ImportPreview==null)throw new InvalidOperationException();
                session.ConfirmImport();
                if(session.ImportError.HasValue||session.Status!=SessionStatus.Ready)throw new InvalidOperationException();
                CloudStatus("Đã khôi phục trên máy. Cloud không đổi.","Restored locally. Cloud unchanged.");
            }
            catch(Exception){session.CancelImport();CloudStatus("Khôi phục chưa được xác nhận. Kiểm tra bản sao cục bộ.","Restore not confirmed. Check local backup.");}
            if(cloudLifetime!=null)DrawCloudBackup();
        }
        void DrawCloudBackup()
        {
            if(cloudLifetime==null)return;
            if(cloudPassword!=null)cloudPassword.text="";
            cloudRedraw=true;
            try{cloudPanel=OpenModal("Cloud backup staging",new Vector2(800,690));}
            finally{cloudRedraw=false;}
            var p=cloudPanel;bool vi=ui.Vietnamese;
            cloudEmail=cloudPassword=null;
            if(pilotMode){DrawPilotBody(p);return;}
            InventoryTitle(p,CloudText("Tài khoản & sao lưu","Account & backup"),CloudText("Thử nghiệm Seoul · Chơi offline vẫn được","Seoul staging · Offline play still works"));
            if(cloudBusy)
            {
                Write(p,cloudNotice,20,Ink,FontStyle.Normal,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,100),new Vector2(-24,-100));
                return;
            }
            if(cloudFlow==null)
            {
                cloudEmail=CloudInput(p,"Email",-128,false);
                cloudPassword=CloudInput(p,CloudText("Mật khẩu","Password"),-204,true);
                InventoryButton(p,CloudText("Đăng nhập","Sign in"),24,-284,366,56,()=>CloudCredentials(false));
                InventoryButton(p,CloudText("Đăng ký","Register"),410,-284,366,56,()=>CloudCredentials(true));
                Write(p,CloudText("Dùng tài khoản riêng của bạn. Chỉ gửi save khi bạn xác nhận. Mật khẩu và token không được lưu vào máy.",
                    "Use your own account. Save upload requires your confirmation. Password and token are not stored on disk."),
                    17,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-450),new Vector2(-24,-360));
            }
            else
            {
                Write(p,CloudText("Đã đăng nhập · UID ","Signed in · UID ")+cloudFlow.Account.UserId.ToString("D"),16,Ink,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-135),new Vector2(-24,-96));
                var snap=cloudFlow.Snapshot;var pending=cloudFlow.Pending;
                string local=CloudDescription(pending?.Payload??cloudSession.ExportText(),vi);
                string remote=!cloudFlow.HasRead?CloudText("Chưa đọc","Not read"):snap==null?CloudText("Chưa có","None"):"v"+snap.Revision+" · "+CloudDescription(snap.Payload,vi);
                Write(p,CloudText("Trên máy: ","Local: ")+local+"\n\n"+CloudText("Cloud: ","Cloud: ")+remote,18,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-300),new Vector2(-24,-150));
                if(pending!=null)
                {
                    InventoryButton(p,cloudRetry?CloudText("Gửi lại đúng bản sao","Retry same backup"):CloudText("Xác nhận ghi cloud","Confirm upload"),24,-320,752,58,CloudSendPrepared);
                    InventoryButton(p,cloudRetry?CloudText("Đọc lại để đối chiếu","Read again to reconcile"):CloudText("Hủy xác nhận","Cancel upload"),24,-388,752,54,
                        ()=>{if(cloudRetry)CloudRead();else{cloudFlow.CancelPrepared();CloudStatus("Đã hủy.","Cancelled.");DrawCloudBackup();}});
                }
                else if(cloudRestore)
                {
                    InventoryButton(p,CloudText("Xác nhận thay tiến trình trên máy","Confirm local restore"),24,-320,752,58,CloudConfirmRestore);
                    InventoryButton(p,CloudText("Hủy khôi phục","Cancel restore"),24,-388,752,54,()=>{cloudRestore=false;CloudStatus("Đã hủy.","Cancelled.");DrawCloudBackup();});
                }
                else
                {
                    InventoryButton(p,CloudText("Đọc cloud","Read cloud"),24,-310,752,54,CloudRead);
                    InventoryButton(p,CloudText("Sao lưu","Upload backup"),24,-374,366,54,CloudPrepareUpload,cloudFlow.HasRead&&cloudSession.Status==SessionStatus.Ready);
                    InventoryButton(p,CloudText("Khôi phục","Restore"),410,-374,366,54,CloudPrepareRestore,snap!=null&&cloudSession.Persistent&&cloudSession.Status==SessionStatus.Ready);
                    InventoryButton(p,CloudText("Đăng xuất","Sign out"),24,-438,366,48,()=>{cloudFlow=null;CloudStatus("Đã đăng xuất trên máy.","Signed out locally.");DrawCloudBackup();});
                    InventoryButton(p,CloudText("Kinh tế online thử nghiệm","Online economy pilot"),410,-438,366,48,OpenPilotGame);
                }
            }
            Write(p,cloudNotice,16,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-600),new Vector2(-24,-500));
            InventoryButton(p,CloudText("Tiếp tục offline","Continue offline"),24,-614,752,48,()=>CloseModal(false));
        }
    }
}
