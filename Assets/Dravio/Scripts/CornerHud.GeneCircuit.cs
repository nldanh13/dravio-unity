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
        // Local practice presets are scoped to a save and a dragon. Not canonical equipment,
        // never sent to the reward-bearing arena, and always revalidated from the live profile.
        static string CircuitKey(string save,string uid)=>"dravio.lab.circuit.v1."+
            Convert.ToBase64String(Encoding.UTF8.GetBytes(save))+":"+Convert.ToBase64String(Encoding.UTF8.GetBytes(uid));
        static IReadOnlyList<GeneCircuit> ReadCircuit(string save,string uid,GeneCircuitProfile profile)
        {
            try
            {
                if(profile.TryDecode(PlayerPrefs.GetString(CircuitKey(save,uid),""),out var circuits))return circuits;
            }
            catch(Exception ex){Debug.LogWarning("Circuit preferences unavailable: "+ex.Message);}
            return profile.Default();
        }
        static string CircuitForm(LabForm f,bool vi)=>f==LabForm.Bolt?(vi?"Tia":"Bolt"):f==LabForm.Burst?(vi?"Vùng":"Burst"):(vi?"Dây chuyền":"Chain");
        static string CircuitEffect(LabEffect e,bool vi)=>e==LabEffect.Push?(vi?"Đẩy":"Push"):e==LabEffect.Weaken?(vi?"Suy yếu":"Weaken"):(vi?"Khiên":"Ward");
        static string CircuitLabel(GeneCircuit c,bool vi)=>PassportPolicy.Element(c.Element,vi)+" · "+CircuitForm(c.Form,vi)+" · "+CircuitEffect(c.Effect,vi)+" · "+c.Cost;
        static T NextModule<T>(IReadOnlyList<T> list,T value)
        {
            for(int i=0;i<list.Count;i++)if(EqualityComparer<T>.Default.Equals(list[i],value))return list[(i+1)%list.Count];
            return list[0];
        }
        void OpenCircuitEditor(string uid)
        {
            var s=host.Session?.State;var d=s?.FindDragon(uid);
            if(d==null||s.SaveId!=labSave||d.Location.Kind==LocationKind.Released)return;
            var profile=GeneCircuitProfile.From(s,d);
            DrawCircuitEditor(uid,new List<GeneCircuit>(ReadCircuit(s.SaveId,uid,profile)),0,"");
        }
        void DrawCircuitEditor(string uid,List<GeneCircuit> draft,int slot,string notice)
        {
            var s=host.Session?.State;var d=s?.FindDragon(uid);
            if(d==null||s.SaveId!=labSave||d.Location.Kind==LocationKind.Released){ShowLabRoster();return;}
            bool vi=ui.Vietnamese;var profile=GeneCircuitProfile.From(s,d);
            slot=Mathf.Clamp(slot,0,draft.Count-1);var selected=draft[slot];
            var panel=OpenModal("Gene circuit editor",new Vector2(1040,690));
            InventoryTitle(panel,(vi?"Gene Circuit · ":"Gene Circuit · ")+PassportPolicy.NameOf(d),
                (vi?"Cấp ":"Level ")+profile.Level+" · "+PassportPolicy.ElementList(profile.Elements,vi)+" · "+(vi?"Ngân sách ":"Budget ")+GeneCircuitProfile.Cost(draft)+"/"+GeneCircuitProfile.Budget);
            string inherited=profile.InheritedSkillId==null?(vi?"Không có kỹ năng thừa kế":"No inherited skill"):
                (vi?"Thừa kế: ":"Inherited: ")+PassportPolicy.SkillName(profile.InheritedSkillId,vi)+(profile.InheritanceUnlocked?"":(vi?" · mở ở cấp 5":" · unlocks at level 5"));
            Write(panel,inherited,18,Ink,FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-128),new Vector2(-24,-94));
            for(int i=0;i<draft.Count;i++)
            {
                int index=i;
                InventoryButton(panel,(slot==i?"▶ ":"")+(i+1)+". "+CircuitLabel(draft[i],vi),24,-138-i*60,992,52,()=>DrawCircuitEditor(uid,draft,index,""));
            }
            if(draft.Count<GeneCircuitProfile.MaxSlots)
                InventoryButton(panel,vi?"+ Thêm tổ hợp thứ hai":"+ Add second circuit",24,-198,992,52,()=>{
                    foreach(var element in profile.Elements)foreach(var form in profile.Forms)foreach(var effect in profile.Effects)
                    {
                        var c=new GeneCircuit(element,form,effect);
                        var trial=new List<GeneCircuit>(draft){c};
                        if(!profile.Valid(trial))continue;
                        DrawCircuitEditor(uid,trial,trial.Count-1,"");return;
                    }
                    DrawCircuitEditor(uid,draft,slot,vi?"Chưa có tổ hợp thứ hai hợp lệ":"No valid second circuit yet");
                });
            InventoryButton(panel,(vi?"Hệ: ":"Element: ")+PassportPolicy.Element(selected.Element,vi),24,-274,318,64,()=>{
                draft[slot]=new GeneCircuit(NextModule(profile.Elements,selected.Element),selected.Form,selected.Effect);
                DrawCircuitEditor(uid,draft,slot,"");
            });
            InventoryButton(panel,CircuitForm(selected.Form,vi),360,-274,318,64,()=>{
                draft[slot]=new GeneCircuit(selected.Element,NextModule(profile.Forms,selected.Form),selected.Effect);
                DrawCircuitEditor(uid,draft,slot,"");
            });
            InventoryButton(panel,CircuitEffect(selected.Effect,vi),696,-274,320,64,()=>{
                draft[slot]=new GeneCircuit(selected.Element,selected.Form,NextModule(profile.Effects,selected.Effect));
                DrawCircuitEditor(uid,draft,slot,"");
            });
            var forms=new List<string>();foreach(var f in profile.Forms)forms.Add(CircuitForm(f,vi));
            var effects=new List<string>();foreach(var e in profile.Effects)effects.Add(CircuitEffect(e,vi));
            string rules=(vi?"Đã mở: ":"Unlocked: ")+string.Join(" / ",forms)+" · "+string.Join(" / ",effects)+
                (vi?"\nTia 1 · Vùng 2 · Dây chuyền 3 điểm; Đẩy 1 · Suy yếu/Khiên 2 điểm.\nCấp 5 mở mảnh hệ gốc và thừa kế; cấp 10 mở Vùng.":"\nBolt 1 · Burst 2 · Chain 3; Push 1 · Weaken/Ward 2.\nLevel 5 unlocks native/inherited modules; level 10 unlocks Burst.");
            Write(panel,rules,18,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-454),new Vector2(-24,-356));
            bool valid=profile.Valid(draft);
            Write(panel,string.IsNullOrEmpty(notice)?(valid?(vi?"Tổ hợp hợp lệ · chỉ dùng trong đài tập":"Valid loadout · practice only"):(vi?"Vượt ngân sách, trùng hoặc chưa mở mảnh":"Over budget, duplicate or locked module")):notice,
                18,Ink2,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-496),new Vector2(-24,-454));
            InventoryButton(panel,vi?"Xóa tổ hợp":"Remove circuit",24,-508,318,52,()=>{draft.RemoveAt(slot);DrawCircuitEditor(uid,draft,0,"");},draft.Count>1);
            InventoryButton(panel,vi?"Mặc định":"Default",360,-508,318,52,()=>DrawCircuitEditor(uid,new List<GeneCircuit>(profile.Default()),0,""));
            InventoryButton(panel,vi?"Lưu cấu hình":"Save loadout",696,-508,320,52,()=>{
                var latest=host.Session?.State;var dragon=latest?.FindDragon(uid);
                if(dragon==null||latest.SaveId!=labSave||dragon.Location.Kind==LocationKind.Released){ShowLabRoster();return;}
                if(!GeneCircuitProfile.From(latest,dragon).Valid(draft)){DrawCircuitEditor(uid,draft,slot,vi?"Điều kiện đã thay đổi":"Eligibility changed");return;}
                try
                {
                    PlayerPrefs.SetString(CircuitKey(latest.SaveId,uid),GeneCircuitProfile.Encode(draft));PlayerPrefs.Save();
                    ShowLabRoster();
                }
                catch(Exception ex){Debug.LogWarning("Circuit save failed: "+ex.Message);DrawCircuitEditor(uid,draft,slot,vi?"Không lưu được cấu hình":"Could not save preset");}
            },valid);
            InventoryButton(panel,vi?"Quay lại · không lưu":"Back · discard changes",24,-598,992,56,ShowLabRoster);
        }
    }
}
