using System.Collections.Generic;
using System.Linq;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Domain.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    // Wave 3 of Docs/DRAVIO_UI_UX_DESIGN_SPEC.md: nest modal (3.2) with the welcome card, greenhouse modal with research and
    // breeding tabs (3.3), build tray with two-step confirm on the diorama plot (3.6). Texts and rules: Wave3Policy.cs.
    public sealed partial class CornerHud
    {
        static long NowMs=>System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        /// <summary>Sends a command; on rejection shows the reason and returns false.</summary>
        bool Send(System.Func<string,GameCommand> build)
        {
            var session=host.Session;
            if(session==null)return false;
            var err=session.Send(build);
            if(err!=null){Hint("Chưa làm được: "+err.WireCode,"Not possible: "+err.WireCode);return false;}
            return true;
        }

        /// <summary>Hooks the building plates of IslandHud: the hatchery and research buildings open the new modals.</summary>
        bool PageOverride(HudPage page)
        {
            if(TryOpenGameplayPage(page))return true;
            if(page==HudPage.Research){OpenGreenhouse(0);return true;}
            if(Hybrid25DWorld.Active && page==HudPage.Manage){OpenMarket();return true;}
            if(Hybrid25DWorld.Active && page==HudPage.Biology){OpenRestoration(false);return true;}
            // The "Bách khoa" building opens the dragon codex; its "Hồ sơ nghiên cứu" button still reaches the Biology page.
            if(page==HudPage.Biology){OpenCodex(null,0);return true;}
            return false;
        }

        // ---------------- 3.2 nest modal ----------------

        int nestFocus;
        RectTransform liveNestPanel,liveEggFill;
        Text liveEggStatus;
        Button liveWarm,liveHatch;
        NestPolicy.Egg liveEgg;
        float nextNestUpdate;

        void OpenNest(int focus)
        {
            var s=host.Session?.State;
            if(s==null)return;
            bool vi=ui.Vietnamese;
            var eggs=NestPolicy.Eggs(s,NowMs,vi);
            nestFocus=Mathf.Clamp(focus,0,Mathf.Max(0,eggs.Count-1));
            var panel=OpenModal("Nest",new Vector2(980,580));
            liveNestPanel=panel;liveEggFill=null;liveEggStatus=null;nextNestUpdate=0;
            var ink=C(DravioUiTokens.TextInkPrimary);var ink2=C(DravioUiTokens.TextInkSecondary);
            Write(panel,vi?"Tổ trứng":"Nest",26,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(.45f,1),new Vector2(24,-56),new Vector2(0,-16));
            var left=Box(panel,new Vector2(0,0),new Vector2(.45f,1),new Vector2(24,84),new Vector2(-12,-64));
            var right=Box(panel,new Vector2(.45f,0),new Vector2(1,1),new Vector2(12,84),new Vector2(-24,-64));

            // Left: the egg stage.
            var egg=eggs.Count>0?eggs[nestFocus]:null;liveEgg=egg;
            var shape=Node("Egg",left);Pin(shape,new Vector2(.5f,1),new Vector2(0,-10),new Vector2(150,190));
            var si=shape.gameObject.AddComponent<Image>();si.sprite=circle;
            si.color=egg!=null?ElementColor(egg.MainElement):C(DravioUiTokens.SurfaceLocked);
            if(egg!=null)GameplayAssetArt.SetIcon(si,"egg",true);
            shape.gameObject.AddComponent<Outline>().effectColor=C(DravioUiTokens.AccentAntiqueGold);
            if(egg==null)
            {
                Write(left,vi?"Chưa có trứng nào trong tổ.\nMua gói trứng bên phải, hoặc lai tạo ở Nhà kính.":"No egg in the nest yet.\nBuy a pack on the right, or breed in the greenhouse.",
                    17,ink2,FontStyle.Normal,TextAnchor.UpperCenter,new Vector2(0,0),new Vector2(1,1),new Vector2(0,0),new Vector2(0,-216));
            }
            else
            {
                Write(left,egg.Title,22,ink,FontStyle.Bold,TextAnchor.UpperCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-246),new Vector2(0,-210));
                Write(left,egg.Elements,16,ink2,FontStyle.Normal,TextAnchor.UpperCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-272),new Vector2(0,-246));
                var track=Node("Progress",left);track.anchorMin=new Vector2(.1f,1);track.anchorMax=new Vector2(.9f,1);
                track.offsetMin=new Vector2(0,-300);track.offsetMax=new Vector2(0,-284);
                var tb=track.gameObject.AddComponent<Image>();tb.sprite=rounded;tb.type=Image.Type.Sliced;tb.color=C(DravioUiTokens.SurfaceLocked);
                var fill=Node("Fill",track);Stretch(fill);fill.anchorMax=new Vector2(egg.Progress,1);liveEggFill=fill;
                var fi=fill.gameObject.AddComponent<Image>();fi.sprite=rounded;fi.type=Image.Type.Sliced;fi.color=C(DravioUiTokens.StatusSuccess);
                liveEggStatus=Write(left,egg.Status,16,ink,FontStyle.Bold,TextAnchor.UpperCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-330),new Vector2(0,-304));
            }

            // Right: up to six slots (only real eggs are filled), then the two actions and the pack shop.
            Write(right,vi?"Trứng trong tổ":"Eggs in the nest",18,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-28),new Vector2(0,0));
            for(int i=0;i<NestPolicy.Slots;i++)
            {
                int col=i%3,row=i/3;
                var slot=Node("Slot",right);slot.anchorMin=slot.anchorMax=slot.pivot=new Vector2(0,1);
                slot.anchoredPosition=new Vector2(col*122,-36-row*96);slot.sizeDelta=new Vector2(112,86);
                var img=slot.gameObject.AddComponent<Image>();img.sprite=rounded;img.type=Image.Type.Sliced;
                bool has=i<eggs.Count;
                img.color=has?(i==nestFocus?C(DravioUiTokens.ActionUnlockGold,.55f):C(DravioUiTokens.SurfaceParchmentAlt)):C(DravioUiTokens.SurfaceLocked,.5f);
                var t=Label(slot,14,has?ink:ink2,TextAnchor.MiddleCenter,has?FontStyle.Bold:FontStyle.Italic);
                t.text=has?eggs[i].Title+"\n"+Mathf.RoundToInt(eggs[i].Progress*100)+"%":(vi?"Trống":"Empty");
                if(has){int k=i;var b=slot.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>OpenNest(k));GameplayAssetArt.ButtonIcon(b,t,"egg",true); }
            }
            var warm=Pill(right,vi?"Ủ ấm / Chăm trứng":"Warm the egg",C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),
                ()=>{var latest=NestPolicy.CurrentEgg(host.Session?.State,egg,NowMs,ui.Vietnamese);if(latest!=null&&latest.Kind==NestPolicy.EggKind.Nest&&latest.CanTap&&Send(id=>new TapEggCommand(id)))RefreshLiveNest(true);});
            Pin((RectTransform)warm.transform,new Vector2(0,1),new Vector2(0,-240),new Vector2(220,Touch));
            liveWarm=warm;warm.interactable=egg!=null && egg.Kind==NestPolicy.EggKind.Nest && egg.CanTap;
            var hatch=Pill(right,vi?"Ấp nở ngay!":"Hatch now!",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),()=>Hatch(egg));
            Pin((RectTransform)hatch.transform,new Vector2(0,1),new Vector2(232,-240),new Vector2(220,Touch));
            liveHatch=hatch;hatch.interactable=egg!=null && egg.CanHatch;
            Write(right,vi?"Gói trứng · mua bằng vàng (không quảng cáo)":"Egg packs · paid in gold (no ads)",15,ink2,FontStyle.Bold,TextAnchor.UpperLeft,
                new Vector2(0,1),new Vector2(1,1),new Vector2(0,-334),new Vector2(0,-306));
            int n=0;
            foreach(var (id,label,canBuy) in NestPolicy.Shop(s,vi))
            {
                string pack=id;
                var b=Pill(right,label,C(DravioUiTokens.BorderWoodDark),C(DravioUiTokens.SurfaceParchment),()=>{if(Send(x=>new BuyPackCommand(x,pack)))OpenNest(0);});
                Pin((RectTransform)b.transform,new Vector2(0,1),new Vector2((n%2)*232,-342-(n/2)*58),new Vector2(220,50));
                b.interactable=canBuy;n++;
                GameplayAssetArt.ButtonIcon(b,b.GetComponentInChildren<Text>(true),"pack_"+pack,true);
            }
        }

        void RefreshLiveNest(bool force=false)
        {
            if(modal==null||liveNestPanel==null||modal.panel!=liveNestPanel||(!force&&Time.unscaledTime<nextNestUpdate))return;
            nextNestUpdate=Time.unscaledTime+.25f;
            var s=host.Session?.State;if(s==null)return;
            var e=NestPolicy.CurrentEgg(s,liveEgg,NowMs,ui.Vietnamese);
            if(e==null&&liveEgg!=null){OpenNest(0);return;}
            if(e==null&&NestPolicy.Eggs(s,NowMs,ui.Vietnamese).Count>0){OpenNest(0);return;}
            if(e==null)return;
            if(liveEggFill!=null)liveEggFill.anchorMax=new Vector2(e.Progress,1);
            if(liveEggStatus!=null)liveEggStatus.text=e.Status;
            if(liveWarm!=null)liveWarm.interactable=e.CanTap;
            if(liveHatch!=null)liveHatch.interactable=e.CanHatch;
        }
        void Hatch(NestPolicy.Egg egg)
        {
            var s=host.Session?.State;if(s==null||egg==null)return;
            if(!NestPolicy.TryChooseHatchTarget(s,egg,NowMs,out var target,out var blocked))
            {Hint("Chưa thể nở: "+blocked,"Cannot hatch: "+blocked);RefreshLiveNest(true);return;}
            var before=new HashSet<string>(s.Dragons.Select(d=>d.Uid));
            bool ok=egg.Kind==NestPolicy.EggKind.Nest
                ?Send(id=>new ClaimBreedCommand(id,target)):Send(id=>new ClaimPackCommand(id,target));
            if(!ok)return;
            var born=host.Session.State.Dragons.FirstOrDefault(d=>!before.Contains(d.Uid));
            CloseModal(true);
            if(born==null)return;
            if(born.Location.Kind==LocationKind.Zone)
            {
                hud.Camera3D?.TryFocus(DioramaPresentationConfig.AnchorForZone(born.Location.ZoneId));
                living?.SelectAfterRosterRefresh(born.Uid);
            }
            ShowWelcome(born.Uid);
        }

        int nameIndex;

        /// <summary>Spec 3.2 hatch celebration: name the new dragon (suggestion button) and welcome it.</summary>
        void ShowWelcome(string uid)
        {
            bool vi=ui.Vietnamese;
            var d=host.Session?.State?.FindDragon(uid);
            if(d==null)return;
            var panel=OpenModal("Welcome",new Vector2(720,420));
            var portrait=Node("Hatched dragon portrait",panel);Pin(portrait,new Vector2(1,1),new Vector2(-24,-80),new Vector2(180,180));DrawDragonArt(portrait,host.Session.State,d);
            if(!host.Session.State.Player.Settings.ReducedMotion)portrait.gameObject.AddComponent<HatchPortraitReveal>();
            var ink=C(DravioUiTokens.TextInkPrimary);
            Write(panel,(vi?"Chào mừng ":"Welcome, ")+PassportPolicy.NameOf(d)+"!",24,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-56),new Vector2(-110,-16));
            Write(panel,vi?"Đặt tên cho rồng mới:":"Name your new dragon:",16,C(DravioUiTokens.TextInkSecondary),FontStyle.Normal,TextAnchor.UpperLeft,
                new Vector2(0,1),new Vector2(1,1),new Vector2(24,-90),new Vector2(-24,-62));
            var fieldNode=Node("Name field",panel);fieldNode.anchorMin=new Vector2(0,1);fieldNode.anchorMax=new Vector2(1,1);
            fieldNode.offsetMin=new Vector2(24,-150);fieldNode.offsetMax=new Vector2(-300,-98);
            var bg=fieldNode.gameObject.AddComponent<Image>();bg.sprite=rounded;bg.type=Image.Type.Sliced;bg.color=C(DravioUiTokens.SurfaceParchmentAlt);
            fieldNode.gameObject.AddComponent<Outline>().effectColor=C(DravioUiTokens.BorderWoodLight);
            var text=Label(fieldNode,20,ink,TextAnchor.MiddleLeft,FontStyle.Bold);text.supportRichText=false;
            var holder=Label(fieldNode,18,C(DravioUiTokens.TextInkSecondary),TextAnchor.MiddleLeft,FontStyle.Italic);holder.text=vi?"Tên rồng…":"Dragon name…";
            var field=fieldNode.gameObject.AddComponent<InputField>();field.textComponent=text;field.placeholder=holder;field.characterLimit=24;
            field.text=NestPolicy.SuggestName(nameIndex);
            var suggest=Pill(panel,vi?"Gợi ý":"Suggest",C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>field.text=NestPolicy.SuggestName(++nameIndex));
            Pin((RectTransform)suggest.transform,new Vector2(1,1),new Vector2(-168,-98),new Vector2(124,Touch));
            var welcome=Pill(panel,vi?"Chào đón":"Welcome",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),()=>
            {
                string name=field.text?.Trim();
                if(!string.IsNullOrEmpty(name) && Send(id=>new RenameDragonCommand(id,uid,name))){nameIndex++;CloseModal(false);}
                else if(string.IsNullOrEmpty(name))CloseModal(false);
            });
            Write(panel,d.Location.Kind==LocationKind.Storage?(vi?"Rồng đã vào kho. Mở Kho rồng để chọn sinh cảnh.":"Dragon is in storage. Open inventory to place it."):(vi?"Rồng đã có nhà: ":"Dragon placed in: ")+ResearchDiscoveryView.HabitatName(d.Location.HabitatId,vi),16,ink,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(0,0),new Vector2(1,0),new Vector2(24,88),new Vector2(-24,140));
            var wr=(RectTransform)welcome.transform;wr.anchorMin=new Vector2(0,0);wr.anchorMax=new Vector2(1,0);wr.pivot=new Vector2(.5f,0);
            wr.offsetMin=new Vector2(24,22);wr.offsetMax=new Vector2(-24,22+Touch);
        }

        // ---------------- 3.3 greenhouse modal ----------------

        int greenhouseTab,researchPick;
        string parentA,parentB;

        void OpenGreenhouse(int tab)
        {
            var s=host.Session?.State;
            if(s==null)return;
            greenhouseTab=tab;
            bool vi=ui.Vietnamese;
            // Research: three cards and the bottom bar, no empty band below the cards; breeding keeps the taller layout.
            var panel=OpenModal("Greenhouse",new Vector2(1120,tab==0?470:640));
            var ink=C(DravioUiTokens.TextInkPrimary);var ink2=C(DravioUiTokens.TextInkSecondary);
            string[] tabs=vi?new[]{"Nghiên cứu","Lai tạo"}:new[]{"Research","Breeding"};
            for(int i=0;i<2;i++)
            {
                int k=i;
                var t=Pill(panel,tabs[i],i==tab?C(DravioUiTokens.BorderWoodDark):C(DravioUiTokens.SurfaceParchmentAlt),
                    i==tab?C(DravioUiTokens.SurfaceParchment):ink,()=>OpenGreenhouse(k));
                Pin((RectTransform)t.transform,new Vector2(0,1),new Vector2(24+i*196,-16),new Vector2(184,Touch));
            }
            var body=Box(panel,new Vector2(0,0),new Vector2(1,1),new Vector2(24,20),new Vector2(-24,-84));
            if(tab==0)ResearchTab(body,s,vi,ink,ink2);else BreedingTab(body,s,vi,ink,ink2);
        }

        void ResearchTab(RectTransform body,GameState s,bool vi,Color ink,Color ink2)
        {
            var cards=GreenhousePolicy.Research(s,vi);
            researchPick=Mathf.Clamp(researchPick,0,cards.Count-1);
            for(int i=0;i<cards.Count;i++)
            {
                var c=cards[i];int k=i;
                var col=Box(body,new Vector2(i/3f,0),new Vector2((i+1)/3f,1),new Vector2(8,120),new Vector2(-8,0));
                Write(col,c.Branch,17,ink2,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-28),new Vector2(0,0));
                bool picked=i==researchPick;
                var card=Panel("Research card",col,picked?Color.Lerp(C(DravioUiTokens.SurfaceParchment),Color.white,.45f):C(DravioUiTokens.SurfaceParchment));
                if(picked)
                {
                    // Chosen card: 4 px antique-gold border (#D9A74A) and a slightly lighter paper.
                    var edge=card.GetComponent<Outline>();
                    edge.effectColor=C(DravioUiTokens.AccentAntiqueGold);edge.effectDistance=new Vector2(4,-4);
                }
                card.anchorMin=new Vector2(0,1);card.anchorMax=new Vector2(1,1);card.offsetMin=new Vector2(0,-220);card.offsetMax=new Vector2(0,-36);
                card.gameObject.AddComponent<Button>().onClick.AddListener(()=>{researchPick=k;OpenGreenhouse(0);});
                Color state=c.State==GreenhousePolicy.ResearchState.Done?C(DravioUiTokens.StatusSuccess):c.State==GreenhousePolicy.ResearchState.Ready?C(DravioUiTokens.ActionTealPrimary):C(DravioUiTokens.ActionWarmDanger);
                Write(card,c.Name,20,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(14,-44),new Vector2(-14,-10));
                Write(card,c.Status,16,state,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(14,-72),new Vector2(-14,-46));
                Write(card,(vi?"Chi phí: ":"Cost: ")+c.Cost,15,ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(14,-98),new Vector2(-14,-74));
                Write(card,c.Unlock,15,ink,FontStyle.Italic,TextAnchor.UpperLeft,new Vector2(0,0),new Vector2(1,1),new Vector2(14,8),new Vector2(-14,-100));
            }
            // Bottom bar: details of the chosen card and the start button.
            var pick=cards[researchPick];
            Write(body,pick.Name+" · "+pick.Status+" · "+pick.Cost+"\n"+pick.Unlock,16,ink,FontStyle.Normal,TextAnchor.MiddleLeft,
                new Vector2(0,0),new Vector2(1,0),new Vector2(8,10),new Vector2(-280,100));
            var start=Pill(body,vi?"Bắt đầu nghiên cứu":"Start research",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),()=>
            {
                string id=pick.Def.Id;
                if(Send(x=>new CompleteResearchCommand(x,id)))
                {
                    Hint("Đã xong: "+pick.Def.NameVi+". Xem checklist màn mây để vén mây.","Done: "+pick.Def.NameEn+". Check the cloud checklist to clear the clouds.");
                    OpenGreenhouse(0);
                }
            });
            Pin((RectTransform)start.transform,new Vector2(1,0),new Vector2(-8,26),new Vector2(260,Touch));
            start.interactable=pick.State==GreenhousePolicy.ResearchState.Ready;
        }

        void BreedingTab(RectTransform body,GameState s,bool vi,Color ink,Color ink2)
        {
            var parents=GreenhousePolicy.Parents(s);
            if(parentA!=null && !parents.Contains(parentA))parentA=null;
            if(parentB!=null && !parents.Contains(parentB))parentB=null;
            for(int side=0;side<2;side++)
            {
                int sd=side;
                string uid=side==0?parentA:parentB;
                var ped=Panel("Pedestal",body,C(DravioUiTokens.SurfaceParchmentAlt));
                ped.anchorMin=ped.anchorMax=ped.pivot=new Vector2(side==0?0:1,1);
                ped.anchoredPosition=new Vector2(side==0?40:-40,-10);ped.sizeDelta=new Vector2(360,200);
                var d=uid!=null?s.FindDragon(uid):null;
                if(d!=null){var pic=Node("Parent portrait",ped);Pin(pic,new Vector2(.5f,1),new Vector2(0,-32),new Vector2(86,76));DrawDragonArt(pic,s,d);}
                Write(ped,(vi?"Rồng ":"Dragon ")+(side+1),15,ink2,FontStyle.Bold,TextAnchor.UpperCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-30),new Vector2(0,-8));
                Write(ped,d!=null?PassportPolicy.NameOf(d)+"\n"+PassportPolicy.For(s,d,vi).Elements:(vi?"Chưa chọn":"Not chosen"),20,ink,FontStyle.Bold,TextAnchor.MiddleCenter,
                    new Vector2(0,0),new Vector2(1,1),new Vector2(60,42),new Vector2(-60,-112));
                var prev=Pill(ped,"‹",C(DravioUiTokens.BorderWoodDark),C(DravioUiTokens.SurfaceParchment),()=>PickParent(sd,parents,-1));
                Pin((RectTransform)prev.transform,new Vector2(0,0),new Vector2(10,10),new Vector2(52,Touch));
                var next=Pill(ped,"›",C(DravioUiTokens.BorderWoodDark),C(DravioUiTokens.SurfaceParchment),()=>PickParent(sd,parents,1));
                Pin((RectTransform)next.transform,new Vector2(1,0),new Vector2(-10,10),new Vector2(52,Touch));
                prev.interactable=next.interactable=parents.Count>0;
            }
            Text heart=Write(body,"♥",56,C(DravioUiTokens.ActionWarmDanger),FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-40,-150),new Vector2(40,-60));
            heart.raycastTarget=false;
            string forecast=parents.Count<2?(vi?"Cần ít nhất hai rồng trưởng thành, đang rảnh. Rồng lớn dần theo thời gian.":"You need two idle adult dragons. Dragons grow over time.")
                :GreenhousePolicy.Forecast(s,parentA,parentB,NowMs,vi);
            if(parentA!=null && parentB!=null && parentA!=parentB && Dravio.Domain.Breeding.Hatchery.CheckStartBreed(s,parentA,parentB,NowMs) is DomainErrorCode reason)
                forecast+="\n"+GreenhousePolicy.Reason(reason,vi);
            var box=Panel("Forecast",body,C(DravioUiTokens.SurfaceParchment));
            box.anchorMin=new Vector2(.2f,0);box.anchorMax=new Vector2(.8f,0);box.offsetMin=new Vector2(0,90);box.offsetMax=new Vector2(0,290);
            Write(box,(vi?"Dự báo di truyền\n":"Genetic forecast\n")+forecast,17,ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,0),new Vector2(1,1),new Vector2(16,10),new Vector2(-16,-10));
            var breed=Pill(body,vi?"Lai tạo":"Breed",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),()=>
            {
                string a=parentA,b=parentB;
                if(Send(x=>new StartBreedCommand(x,a,b))){Hint("Trứng mới đã vào Tổ trứng","A new egg is in the nest");OpenNest(0);}
            });
            Pin((RectTransform)breed.transform,new Vector2(.5f,0),new Vector2(0,20),new Vector2(260,Touch));
            breed.interactable=parentA!=null && parentB!=null && parentA!=parentB && Dravio.Domain.Breeding.Hatchery.CheckStartBreed(s,parentA,parentB,NowMs)==null;
        }

        void PickParent(int side,List<string> parents,int delta)
        {
            if(side==0)parentA=PassportPolicy.Step(parents,parentA,delta);else parentB=PassportPolicy.Step(parents,parentB,delta);
            OpenGreenhouse(1);
        }

        // ---------------- 3.6 build tray ----------------

        RectTransform tray,trayContent,confirm;
        object trayState;bool trayVi;
        string trayPick;

        void UpdateBuildTray()
        {
            bool on=hud.BuildModeOn && (hud.InDioramaMode || Hybrid25DWorld.Active);
            if(tray==null)BuildTrayRoot();
            tray.gameObject.SetActive(on);
            if(!on){trayPick=null;confirm.gameObject.SetActive(false);trayState=null;return;}
            tray.SetAsLastSibling();confirm.SetAsLastSibling();
            doneLabel.text=ui.Vietnamese?"Xong":"Done";
            var s=host.Session?.State;
            if(s!=trayState || ui.Vietnamese!=trayVi){trayState=s;trayVi=ui.Vietnamese;FillTray(s);}
            PlaceConfirm();
        }

        void BuildTrayRoot()
        {
            // Under SafeRoot (not root) so it can sit above IslandHud's full-screen build input overlay.
            tray=Panel("Build tray",ui.SafeRoot,C(DravioUiTokens.SurfaceParchment,.96f));
            tray.anchorMin=new Vector2(0,0);tray.anchorMax=new Vector2(1,0);tray.pivot=new Vector2(.5f,0);
            tray.offsetMin=new Vector2(Margin,Margin);tray.offsetMax=new Vector2(-Margin,Margin+150);
            var view=Node("Viewport",tray);Stretch(view);view.offsetMin=new Vector2(10,10);view.offsetMax=new Vector2(-150,-10);
            var done=Pill(tray,"Xong",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),()=>{if(hud.BuildModeOn)hud.ToggleBuild();});
            Pin((RectTransform)done.transform,new Vector2(1,.5f),new Vector2(-12,0),new Vector2(126,Touch+12));
            doneLabel=done.GetComponentInChildren<Text>();
            view.gameObject.AddComponent<RectMask2D>();
            trayContent=Node("Cards",view);trayContent.anchorMin=new Vector2(0,0);trayContent.anchorMax=new Vector2(0,1);trayContent.pivot=new Vector2(0,.5f);
            var row=trayContent.gameObject.AddComponent<HorizontalLayoutGroup>();row.spacing=DravioUiTokens.Gap;
            row.childControlWidth=row.childControlHeight=true;row.childForceExpandWidth=false;row.childForceExpandHeight=true;
            trayContent.gameObject.AddComponent<ContentSizeFitter>().horizontalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=tray.gameObject.AddComponent<ScrollRect>();scroll.viewport=view;scroll.content=trayContent;scroll.horizontal=true;scroll.vertical=false;
            confirm=Node("Plot confirm",ui.SafeRoot);confirm.sizeDelta=new Vector2(300,Touch);confirm.pivot=new Vector2(.5f,0);
            var ok=Pill(confirm,"✓",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),ConfirmBuild);
            var okr=(RectTransform)ok.transform;okr.anchorMin=new Vector2(0,0);okr.anchorMax=new Vector2(.5f,1);okr.offsetMin=Vector2.zero;okr.offsetMax=new Vector2(-6,0);
            okLabel=ok.GetComponentInChildren<Text>();
            var cancel=Pill(confirm,"✕",C(DravioUiTokens.ActionWarmDanger),C(DravioUiTokens.SurfaceParchment),()=>{trayPick=null;confirm.gameObject.SetActive(false);});
            var cr=(RectTransform)cancel.transform;cr.anchorMin=new Vector2(.5f,0);cr.anchorMax=new Vector2(1,1);cr.offsetMin=new Vector2(6,0);cr.offsetMax=Vector2.zero;
            cancelLabel=cancel.GetComponentInChildren<Text>();
            confirm.gameObject.SetActive(false);
        }
        Text okLabel,cancelLabel,doneLabel;

        void FillTray(GameState s)
        {
            for(int i=trayContent.childCount-1;i>=0;i--)Destroy(trayContent.GetChild(i).gameObject);
            bool vi=ui.Vietnamese;
            var ink=C(DravioUiTokens.TextInkPrimary);
            foreach(var c in BuildTrayPolicy.Cards(s,vi))
            {
                if(Hybrid25DWorld.Active && HabitatCatalogZone(c.HabitatId)!="origin")continue;
                var card=Panel("Habitat card",trayContent,c.HabitatId==trayPick?C(DravioUiTokens.ActionUnlockGold,.5f):C(DravioUiTokens.SurfaceParchmentAlt));
                var le=card.gameObject.AddComponent<LayoutElement>();le.preferredWidth=le.minWidth=288;
                if(Hybrid25DWorld.Active && c.HabitatId=="origin_meadow")
                {
                    var tier=s.PlayerProgress?.HabitatTierOf(c.HabitatId)??1;
                    var sprite=tier>=3?Hybrid25DWorld.Current.meadow3:Hybrid25DWorld.Current.meadow1;
                    if(sprite!=null)
                    {
                        le.preferredWidth=le.minWidth=370;
                        var thumb=Node("Habitat art",card);Pin(thumb,new Vector2(1,.5f),new Vector2(-8,0),new Vector2(72,72));
                        var img=thumb.gameObject.AddComponent<Image>();img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;
                    }
                }
                var stripe=Node("Element",card);stripe.anchorMin=new Vector2(0,0);stripe.anchorMax=new Vector2(0,1);stripe.pivot=new Vector2(0,.5f);
                stripe.sizeDelta=new Vector2(8,-12);stripe.anchoredPosition=new Vector2(6,0);
                stripe.gameObject.AddComponent<Image>().color=ElementColor(c.ElementType);
                Write(card,c.Name+" · "+c.Element,16,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(20,-34),new Vector2(-8,-6));
                Write(card,c.Info,13,C(DravioUiTokens.TextInkSecondary),FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(20,-90),new Vector2(-8,-34));
                Write(card,c.ActionText,14,c.Enabled?C(DravioUiTokens.ActionTealPrimary):C(DravioUiTokens.TextInkSecondary),FontStyle.Bold,TextAnchor.LowerLeft,
                    new Vector2(0,0),new Vector2(1,0),new Vector2(20,6),new Vector2(-8,36));
                string id=c.HabitatId;var action=c.Action;bool enabled=c.Enabled;
                card.gameObject.AddComponent<Button>().onClick.AddListener(()=>PickPlot(id,action,enabled));
            }
        }

        BuildTrayPolicy.Action trayAction;

        /// <summary>Step 1 of 2: choose a card. The camera moves to the plot and ✓ / ✕ float above it.</summary>
        void PickPlot(string habitatId,BuildTrayPolicy.Action action,bool enabled)
        {
            if(action==BuildTrayPolicy.Action.None || !enabled){Hint("Habitat này chưa làm được gì thêm","Nothing to do on this habitat yet");return;}
            trayPick=habitatId;trayAction=action;trayState=null;
            if(Hybrid25DWorld.Active && TryHybridPlot(habitatId,out var p))hud.Camera3D?.TryFocusPoint(DioramaAnchor.Meadow,p);
            else hud.Camera3D?.TryFocus(DioramaPresentationConfig.AnchorForZone(HabitatCatalogZone(habitatId)));
            bool vi=ui.Vietnamese;
            okLabel.text=vi?"✓ Xác nhận":"✓ Confirm";cancelLabel.text=vi?"✕ Hủy":"✕ Cancel";
        }

        static string HabitatCatalogZone(string habitatId)=>Dravio.Domain.Catalog.HabitatCatalog.ZoneOf(habitatId);

        bool TryHybridPlot(string habitatId,out Vector3 point)
        {
            point=default;
            var h=living?.Locations?.FindHabitat(habitatId);
            if(h==null || h.centerXZ==null || h.centerXZ.Length<2)return false;
            point=new Vector3(h.centerXZ[0],0,h.centerXZ[1]);
            return true;
        }
        void PlaceConfirm()
        {
            var cam=Camera.main;
            if(trayPick==null || cam==null){confirm.gameObject.SetActive(false);return;}
            Vector3 point;
            if(Hybrid25DWorld.Active)
            {
                if(!TryHybridPlot(trayPick,out point)){confirm.gameObject.SetActive(false);return;}
                point+=Vector3.up*1.2f;
            }
            else
            {
                if(!SectCompoundScene.TryGetHabitatSlot(trayPick,out var slot)){confirm.gameObject.SetActive(false);return;}
                point=new Vector3(slot.Centre.X,slot.Centre.Y+1.2f,slot.Centre.Z);
            }
            var screen=cam.WorldToScreenPoint(point);
            if(screen.z<0){confirm.gameObject.SetActive(false);return;}
            var canvas=root.GetComponentInParent<Canvas>();
            var uiCam=canvas!=null && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            var parent=(RectTransform)confirm.parent;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,screen,uiCam,out var local)){confirm.gameObject.SetActive(false);return;}
            confirm.anchorMin=confirm.anchorMax=new Vector2(.5f,.5f);
            // Local point is relative to the parent's pivot; convert to an offset from the parent's centre anchor.
            confirm.anchoredPosition=local-parent.rect.center;
            confirm.gameObject.SetActive(true);
        }

        /// <summary>Step 2 of 2: survey (if needed) and build, or upgrade the tier.</summary>
        void ConfirmBuild()
        {
            string id=trayPick;
            if(id==null)return;
            var current=BuildTrayPolicy.Cards(host.Session?.State,ui.Vietnamese).FirstOrDefault(c=>c.HabitatId==id);
            if(current==null||!current.Enabled||current.Action!=trayAction){trayPick=null;trayState=null;confirm.gameObject.SetActive(false);Hint("Điều kiện xây đã thay đổi","Build eligibility changed");return;}
            bool ok=true;
            if(trayAction==BuildTrayPolicy.Action.Survey)ok=Send(x=>new SurveyHabitatCommand(x,id));
            if(ok && (trayAction==BuildTrayPolicy.Action.Survey || trayAction==BuildTrayPolicy.Action.Unlock))ok=Send(x=>new UnlockHabitatCommand(x,id));
            if(trayAction==BuildTrayPolicy.Action.Upgrade)ok=Send(x=>new UpgradeHabitatTierCommand(x,id));
            if(ok)Hint("Xong: "+ResearchDiscoveryView.HabitatName(id,true),"Done: "+ResearchDiscoveryView.HabitatName(id,false));
            trayPick=null;trayState=null;confirm.gameObject.SetActive(false);
        }
    }
}
