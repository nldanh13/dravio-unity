using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Tabbed bag (<see cref="BagPolicy"/>: materials, food &amp; gold, eggs, decorations as a grid with counts) and the
    /// mailbox (<see cref="InboxPolicy"/>: everything waiting, one Claim per row and "Nhận tất cả").
    /// Claims go one by one through <see cref="Send"/>; the Domain re-checks each and the loop stops at the first refusal.
    /// </summary>
    public sealed partial class CornerHud
    {
        const int BagPerPage=12;
        Text inboxLabel;
        float nextInboxCount;

        // ---------------- bag ----------------

        void OpenBag(BagPolicy.Tab tab)=>OpenBag(tab,0);

        void OpenBag(BagPolicy.Tab tab,int page)
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            var cells=BagPolicy.Cells(s,tab,NowMs,vi);
            int pages=Mathf.Max(1,(cells.Count+BagPerPage-1)/BagPerPage);page=Mathf.Clamp(page,0,pages-1);
            var panel=OpenModal("Bag",new Vector2(900,640));
            InventoryTitle(panel,vi?"Túi":"Bag",vi?"Vàng "+CornerHudPolicy.Gold(s)+" · Thức ăn "+CornerHudPolicy.Food(s):"Gold "+CornerHudPolicy.Gold(s)+" · Food "+CornerHudPolicy.Food(s));
            for(int i=0;i<BagPolicy.Tabs.Length;i++)
            {
                var t=BagPolicy.Tabs[i];
                Tab(panel,BagPolicy.TabName(t,vi),24+i*214,-96,204,48,t==tab,()=>OpenBag(t,0));
            }
            if(cells.Count==0)
                Write(panel,BagPolicy.EmptyText(tab,vi),18,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,80),new Vector2(-24,-160));
            for(int i=0;i<BagPerPage && page*BagPerPage+i<cells.Count;i++)
            {
                var c=cells[page*BagPerPage+i];
                int col=i%4,row=i/4;
                var cell=Panel("Bag cell",panel,c.Empty?C(DravioUiTokens.SurfaceLocked,.6f):C(DravioUiTokens.SurfaceParchmentAlt));
                Pin(cell,new Vector2(0,1),new Vector2(24+col*214,-160-row*132),new Vector2(204,122));
                SlotArt(cell.GetComponent<Image>(),c.Slot,c.Empty);
                var pic=Node("Icon",cell);Pin(pic,new Vector2(0,1),new Vector2(10,-10),new Vector2(64,64));
                var img=pic.gameObject.AddComponent<Image>();img.raycastTarget=false;
                if(!GameplayAssetArt.SetIcon(img,c.Icon,c.ItemIcon) && !GameplayAssetArt.SetIcon(img,"inventory")){img.sprite=rounded;img.color=C(DravioUiTokens.SurfaceLocked);}
                if(c.Empty)img.color=new Color(1,1,1,.45f);
                // Count badge in the corner, like an item slot.
                var badge=Panel("Count",cell,C(DravioUiTokens.BorderWoodDark,.92f));Pin(badge,new Vector2(1,1),new Vector2(-8,-8),new Vector2(96,30));
                var bt=Label(badge,15,C(DravioUiTokens.SurfaceParchment),TextAnchor.MiddleCenter,FontStyle.Bold);bt.text=c.Count;
                Write(cell,c.Name,15,Ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,0),new Vector2(1,0),new Vector2(10,24),new Vector2(-8,48));
                if(!string.IsNullOrEmpty(c.Note))
                    Write(cell,c.Note,12,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,0),new Vector2(1,0),new Vector2(10,4),new Vector2(-8,24));
            }
            InventoryButton(panel,vi?"Cửa hàng":"Market",24,-576,220,48,OpenMarket);
            if(pages>1)
            {
                InventoryButton(panel,"‹",592,-576,90,48,()=>OpenBag(tab,page-1),page>0);
                InventoryButton(panel,"›",786,-576,90,48,()=>OpenBag(tab,page+1),page+1<pages);
                Write(panel,(page+1)+"/"+pages,16,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(1,0),new Vector2(1,0),new Vector2(-214,16),new Vector2(-118,64));
            }
        }

        // ---------------- mailbox ----------------

        void OpenInbox()
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            var items=InboxPolicy.Items(s,NowMs,vi);
            int claimable=0;foreach(var it in items)if(it.Claimable)claimable++;
            var panel=OpenModal("Inbox",new Vector2(900,640));
            InventoryTitle(panel,vi?"Hộp thư":"Mailbox",items.Count==0?(vi?"Không có gì đang chờ. Hẹn gặp lại!":"Nothing waiting. See you soon!")
                :(vi?claimable+" phần thưởng nhận được ngay":claimable+" ready to claim"));
            const int rows=6;
            for(int i=0;i<rows && i<items.Count;i++)
            {
                var it=items[i];
                var row=Panel("Mail",panel,it.Claimable?C(DravioUiTokens.SurfaceParchmentAlt):C(DravioUiTokens.SurfaceLocked,.5f));
                Pin(row,new Vector2(0,1),new Vector2(24,-100-i*76),new Vector2(852,68));
                var pic=Node("Icon",row);Pin(pic,new Vector2(0,.5f),new Vector2(10,0),new Vector2(48,48));
                var img=pic.gameObject.AddComponent<Image>();img.raycastTarget=false;
                if(!GameplayAssetArt.SetIcon(img,InboxIcon(it.Kind),it.Kind==InboxPolicy.Kind.Egg)){img.sprite=circle;img.color=C(DravioUiTokens.AccentAntiqueGold);}
                Write(row,it.Title,16,Ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(70,-32),new Vector2(-200,-6));
                Write(row,it.Detail+(string.IsNullOrEmpty(it.Reward)?"":" · "+it.Reward),13,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(70,-60),new Vector2(-200,-32));
                var kind=it.Kind;string id=it.Id;
                var claim=it.Claim;
                var b=Pill(row,it.Claimable?(vi?"Nhận":"Claim"):it.Kind==InboxPolicy.Kind.Choice?(vi?"Chọn quà":"Pick"):(vi?"Mở":"Open"),it.Claimable || it.Kind==InboxPolicy.Kind.Choice?C(DravioUiTokens.ActionUnlockGold):C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>
                {
                    if(claim==null){if(kind==InboxPolicy.Kind.Egg)OpenNest(0);else if(kind==InboxPolicy.Kind.Choice)OpenRewardChoice(id);return;}
                    if(Send(claim))Hint(InboxPolicy.Summary(1,true),InboxPolicy.Summary(1,false));
                    OpenInbox();
                });
                Pin((RectTransform)b.transform,new Vector2(1,.5f),new Vector2(-10,0),new Vector2(170,48));
            }
            if(items.Count>rows)
                Write(panel,(vi?"Và "+(items.Count-rows)+" mục khác · nhận bớt để xem tiếp":"And "+(items.Count-rows)+" more · claim some to see them"),14,Ink2,FontStyle.Italic,TextAnchor.MiddleLeft,
                    new Vector2(0,0),new Vector2(1,0),new Vector2(24,72),new Vector2(-24,96));
            var all=Pill(panel,vi?"Nhận tất cả":"Claim all",C(DravioUiTokens.ActionUnlockGold),C(DravioUiTokens.SurfaceParchment),ClaimAllInbox);
            Pin((RectTransform)all.transform,new Vector2(1,0),new Vector2(-24,20),new Vector2(260,Touch+4));
            all.interactable=claimable>0;
        }

        /// <summary>Pick-one-gift card: three big options, one tap sends <see cref="Dravio.Domain.Core.ChooseRewardCommand"/>.</summary>
        void OpenRewardChoice(string key)
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            if(!System.Linq.Enumerable.Contains(Dravio.Domain.Progression.RewardChoiceRules.Pending(s),key)){OpenInbox();return;}
            var panel=OpenModal("Reward choice",new Vector2(900,520));
            InventoryTitle(panel,InboxPolicy.ChoiceTitle(s,key,vi),vi?"Chọn 1 món. Món đã chọn không đổi lại được.":"Pick one gift. The choice is final.");
            var options=InboxPolicy.ChoiceOptions(key,vi);
            for(int i=0;i<options.Count;i++)
            {
                var o=options[i];string option=o.Option;
                var card=Panel("Gift "+option,panel,C(DravioUiTokens.SurfaceParchmentAlt));
                Pin(card,new Vector2(0,1),new Vector2(24+i*288,-110),new Vector2(276,300));
                var pic=Node("Icon",card);Pin(pic,new Vector2(.5f,1),new Vector2(0,-20),new Vector2(120,120));
                var img=pic.gameObject.AddComponent<Image>();img.raycastTarget=false;
                if(!GameplayAssetArt.SetIcon(img,o.Icon,o.ItemIcon) && !GameplayAssetArt.SetIcon(img,"inventory")){img.sprite=circle;img.color=C(DravioUiTokens.AccentAntiqueGold);}
                Write(card,o.Label,20,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(0,0),new Vector2(1,0),new Vector2(10,90),new Vector2(-10,150));
                var b=Pill(card,vi?"Chọn":"Choose",C(DravioUiTokens.ActionUnlockGold),C(DravioUiTokens.SurfaceParchment),()=>
                {
                    if(Send(id=>new Dravio.Domain.Core.ChooseRewardCommand(id,key,option)))Hint("Đã nhận "+o.Label,"Received "+o.Label);
                    var latest=host.Session?.State;
                    var next=latest==null?null:System.Linq.Enumerable.FirstOrDefault(Dravio.Domain.Progression.RewardChoiceRules.Pending(latest));
                    if(next!=null)OpenRewardChoice(next);else OpenInbox();
                });
                Pin((RectTransform)b.transform,new Vector2(.5f,0),new Vector2(0,20),new Vector2(220,Touch+4));
            }
            InventoryButton(panel,vi?"Để sau":"Later",24,-446,200,48,OpenInbox);
        }

        static string InboxIcon(InboxPolicy.Kind k)=>k switch
        {
            InboxPolicy.Kind.Expedition=>"expedition",
            InboxPolicy.Kind.Egg=>"egg",
            InboxPolicy.Kind.Story=>"quests",
            InboxPolicy.Kind.Choice=>"pack_starter",
            _=>"gold",
        };

        void ClaimAllInbox()
        {
            int claimed=0;
            for(int guard=0;guard<InboxPolicy.MaxClaimAll;guard++)
            {
                var next=InboxPolicy.NextClaim(host.Session?.State,NowMs,ui.Vietnamese);
                if(next==null || !Send(next.Claim))break;
                claimed++;
            }
            Hint(InboxPolicy.Summary(claimed,true),InboxPolicy.Summary(claimed,false));
            // A chest or chapter just claimed offers a gift: show the pick right away.
            var latest=host.Session?.State;
            string gift=latest==null?null:System.Linq.Enumerable.FirstOrDefault(Dravio.Domain.Progression.RewardChoiceRules.Pending(latest));
            if(gift!=null)OpenRewardChoice(gift);else OpenInbox();
        }

        /// <summary>Mail button label with the claimable count, refreshed a few times a second.</summary>
        void RefreshInboxBadge()
        {
            if(inboxLabel==null || Time.unscaledTime<nextInboxCount)return;
            nextInboxCount=Time.unscaledTime+.5f;
            var s=host.Session?.State;
            int n=s==null?0:InboxPolicy.AttentionCount(s,NowMs);
            inboxLabel.text=(ui.Vietnamese?"Thư":"Mail")+(n>0?" ("+n+")":""); // shown only when the icon is missing
            if(inboxCount!=null){inboxCount.text=n>9?"9+":n.ToString();inboxCount.transform.parent.gameObject.SetActive(n>0);}
        }
    }
}
