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
        {
            var b=Pill(panel,text,C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),()=>action());
            Pin((RectTransform)b.transform,new Vector2(0,1),new Vector2(x,y),new Vector2(w,h));
            b.interactable=active;
            GameplayAssetArt.Surface((Image)b.targetGraphic,"ui_btn_primary",88,12);
            if(icon!=null)GameplayAssetArt.ButtonIcon(b,b.GetComponentInChildren<Text>(true),icon,item);
        }
        void DrawDragonArt(RectTransform parent,GameState state,DragonState d)
        {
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
            for(int i=0;i<3;i++){int f=i;InventoryButton(panel,tabs[i]+(i==filter?" ✓":""),24+i*180,-92,166,44,()=>OpenInventory(f,0));}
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
        void OpenMarket()
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            var panel=OpenModal("Market",new Vector2(850,560));
            InventoryTitle(panel,vi?"Cửa hàng & túi vật phẩm":"Market & items",vi?"Vàng "+CornerHudPolicy.Gold(s)+" · Thức ăn "+CornerHudPolicy.Food(s):"Gold "+CornerHudPolicy.Gold(s)+" · Food "+CornerHudPolicy.Food(s));
            InventoryButton(panel,vi?"Mua 15 thức ăn · 10 G":"Buy 15 food · 10 G",24,-100,802,56,()=>{if(Send(id=>new BuyFoodCommand(id,1)))OpenMarket();},FoodRules.CheckBuy(s,1)==null,"fruit",true);
            InventoryButton(panel,vi?"Mua 75 thức ăn · 50 G":"Buy 75 food · 50 G",24,-164,802,56,()=>{if(Send(id=>new BuyFoodCommand(id,5)))OpenMarket();},FoodRules.CheckBuy(s,5)==null,"fruit",true);
            InventoryButton(panel,vi?"Gói trứng & tổ ấp":"Egg packs & hatchery",24,-228,802,56,()=>OpenNest(0),true,"egg",true);
            InventoryButton(panel,vi?"Túi vật phẩm · xem tài nguyên":"Item bag · view resources",24,-292,802,56,()=>OpenItems(0),true,"inventory");
            InventoryButton(panel,vi?"Gói trứng hướng dẫn · 100 G":"Tutorial egg pack · 100 G",24,-356,802,56,()=>{if(Send(id=>new BuyTutorialPackCommand(id)))OpenNest(0);},!InitialStateFactory.HasFirstEgg(s)&&StarterPack.CheckBuy(s)==null,"pack_starter",true);
            Write(panel,vi?"Trứng đã mua xuất hiện trong Tổ trứng. Thức ăn được dùng khi chăm sóc rồng.":"Purchased eggs appear in the hatchery. Food is used to care for dragons.",16,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,20),new Vector2(-24,-426));
        }
        static string ItemName(string id,bool vi)=>!vi?id:id switch
        {
            "wood"=>"Gỗ","seed"=>"Hạt giống","stone"=>"Đá","crystal"=>"Pha lê","coral"=>"San hô","stardust"=>"Bụi sao",
            "fruit"=>"Trái cây","leaf"=>"Lá","aquatic"=>"Thủy thảo","aether"=>"Tinh khí","blueprint"=>"Bản thiết kế",_=>id
        };
        void OpenItems(int page)
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            var items=s.Player.Inventory.OrderBy(x=>x.Key).ToList();
            int pages=Mathf.Max(1,(items.Count+7)/8);page=Mathf.Clamp(page,0,pages-1);
            var panel=OpenModal("Item inventory",new Vector2(900,570));
            InventoryTitle(panel,vi?"Túi vật phẩm":"Item bag",vi?"Vàng "+CornerHudPolicy.Gold(s)+" · Thức ăn "+CornerHudPolicy.Food(s):"Gold "+CornerHudPolicy.Gold(s)+" · Food "+CornerHudPolicy.Food(s));
            if(items.Count==0)Write(panel,vi?"Chưa có vật liệu. Nhận thưởng nhiệm vụ hoặc thám hiểm để thu thập.":"No materials yet. Earn quest and expedition rewards.",20,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,88),new Vector2(-24,-96));
            for(int i=0;i<8 && page*8+i<items.Count;i++)
            {
                var item=items[page*8+i];var row=Panel("Item slot",panel,C(DravioUiTokens.SurfaceParchmentAlt));
                Pin(row,new Vector2(0,1),new Vector2(24+(i%2)*432,-98-(i/2)*96),new Vector2(420,84));
                var pic=Node("Item icon",row);Pin(pic,new Vector2(0,1),new Vector2(8,-8),new Vector2(68,68));
                var img=pic.gameObject.AddComponent<Image>();if(!GameplayAssetArt.SetIcon(img,item.Key,true))GameplayAssetArt.SetIcon(img,"inventory");
                Write(row,ItemName(item.Key,vi)+" · "+CornerHudPolicy.Compact(item.Value),18,Ink,FontStyle.Bold,TextAnchor.MiddleLeft,Vector2.zero,Vector2.one,new Vector2(86,6),new Vector2(-12,-6));
            }
            InventoryButton(panel,vi?"Cửa hàng":"Market",24,-508,240,44,OpenMarket);
            InventoryButton(panel,"‹",580,-508,100,44,()=>OpenItems(page-1),page>0);
            InventoryButton(panel,"›",776,-508,100,44,()=>OpenItems(page+1),page+1<pages);
            Write(panel,(page+1)+"/"+pages,16,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(1,0),new Vector2(1,0),new Vector2(-220,18),new Vector2(-124,62));
        }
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
            InventoryButton(panel,vi?"Thám hiểm":"Expedition",430,-98,382,56,()=>Open(HudPage.Manage),true,"expedition");
            InventoryButton(panel,vi?"Giao chiến PvE":"PvE battle",24,-166,382,56,()=>{if(stage>=SanctuaryStage.Act1A_MeadowCompanion)OpenArena();else Hint("Mở sau khi có bạn đồng hành Đồng Cỏ","Unlocks with Meadow Companion");},true,"world");
            InventoryButton(panel,vi?"Trang trí":"Decorate",430,-166,382,56,()=>{if(stage>=SanctuaryStage.Act0B_FirstHome){CloseModal(true);cozy.Decorate.Toggle();}else Hint("Ấp rồng đầu tiên trước","Hatch your first dragon first");},true,"build");
            InventoryButton(panel,vi?"Đài nghiên cứu chiến thuật (thử nghiệm)":"Tactical Lab (prototype)",24,-444,788,62,OpenTacticalLab,true,"world");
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
