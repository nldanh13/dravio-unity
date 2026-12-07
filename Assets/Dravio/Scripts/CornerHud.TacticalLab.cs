using System;
using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Battle;
using Dravio.Domain.Catalog;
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
        bool labCircuitMode=true;
        bool labAdvancedRoster,labAdvancedBoard;
        int labCircuitIndex;
        LabScenario labScenario;
        string labNotice="";

        void OpenTacticalLab()
        {
            var s=host.Session?.State;if(s==null)return;
            if(labSave!=s.SaveId){lab=null;labTeam.Clear();labSave=s.SaveId;labPage=0;labScenario=LabScenario.MeadowDuel;labCircuitMode=true;labAdvancedRoster=false;labAdvancedBoard=false;Array.Clear(labLoanerRelics,0,labLoanerRelics.Length);}
            ShowLabRoster();
        }
        void ShowLabRoster()
        {
            var s=host.Session?.State;if(s==null||s.SaveId!=labSave)return;
            bool vi=ui.Vietnamese;
            var p=OpenModal("Tactical Lab roster",new Vector2(1000,700));
            InventoryTitle(p,vi?"Đài nghiên cứu chiến thuật":"Tactical research lab",vi?"Thử nghiệm miễn phí · chỉ số chuẩn hóa · không thay đổi save":"Free practice · normalized stats · no save changes");
            var list=new List<DragonState>();foreach(var d in s.Dragons)if(d.Location.Kind!=LocationKind.Released)list.Add(d);
            labTeam.RemoveAll(uid=>!list.Exists(d=>d.Uid==uid));
            const int per=8;int pages=Mathf.Max(1,(list.Count+per-1)/per);labPage=Mathf.Clamp(labPage,0,pages-1);
            for(int i=0;i<per&&labPage*per+i<list.Count;i++)
            {
                var d=list[labPage*per+i];string uid=d.Uid;
                var label=(labTeam.Contains(uid)?"✓ ":"")+PassportPolicy.NameOf(d)+" · "+PassportPolicy.ElementList(BattleElements.Affinities(s,d),vi)+(labAdvancedRoster?" · "+MobilityName(LabDragon.MobilityOf(SpeciesCatalog.Get(d.SpeciesId)),vi):"");
                InventoryButton(p,label,24+(i%2)*478,-108-(i/2)*70,labAdvancedRoster?334:460,60,()=>{
                    if(labTeam.Contains(uid))labTeam.Remove(uid);else if(labTeam.Count<3)labTeam.Add(uid);
                    ShowLabRoster();
                });
                if(labAdvancedRoster)InventoryButton(p,"Circuit",366+(i%2)*478,-108-(i/2)*70,118,60,()=>OpenCircuitEditor(uid));
            }
            Write(p,(vi?"Đội đã chọn ":"Selected ")+labTeam.Count+"/3 · "+(labPage+1)+"/"+pages,18,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-430),new Vector2(-24,-390));
            InventoryButton(p,"‹",24,-438,80,44,()=>{labPage--;ShowLabRoster();},labPage>0);
            InventoryButton(p,"›",896,-438,80,44,()=>{labPage++;ShowLabRoster();},labPage+1<pages);
            InventoryButton(p,vi?"Bắt đầu với rồng của tôi":"Practice with my dragons",24,-500,460,54,()=>{
                var team=new List<LabDragon>();var ids=new List<string>();
                var state=host.Session?.State;if(state==null||state.SaveId!=labSave)return;
                foreach(var uid in labTeam)
                {
                    var d=state.FindDragon(uid);if(d==null||d.Location.Kind==LocationKind.Released)continue;
                    ids.Add(uid);
                    if(labCircuitMode)
                    {
                        var profile=GeneCircuitProfile.From(state,d);
                        team.Add(LabDragon.WithCircuit(PassportPolicy.NameOf(d),profile,ReadCircuit(state.SaveId,uid,profile)).WithRelic(ReadRelic(state.SaveId,uid)));
                    }
                    else team.Add(new LabDragon(PassportPolicy.NameOf(d),BattleElements.Affinities(state,d),LabDragon.MobilityOf(SpeciesCatalog.Get(d.SpeciesId))).WithRelic(ReadRelic(state.SaveId,uid)));
                }
                if(team.Count>0)StartLab(team,ids,OwnedLinks(state,ids,team));
            },labTeam.Count>0);
            InventoryButton(p,vi?"Thử đội mẫu":"Try loaner team",520,-500,456,54,()=>{
                var team=new[]{LabLoaner("emberling").WithRelic(labLoanerRelics[0]),LabLoaner("droplet").WithRelic(labLoanerRelics[1]),LabLoaner("zephyr").WithRelic(labLoanerRelics[2])};
                var links=new[]{LabBondRules.Describe(0,1,Personality.Calm,Personality.Calm,team[0].Affinities,team[1].Affinities),LabBondRules.Describe(0,2,Personality.Calm,Personality.Playful,team[0].Affinities,team[2].Affinities),LabBondRules.Describe(1,2,Personality.Calm,Personality.Playful,team[1].Affinities,team[2].Affinities)};
                StartLab(team,null,links);
            });
            InventoryButton(p,(vi?"Bản đồ: ":"Map: ")+ScenarioName(labScenario,vi),24,-564,460,48,()=>{labScenario=(LabScenario)(((int)labScenario+1)%3);ShowLabRoster();});
            InventoryButton(p,labAdvancedRoster?(vi?"Ẩn tùy chỉnh":"Hide setup"):(vi?"Tùy chỉnh nâng cao":"Advanced setup"),520,-564,456,48,()=>{
                labAdvancedRoster=!labAdvancedRoster;
                // Free-form sandbox needs the advanced controls; leaving setup returns to equipped circuits.
                if(!labAdvancedRoster)labCircuitMode=true;
                ShowLabRoster();
            });
            if(labAdvancedRoster)
            {
                InventoryButton(p,labCircuitMode?(vi?"Circuit":"Circuit"):(vi?"Tự do":"Sandbox"),24,-626,222,44,()=>{labCircuitMode=!labCircuitMode;ShowLabRoster();});
                InventoryButton(p,vi?"Liên kết":"Bonds",256,-626,222,44,ShowBondRoster,labTeam.Count>=2);
                InventoryButton(p,vi?"Cổ vật":"Relics",488,-626,222,44,ShowRelicRoster);
                InventoryButton(p,vi?"Tiếp tục":"Resume",720,-626,256,44,ShowLab,lab!=null);
            }
            else
            {
                InventoryButton(p,vi?"Hướng dẫn nhanh":"Quick guide",24,-626,460,44,()=>ShowLabBasics(false));
                InventoryButton(p,vi?"Tiếp tục buổi tập":"Resume practice",520,-626,456,44,ShowLab,lab!=null);
            }
        }
        LabDragon LabLoaner(string species)
        {
            if(!labCircuitMode)return LabDragon.Sample(species);
            var profile=GeneCircuitProfile.From(SpeciesCatalog.Get(species),10);
            return LabDragon.WithCircuit(species,profile,profile.Default());
        }
        void StartLab(IReadOnlyList<LabDragon> team,List<string> ids=null,IReadOnlyList<LabBondLink> links=null)
        {lab=new TacticalLab(team,labScenario,links);labAdvancedBoard=false;foreach(var d in team)if(!d.CircuitMode)labAdvancedBoard=true;ResetLabInstincts();labBondUids=ids==null?null:new List<string>(ids);labBondRecorded=false;labPartner=-1;labActor=0;labElement=0;labCircuitIndex=0;labKind=LabActionKind.Cast;labForm=LabForm.Bolt;labEffect=LabEffect.Push;labPreview=false;labNotice="";ShowLab();}
        static string ScenarioName(LabScenario scenario,bool vi)=>scenario switch
        {
            LabScenario.ShrineGuard=>vi?"Giữ đền":"Hold shrine",
            LabScenario.RiverCrossing=>vi?"Vượt sông":"River crossing",
            _=>vi?"Đồng cỏ":"Meadow duel"
        };
        static string MobilityName(LabMobility mobility,bool vi)
        {
            var modes=new List<string>();
            if((mobility&LabMobility.Walk)!=0)modes.Add(vi?"Đi":"Walk");
            if((mobility&LabMobility.Swim)!=0)modes.Add(vi?"Bơi":"Swim");
            if((mobility&LabMobility.Fly)!=0)modes.Add(vi?"Bay":"Fly");
            if((mobility&LabMobility.Burrow)!=0)modes.Add(vi?"Đào":"Burrow");
            return string.Join("/",modes);
        }
        static string ObjectiveText(LabBoard b,bool vi)=>b.Scenario switch
        {
            LabScenario.ShrineGuard=>(vi?"Giữ đền 3 vòng liên tiếp ":"Hold shrine for 3 consecutive rounds ")+b.ObjectiveProgress+"/3",
            LabScenario.RiverCrossing=>(vi?"Đến cổng cuối vòng ":"Reach the exit at round end ")+b.ObjectiveProgress+"/1",
            _=>vi?"Hạ toàn bộ đối thủ":"Defeat all opponents"
        };
        void ShowLabBasics(bool fromBoard)
        {
            bool vi=ui.Vietnamese;var p=OpenModal("Quick tactical guide",new Vector2(900,660));
            InventoryTitle(p,vi?"Học chiến thuật từng bước":"Learn tactics step by step",vi?"Không cần nhớ công thức. Hãy xem dự báo.":"No formulas to memorize. Check the forecast.");
            string guide=vi?
                "1. Chọn rồng và Di chuyển hoặc một kỹ năng; chạm ô sáng để lập kế hoạch.\n\n2. Ô ! là vị trí đối thủ định đánh. Dời rồng khỏi ô nguy hiểm nếu cần.\n\n3. Chú ý ô có nguyên tố: dùng một hệ khác để tạo phản ứng.\n\n4. Bấm Gợi ý đội nếu chưa biết làm gì. Xem dự báo; Hoàn tác nếu muốn đổi, rồi Chốt lượt.\n\nKhi đã quen, thử Giữ đền / Vượt sông. Mục Tùy chỉnh nâng cao có Circuit, Liên kết và Cổ vật. Cấu hình đã lưu vẫn có hiệu lực khi dùng giao diện đơn giản.":
                "1. Select a dragon and Move or an equipped skill; tap a bright tile to plan.\n\n2. ! marks an incoming enemy attack. Move away if needed.\n\n3. Notice elemental tiles: paint a different element to create a reaction.\n\n4. Use Suggest team if unsure. Check the forecast, Undo to change, then Confirm.\n\nWhen comfortable, try Hold shrine / River crossing. Advanced setup contains Circuit, Bonds and Relics. Saved loadouts still apply in the simple view.";
            Write(p,guide,20,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,0),new Vector2(1,1),new Vector2(24,90),new Vector2(-24,-102));
            InventoryButton(p,vi?"Quay lại":"Back",24,-582,852,52,()=>{if(fromBoard)ShowLab();else ShowLabRoster();});
        }
        static string SimpleSkill(GeneCircuit circuit,bool vi)
            =>PassportPolicy.Element(circuit.Element,vi)+" · "+CircuitForm(circuit.Form,vi)+" · "+CircuitEffect(circuit.Effect,vi);
        void ShowLabGuide()
        {
            bool vi=ui.Vietnamese;var p=OpenModal("Reaction guide",new Vector2(900,710));
            InventoryTitle(p,vi?"Sổ phản ứng nguyên tố":"Elemental reaction guide",vi?"Tác động nguyên tố thứ hai lên ô đã có hệ thứ nhất.":"Paint a second element on a tile with the first.");
            string guide=vi?"Lửa + Nước = Sương · giảm nửa sát thương tiếp theo trên ô\nNước + Trời = Băng · chặn di chuyển; rồng bay (hoặc hệ Trời ở Đồng cỏ) được qua\nLửa + Trời = Sét · đánh lan địch ở ô ướt kề bên (4 HP)\nNước + Thiên nhiên = Mầm · hồi 3 HP cuối vòng\nLửa + Thiên nhiên = Tro · trừ 3 HP cuối vòng\nThiên nhiên + Trời = Bào tử · lan Cây ra ô trống kề bên\n\nTia: tầm 3, 10 HP · Vùng: tầm 2, 5 HP · Dây chuyền: tầm 3, 6 HP\nĐẩy lùi 1 ô · Suy yếu đòn tiếp theo · Tạo khiên 4 HP":"Fire + Water = Steam · halves later damage on tile\nWater + Sky = Ice · blocks entry except flyers (or Sky in Meadow)\nFire + Sky = Lightning · 4 HP to adjacent wet enemies\nWater + Nature = Growth · heals 3 HP after round\nFire + Nature = Ash · deals 3 HP after round\nNature + Sky = Spores · spreads Nature to clear neighbors\n\nBolt: range 3, 10 HP · Burst: range 2, 5 HP · Chain: range 3, 6 HP\nPush one tile · Weaken next attack · Ward 4 HP";
            guide+=vi?"\n\nBản đồ nâng cao: đá chặn điểm đến; hồ sâu cần bơi/bay. Bay đi 2 ô, đào vượt 1 đá, bơi đi 2 ô qua hồ. Ô ! là đòn địch đã báo trước. Giữ đền hoặc tới cổng phải sống qua cuối vòng.":"\n\nAdvanced maps: rocks block landing; deep water needs swim/fly. Fly 2 cells, burrow across one rock, swim 2 cells via water. ! marks enemy intent. Hold shrine or reach exit alive at round end.";
            Write(p,guide,18,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,0),new Vector2(1,1),new Vector2(24,100),new Vector2(-24,-104));
            InventoryButton(p,vi?"Quay lại chiến trường":"Back to board",24,-632,852,56,ShowLab);
        }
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
                foreach(var candidate in current.Units)if(!candidate.Enemy&&candidate.Alive&&!lab.HasActed(candidate.Id)){labActor=candidate.Id;labElement=0;labCircuitIndex=0;labKind=LabActionKind.Cast;break;}
            var active=current.Units[labActor];labElement=Mathf.Clamp(labElement,0,active.Dragon.Affinities.Count-1);
            var castElement=active.Dragon.Affinities[labElement];var castForm=labForm;var castEffect=labEffect;
            if(active.Dragon.CircuitMode)
            {
                labCircuitIndex=Mathf.Clamp(labCircuitIndex,0,active.Dragon.Circuits.Count-1);
                var circuit=active.Dragon.Circuits[labCircuitIndex];castElement=circuit.Element;castForm=circuit.Form;castEffect=circuit.Effect;
            }
            var partners=new List<int>();
            foreach(var link in current.Links)
            {
                int other=link.Other(labActor);
                if(other>=0&&current.Units[other].Alive&&!lab.HasActed(other)&&!lab.HasActed(labActor)&&(current.UsedBondMask&link.Mask)==0)partners.Add(other);
            }
            if(!partners.Contains(labPartner))labPartner=partners.Count>0?partners[0]:-1;
            if(labKind==LabActionKind.Bond&&labPartner<0)labKind=LabActionKind.Cast;
            int chosenPartner=labKind==LabActionKind.Bond?labPartner:-1;
            var summary=LabForecastSummary.For(lab);
            var view=labPreview?lab.Preview():current;
            var p=OpenModal("Living element board",new Vector2(1200,750));
            InventoryTitle(p,(vi?"Đài nghiên cứu · ":"Tactical Lab · ")+ScenarioName(current.Scenario,vi),
                (vi?"Vòng ":"Round ")+current.Round+"/"+TacticalLab.MaxRounds+" · "+(labPreview?(lab.Ready?(vi?"Dự báo hoàn chỉnh":"Full forecast"):(vi?"Dự báo tạm · rồng chưa chọn sẽ chờ":"Partial forecast · unplanned allies wait")):(vi?"Lập kế hoạch":"Planning"))+" · "+ObjectiveText(view,vi)+(string.IsNullOrEmpty(labNotice)?"":" · "+labNotice));
            for(int cell=0;cell<25;cell++)
            {
                int targetCell=cell;
                var tile=Node("Tile "+cell,p);Pin(tile,new Vector2(0,1),new Vector2(24+cell%5*108,-104-cell/5*108),new Vector2(102,102));
                var image=tile.gameObject.AddComponent<Image>();image.sprite=rounded;image.type=Image.Type.Sliced;image.color=view.Terrain(cell)==LabTerrain.Rock?new Color(.58f,.56f,.54f):view.Terrain(cell)==LabTerrain.DeepWater?new Color(.28f,.60f,.82f):LabColor(view.Surface(cell));
                var u=view.At(cell);
                bool marked=false,moving=false;foreach(var intent in lab.Intents)if(intent.Cell==cell){if(intent.Attack)marked=true;else moving=true;}
                var legal=!labPreview&&lab.CanPlan(new LabAction(labActor,labKind,cell,castElement,castForm,castEffect,chosenPartner));
                string name=u==null?"":(u.Enemy?"E":"D")+(u.Id+1)+" "+u.Dragon.Name+"\n"+u.Hp+"/30"+(u.Shield>0?" +"+u.Shield:"")+(u.Weakened?" ↓":"");
                string terrain=view.Terrain(cell)==LabTerrain.Rock?(vi?"Đá":"Rock"):view.Terrain(cell)==LabTerrain.DeepWater?(vi?"Hồ sâu":"Deep water"):"";
                string objective=cell==view.ObjectiveCell?(view.Scenario==LabScenario.ShrineGuard?(vi?"ĐỀN":"SHRINE"):(vi?"CỔNG":"EXIT")):"";
                var label=(objective.Length>0?objective+"\n":"")+(terrain.Length>0?terrain+"\n":"")+LabSurfaceName(view.Surface(cell),vi)+(view.Remaining(cell)>0?" "+view.Remaining(cell):"")+(marked?" !":"")+(moving?" →":"")+(name.Length>0?"\n"+name:"");
                if(!legal&&!labPreview)image.color=Color.Lerp(image.color,new Color(.56f,.56f,.56f),.22f);
                Write(tile,label,14,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(3,3),new Vector2(-3,-3));
                if(u!=null&&(u.Enemy||u.Id==labActor)||marked)
                {
                    var outline=tile.gameObject.AddComponent<Outline>();outline.effectColor=marked?new Color(.8f,.24f,.19f):u.Enemy?new Color(.7f,.24f,.22f):new Color(.15f,.55f,.45f);outline.effectDistance=new Vector2(3,3);
                }
                var btn=tile.gameObject.AddComponent<Button>();btn.targetGraphic=image;
                btn.interactable=legal||labPreview;
                btn.onClick.AddListener(()=>{
                    if(labPreview){labPreview=false;ShowLab();return;}
                    var a=new LabAction(labActor,labKind,targetCell,castElement,castForm,castEffect,chosenPartner);
                    labNotice=lab.TryPlan(a)?"":(vi?"Ô hoặc thao tác không hợp lệ":"Illegal tile or action");
                    ShowLab();
                });
            }
            int row=0;
            foreach(var ally in current.Units)
            {
                if(ally.Enemy)continue;int id=ally.Id;
                InventoryButton(p,(id==labActor?"▶ ":"")+ally.Dragon.Name+" · "+(labAdvancedBoard?MobilityName(ally.Dragon.Mobility,vi)+" · ":"")+ally.Hp+"/30"+(labAdvancedBoard&&ally.Dragon.Relic!=LabRelic.None?" · "+RelicName(ally.Dragon.Relic,vi)+(ally.Dragon.Relic==LabRelic.WindCompass&&ally.RelicUses>0?" (✓)":""):"")+(lab.HasActed(id)?" ✓":""),580,-100-row*48,590,42,()=>{labActor=id;labElement=0;labCircuitIndex=0;labKind=LabActionKind.Cast;labPreview=false;ShowLab();},ally.Alive&&!lab.HasActed(id));row++;
            }
            if(!labAdvancedBoard&&active.Dragon.CircuitMode)
            {
                InventoryButton(p,(vi?"Di chuyển":"Move")+(labKind==LabActionKind.Move?" ✓":""),580,-250,138,46,()=>{labKind=LabActionKind.Move;labPreview=false;ShowLab();});
                InventoryButton(p,(vi?"Liên kết":"Bond")+(labKind==LabActionKind.Bond?" ✓":""),728,-250,138,46,()=>{labKind=LabActionKind.Bond;labPreview=false;ShowLab();},partners.Count>0);
                InventoryButton(p,vi?"Chờ":"Wait",876,-250,138,46,()=>{lab.TryPlan(new LabAction(labActor,LabActionKind.Wait,active.Cell));labPreview=false;ShowLab();},active.Alive&&!lab.HasActed(labActor)&&current.Outcome==LabOutcome.Ongoing);
                InventoryButton(p,vi?"Gợi ý đội":"Suggest team",1024,-250,146,46,()=>{
                    BattleInstinct.FillPlan(lab,labInstincts);labPreview=false;labNotice="";ShowLab();
                },current.Outcome==LabOutcome.Ongoing&&!lab.Ready);
                if(labKind==LabActionKind.Bond&&chosenPartner>=0)
                {
                    var link=TacticalLab.Link(current,labActor,chosenPartner);
                    InventoryButton(p,BondName(link,vi)+" · "+current.Units[chosenPartner].Dragon.Name,580,-304,590,44,
                        ()=>{labPartner=partners[(partners.IndexOf(chosenPartner)+1)%partners.Count];labPreview=false;ShowLab();});
                    Write(p,BondDetail(link,vi),15,Ink,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(580,-402),new Vector2(-230,-354));
                    InventoryButton(p,vi?"Về kỹ năng":"Back to skills",970,-354,200,44,()=>{labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
                }
                else
                {
                    for(int i=0;i<active.Dragon.Circuits.Count;i++)
                    {
                        int index=i;
                        InventoryButton(p,(labKind==LabActionKind.Cast&&labCircuitIndex==index?"▶ ":"")+SimpleSkill(active.Dragon.Circuits[index],vi),580,-304-i*50,590,44,
                            ()=>{labCircuitIndex=index;labKind=LabActionKind.Cast;labPreview=false;ShowLab();},current.Outcome==LabOutcome.Ongoing&&active.Alive&&!lab.HasActed(labActor));
                    }
                }
            }
            else
            {
            InventoryButton(p,(vi?"Di chuyển":"Move")+(labKind==LabActionKind.Move?" ✓":""),580,-250,138,46,()=>{labKind=LabActionKind.Move;labPreview=false;ShowLab();});
            InventoryButton(p,(vi?"Thi triển":"Cast")+(labKind==LabActionKind.Cast?" ✓":""),728,-250,138,46,()=>{labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
            InventoryButton(p,(vi?"Liên kết":"Bond")+(labKind==LabActionKind.Bond?" ✓":""),876,-250,144,46,()=>{labKind=LabActionKind.Bond;labPreview=false;ShowLab();},partners.Count>0);
            InventoryButton(p,vi?"Chờ":"Wait",1030,-250,140,46,()=>{lab.TryPlan(new LabAction(labActor,LabActionKind.Wait,active.Cell));labPreview=false;ShowLab();},active.Alive&&!lab.HasActed(labActor));
            if(labKind==LabActionKind.Bond&&chosenPartner>=0)
            {
                var link=TacticalLab.Link(current,labActor,chosenPartner);
                InventoryButton(p,(vi?"Đồng đội: ":"Partner: ")+current.Units[chosenPartner].Dragon.Name+" · "+BondName(link,vi),580,-304,590,44,()=>{labPartner=partners[(partners.IndexOf(chosenPartner)+1)%partners.Count];labPreview=false;ShowLab();});
                Write(p,BondDetail(link,vi)+((active.Dragon.Relic==LabRelic.CompanionPendant||current.Units[chosenPartner].Dragon.Relic==LabRelic.CompanionPendant)?(vi?" · cách nhau tối đa 3 ô":" · pair within 3 cells"):(vi?" · cách nhau tối đa 2 ô":" · pair within 2 cells")),16,Ink,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(580,-402),new Vector2(-26,-354));
            }
            else if(active.Dragon.CircuitMode)
            {
                for(int i=0;i<active.Dragon.Circuits.Count;i++)
                {
                    int index=i;
                    InventoryButton(p,(labCircuitIndex==index?"▶ ":"")+(index+1)+". "+CircuitLabel(active.Dragon.Circuits[index],vi),580,-304-i*50,590,44,
                        ()=>{labCircuitIndex=index;labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
                }
            }
            else
            {
            InventoryButton(p,(vi?"Hệ: ":"Element: ")+PassportPolicy.Element(active.Dragon.Affinities[labElement],vi),580,-304,590,44,()=>{labElement=(labElement+1)%active.Dragon.Affinities.Count;labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
            string form=labForm==LabForm.Bolt?(vi?"Tia":"Bolt"):labForm==LabForm.Burst?(vi?"Vùng":"Burst"):(vi?"Dây chuyền":"Chain");
            string effect=labEffect==LabEffect.Push?(vi?"Đẩy lùi":"Push"):labEffect==LabEffect.Weaken?(vi?"Suy yếu":"Weaken"):(vi?"Tạo khiên":"Ward");
            InventoryButton(p,(vi?"Dạng: ":"Form: ")+form,580,-354,285,44,()=>{labForm=(LabForm)(((int)labForm+1)%3);labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
            InventoryButton(p,effect,875,-354,295,44,()=>{labEffect=(LabEffect)(((int)labEffect+1)%3);labKind=LabActionKind.Cast;labPreview=false;ShowLab();});
            }
            }
            Write(p,vi?"! Địch báo đánh · → Địch di chuyển. Ô sáng: hợp lệ. Mỗi rồng 1 hành động.":"! Enemy attack · → enemy move. Bright tiles are legal. One action per dragon.",16,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(580,-458),new Vector2(-26,-406));
            if(labAdvancedBoard)
            {
            var lines=new List<string>();foreach(var line in view.Log)lines.Add(line);
            string log=string.Join("\n",lines.GetRange(Math.Max(0,lines.Count-4),Math.Min(4,lines.Count)));
            Write(p,log,14,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(580,-554),new Vector2(-26,-462));
            }
            else
            {
                string heading=current.Outcome!=LabOutcome.Ongoing?(vi?"Kết quả trận":"Match result"):(summary.Complete?(vi?"Dự báo lượt":"Round forecast"):(vi?"Dự báo tạm (rồng chưa chọn sẽ chờ)":"Partial forecast (unplanned dragons wait)"));
                string detail=heading+" · "+summary.PlannedAllies+"/"+summary.LivingAllies+"\n"+
                    (vi?"Địch mất ":"Enemy HP lost ")+summary.EnemyHpLost+(vi?" · Đội mất ":" · Ally HP lost ")+summary.AllyHpLost+
                    (summary.AllyHealing>0?(vi?" · Hồi ":" · Heal ")+summary.AllyHealing:"")+"\n"+
                    (summary.AllyKnockouts>0?(vi?"Cảnh báo: rồng có thể gục ":"Warning: ally knockouts ")+summary.AllyKnockouts:
                        summary.AllyHpLost>0?(vi?"Có nguy cơ nhận sát thương":"Incoming damage predicted"):(vi?"Không dự báo mất HP":"No predicted ally HP loss"))+
                    (summary.Reactions>0?(vi?" · Phản ứng ":" · Reactions ")+summary.Reactions:"");
                if(current.Outcome!=LabOutcome.Ongoing)detail=vi?"Trận đã kết thúc. Chọn đội để chơi lại.":"Match complete. Return to team to restart.";
                Write(p,detail,17,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(580,-554),new Vector2(-26,-462));
            }
            string result=view.Outcome switch{LabOutcome.Won=>vi?"Thắng":"Victory",LabOutcome.Lost=>vi?"Thua":"Defeat",LabOutcome.Draw=>vi?"Hòa":"Draw",_=>""};
            if(labPreview&&current.Outcome==LabOutcome.Ongoing&&result.Length>0)result=(vi?"Dự báo: ":"Forecast: ")+result;
            Write(p,result,18,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(580,-586),new Vector2(-26,-554));
            InventoryButton(p,vi?"Hoàn tác":"Undo",580,-592,185,46,()=>{lab.Undo();labPreview=false;ShowLab();},lab.Plan.Count>0);
            InventoryButton(p,labPreview?(vi?"Về kế hoạch":"Back to plan"):(vi?"Xem trước":"Preview"),775,-592,185,46,()=>{labPreview=!labPreview;ShowLab();});
            InventoryButton(p,vi?"Chốt lượt":"Confirm",970,-592,200,46,()=>{if(lab.Commit()){labPreview=false;labNotice="";RecordCompletedBonds();}ShowLab();},lab.Ready);
            InventoryButton(p,vi?"Chọn đội / chơi lại":"Team / restart",24,-654,264,60,ShowLabRoster);
            bool canSimple=true;foreach(var ally in current.Units)if(!ally.Enemy&&!ally.Dragon.CircuitMode)canSimple=false;
            InventoryButton(p,labAdvancedBoard?(vi?"Giao diện đơn giản":"Simple view"):(vi?"Chi tiết nâng cao":"Advanced view"),300,-654,264,60,()=>{
                labAdvancedBoard=!labAdvancedBoard;ShowLab();
            },!labAdvancedBoard||canSimple);
            if(labAdvancedBoard)
            {
                InventoryButton(p,vi?"Bản năng / Thống kê":"Instinct / Stats",580,-654,285,60,ShowLabInstincts);
                InventoryButton(p,vi?"Sổ phản ứng":"Reaction guide",875,-654,295,60,ShowLabGuide);
            }
            else
            {
                InventoryButton(p,vi?"Xóa kế hoạch":"Clear plan",580,-654,285,60,()=>{lab.ClearPlan();labPreview=false;ShowLab();},lab.Plan.Count>0);
                InventoryButton(p,vi?"Hướng dẫn nhanh":"Quick guide",875,-654,295,60,()=>ShowLabBasics(true));
            }
        }
    }
}
