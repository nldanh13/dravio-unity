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
        int labPartner=-1;
        bool labBondRecorded;
        List<string> labBondUids;

        static string PairKey(string save,string a,string b)
        {
            if(string.CompareOrdinal(a,b)>0){string tmp=a;a=b;b=tmp;}
            string Encode(string value)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
            return "dravio.lab.bond.v1."+Encode(save)+":"+Encode(a)+":"+Encode(b);
        }
        static bool Practiced(string save,string a,string b)
        {
            try{return PlayerPrefs.GetInt(PairKey(save,a,b),0)==1;}
            catch(Exception ex){Debug.LogWarning("Bond preferences unavailable: "+ex.Message);return false;}
        }
        static string BondName(LabBondLink link,bool vi)
        {
            return link.Kind switch
            {
                LabBondKind.Guard=>vi?"Hộ vệ song hành":"Mutual guard",
                LabBondKind.Relay=>vi?"Đổi vị trí":"Rescue relay",
                _=>(vi?"Hòa nguyên tố: ":"Confluence: ")+LabSurfaceName(link.Surface,vi)
            };
        }
        static string BondDetail(LabBondLink link,bool vi)
        {
            if(link.Kind==LabBondKind.Guard)return vi?"Cả hai nhận khiên 7, xóa suy yếu":"Both gain shield 7 and clear Weaken";
            if(link.Kind==LabBondKind.Relay)return vi?"Đổi vị trí hợp lệ, cả hai nhận khiên 4":"Swap legal positions; both gain shield 4";
            return vi?"Tạo địa hình 3 vòng, ô cách cả hai tối đa 2":"Create surface for 3 rounds within 2 of both";
        }
        List<LabBondLink> OwnedLinks(GameState state,IReadOnlyList<string> ids,IReadOnlyList<LabDragon> team)
        {
            var links=new List<LabBondLink>();
            for(int a=0;a<ids.Count;a++)for(int b=a+1;b<ids.Count;b++)
            {
                var first=state.FindDragon(ids[a]);var second=state.FindDragon(ids[b]);
                if(!LabBondRules.Ready(first,second,Practiced(state.SaveId,ids[a],ids[b])))continue;
                links.Add(LabBondRules.Describe(a,b,first.Personality,second.Personality,team[a].Affinities,team[b].Affinities));
            }
            return links;
        }
        void ShowBondRoster()
        {
            var s=host.Session?.State;if(s==null||s.SaveId!=labSave)return;
            bool vi=ui.Vietnamese;var p=OpenModal("Dragon bond",new Vector2(1000,640));
            InventoryTitle(p,vi?"Liên kết đồng đội":"Dragon bonds",vi?"Hai rồng dùng chung một chiêu · mỗi cặp một lần/trận":"Two dragons spend their actions together · once per pair/match");
            Write(p,vi?"Mở bằng tập luyện chung: cả hai hành động (không Chờ), sống và đứng cạnh nhau cuối một vòng; hoàn thành trận. Hoặc ở cùng sinh cảnh, mỗi rồng có Gắn bó từ 40.":"Unlock by finishing a practice match with both acting (not Wait), alive and adjacent at a round end. Or share a habitat with caretaker Bond 40 each.",
                18,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-178),new Vector2(-24,-98));
            int row=0;
            for(int a=0;a<labTeam.Count;a++)for(int b=a+1;b<labTeam.Count;b++)
            {
                var first=s.FindDragon(labTeam[a]);var second=s.FindDragon(labTeam[b]);if(first==null||second==null)continue;
                bool learned=Practiced(s.SaveId,first.Uid,second.Uid);
                bool ready=LabBondRules.Ready(first,second,learned);
                var ea=labCircuitMode?GeneCircuitProfile.From(s,first).Elements:BattleElements.Affinities(s,first);
                var eb=labCircuitMode?GeneCircuitProfile.From(s,second).Elements:BattleElements.Affinities(s,second);
                var link=LabBondRules.Describe(a,b,first.Personality,second.Personality,ea,eb);
                string status=learned?(vi?"Đã tập cùng":"Practiced"):ready?(vi?"Cùng sinh cảnh":"Shared habitat"):(vi?"Chưa mở":"Locked");
                string name=PassportPolicy.NameOf(first)+" + "+PassportPolicy.NameOf(second)+" · "+status;
                string detail=BondName(link,vi)+" · "+BondDetail(link,vi);
                Write(p,name,19,Ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-222-row*106),new Vector2(-24,-184-row*106));
                Write(p,detail,16,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-278-row*106),new Vector2(-24,-222-row*106));row++;
            }
            if(row==0)Write(p,vi?"Chọn ít nhất hai rồng để xem cặp.":"Select at least two dragons to inspect pairs.",20,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-300),new Vector2(-24,-190));
            InventoryButton(p,vi?"Quay lại đội hình":"Back to team",24,-558,952,56,ShowLabRoster);
        }
        void RecordCompletedBonds()
        {
            if(lab==null||labBondRecorded||labBondUids==null||host.Session?.State?.SaveId!=labSave)return;
            var b=lab.Current;if(b.Outcome==LabOutcome.Ongoing)return;
            labBondRecorded=true;
            int added=0;var s=host.Session.State;
            try
            {
                for(int a=0;a<labBondUids.Count;a++)for(int other=a+1;other<labBondUids.Count;other++)
                {
                    if((b.PracticedPairMask&LabBondRules.PairMask(a,other))==0)continue;
                    var first=s.FindDragon(labBondUids[a]);var second=s.FindDragon(labBondUids[other]);
                    if(!LabBondRules.Ready(first,second,true)||Practiced(labSave,first.Uid,second.Uid))continue;
                    PlayerPrefs.SetInt(PairKey(labSave,first.Uid,second.Uid),1);added++;
                }
                if(added>0){PlayerPrefs.Save();labNotice=ui.Vietnamese?"Liên kết mới: "+added:"New bonds: "+added;}
            }
            catch(Exception ex){Debug.LogWarning("Bond practice mark save failed: "+ex.Message);labNotice=ui.Vietnamese?"Không lưu được liên kết":"Could not save bonds";}
        }
    }
}
