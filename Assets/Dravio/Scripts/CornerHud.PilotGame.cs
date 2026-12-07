using System;
using System.Globalization;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Platform;
using UnityEngine;

namespace Dravio
{
    public sealed partial class CornerHud
    {
        // Deliberately no public service configured. Editor can reach a trusted local host.
        // Development/mobile builds require an explicitly reviewed HTTPS origin.
#if UNITY_EDITOR
        const string PilotEndpoint="http://127.0.0.1:5080";
        const bool PilotAllowLoopback=true;
#else
        const string PilotEndpoint="";
        const bool PilotAllowLoopback=false;
#endif
        bool pilotMode,pilotLeaseActive;
        long? pilotOccupiedGeneration;
        PilotGameClient pilotClient;
        PilotGameFlow pilotFlow;
        void ResetPilotGame()
        {
            pilotClient?.Dispose();pilotClient=null;pilotFlow=null;pilotMode=false;pilotLeaseActive=false;pilotOccupiedGeneration=null;
            pilotDevicesPage=false;pilotDevices=null;pilotRemoveConfirm=null;
        }
        void OpenPilotGame()
        {
            if(cloudFlow?.Account==null||cloudBusy)return;
            if(string.IsNullOrEmpty(PilotEndpoint))
            {
                CloudStatus("Chưa cấu hình máy chủ Game API HTTPS. Save cục bộ không đổi.","HTTPS Game API is not configured. Local save unchanged.");
                DrawCloudBackup();return;
            }
            try
            {
                ResetPilotGame();
                pilotClient=new PilotGameClient(PilotEndpoint,CloudProjectUrl,cloudFlow.Account,PilotAllowLoopback,PilotInstallId(),PilotPlatform());
                pilotFlow=new PilotGameFlow(cloudFlow.Account);pilotMode=true;
                CloudStatus("Xin quyền chơi trên thiết bị này trước.","Acquire play permission on this device first.");
            }
            catch(Exception){ResetPilotGame();CloudStatus("Cấu hình máy chủ không hợp lệ.","Invalid server configuration.");}
            DrawCloudBackup();
        }
        void PilotAcquire(bool takeover=false)
        {
            var client=pilotClient;var flow=pilotFlow;
            if(client==null||flow==null||takeover&&!pilotOccupiedGeneration.HasValue)return;
            long? generation=takeover?pilotOccupiedGeneration:null;
            RunCloud(async token=>{
                var lease=await client.AcquireAsync(generation,token);
                return ()=>{
                    flow.Disconnect();pilotLeaseActive=lease.Status=="active";
                    if(pilotLeaseActive)pilotFlow=new PilotGameFlow(flow.Account); // Read fresh after acquiring; never replay an old-lease operation automatically.
                    pilotOccupiedGeneration=lease.Status=="occupied"?(long?)lease.Generation:null;
                    if(pilotLeaseActive)pilotNextHeartbeat=Time.realtimeSinceStartup+60f;
                    if(lease.Status=="deviceLimit"){CloudStatus("Đã đủ 5 thiết bị. Mở danh sách để xóa thiết bị không dùng.","5 devices remembered. Remove an inactive device first.");return;}
                    CloudStatus(pilotLeaseActive?"Đã cấp quyền chơi. Đọc lại trạng thái.":"Tài khoản đang chơi trên thiết bị khác. Xác nhận chuyển phiên nếu muốn.",
                        pilotLeaseActive?"Play permission acquired. Read state again.":"Account active elsewhere. Confirm transfer if you wish.");
                };
            });
        }
        void PilotRelease()
        {
            var client=pilotClient;if(client==null)return;
            RunCloud(async token=>{
                await client.ReleaseAsync(token);
                return ()=>{ResetPilotGame();CloudStatus("Đã giải phóng phiên chơi.","Play session released.");};
            });
        }
        void PilotHeartbeat()
        {
            var client=pilotClient;if(client==null||!pilotLeaseActive)return;
            RunCloud(async token=>{await client.HeartbeatAsync(token);return ()=>CloudStatus("Phiên chơi còn hiệu lực.","Play session renewed.");});
        }
        void PilotRead(bool enroll=false)
        {
            var client=pilotClient;var flow=pilotFlow;if(client==null||flow==null||!pilotLeaseActive)return;
            RunCloud(async token=>{
                var r=enroll?await client.EnrollAsync(token):await client.ReadAsync(token);
                return ()=>{
                    flow.Observe(r);
                    CloudStatus(r.Status==PilotStatus.NotEnrolled?"Chưa có khu bảo tồn thử nghiệm.":"Đã đọc tiến trình máy chủ.",
                        r.Status==PilotStatus.NotEnrolled?"No pilot sanctuary yet.":"Server progress loaded.");
                };
            });
        }
        void PilotAct(PilotAction action,string target=null,bool enabled=false,int packs=0)
        {
            try{pilotFlow.Prepare(action,Guid.NewGuid(),target:target,enabled:enabled,packs:packs);}
            catch(Exception){CloudStatus("Đọc lại trạng thái trước khi gửi lệnh.","Read state before sending a command.");DrawCloudBackup();return;}
            PilotSend();
        }
        void PilotSend()
        {
            var client=pilotClient;var flow=pilotFlow;var pending=flow?.Pending;
            if(client==null||pending==null)return;
            RunCloud(async token=>{
                var r=await client.ExecuteAsync(pending,token);
                return ()=>{
                    flow.Complete(pending,r);
                    if(r.Status==PilotStatus.Applied)
                        CloudStatus(pending.Action==PilotAction.Collect?"Đã thu hoạch "+PilotGold(r.CollectedMicro)+" G.":"Máy chủ đã xác nhận.",
                            pending.Action==PilotAction.Collect?"Collected "+PilotGold(r.CollectedMicro)+" G.":"Confirmed by server.");
                    else if(r.Status==PilotStatus.Conflict)
                        CloudStatus("Phiên bản đã đổi. Đọc lại; không tự gửi lệnh mới.","Revision changed. Read again; no automatic resubmission.");
                    else CloudStatus("Lệnh bị từ chối. Đọc lại trạng thái.","Command rejected. Read state again.");
                };
            });
        }
        static string PilotGold(long micro)=>(micro/1000000m).ToString("0.##",CultureInfo.InvariantCulture);
        void DrawPilotBody(RectTransform p)
        {
            if(pilotDevicesPage){DrawPilotDevices(p);return;}
            InventoryTitle(p,CloudText("Kinh tế online · thử nghiệm","Online economy · pilot"),
                CloudText("Độc lập với save cục bộ · chỉ Đồng Cỏ","Separate from local save · Meadow only"));
            if(cloudBusy)
            {
                Write(p,cloudNotice,20,Ink,FontStyle.Normal,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,100),new Vector2(-24,-100));
                return;
            }
            var flow=pilotFlow;var view=flow?.View;var s=view?.ReadView();
            string summary=s==null?CloudText("Chưa có dữ liệu máy chủ.","No server state loaded."):
                CloudText("Ví: ","Wallet: ")+PilotGold(s.Player.Gold.Micro)+" G  ·  "+
                CloudText("Chờ thu hoạch: ","Available: ")+PilotGold(view.AvailableMicro)+" G\n"+
                CloudText("Rồng: ","Dragons: ")+s.Dragons.Count+"  ·  v"+view.Revision+
                (!flow.Connected?CloudText(" · Bản xem cũ, chỉ đọc"," · Cached view, read only"):"");
            Write(p,summary,21,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),Vector2.one,new Vector2(24,-230),new Vector2(-24,-112));
            if(!pilotLeaseActive)
            {
                InventoryButton(p,CloudText("Xin quyền chơi","Acquire play session"),24,-244,752,56,()=>PilotAcquire());
                if(pilotOccupiedGeneration.HasValue)
                    InventoryButton(p,CloudText("Xác nhận chuyển phiên sang máy này","Confirm transfer to this device"),24,-312,752,56,()=>PilotAcquire(true));
            }
            else if(flow?.Pending!=null)
            {
                InventoryButton(p,CloudText("Gửi lại đúng lệnh cũ","Retry exact command"),24,-244,752,56,PilotSend);
                InventoryButton(p,CloudText("Đọc lại để đối chiếu","Read to reconcile"),24,-312,752,56,()=>PilotRead());
            }
            else
            {
                InventoryButton(p,CloudText("Đọc trạng thái","Read state"),24,-244,366,52,()=>PilotRead());
                if(flow?.Connected==true&&flow.NotEnrolled)
                    InventoryButton(p,CloudText("Tạo khu bảo tồn thử nghiệm","Create pilot sanctuary"),410,-244,366,52,()=>PilotRead(true));
                if(flow?.Connected==true&&s!=null)
                {
                    InventoryButton(p,CloudText("Cập nhật sản lượng","Refresh production"),410,-244,366,52,()=>PilotAct(PilotAction.Refresh));
                    if(InitialStateFactory.HasFirstEgg(s))
                        InventoryButton(p,CloudText("Nhận rồng đầu tiên","Hatch first dragon"),24,-308,752,54,()=>PilotAct(PilotAction.ClaimFirstEgg));
                    else
                    {
                        InventoryButton(p,CloudText("Thu hoạch tất cả","Collect all"),24,-308,366,54,()=>PilotAct(PilotAction.Collect));
                        InventoryButton(p,CloudText("Mua 15 thức ăn","Buy 15 food"),410,-308,366,54,()=>PilotAct(PilotAction.BuyFood,packs:1));
                        if(s.Dragons.Count>0)
                        {
                            string uid=s.Dragons[0].Uid;bool producing=s.ProductionDragonIds.Contains(uid);
                            InventoryButton(p,CloudText("Vuốt ve rồng (online)","Pet dragon (online)"),24,-374,366,54,()=>PilotAct(PilotAction.Pet,uid));
                            InventoryButton(p,producing?CloudText("Dừng sản xuất","Stop production"):CloudText("Bật sản xuất","Enable production"),
                                410,-374,366,54,()=>PilotAct(PilotAction.SetProduction,uid,!producing));
                        }
                    }
                }
            }
            if(pilotLeaseActive)
                InventoryButton(p,CloudText("Duy trì phiên","Keep session"),24,-438,366,48,PilotHeartbeat);
            InventoryButton(p,CloudText("Thiết bị & bảo mật","Devices & security"),410,-438,366,48,OpenPilotDevices);
            Write(p,cloudNotice,17,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),Vector2.one,new Vector2(24,-588),new Vector2(-24,-470));
            InventoryButton(p,pilotLeaseActive?CloudText("Giải phóng phiên và thoát","Release session and exit"):CloudText("Thoát thử nghiệm","Exit pilot"),24,-614,752,48,()=>{
                if(pilotLeaseActive){PilotRelease();return;}
                ResetPilotGame();CloudStatus("Đã thoát. Save cục bộ không đổi.","Exited. Local save unchanged.");DrawCloudBackup();
            });
        }
    }
}
