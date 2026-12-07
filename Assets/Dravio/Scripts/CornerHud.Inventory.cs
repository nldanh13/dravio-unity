using System.Collections.Generic;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Catalog;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using Dravio.Domain.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    public sealed partial class CornerHud
    {
        public bool TryOpenGameplayPage(HudPage page)
        {
            if(!built || hud==null || !hud.CornerMode)return false;
            if(page==HudPage.Dragons){OpenInventory(0,0);return true;}
            if(page==HudPage.Eggs){OpenNest(0);return true;}
            if(page==HudPage.Care && living!=null && living.SelectedUid!=null)
            {dismissed=null;ui.SetCollapsed(true);return true;}
            return false;
        }
        void InventoryTitle(RectTransform panel,string title,string detail)
        {
            Write(panel,title,26,Ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-50),new Vector2(-110,-12));
            Write(panel,detail,16,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-88),new Vector2(-24,-50));
        }
        void InventoryButton(RectTransform panel,string text,float x,float y,float w,float h,System.Action action,bool active=true,string icon=null,bool item=false)
            =>InventoryButton(panel,text,x,y,w,h,action,Look.Secondary,active,icon,item);
        void InventoryButton(RectTransform panel,string text,float x,float y,float w,float h,System.Action action,Look look,bool active=true,string icon=null,bool item=false)
        {
            var b=Pill(panel,text,C(DravioUiTokens.BorderWoodLight),Ink,()=>action());
            Pin((RectTransform)b.transform,new Vector2(0,1),new Vector2(x,y),new Vector2(w,h));
            b.interactable=active;
            Skin(b,look);
            if(icon!=null)GameplayAssetArt.ButtonIcon(b,b.GetComponentInChildren<Text>(true),icon,item);
        }
        void DrawDragonArt(RectTransform parent,GameState state,DragonState d)
        {
            parent=PortraitDisc(parent,C(DravioUiTokens.SurfaceParchment));
            var shot=DragonPortraitStudio.Portrait(d.SpeciesId,DragonPortraitStudio.StageOf(DragonLevels.StageOf(DragonLevels.LevelOf(state,d.Uid))));
            if(shot!=null){var raw=parent.gameObject.AddComponent<RawImage>();raw.texture=shot;raw.raycastTarget=false;return;}
            var story=SanctuaryIllustration.Art(d.SpeciesId);
            if(story!=null){var img=parent.gameObject.AddComponent<Image>();img.sprite=story;img.preserveAspect=true;img.raycastTarget=false;return;}
            var fallback=parent.gameObject.AddComponent<Image>();GameplayAssetArt.SetIcon(fallback,"dragons");
        }
        void OpenInventory(int filter,int page)
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            var all=s.Dragons.Where(d=>d.Location.Kind!=LocationKind.Released).ToList();
            var island=all.Count(d=>d.Location.Kind==LocationKind.Zone);
            var storage=all.Count(d=>d.Location.Kind==LocationKind.Storage);
            var list=all.Where(d=>filter==0 || (filter==1?d.Location.Kind==LocationKind.Zone:d.Location.Kind==LocationKind.Storage)).ToList();
            const int perPage=4;int pages=Mathf.Max(1,(list.Count+perPage-1)/perPage);page=Mathf.Clamp(page,0,pages-1);
            var panel=OpenModal("Dragon inventory",new Vector2(1080,650));
            InventoryTitle(panel,vi?"Kho rồng":"Dragon inventory",vi?$"Sở hữu {all.Count} · Trên đảo {island} · Trong kho {storage}":$"Owned {all.Count} · On island {island} · In storage {storage}");
            string[] tabs=vi?new[]{"Tất cả","Trên đảo","Trong kho"}:new[]{"All","On island","Storage"};
            for(int i=0;i<3;i++){int f=i;Tab(panel,tabs[i],24+i*180,-92,166,48,i==filter,()=>OpenInventory(f,0));}
            InventoryButton(panel,vi?"Đồ giám":"Codex",564,-92,166,44,()=>OpenCodex(null,0),true,"quests");
            if(list.Count==0)Write(panel,vi?"Chưa có rồng trong mục này. Hãy ấp trứng hoặc chọn mục Tất cả.":"No dragons here. Hatch an egg or select All.",20,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,80),new Vector2(-24,-150));
            for(int i=0;i<perPage && page*perPage+i<list.Count;i++)
            {
                var d=list[page*perPage+i];string uid=d.Uid;float y=-148-i*110;
                var row=Panel("Dragon row",panel,C(DravioUiTokens.SurfaceParchmentAlt));
                Pin(row,new Vector2(0,1),new Vector2(24,y),new Vector2(1032,98));
                var picture=Node("Portrait",row);Pin(picture,new Vector2(0,1),new Vector2(8,-6),new Vector2(84,84));DrawDragonArt(picture,s,d);
                Write(row,PassportPolicy.NameOf(d)+" · Lv "+DragonLevels.LevelOf(s,uid),20,Ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(104,-35),new Vector2(-400,-8));
                Write(row,PassportPolicy.StampOf(d,vi)+" · "+PassportPolicy.For(s,d,vi).Elements,15,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(104,-78),new Vector2(-400,-38));
                InventoryButton(row,vi?"Hồ sơ":"Profile",580,-16,118,62,()=>OpenPassport(uid));
                if(d.Location.Kind==LocationKind.Zone)
                {
                    bool producing=s.ProductionDragonIds.Contains(uid);
                    InventoryButton(row,producing?(vi?"Đang sinh vàng":"Producing"):(vi?"Bật sinh vàng":"Enable gold"),350,-52,212,36,
                        ()=>{if(Send(id=>new SetProductionSlotCommand(id,uid,!producing)))OpenInventory(filter,page);},Zones.CheckProduction(s,d,!producing)==null);
                    InventoryButton(row,vi?"Đổi chỗ":"Move",708,-16,128,62,()=>OpenHabitatPicker(uid));
                    InventoryButton(row,vi?"Cất kho":"Store",844,-16,178,62,()=>{if(Send(id=>new MoveDragonCommand(id,uid,MoveTarget.Storage)))OpenInventory(filter,page);},Zones.CheckMove(s,d,MoveTarget.Storage)==null);
                }
                else if(d.Location.Kind==LocationKind.Storage)InventoryButton(row,vi?"Đưa ra đảo":"Place",708,-16,314,62,()=>OpenHabitatPicker(uid));
                else Write(row,vi?"Đang bận / chăm sóc":"Busy / in care",15,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,new Vector2(.7f,0),Vector2.one,Vector2.zero,Vector2.zero);
            }
            InventoryButton(panel,"‹",24,-598,80,40,()=>OpenInventory(filter,page-1),page>0);
            InventoryButton(panel,"›",976,-598,80,40,()=>OpenInventory(filter,page+1),page+1<pages);
            Write(panel,(page+1)+"/"+pages,16,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(0,0),new Vector2(1,0),new Vector2(110,12),new Vector2(-110,52));
        }
        static string MoveReason(DomainErrorCode code,bool vi)=>code switch
        {
            DomainErrorCode.ZoneLocked=>vi?"Vùng chưa mở":"Realm locked",
            DomainErrorCode.HabitatLocked=>vi?"Sinh cảnh chưa mở":"Habitat locked",
            DomainErrorCode.HabitatUnsuitable=>vi?"Không phù hợp với loài":"Unsuitable habitat",
            DomainErrorCode.ZoneFull=>vi?"Đã đầy":"Full",
            DomainErrorCode.AlreadyThere=>vi?"Đang ở đây":"Already here",
            DomainErrorCode.DragonUnavailable=>vi?"Rồng đang bận":"Dragon busy",
            _=>code.ToString()
        };
        void OpenHabitatPicker(string uid,int page=0)
        {
            var s=host.Session?.State;var d=s?.FindDragon(uid);if(d==null)return;bool vi=ui.Vietnamese;
            var panel=OpenModal("Choose habitat",new Vector2(900,620));
            InventoryTitle(panel,(vi?"Chọn sinh cảnh cho ":"Choose habitat for ")+PassportPolicy.NameOf(d),vi?"Số chỗ trống tính theo vùng; rồng chỉ vào nơi phù hợp và đã mở.":"Capacity is shared by realm; dragons need a suitable, unlocked habitat.");
            int n=0;
            const int pageSize=7;
            int total=s.Zones.Where(z=>z!=null).Sum(z=>Zones.HabitatsOfZone(z.Id).Count);
            int pages=Mathf.Max(1,(total+pageSize-1)/pageSize);page=Mathf.Clamp(page,0,pages-1);
            foreach(var zone in s.Zones)
            {
                if(zone==null)continue;
                foreach(var h in Zones.HabitatsOfZone(zone.Id))
                {
                    int index=n++;
                    if(index<page*pageSize || index>=(page+1)*pageSize)continue;
                    var target=MoveTarget.Zone(zone.Id,h);
                    var err=Zones.CheckMove(s,d,target);
                    int free=zone.Unlocked?Mathf.Max(0,HabitatTiers.ZoneCapacity(s,zone)-Zones.ZoneOccupancy(s,zone.Id)+(d.Location.Kind==LocationKind.Zone && d.Location.ZoneId==zone.Id?1:0)):0;
                    string name=ResearchDiscoveryView.HabitatName(h,vi);
                    float y=-94-(index%pageSize)*58;
                    InventoryButton(panel,name+" · "+(vi?"Trống ":"Free ")+free+(err.HasValue?" · "+MoveReason(err.Value,vi):""),24,y,852,50,
                        ()=>{if(Send(id=>new MoveDragonCommand(id,uid,target))){CloseModal(false);hud.Camera3D?.TryFocus(DioramaPresentationConfig.AnchorForZone(target.ZoneId));living?.SelectResident(uid);Hint("Đã đưa rồng vào sinh cảnh","Dragon placed in habitat");}},!err.HasValue);
                }
            }
            InventoryButton(panel,vi?"Quay lại kho":"Back to inventory",24,-564,300,44,()=>OpenInventory(0,0));
            InventoryButton(panel,"‹",568,-564,82,44,()=>OpenHabitatPicker(uid,page-1),page>0);
            InventoryButton(panel,"›",794,-564,82,44,()=>OpenHabitatPicker(uid,page+1),page+1<pages);
            Write(panel,(page+1)+"/"+pages,16,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(1,0),new Vector2(1,0),new Vector2(-248,12),new Vector2(-110,56));
        }
        int marketPacks=1;
        void OpenMarket()
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            var panel=OpenModal("Market",new Vector2(850,560));
            InventoryTitle(panel,vi?"Cửa hàng & túi vật phẩm":"Market & items",vi?"Vàng "+CornerHudPolicy.Gold(s)+" · Thức ăn "+CornerHudPolicy.Food(s):"Gold "+CornerHudPolicy.Gold(s)+" · Food "+CornerHudPolicy.Food(s));
            // Quantity picker: − / + / max, then one BuyFoodCommand for the whole order (the Domain checks gold and the order cap).
            int maxPacks=QuantityPolicy.MaxFoodPacks(s);marketPacks=QuantityPolicy.Clamp(marketPacks,maxPacks);
            InventoryButton(panel,"-",24,-100,72,56,()=>{marketPacks=QuantityPolicy.Clamp(marketPacks-1,maxPacks);OpenMarket();},marketPacks>1);
            var amount=Panel("Food amount",panel,C(DravioUiTokens.SurfaceParchmentAlt));Pin(amount,new Vector2(0,1),new Vector2(104,-100),new Vector2(120,56));
            var at=Label(amount,20,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);at.text="x"+marketPacks;
            InventoryButton(panel,"+",232,-100,72,56,()=>{marketPacks=QuantityPolicy.Clamp(marketPacks+1,maxPacks);OpenMarket();},marketPacks<maxPacks);
            InventoryButton(panel,vi?"Tối đa":"Max",312,-100,110,56,()=>{marketPacks=maxPacks;OpenMarket();},marketPacks<maxPacks);
            InventoryButton(panel,QuantityPolicy.FoodOrder(marketPacks,vi),432,-100,394,56,()=>{int n=marketPacks;if(Send(id=>new BuyFoodCommand(id,n)))OpenMarket();},Look.Primary,FoodRules.CheckBuy(s,marketPacks)==null,"fruit",true);
            Write(panel,vi?"Mỗi gói: "+FoodRules.PackFood+" thức ăn · "+FoodRules.PackPriceG+" G":"Per pack: "+FoodRules.PackFood+" food · "+FoodRules.PackPriceG+" G",
                14,Ink2,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-196),new Vector2(-24,-162));
            InventoryButton(panel,vi?"Gói trứng & tổ ấp":"Egg packs & hatchery",24,-228,802,56,()=>OpenNest(0),true,"egg",true);
            InventoryButton(panel,vi?"Túi · vật liệu, thức ăn, trứng, trang trí":"Bag · materials, food, eggs, decor",24,-292,802,56,()=>OpenBag(BagPolicy.Tab.Materials),true,"inventory");
            InventoryButton(panel,vi?"Gói trứng hướng dẫn · 100 G":"Tutorial egg pack · 100 G",24,-356,802,56,()=>{if(Send(id=>new BuyTutorialPackCommand(id)))OpenNest(0);},!InitialStateFactory.HasFirstEgg(s)&&StarterPack.CheckBuy(s)==null,"pack_starter",true);
            Write(panel,vi?"Trứng đã mua xuất hiện trong Tổ trứng. Thức ăn được dùng khi chăm sóc rồng.":"Purchased eggs appear in the hatchery. Food is used to care for dragons.",16,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,20),new Vector2(-24,-426));
        }
        static string ItemName(string id,bool vi)=>BagPolicy.ItemName(id,vi);
        /// <summary>Old entry points (Build hub, Market) now open the tabbed bag on its Materials tab.</summary>
        void OpenItems(int page)=>OpenBag(BagPolicy.Tab.Materials);
        void OpenMore()
        {
            bool vi=ui.Vietnamese;var stage=SanctuaryVisualStage.Effective;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var panel=OpenModal("More gameplay",new Vector2(840,640));
#else
            var panel=OpenModal("More gameplay",new Vector2(840,570));
#endif
            InventoryTitle(panel,vi?"Khám phá thêm":"More activities",vi?"Chức năng chưa mở sẽ giải thích điều kiện.":"Locked activities explain their requirements.");
            InventoryButton(panel,vi?"Nghiên cứu / Nhà kính":"Research / Greenhouse",24,-98,382,56,()=>{if(CornerHudPolicy.ShowGreenhouse(stage))OpenGreenhouse(0);else OpenVeilCard(null);},true,"research");
            InventoryButton(panel,vi?"Thám hiểm":"Expedition",430,-98,382,56,()=>OpenExpedition(),true,"expedition");
            InventoryButton(panel,vi?"Giao chiến PvE":"PvE battle",24,-166,382,56,()=>{if(stage>=SanctuaryStage.Act1A_MeadowCompanion)OpenArena();else Hint("Mở sau khi có bạn đồng hành Đồng Cỏ","Unlocks with Meadow Companion");},true,"world");
            InventoryButton(panel,vi?"Trang trí":"Decorate",430,-166,382,56,()=>{if(stage>=SanctuaryStage.Act0B_FirstHome){CloseModal(true);cozy.Decorate.Toggle();}else Hint("Ấp rồng đầu tiên trước","Hatch your first dragon first");},true,"build");
            // Row 3 left is the fifth realm button (below); Bag fills the right half, Mailbox and the lab share the next row.
            InventoryButton(panel,vi?"Túi":"Bag",430,-370,382,56,()=>OpenBag(BagPolicy.Tab.Materials),true,"inventory");
            InventoryButton(panel,vi?"Hộp thư":"Mailbox",24,-444,382,62,OpenInbox,true,"gold",true);
            InventoryButton(panel,vi?"Phòng chiến thuật (thử)":"Tactical Lab (prototype)",430,-444,382,62,OpenTacticalLab,true,"world");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            InventoryButton(panel,vi?"Tài khoản & sao lưu (thử nghiệm)":"Account & backup (staging)",24,-518,788,56,OpenCloudBackup,true);
#endif
            int i=0;
            foreach(var realm in CornerHudPolicy.Realms)
            {
                var anchor=realm.anchor;bool unlocked=CornerHudPolicy.RealmOpen(anchor,stage);
                InventoryButton(panel,(vi?realm.vi:realm.en)+(unlocked?"":(vi?" · khóa":" · locked")),24+(i%2)*406,-234-(i/2)*68,382,56,
                    ()=>{if(unlocked){CloseModal(true);FocusRealm(anchor);}else OpenVeilCard(VeilOfRealm(anchor));},true,unlocked?"world":"lock");i++;
            }
        }
    }
}
