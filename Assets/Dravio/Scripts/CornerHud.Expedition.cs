using Dravio.Domain;
using Dravio.Domain.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Expedition modal (texts and choices: <see cref="ExpeditionPlannerPolicy"/>).
    /// Left: one card per catalog route (picture, zone, duration, needed locomotion, possible materials as a range, status).
    /// Right: departure panel (dragon chips, chosen dragon and why it can or cannot leave, expected range, "pick a suitable
    /// dragon", Depart button carrying the duration). On top, while a trip runs: countdown, progress and Claim.
    /// Commands go through <see cref="Send"/> after a fresh canonical check; nothing is claimed or started automatically.
    /// </summary>
    public sealed partial class CornerHud
    {
        RectTransform expPanel,expTripFill;
        Text expTripStatus;
        Button expClaim;
        string expRouteId,expDragonUid;
        bool expTripReady;
        float nextExpUpdate;

        void OpenExpedition()=>OpenExpedition(expRouteId,expDragonUid);

        void OpenExpedition(string routeId,string dragonUid)
        {
            var s=host.Session?.State;
            if(s==null)return;
            bool vi=ui.Vietnamese;
            var ink=Ink;var ink2=Ink2;
            var cards=ExpeditionPlannerPolicy.Routes(s,vi);
            expRouteId=ExpeditionPlannerPolicy.DefaultRoute(cards,routeId);
            expDragonUid=ExpeditionPlannerPolicy.KeepOrPick(s,expRouteId,dragonUid);
            var trip=ExpeditionPlannerPolicy.Current(s,NowMs,vi);

            var panel=OpenModal("Expedition",new Vector2(1080,660));
            expPanel=panel;expTripFill=null;expTripStatus=null;expClaim=null;nextExpUpdate=0;
            Write(panel,vi?"Thám hiểm":"Expedition",26,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(.6f,1),new Vector2(24,-56),new Vector2(0,-16));

            float top=-68;
            if(trip!=null)
            {
                var band=Panel("Trip",panel,trip.Ready?C(DravioUiTokens.ActionUnlockGold,.9f):C(DravioUiTokens.SurfaceParchmentAlt));
                band.anchorMin=new Vector2(0,1);band.anchorMax=new Vector2(1,1);band.pivot=new Vector2(.5f,1);
                band.offsetMin=new Vector2(24,top-92);band.offsetMax=new Vector2(-24,top);
                Write(band,trip.Title+" · "+trip.Dragon,18,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(.7f,1),new Vector2(16,-36),new Vector2(0,-8));
                expTripStatus=Write(band,TripLine(trip,vi),15,ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(.7f,1),new Vector2(16,-62),new Vector2(0,-38));
                var track=Node("Bar",band);track.anchorMin=new Vector2(0,0);track.anchorMax=new Vector2(.7f,0);
                track.offsetMin=new Vector2(16,12);track.offsetMax=new Vector2(0,22);
                var tb=track.gameObject.AddComponent<Image>();tb.sprite=rounded;tb.type=Image.Type.Sliced;tb.color=C(DravioUiTokens.SurfaceLocked);
                var fill=Node("Fill",track);Stretch(fill);fill.anchorMax=new Vector2(trip.Progress,1);expTripFill=fill;
                var fi=fill.gameObject.AddComponent<Image>();fi.sprite=rounded;fi.type=Image.Type.Sliced;fi.color=C(DravioUiTokens.StatusSuccess);
                expClaim=Pill(band,vi?"Nhận thưởng":"Claim",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),ClaimExpedition);
                Pin((RectTransform)expClaim.transform,new Vector2(1,.5f),new Vector2(-16,0),new Vector2(220,Touch));
                GameplayAssetArt.Surface((Image)expClaim.targetGraphic,"ui_btn_primary",88,12);
                expClaim.interactable=trip.CanClaim;expTripReady=trip.Ready;
                top-=104;
            }

            // ---- left: route cards ----
            var left=Box(panel,new Vector2(0,0),new Vector2(.42f,1),new Vector2(24,24),new Vector2(-8,top));
            Write(left,vi?"Chọn tuyến":"Choose a route",17,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-26),Vector2.zero);
            for(int i=0;i<cards.Count;i++)
            {
                var c=cards[i];
                bool selected=c.RouteId==expRouteId;
                var card=Panel("Route "+c.RouteId,left,selected?C(DravioUiTokens.ActionUnlockGold,.55f):c.Available?C(DravioUiTokens.SurfaceParchmentAlt):C(DravioUiTokens.SurfaceLocked,.6f));
                card.anchorMin=new Vector2(0,1);card.anchorMax=new Vector2(1,1);card.pivot=new Vector2(.5f,1);
                card.offsetMin=new Vector2(0,-34-(i+1)*116+10);card.offsetMax=new Vector2(0,-34-i*116);
                string id=c.RouteId;
                card.gameObject.AddComponent<Button>().onClick.AddListener(()=>OpenExpedition(id,expDragonUid));
                card.gameObject.AddComponent<Dravio.UI.DravioPressFeedback>();
                var pic=Node("Picture",card);Pin(pic,new Vector2(0,.5f),new Vector2(10,0),new Vector2(84,84));
                var pi=pic.gameObject.AddComponent<Image>();pi.sprite=rounded;pi.type=Image.Type.Sliced;pi.color=ZoneTint(id);pi.raycastTarget=false;
                var icon=Node("Icon",pic);Stretch(icon);icon.offsetMin=new Vector2(10,10);icon.offsetMax=new Vector2(-10,-10);
                var ii=icon.gameObject.AddComponent<Image>();ii.raycastTarget=false;ii.preserveAspect=true;
                if(!GameplayAssetArt.SetIcon(ii,"expedition"))ii.enabled=false;
                Write(card,c.Title+" · "+c.Zone,16,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(104,-30),new Vector2(-8,-6));
                Write(card,c.Duration+" · "+c.Requirement,14,ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(104,-52),new Vector2(-8,-30));
                Write(card,(vi?"Có thể nhận: ":"Possible: ")+c.Materials,14,ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(104,-74),new Vector2(-8,-52));
                Write(card,c.Status,14,c.Available?C(DravioUiTokens.StatusSuccess):ink2,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(104,-98),new Vector2(-8,-76));
            }

            // ---- right: departure panel ----
            var right=Box(panel,new Vector2(.42f,0),new Vector2(1,1),new Vector2(16,24),new Vector2(-24,top));
            var route=ExpeditionPresentation.Route(s,expRouteId);
            var chips=ExpeditionPlannerPolicy.Chips(s,expRouteId,vi);
            Write(right,vi?"Chọn rồng":"Choose a dragon",17,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-26),Vector2.zero);
            if(chips.Count==0)
                Write(right,vi?"Chưa có rồng nào. Hãy ấp trứng ở Tổ trứng.":"No dragons yet. Hatch an egg in the Nest.",15,ink2,FontStyle.Italic,TextAnchor.UpperLeft,
                    new Vector2(0,1),new Vector2(1,1),new Vector2(0,-60),new Vector2(0,-34));
            ExpeditionPlannerPolicy.DragonChip chosen=null;
            for(int i=0;i<chips.Count;i++)
            {
                var ch=chips[i];
                bool selected=ch.Uid==expDragonUid;if(selected)chosen=ch;
                var slot=Node("Dragon "+i,right);slot.anchorMin=slot.anchorMax=slot.pivot=new Vector2(0,1);
                slot.anchoredPosition=new Vector2(i*96,-34);slot.sizeDelta=new Vector2(88,116);
                var bg=slot.gameObject.AddComponent<Image>();bg.sprite=rounded;bg.type=Image.Type.Sliced;
                bg.color=selected?C(DravioUiTokens.ActionUnlockGold,.7f):ch.Eligible?C(DravioUiTokens.SurfaceParchmentAlt):C(DravioUiTokens.SurfaceLocked,.6f);
                if(selected)slot.gameObject.AddComponent<Outline>().effectColor=C(DravioUiTokens.BorderWoodDark);
                string uid=ch.Uid;
                slot.gameObject.AddComponent<Button>().onClick.AddListener(()=>OpenExpedition(expRouteId,uid));
                var art=Node("Art",slot);art.anchorMin=new Vector2(0,1);art.anchorMax=new Vector2(1,1);art.pivot=new Vector2(.5f,1);
                art.offsetMin=new Vector2(6,-76);art.offsetMax=new Vector2(-6,-6);
                var d=s.FindDragon(uid);if(d!=null)DrawDragonArt(art,s,d);
                if(!ch.Eligible){var g=art.GetComponent<Graphic>();if(g!=null)g.color=new Color(1,1,1,.45f);}
                Write(slot,ch.Name,13,ink,FontStyle.Bold,TextAnchor.LowerCenter,new Vector2(0,0),new Vector2(1,0),new Vector2(2,4),new Vector2(-2,38));
            }

            string detail=chosen==null?(vi?"Chưa chọn rồng":"No dragon selected"):
                chosen.Name+" · "+chosen.Stage+" · "+(vi?"Sức khỏe ":"Health ")+chosen.Health+"\n"+chosen.Reason;
            Write(right,detail,15,chosen!=null&&chosen.Eligible?ink:C(DravioUiTokens.ActionWarmDanger),FontStyle.Normal,TextAnchor.UpperLeft,
                new Vector2(0,1),new Vector2(1,1),new Vector2(0,-212),new Vector2(0,-160));
            var expected=Panel("Expected",right,C(DravioUiTokens.SurfaceParchmentAlt));
            expected.anchorMin=new Vector2(0,1);expected.anchorMax=new Vector2(1,1);expected.pivot=new Vector2(.5f,1);
            expected.offsetMin=new Vector2(0,-272);expected.offsetMax=new Vector2(0,-220);
            var et=Label(expected,16,ink,TextAnchor.MiddleLeft,FontStyle.Bold);et.rectTransform.offsetMin=new Vector2(14,2);
            et.text=(vi?"Lượng thu dự kiến: ":"Expected haul: ")+ExpeditionPlannerPolicy.Expected(route,vi);

            bool canStart=ExpeditionPresentation.CanStart(s,expRouteId,expDragonUid,out _);
            var auto=Pill(right,vi?"Chọn rồng phù hợp":"Pick a suitable dragon",C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>
            {
                var latest=host.Session?.State;
                var pick=ExpeditionPlannerPolicy.AutoPick(latest,expRouteId);
                if(pick==null){Hint("Chưa có rồng nào đủ điều kiện cho tuyến này","No dragon can take this route yet");return;}
                OpenExpedition(expRouteId,pick);
            });
            Pin((RectTransform)auto.transform,new Vector2(0,0),new Vector2(0,40),new Vector2(250,Touch+4));
            auto.interactable=ExpeditionPlannerPolicy.AutoPick(s,expRouteId)!=null;
            var go=Pill(right,ExpeditionPlannerPolicy.DepartLabel(route,vi),C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),StartExpedition);
            Pin((RectTransform)go.transform,new Vector2(1,0),new Vector2(0,40),new Vector2(300,Touch+4));
            GameplayAssetArt.Surface((Image)go.targetGraphic,"ui_btn_primary",88,12);
            GameplayAssetArt.ButtonIcon(go,go.GetComponentInChildren<Text>(true),"expedition",false,true);
            go.interactable=canStart;
            Write(right,vi?"Rồng tự trở về; phần thưởng chính xác hiện khi rồng về và cần bấm nhận.":"The dragon returns on its own; exact rewards show on return and need a claim.",
                13,ink2,FontStyle.Italic,TextAnchor.LowerLeft,new Vector2(0,0),new Vector2(1,0),new Vector2(0,0),new Vector2(0,32));
        }

        static string TripLine(ExpeditionPlannerPolicy.Trip t,bool vi)=>
            t.Status+(t.Rewards!=null?(vi?" · Thưởng: ":" · Rewards: ")+t.Rewards:t.Ready?(vi?" · đang xác nhận thưởng…":" · confirming rewards…"):"");

        Color ZoneTint(string routeId)=>routeId!=null&&routeId.StartsWith("ocean")?C(DravioUiTokens.ActionTealPrimary,.55f)
            :routeId!=null&&routeId.StartsWith("sky")?C(DravioUiTokens.StatusAstral,.55f):C(DravioUiTokens.StatusSuccess,.45f);

        void StartExpedition()
        {
            var s=host.Session?.State;if(s==null)return;
            string route=expRouteId,dragon=expDragonUid;
            if(!ExpeditionPresentation.CanStart(s,route,dragon,out string reason))
            {Hint(ExpeditionPresentation.Reason(reason,true),ExpeditionPresentation.Reason(reason,false));OpenExpedition(route,dragon);return;}
            if(Send(id=>new StartExpeditionCommand(id,route,dragon)))
            {
                Hint("Đã khởi hành · rồng tự trở về","Departed · the dragon returns on its own");
                OpenExpedition(route,null);
            }
        }

        void ClaimExpedition()
        {
            var s=host.Session?.State;if(s==null)return;
            if(!ExpeditionPresentation.CanClaim(s)){Hint("Chưa thể nhận thưởng","Reward not ready yet");return;}
            // Committed rewards are read before the claim clears the slot.
            string gotVi=ExpeditionPlannerPolicy.Current(s,NowMs,true)?.Rewards,gotEn=ExpeditionPlannerPolicy.Current(s,NowMs,false)?.Rewards;
            if(Send(id=>new ClaimExpeditionCommand(id)))
            {
                Hint(gotVi==null?"Đã nhận thưởng thám hiểm":"Đã nhận: "+gotVi,gotEn==null?"Expedition reward claimed":"Claimed: "+gotEn);
                OpenExpedition(expRouteId,null);
            }
        }

        /// <summary>Live countdown of the running trip; reopens when it comes back so Claim and rewards appear.</summary>
        void RefreshLiveExpedition()
        {
            if(modal==null||expPanel==null||modal.panel!=expPanel||Time.unscaledTime<nextExpUpdate)return;
            nextExpUpdate=Time.unscaledTime+.25f;
            var s=host.Session?.State;if(s==null)return;
            var trip=ExpeditionPlannerPolicy.Current(s,NowMs,ui.Vietnamese);
            if(expTripStatus==null)return;
            if(trip==null || trip.Ready!=expTripReady || (expClaim!=null && trip.CanClaim!=expClaim.interactable)){OpenExpedition(expRouteId,expDragonUid);return;}
            expTripStatus.text=TripLine(trip,ui.Vietnamese);
            if(expTripFill!=null)expTripFill.anchorMax=new Vector2(trip.Progress,1);
        }
    }
}
