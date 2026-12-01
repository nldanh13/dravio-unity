using System;
using System.Collections.Generic;
using Dravio.Domain.Battle;
using UnityEngine;

namespace Dravio
{
    public sealed partial class CornerHud
    {
        readonly InstinctProfile[] labInstincts=new InstinctProfile[3];
        string labInstinctNotice="";
        void ResetLabInstincts()
        {
            for(int i=0;i<labInstincts.Length;i++)labInstincts[i]=InstinctProfile.Default;
            labInstinctNotice="";
        }
        bool ValidLab()=>lab!=null&&host.Session?.State?.SaveId==labSave;
        static string InstinctName(InstinctFocus focus,bool vi)=>focus switch
        {
            InstinctFocus.Assault=>vi?"Tấn công":"Assault",
            InstinctFocus.Survival=>vi?"Sinh tồn":"Survival",
            InstinctFocus.Elemental=>vi?"Nguyên tố":"Elemental",
            InstinctFocus.Objective=>vi?"Mục tiêu":"Objective",
            _=>vi?"Cân bằng":"Balanced"
        };
        static string InstinctBondName(InstinctBond bond,bool vi)=>bond switch
        {
            InstinctBond.Never=>vi?"Giữ liên kết":"Never",
            InstinctBond.Allowed=>vi?"Cho phép":"Allowed",
            _=>vi?"Khẩn cấp":"Emergency"
        };
        static string InstinctActionName(LabBoard b,LabAction a,bool vi)
        {
            string name=b.Units[a.Unit].Dragon.Name+" · ";
            string tile=" ("+(a.Cell%5+1)+","+(a.Cell/5+1)+")";
            switch(a.Kind)
            {
                case LabActionKind.Move:return name+(vi?"Di chuyển":"Move")+tile;
                case LabActionKind.Wait:return name+(vi?"Chờ":"Wait");
                case LabActionKind.Bond:return name+BondName(TacticalLab.Link(b,a.Unit,a.Partner),vi)+" + "+b.Units[a.Partner].Dragon.Name+tile;
                default:return name+CircuitLabel(new GeneCircuit(a.Element,a.Form,a.Effect),vi)+tile;
            }
        }
        void ShowLabInstincts()
        {
            if(!ValidLab())return;
            bool vi=ui.Vietnamese;var b=lab.Draft;var p=OpenModal("Battle instinct",new Vector2(1120,740));
            InventoryTitle(p,vi?"Battle Instinct · Thiết lập chiến thuật":"Battle Instinct · Tactical setup",
                vi?"AI đề xuất hành động hợp lệ. Không tự chốt lượt.":"AI proposes legal actions. Never auto-confirms.");
            int row=0;
            foreach(var ally in b.Units)
            {
                if(ally.Enemy)continue;int id=ally.Id;
                Write(p,ally.Dragon.Name+" · "+ally.Hp+"/30"+(lab.HasActed(id)?" ✓":""),18,Ink,FontStyle.Bold,TextAnchor.MiddleLeft,
                    new Vector2(0,1),new Vector2(1,1),new Vector2(24,-140-row*66),new Vector2(-700,-102-row*66));
                InventoryButton(p,InstinctName(labInstincts[id].Focus,vi),420,-98-row*66,220,52,()=>{
                    var old=labInstincts[id];labInstincts[id]=new InstinctProfile((InstinctFocus)(((int)old.Focus+1)%5),old.Bond);ShowLabInstincts();
                });
                InventoryButton(p,InstinctBondName(labInstincts[id].Bond,vi),650,-98-row*66,220,52,()=>{
                    var old=labInstincts[id];labInstincts[id]=new InstinctProfile(old.Focus,(InstinctBond)(((int)old.Bond+1)%3));ShowLabInstincts();
                });
                InventoryButton(p,vi?"Đề xuất":"Suggest",880,-98-row*66,216,52,()=>{
                    if(BattleInstinct.TrySuggest(lab,id,labInstincts,out var pick)&&lab.TryPlan(pick.Action))
                        labInstinctNotice=InstinctActionName(b,pick.Action,vi)+" · "+(vi?"Điểm ưu tiên ":"Score ")+pick.Score;
                    ShowLabInstincts();
                },b.Outcome==LabOutcome.Ongoing&&ally.Alive&&!lab.HasActed(id));
                row++;
            }
            Write(p,vi?"Cân bằng / Tấn công / Sinh tồn / Nguyên tố / Mục tiêu. Liên kết: giữ, khẩn cấp (HP ≤12) hoặc cho phép. Cả hai phải đồng ý.":"Balanced / Assault / Survival / Elemental / Objective. Bonds: never, emergency (HP ≤12), or allowed. Both profiles must permit.",
                17,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-362),new Vector2(-24,-308));
            var lines=new List<string>();
            foreach(var action in lab.Plan)lines.Add(InstinctActionName(b,action,vi));
            string planText=(vi?"Kế hoạch hiện tại:":"Current plan:")+"\n"+(lines.Count==0?(vi?"Chưa có hành động":"No actions yet"):string.Join("\n",lines));
            Write(p,planText,17,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-476),new Vector2(-24,-370));
            Write(p,labInstinctNotice,16,Ink2,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-528),new Vector2(-24,-482));
            InventoryButton(p,vi?"Lập kế hoạch còn lại":"Fill remaining plan",24,-538,350,54,()=>{
                int n=BattleInstinct.FillPlan(lab,labInstincts);labInstinctNotice=(vi?"Đã thêm hành động: ":"Actions added: ")+n;ShowLabInstincts();
            },b.Outcome==LabOutcome.Ongoing&&!lab.Ready);
            InventoryButton(p,vi?"Hoàn tác":"Undo",385,-538,220,54,()=>{lab.Undo();labInstinctNotice="";ShowLabInstincts();},lab.Plan.Count>0);
            InventoryButton(p,vi?"Xem dự báo":"Forecast",616,-538,480,54,()=>{labPreview=true;ShowLab();});
            InventoryButton(p,vi?"Thống kê trận":"Match statistics",24,-610,530,56,ShowLabStats);
            InventoryButton(p,vi?"Quay về bàn":"Back to board",566,-610,530,56,()=>{labPreview=false;ShowLab();});
        }
        void ShowLabStats()
        {
            if(!ValidLab())return;
            bool vi=ui.Vietnamese;var board=lab.Current;var p=OpenModal("Practice stats",new Vector2(1040,610));
            InventoryTitle(p,vi?"Thống kê chiến thuật":"Tactical statistics",
                vi?"Chỉ tính lượt đã xác nhận, không tính dự báo.":"Committed rounds only; forecasts are excluded.");
            int row=0;
            foreach(var unit in board.Units)
            {
                if(unit.Enemy)continue;
                string head=unit.Dragon.Name+" · "+unit.Hp+"/30"+(unit.Dragon.Relic!=LabRelic.None?" · "+RelicName(unit.Dragon.Relic,vi):"");
                string stats=(vi?"Gây sát thương trực tiếp ":"Direct damage ")+unit.DamageDealt+
                    (vi?" · Mất HP ":" · HP lost ")+unit.DamageTaken+
                    (vi?" · Khiên hấp thụ ":" · Shield absorbed ")+unit.ShieldAbsorbed+"\n"+
                    (vi?"Hồi HP nhận ":"Healing received ")+unit.HealingReceived+
                    (vi?" · Phản ứng ":" · Reactions ")+unit.Reactions+
                    (vi?" · Hành động ":" · Actions ")+unit.Actions+
                    (vi?" · Liên kết ":" · Bonds ")+unit.BondActions+(vi?" · Cổ vật ":" · Relic uses ")+unit.RelicUses;
                Write(p,head,21,Ink,FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-132-row*112),new Vector2(-24,-94-row*112));
                Write(p,stats,18,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-204-row*112),new Vector2(-24,-136-row*112));row++;
            }
            Write(p,vi?"Sát thương gồm đòn trực tiếp và Sét; Tro không gán người tạo. Hồi HP và khiên tính theo người nhận.":"Damage includes direct hits and lightning; Ash is unattributed. Healing and shield totals belong to the recipient.",
                16,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-494),new Vector2(-24,-446));
            InventoryButton(p,vi?"Quay lại chiến thuật":"Back to tactics",24,-526,480,54,ShowLabInstincts);
            InventoryButton(p,vi?"Quay lại bàn":"Back to board",520,-526,496,54,ShowLab);
        }
    }
}
