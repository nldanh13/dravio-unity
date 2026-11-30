using System;
using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    public sealed partial class CornerHud
    {
        TacticalLab lab;
        string labSave;
        readonly List<string> labTeam=new List<string>();
        int labPage,labActor,labElement;
        LabActionKind labKind=LabActionKind.Cast;
        LabForm labForm;
        LabEffect labEffect;
        bool labPreview;
        string labNotice="";

        void OpenTacticalLab()
        {
            var s=host.Session?.State;if(s==null)return;
            if(labSave!=s.SaveId){lab=null;labTeam.Clear();labSave=s.SaveId;labPage=0;}
            ShowLabRoster();
        }
        void ShowLabRoster()
        {
            var s=host.Session?.State;if(s==null||s.SaveId!=labSave)return;
            bool vi=ui.Vietnamese;
            var p=OpenModal("Tactical Lab roster",new Vector2(1000,630));
            InventoryTitle(p,vi?"Đài nghiên cứu chiến thuật":"Tactical research lab",vi?"Thử nghiệm miễn phí · chỉ số chuẩn hóa · không thay đổi save":"Free practice · normalized stats · no save changes");
            var list=new List<DragonState>();foreach(var d in s.Dragons)if(d.Location.Kind!=LocationKind.Released)list.Add(d);
            labTeam.RemoveAll(uid=>!list.Exists(d=>d.Uid==uid));
            const int per=8;int pages=Mathf.Max(1,(list.Count+per-1)/per);labPage=Mathf.Clamp(labPage,0,pages-1);
            for(int i=0;i<per&&labPage*per+i<list.Count;i++)
            {
                var d=list[labPage*per+i];string uid=d.Uid;
                var label=(labTeam.Contains(uid)?"✓ ":"")+PassportPolicy.NameOf(d)+" · "+PassportPolicy.ElementList(BattleElements.Affinities(s,d),vi);
                InventoryButton(p,label,24+(i%2)*478,-108-(i/2)*70,460,60,()=>{
                    if(labTeam.Contains(uid))labTeam.Remove(uid);else if(labTeam.Count<3)labTeam.Add(uid);
                    ShowLabRoster();
                });
            }
            Write(p,(vi?"Đội đã chọn ":"Selected ")+labTeam.Count+"/3 · "+(labPage+1)+"/"+pages,18,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-430),new Vector2(-24,-390));
            InventoryButton(p,"‹",24,-438,80,44,()=>{labPage--;ShowLabRoster();},labPage>0);
            InventoryButton(p,"›",896,-438,80,44,()=>{labPage++;ShowLabRoster();},labPage+1<pages);
            InventoryButton(p,vi?"Bắt đầu với rồng của tôi":"Practice with my dragons",24,-500,460,54,()=>{
                var team=new List<LabDragon>();
                foreach(var uid in labTeam){var d=host.Session.State.FindDragon(uid);if(d!=null&&d.Location.Kind!=LocationKind.Released)team.Add(new LabDragon(PassportPolicy.NameOf(d),BattleElements.Affinities(host.Session.State,d)));}
                if(team.Count>0)StartLab(team);
            },labTeam.Count>0);
            InventoryButton(p,vi?"Thử đội mẫu":"Try loaner team",520,-500,456,54,()=>StartLab(new[]{LabDragon.Sample("emberling"),LabDragon.Sample("droplet"),LabDragon.Sample("zephyr")}));
            InventoryButton(p,vi?"Tiếp tục buổi tập":"Resume practice",24,-564,952,44,ShowLab,lab!=null);
        }
        void StartLab(IReadOnlyList<LabDragon> team)
        {lab=new TacticalLab(team);labActor=0;labElement=0;labKind=LabActionKind.Cast;labForm=LabForm.Bolt;labEffect=LabEffect.Push;labPreview=false;labNotice="";ShowLab();}
        static string LabSurfaceName(LabSurface s,bool vi)
        {
            if(!vi)return s.ToString();
            return s switch{LabSurface.Fire=>"Lửa",LabSurface.Water=>"Ướt",LabSurface.Nature=>"Cây",LabSurface.Sky=>"Gió",LabSurface.Astral=>"Sao",LabSurface.Steam=>"Sương",LabSurface.Ice=>"Băng",LabSurface.Lightning=>"Sét",LabSurface.Growth=>"Mầm",LabSurface.Ash=>"Tro",LabSurface.Spores=>"Bào tử",_=>""};
        }
        static Color LabColor(LabSurface s)=>s switch
        {
            LabSurface.Fire=>new Color(.90f,.57f,.35f),LabSurface.Water=>new Color(.47f,.72f,.87f),
            LabSurface.Nature=>new Color(.56f,.76f,.39f),LabSurface.Sky=>new Color(.75f,.85f,.89f),
            LabSurface.Astral=>new Color(.70f,.60f,.84f),LabSurface.Steam=>new Color(.78f,.80f,.82f),
            LabSurface.Ice=>new Color(.65f,.89f,.96f),LabSurface.Lightning=>new Color(.96f,.84f,.32f),
            LabSurface.Growth=>new Color(.47f,.81f,.58f),LabSurface.Ash=>new Color(.67f,.55f,.49f),
            LabSurface.Spores=>new Color(.83f,.71f,.88f),_=>new Color(.88f,.88f,.72f)
        };
        void ShowLab()
        {
            if(lab==null||host.Session?.State?.SaveId!=labSave)return;
            bool vi=ui.Vietnamese;var current=lab.Draft;
            if(labActor>=current.Units.Count||current.Units[labActor].Enemy||!current.Units[labActor].Alive||lab.HasActed(labActor))
                foreach(var candidate in current.Units)if(!candidate.Enemy&&candidate.Alive&&!lab.HasActed(candidate.Id)){labActor=candidate.Id;labElement=0;break;}
            var active=current.Units[labActor];labElement=Mathf.Clamp(labElement,0,active.Dragon.Affinities.Count-1);
            var view=labPreview?lab.Preview():current;
            var p=OpenModal("Living element board",new Vector2(1200,750));
            InventoryTitle(p,vi?"Đài nghiên cứu · Nguyên tố sống":"Tactical Lab · Living elements",
                (vi?"Vòng ":"Round ")+current.Round+"/"+TacticalLab.MaxRounds+" · "+(labPreview?(vi?"Dự báo sau lượt địch":"Forecast after enemies"):(vi?"Lập kế hoạch":"Planning"))+" · "+labNotice);
            for(int cell=0;cell<25;cell++)
            {
                int targetCell=cell;
                var tile=Node("Tile "+cell,p);Pin(tile,new Vector2(0,1),new Vector2(24+cell%5*108,-104-cell/5*108),new Vector2(102,102));
                var image=tile.gameObject.AddComponent<Image>();image.sprite=rounded;image.type=Image.Type.Sliced;image.color=LabColor(view.Surface(cell));
                var u=view.At(cell);
                bool marked=false;foreach(var intent in lab.Intents)if(intent.Attack&&intent.Cell==cell)marked=true;
                string name=u==null?"":(u.Enemy?"E":"D")+(u.Id+1)+" "+u.Dragon.Name+"\n"+u.Hp+"/30"+(u.Shield>0?" +"+u.Shield:"")+(u.Weakened?" ↓":"");
                var label=LabSurfaceName(view.Surface(cell),vi)+(marked?" !":"")+(name.Length>0?"\n"+name:"");
                Write(tile,label,14,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(3,3),new Vector2(-3,-3));
                if(u!=null&&(u.Enemy||u.Id==labActor)||marked)
                {
                    var outline=tile.gameObject.AddComponent<Outline>();outline.effectColor=marked?new Color(.8f,.24f,.19f):u.Enemy?new Color(.7f,.24f,.22f):new Color(.15f,.55f,.45f);outline.effectDistance=new Vector2(3,3);
                }
                var btn=tile.gameObject.AddComponent<Button>();btn.targetGraphic=image;
                btn.onClick.AddListener(()=>{
                    if(labPreview){labPreview=false;ShowLab();return;}
                    var a=new LabAction(labActor,labKind,targetCell,active.Dragon.Affinities[labElement],labForm,labEffect);
                    labNotice=lab.TryPlan(a)?"":(vi?"Ô hoặc thao tác không hợp lệ":"Illegal tile or action");
                    ShowLab();
                });
            }
            int row=0;
            foreach(var ally in current.Units)
            {
                if(ally.Enemy)continue;int id=ally.Id;
                InventoryButton(p,(id==labActor?"▶ ":"")+ally.Dragon.Name+" "+ally.Hp+"/30"+(lab.HasActed(id)?" ✓":""),580,-100-row*48,590,42,()=>{labActor=id;labElement=0;labPreview=false;ShowLab();},ally.Alive&&!lab.HasActed(id));row++;
            }
            InventoryButton(p,(vi?"Di chuyển":"Move")+(labKind==LabActionKind.Move?" ✓":""),580,-250,185,46,()=>{labKind=LabActionKind.Move;labPreview=false;ShowLab();});
            InventoryButton(p,(vi?"Thi triển":"Cast")+(labKind==LabActionKind.Cast?" ✓":""),775,-250,185,46,()=>{labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
            InventoryButton(p,vi?"Chờ":"Wait",970,-250,200,46,()=>{lab.TryPlan(new LabAction(labActor,LabActionKind.Wait,active.Cell));labPreview=false;ShowLab();},active.Alive&&!lab.HasActed(labActor));
            InventoryButton(p,(vi?"Hệ: ":"Element: ")+PassportPolicy.Element(active.Dragon.Affinities[labElement],vi),580,-304,590,44,()=>{labElement=(labElement+1)%active.Dragon.Affinities.Count;labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
            string form=labForm==LabForm.Bolt?(vi?"Tia":"Bolt"):labForm==LabForm.Burst?(vi?"Vùng":"Burst"):(vi?"Dây chuyền":"Chain");
            string effect=labEffect==LabEffect.Push?(vi?"Đẩy lùi":"Push"):labEffect==LabEffect.Weaken?(vi?"Suy yếu":"Weaken"):(vi?"Tạo khiên":"Ward");
            InventoryButton(p,(vi?"Dạng: ":"Form: ")+form,580,-354,285,44,()=>{labForm=(LabForm)(((int)labForm+1)%3);labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
            InventoryButton(p,effect,875,-354,295,44,()=>{labEffect=(LabEffect)(((int)labEffect+1)%3);labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
            Write(p,vi?"! Ô địch báo đánh. Chọn rồng, hành động rồi ô đích. Mỗi rồng 1 hành động.":"! Enemy attack tile. Select dragon, action, then cell. One action per dragon.",16,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(580,-458),new Vector2(-26,-406));
            var lines=new List<string>();foreach(var line in view.Log)lines.Add(line);
            string log=string.Join("\n",lines.GetRange(Math.Max(0,lines.Count-4),Math.Min(4,lines.Count)));
            Write(p,log,14,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(580,-554),new Vector2(-26,-462));
            string result=view.Outcome==LabOutcome.Ongoing?"":view.Outcome.ToString();
            Write(p,result,18,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(580,-586),new Vector2(-26,-554));
            InventoryButton(p,vi?"Hoàn tác":"Undo",580,-592,185,46,()=>{lab.Undo();labPreview=false;ShowLab();},lab.Plan.Count>0);
            InventoryButton(p,labPreview?(vi?"Về kế hoạch":"Back to plan"):(vi?"Xem trước":"Preview"),775,-592,185,46,()=>{labPreview=!labPreview;ShowLab();});
            InventoryButton(p,vi?"Chốt lượt":"Confirm",970,-592,200,46,()=>{if(lab.Commit()){labPreview=false;labNotice="";}ShowLab();},lab.Ready);
            InventoryButton(p,vi?"Chọn đội / chơi lại":"Team / restart",24,-654,540,60,ShowLabRoster);
            InventoryButton(p,vi?"Xóa kế hoạch":"Clear plan",580,-654,590,60,()=>{lab.ClearPlan();labPreview=false;ShowLab();},lab.Plan.Count>0);
        }
    }
}
