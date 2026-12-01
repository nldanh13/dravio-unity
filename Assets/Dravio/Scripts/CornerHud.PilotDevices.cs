using System;
using System.Globalization;
using Dravio.Platform;
using UnityEngine;

namespace Dravio
{
    public sealed partial class CornerHud
    {
        const string InstallKey="dravio.pilot.install.v1";
        static Guid PilotInstallId()
        {
            if(Guid.TryParse(PlayerPrefs.GetString(InstallKey,""),out var id)&&id!=Guid.Empty)return id;
            id=Guid.NewGuid();PlayerPrefs.SetString(InstallKey,id.ToString("D"));PlayerPrefs.Save();return id;
        }
        static string PilotPlatform()
        {
#if UNITY_EDITOR
            return "editor";
#elif UNITY_ANDROID
            return "android";
#elif UNITY_IOS
            return "ios";
#elif UNITY_STANDALONE_WIN
            return "windows";
#elif UNITY_STANDALONE_OSX
            return "mac";
#elif UNITY_STANDALONE_LINUX
            return "linux";
#else
            return "other";
#endif
        }
        bool pilotDevicesPage;
        PilotDevices pilotDevices;
        Guid? pilotRemoveConfirm;
        float pilotNextHeartbeat;
        void TickPilotHeartbeat()
        {
            if(!pilotMode||!pilotLeaseActive||cloudBusy||pilotRemoveConfirm.HasValue||!Application.isFocused||pilotClient==null||Time.realtimeSinceStartup<pilotNextHeartbeat)return;
            pilotNextHeartbeat=Time.realtimeSinceStartup+60f;
            // No automatic takeover. A failed heartbeat makes the pilot view read-only via RunCloud.
            var client=pilotClient;
            RunCloud(async token=>{await client.HeartbeatAsync(token);return ()=>CloudStatus("Phiên chơi đã được duy trì.","Play session renewed.");});
        }
        void OpenPilotDevices()
        {
            var client=pilotClient;if(client==null)return;
            pilotDevicesPage=true;pilotRemoveConfirm=null;pilotDevices=null;
            RunCloud(async token=>{
                var result=await client.DevicesAsync(token);
                return ()=>{pilotDevices=result;CloudStatus("Chỉ lưu mã bản cài đặt, không lưu mã phần cứng.","Installation labels only; no hardware identifier.");};
            });
        }
        void ConfirmRemovePilotDevice(Guid id)
        {
            var client=pilotClient;if(client==null)return;
            if(pilotRemoveConfirm!=id){pilotRemoveConfirm=id;CloudStatus("Bấm lại để xác nhận xóa thiết bị không hoạt động.","Tap again to confirm removal of inactive device.");DrawCloudBackup();return;}
            pilotRemoveConfirm=null;
            RunCloud(async token=>{
                await client.RemoveDeviceAsync(id,token);
                var result=await client.DevicesAsync(token);
                return ()=>{pilotDevices=result;CloudStatus("Đã xóa thiết bị. Không thay đổi save.","Device removed. Save unchanged.");};
            });
        }
        string PilotDeviceLabel(Guid id,string platform)
            =>platform+" · "+id.ToString("N").Substring(0,6)+(id==pilotClient.InstallationId?CloudText(" · Máy này"," · This install"):"");
        static string PilotTime(long ms)=>DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("dd/MM HH:mm",CultureInfo.InvariantCulture);
        void DrawPilotDevices(RectTransform p)
        {
            InventoryTitle(p,CloudText("Thiết bị & bảo mật","Devices & security"),CloudText("Tối đa 5 thiết bị đã dùng · 1 phiên chơi","Up to 5 remembered installs · 1 play session"));
            if(cloudBusy){Write(p,cloudNotice,20,Ink,FontStyle.Normal,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,100),new Vector2(-24,-100));return;}
            int i=0;
            if(pilotDevices!=null)
            {
                foreach(var d in pilotDevices.Devices)
                {
                    float y=-128-i++*64;
                    string label=PilotDeviceLabel(d.Id,d.Platform)+"\n"+(d.Active?CloudText("Đang chơi","Active"):PilotTime(d.LastSeenMs));
                    Write(p,label,18,Ink,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),Vector2.one,new Vector2(24,y-58),new Vector2(-230,y));
                    var id=d.Id;
                    if(!d.Active)InventoryButton(p,pilotRemoveConfirm==id?CloudText("Xác nhận xóa","Confirm removal"):CloudText("Xóa","Remove"),570,y,206,54,()=>ConfirmRemovePilotDevice(id));
                }
                if(i==0)Write(p,CloudText("Chưa ghi nhận thiết bị.","No remembered devices."),19,Ink,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),Vector2.one,new Vector2(24,-200),new Vector2(-24,-128));
                string recent=CloudText("Hoạt động gần đây: ","Recent activity: ");
                for(int j=0;j<Math.Min(2,pilotDevices.Events.Count);j++)
                {
                    var e=pilotDevices.Events[j];string kind=e.Kind=="acquired"?CloudText("Cấp phiên","Acquired"):e.Kind=="transferred"?CloudText("Chuyển phiên","Transferred"):e.Kind=="released"?CloudText("Giải phóng","Released"):CloudText("Xóa thiết bị","Removed");
                    recent+="\n"+PilotTime(e.AtMs)+" · "+kind+" · "+e.DeviceId.ToString("N").Substring(0,6);
                }
                Write(p,recent,17,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),Vector2.one,new Vector2(24,-535),new Vector2(-24,-452));
            }
            Write(p,cloudNotice,16,Ink2,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),Vector2.one,new Vector2(24,-603),new Vector2(-24,-541));
            InventoryButton(p,CloudText("Quay lại","Back"),24,-614,366,48,()=>{pilotDevicesPage=false;pilotRemoveConfirm=null;DrawCloudBackup();});
            InventoryButton(p,CloudText("Làm mới","Refresh"),410,-614,366,48,OpenPilotDevices);
        }
    }
}
