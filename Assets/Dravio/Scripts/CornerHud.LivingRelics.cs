using System;
using System.Collections.Generic;
using System.Text;
using Dravio.Domain;
using Dravio.Domain.Battle;
using UnityEngine;

namespace Dravio
{
    public sealed partial class CornerHud
    {
        readonly LabRelic[] labLoanerRelics=new LabRelic[3];
        static string RelicKey(string save,string uid)=>"dravio.lab.relic.v1."+
            Convert.ToBase64String(Encoding.UTF8.GetBytes(save))+":"+Convert.ToBase64String(Encoding.UTF8.GetBytes(uid));
        static LabRelic ReadRelic(string save,string uid)
        {
            try
            {
                int raw=PlayerPrefs.GetInt(RelicKey(save,uid),0);
                return Enum.IsDefined(typeof(LabRelic),raw)?(LabRelic)raw:LabRelic.None;
            }
            catch(Exception ex){Debug.LogWarning("Relic preferences unavailable: "+ex.Message);return LabRelic.None;}
        }
        static string RelicName(LabRelic relic,bool vi)=>relic switch
        {
            LabRelic.WindCompass=>vi?"La bàn Gió":"Wind Compass",
            LabRelic.ResonanceCrystal=>vi?"Pha lê Cộng hưởng":"Resonance Crystal",
            LabRelic.AncientSeed=>vi?"Hạt giống Cổ đại":"Ancient Seed",
            LabRelic.AstralMirror=>vi?"Gương Tinh Tú":"Astral Mirror",
            LabRelic.CompanionPendant=>vi?"Dây chuyền Đồng hành":"Companion Pendant",
            _=>vi?"Không trang bị":"None"
        };
        static string RelicDetail(LabRelic relic,bool vi)=>relic switch
        {
            LabRelic.WindCompass=>vi?"Một lần/trận: đi 2 ô đất qua ô trống hợp lệ, không biến thành rồng bay.":"Once/match: move two dry-land steps through a legal empty tile; no flight.",
            LabRelic.ResonanceCrystal=>vi?"Sét lan đến ô ướt cách tối đa 2 ô; mỗi mục tiêu trúng tối đa một lần lan mỗi chiêu.":"Lightning reaches wet tiles within two cells; at most one chain hit per target per cast.",
            LabRelic.AncientSeed=>vi?"Sinh trưởng do chiêu của rồng tạo tồn tại thêm một vòng.":"Growth created by the dragon's casts lasts one extra round.",
            LabRelic.AstralMirror=>vi?"Tia gieo thêm nguyên tố ở ô phía sau đích; không thêm đòn đánh trực tiếp.":"Bolt paints one tile beyond its target; no extra direct hit.",
            LabRelic.CompanionPendant=>vi?"Liên kết từ cách 3 ô thay vì 2; vẫn dùng lượt cả hai và giữ luật địa hình.":"Bond within three cells instead of two; still costs both actions and respects terrain.",
            _=>vi?"Luật chiến đấu cơ bản.":"Baseline combat rules."
        };
        void ShowRelicRoster()
        {
            var s=host.Session?.State;if(s==null||s.SaveId!=labSave)return;
            bool vi=ui.Vietnamese;var p=OpenModal("Living relics",new Vector2(1060,690));
            InventoryTitle(p,vi?"Cổ vật sống · Đài nghiên cứu":"Living relics · Research lab",
                vi?"Một cổ vật mỗi rồng · miễn phí · không thuộc kho trang bị thật":"One relic per dragon · free · not real inventory");
            int row=0;
            foreach(var uid in labTeam)
            {
                var d=s.FindDragon(uid);if(d==null||d.Location.Kind==LocationKind.Released)continue;
                string id=uid;var relic=ReadRelic(s.SaveId,id);
                InventoryButton(p,PassportPolicy.NameOf(d)+" · "+RelicName(relic,vi),24,-104-row*54,1012,46,
                    ()=>ShowRelicPicker(id,-1,relic,""));row++;
            }
            if(row==0)Write(p,vi?"Chọn rồng ở đội hình để chỉnh cổ vật riêng.":"Select owned dragons in the roster to equip relics.",18,Ink,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-158),new Vector2(-24,-104));
            Write(p,vi?"Đội rồng mẫu":"Loaner team",20,Ink,FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-326),new Vector2(-24,-282));
            string[] names={"Emberling","Droplet","Zephyr"};
            for(int i=0;i<3;i++)
            {
                int slot=i;var relic=labLoanerRelics[i];
                InventoryButton(p,names[i]+" · "+RelicName(relic,vi),24,-334-i*54,1012,46,()=>ShowRelicPicker(null,slot,relic,""));
            }
            Write(p,vi?"Cấu hình mới áp dụng khi bắt đầu trận mới.":"New loadouts apply when starting a new match.",18,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-554),new Vector2(-24,-510));
            InventoryButton(p,vi?"Quay lại đội hình":"Back to team",24,-590,1012,56,ShowLabRoster);
        }
        void ShowRelicPicker(string uid,int loaner,LabRelic selected,string notice)
        {
            var s=host.Session?.State;if(s==null||s.SaveId!=labSave)return;
            var d=uid==null?null:s.FindDragon(uid);
            if(uid!=null&&(d==null||d.Location.Kind==LocationKind.Released)){ShowRelicRoster();return;}
            if(uid==null&&(loaner<0||loaner>=3)){ShowRelicRoster();return;}
            bool vi=ui.Vietnamese;var p=OpenModal("Relic picker",new Vector2(1060,740));
            InventoryTitle(p,vi?"Chọn cổ vật":"Choose relic",d!=null?PassportPolicy.NameOf(d):(vi?"Rồng mẫu ":"Loaner ")+(loaner+1));
            for(int i=0;i<=5;i++)
            {
                var relic=(LabRelic)i;
                InventoryButton(p,(selected==relic?"✓ ":"")+RelicName(relic,vi),24,-102-i*77,340,64,()=>ShowRelicPicker(uid,loaner,relic,""));
                Write(p,RelicDetail(relic,vi),17,Ink,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(386,-166-i*77),new Vector2(-24,-102-i*77));
            }
            Write(p,notice,17,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-610),new Vector2(-24,-568));
            InventoryButton(p,vi?"Không lưu":"Cancel",24,-632,496,56,ShowRelicRoster);
            InventoryButton(p,vi?"Lưu cổ vật":"Save relic",536,-632,500,56,()=>{
                var state=host.Session?.State;if(state==null||state.SaveId!=labSave)return;
                var latest=uid==null?null:state.FindDragon(uid);
                if(uid!=null&&(latest==null||latest.Location.Kind==LocationKind.Released)){ShowRelicRoster();return;}
                try
                {
                    if(uid==null)labLoanerRelics[loaner]=selected;
                    else{PlayerPrefs.SetInt(RelicKey(state.SaveId,uid),(int)selected);PlayerPrefs.Save();}
                    ShowRelicRoster();
                }
                catch(Exception ex){Debug.LogWarning("Relic save failed: "+ex.Message);ShowRelicPicker(uid,loaner,selected,vi?"Không lưu được":"Could not save");}
            });
        }
    }
}
