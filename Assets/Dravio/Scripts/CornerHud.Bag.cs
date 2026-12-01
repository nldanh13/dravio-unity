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
                InventoryButton(panel,BagPolicy.TabName(t,vi),24+i*214,-96,204,48,()=>OpenBag(t,0),t!=tab);
            }
            if(cells.Count==0)
                Write(panel,BagPolicy.EmptyText(tab,vi),18,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,80),new Vector2(-24,-160));
            for(int i=0;i<BagPerPage && page*BagPerPage+i<cells.Count;i++)
            {
                var c=cells[page*BagPerPage+i];
                int col=i%4,row=i/4;
                var cell=Panel("Bag cell",panel,c.Empty?C(DravioUiTokens.SurfaceLocked,.6f):C(DravioUiTokens.SurfaceParchmentAlt));
                Pin(cell,new Vector2(0,1),new Vector2(24+col*214,-160-row*132),new Vector2(204,122));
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
                var kind=it.Kind;
                var claim=it.Claim;
                var b=Pill(row,it.Claimable?(vi?"Nhận":"Claim"):(vi?"Mở":"Open"),it.Claimable?C(DravioUiTokens.ActionTealPrimary):C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>
                {
                    if(claim==null){if(kind==InboxPolicy.Kind.Egg)OpenNest(0);return;}
                    if(Send(claim))Hint(InboxPolicy.Summary(1,true),InboxPolicy.Summary(1,false));
                    OpenInbox();
                });
                Pin((RectTransform)b.transform,new Vector2(1,.5f),new Vector2(-10,0),new Vector2(170,48));
            }
            if(items.Count>rows)
                Write(panel,(vi?"Và "+(items.Count-rows)+" mục khác · nhận bớt để xem tiếp":"And "+(items.Count-rows)+" more · claim some to see them"),14,Ink2,FontStyle.Italic,TextAnchor.MiddleLeft,
                    new Vector2(0,0),new Vector2(1,0),new Vector2(24,72),new Vector2(-24,96));
            var all=Pill(panel,vi?"Nhận tất cả":"Claim all",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),ClaimAllInbox);
            Pin((RectTransform)all.transform,new Vector2(1,0),new Vector2(-24,20),new Vector2(260,Touch+4));
            GameplayAssetArt.Surface((Image)all.targetGraphic,"ui_btn_primary",88,12);
            all.interactable=claimable>0;
        }

        static string InboxIcon(InboxPolicy.Kind k)=>k switch
        {
            InboxPolicy.Kind.Expedition=>"expedition",
            InboxPolicy.Kind.Egg=>"egg",
            InboxPolicy.Kind.Story=>"quests",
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
            OpenInbox();
        }

        /// <summary>Mail button label with the claimable count, refreshed a few times a second.</summary>
        void RefreshInboxBadge()
        {
            if(inboxLabel==null || Time.unscaledTime<nextInboxCount)return;
            nextInboxCount=Time.unscaledTime+.5f;
            var s=host.Session?.State;
            int n=s==null?0:InboxPolicy.ClaimableCount(s,NowMs);
            inboxLabel.text=(ui.Vietnamese?"Thư":"Mail")+(n>0?" ("+n+")":"");
        }
    }
}
