using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Core;
using Dravio.Domain.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dravio
{
    // Wave 2 of Docs/DRAVIO_UI_UX_DESIGN_SPEC.md: one modal at a time (spec 2) with the 4.1 open/close motion,
    // the locked-veil checklist card (3.5) and the dragon passport book (3.4 level 2).
    public sealed partial class CornerHud
    {
        const float OpenSeconds=.22f,CloseSeconds=.14f;
        /// <summary>Modal cards use at most 74% of the screen height (and 94% of its width), so the top HUD bar stays clear.</summary>
        const float MaxHeightShare=.74f,MaxWidthShare=.94f;
        /// <summary>Own sorting layer of the modal: backdrop and card above every HUD element of the shared canvas, the hint above them.</summary>
        const int ModalSortingOrder=300,HintSortingOrder=310;

        sealed class Modal
        {
            public RectTransform root,panel;public CanvasGroup group;public float startedAt;public bool closing;
            /// <summary>Uniform scale that keeps the card within <see cref="MaxHeightShare"/> of the screen height.</summary>
            public float fit=1f;
        }
        Modal modal,closingModal;
        Vector2 pressAt;bool pressed;
        string passportUid;

        public bool ModalOpen=>modal!=null;

        // ---------------- framework ----------------

        /// <summary>Opens a new modal (closing any other modal and the drawer: single-modal rule). Returns the panel to fill.</summary>
        RectTransform OpenModal(string name,Vector2 size)
        {
            CloseModal(true);
            if(!ui.Collapsed)ui.SetCollapsed(true);
            settings.gameObject.SetActive(false);
            var m=new Modal();
            m.root=Node(name,ui.SafeRoot);Stretch(m.root);m.root.SetAsLastSibling();
            // A nested canvas with its own sorting: the dim backdrop (#142238, 40%) covers the whole HUD, the card sits on it.
            var layer=m.root.gameObject.AddComponent<Canvas>();layer.overrideSorting=true;layer.sortingOrder=ModalSortingOrder;
            m.root.gameObject.AddComponent<GraphicRaycaster>();
            m.group=m.root.gameObject.AddComponent<CanvasGroup>();m.group.alpha=0;
            var dim=m.root.gameObject.AddComponent<Image>();dim.color=C(DravioUiTokens.BackdropDim,DravioUiTokens.BackdropAlpha);
            m.root.gameObject.AddComponent<Button>().onClick.AddListener(()=>CloseModal(false));
            m.panel=Panel("Panel",m.root,C(DravioUiTokens.SurfaceParchment));
            Pin(m.panel,new Vector2(.5f,.5f),Vector2.zero,size);
            var area=ui.SafeRoot.rect;
            if(area.height>1f && area.width>1f)
                m.fit=Mathf.Min(1f,MaxHeightShare*area.height/size.y,MaxWidthShare*area.width/size.x);
            KeepHintOnTop();
            m.panel.gameObject.AddComponent<Button>().transition=Selectable.Transition.None; // taps on the card do not close it
            var close=RoundButton(m.panel,"Close","Đóng","Close",C(DravioUiTokens.ActionWarmDanger),()=>CloseModal(false),out var cl);
            ((Image)close.targetGraphic).sprite=rounded;((Image)close.targetGraphic).type=Image.Type.Sliced;
            Pin((RectTransform)close.transform,new Vector2(1,1),new Vector2(-12,-12),new Vector2(86,40));
            cl.text=ui.Vietnamese?"Đóng":"Close";
            if(GameplayAssetArt.Surface((Image)close.targetGraphic,"ui_btn_close",0))
            {
                ((Image)close.targetGraphic).preserveAspect=true;cl.enabled=false;
                var o=close.GetComponent<Outline>();if(o!=null)o.enabled=false;
                var st=close.spriteState;st.pressedSprite=GameplayAssetArt.Load("ui_btn_close_pressed");close.spriteState=st;
                if(st.pressedSprite!=null)close.transition=Selectable.Transition.SpriteSwap;
                Pin((RectTransform)close.transform,new Vector2(1,1),new Vector2(-10,-10),new Vector2(56,56));
            }
            m.startedAt=Time.unscaledTime;
            modal=m;
            Animate(m);
            return m.panel;
        }

        /// <summary>Error / info hints shown while a modal is open must not hide under its backdrop.</summary>
        void KeepHintOnTop()
        {
            if(hintPlate==null || hintPlate.GetComponent<Canvas>()!=null)return;
            var c=hintPlate.gameObject.AddComponent<Canvas>();c.overrideSorting=true;c.sortingOrder=HintSortingOrder;
        }

        void CloseModal(bool instant)
        {
            if(modal==null)return;
            if(cloudPanel!=null&&modal.panel==cloudPanel&&!cloudRedraw)ResetCloudBackup();
            if(closingModal!=null && closingModal.root!=null)Destroy(closingModal.root.gameObject);
            closingModal=null;
            if(instant){Destroy(modal.root.gameObject);modal=null;return;}
            modal.closing=true;modal.startedAt=Time.unscaledTime;
            modal.group.blocksRaycasts=false;
            closingModal=modal;modal=null;
        }

        /// <summary>Spec 4.1: open 0.22 s scale 0.92 → 1 (EaseOutBack) and fade in; close 0.14 s scale 1 → 0.95 (EaseInQuad) and fade out.</summary>
        void Animate(Modal m)
        {
            if(m==null || m.root==null)return;
            float t=Time.unscaledTime-m.startedAt;
            if(!m.closing)
            {
                float k=Mathf.Clamp01(t/OpenSeconds);
                m.group.alpha=k;
                m.panel.localScale=Vector3.one*(m.fit*Mathf.LerpUnclamped(.92f,1f,EaseOutBack(k)));
            }
            else
            {
                float k=Mathf.Clamp01(t/CloseSeconds);
                m.group.alpha=1f-k;
                m.panel.localScale=Vector3.one*(m.fit*Mathf.Lerp(1f,.95f,k*k));
                if(k>=1f){Destroy(m.root.gameObject);if(closingModal==m)closingModal=null;}
            }
        }

        static float EaseOutBack(float x){const float c1=1.70158f,c3=c1+1f;return 1f+c3*Mathf.Pow(x-1f,3)+c1*Mathf.Pow(x-1f,2);}

        /// <summary>Called every frame from Update: animation, ESC, world taps on cloud veils.</summary>
        void UpdateModals()
        {
            Animate(modal);Animate(closingModal);
            if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame && modal!=null){CloseModal(false);escHandled=true;MobileBack.Consume();}
            var p=Pointer.current;
            if(p==null || modal!=null || !ui.Collapsed || hud.BuildModeOn)return;
            if(p.press.wasPressedThisFrame){pressAt=p.position.ReadValue();pressed=!OverUi();}
            if(p.press.wasReleasedThisFrame && pressed)
            {
                pressed=false;
                var at=p.position.ReadValue();
                if((at-pressAt).sqrMagnitude>12f*12f || (hud.Camera3D!=null && hud.Camera3D.Dragging))return;
                var cam=Camera.main;if(cam==null)return;
                foreach(var hit in Physics.RaycastAll(cam.ScreenPointToRay(at),600f,~0,QueryTriggerInteraction.Collide))
                {
                    var veil=hit.collider.GetComponentInParent<BiomeCloudVeil>();
                    if(veil!=null && veil.Coverage>0f){OpenVeilCard(veil.veilId);return;}
                }
            }
        }
        bool escHandled;

        static bool OverUi()=>EventSystem.current!=null && EventSystem.current.IsPointerOverGameObject();

        RectTransform Box(Transform parent,Vector2 anchorMin,Vector2 anchorMax,Vector2 offMin,Vector2 offMax)
        {
            var r=Node("Box",parent);r.anchorMin=anchorMin;r.anchorMax=anchorMax;r.offsetMin=offMin;r.offsetMax=offMax;return r;
        }

        Text Write(Transform parent,string text,int size,Color color,FontStyle style,TextAnchor align,Vector2 aMin,Vector2 aMax,Vector2 oMin,Vector2 oMax)
        {
            var box=Box(parent,aMin,aMax,oMin,oMax);
            var t=Label(box,size,color,align,style);
            t.resizeTextMinSize=Mathf.Min(size,13);
            t.text=text;
            return t;
        }

        Button Pill(Transform parent,string text,Color fill,Color ink,UnityEngine.Events.UnityAction run)
        {
            var b=RoundButton(parent,text,text,text,fill,run,out var label);
            ((Image)b.targetGraphic).sprite=rounded;((Image)b.targetGraphic).type=Image.Type.Sliced;
            label.text=text;label.color=ink;label.fontSize=16;
            Skin(b,LookOf(fill));
            return b;
        }

        // ---------------- 3.5 locked-veil checklist card ----------------

        static string VeilOfRealm(DioramaAnchor a)=>a switch
        {
            DioramaAnchor.AquaticAbyss=>"Veil_Zone2_Upper",
            DioramaAnchor.SkyAstral=>"Veil_Zone3_Sky",
            DioramaAnchor.RuinedPlateau=>"Veil_Zone4_Ruins",
            _=>null,
        };

        void OpenVeilCard(string veilId)
        {
            var s=host.Session?.State;
            if(s==null)return;
            bool vi=ui.Vietnamese;
            var snapshot=SanctuaryProgressSource.FromState(s,SanctuaryVisualStage.ClearedGates);
            var card=VeilChecklistPolicy.For(snapshot,SanctuaryVisualStage.Effective,veilId,vi);
            var panel=OpenModal("Veil checklist",new Vector2(560,150+card.Rows.Count*54+(card.Note!=null?44:0)));
            var ink=C(DravioUiTokens.TextInkPrimary);var ink2=C(DravioUiTokens.TextInkSecondary);
            Write(panel,card.Title,24,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(22,-50),new Vector2(-110,-14));
            Write(panel,card.Lore,15,ink2,FontStyle.Italic,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(22,-96),new Vector2(-22,-52));
            float y=-102;
            if(card.Note!=null)
            {
                Write(panel,card.Note,14,C(DravioUiTokens.ActionWarmDanger),FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(22,y-40),new Vector2(-22,y));
                y-=44;
            }
            foreach(var row in card.Rows)
            {
                var color=row.Met?C(DravioUiTokens.StatusSuccess):new Color(.72f,.33f,.24f); // spec: [✓] #4C9A3F, [ ] #B8533E
                Write(panel,row.Text,17,color,FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(22,y-48),new Vector2(-80,y));
                if(row.GoTo!=ChecklistGoTo.None)
                {
                    var go=row.GoTo;
                    var arrow=Pill(panel,"→",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),()=>GoTo(go));
                    Pin((RectTransform)arrow.transform,new Vector2(1,1),new Vector2(-22,y-4),new Vector2(52,44));
                }
                y-=54;
            }
            Color fill=card.Footer==VeilChecklistPolicy.Footer.Ready?C(DravioUiTokens.ActionUnlockGold)
                :card.Footer==VeilChecklistPolicy.Footer.Locked?C(DravioUiTokens.SurfaceLocked):C(DravioUiTokens.StatusSuccess);
            var footer=Pill(panel,card.FooterText,fill,ink,()=>{if(card.Footer==VeilChecklistPolicy.Footer.Ready)ClearVeil(card.Stage);});
            var fr=(RectTransform)footer.transform;fr.anchorMin=new Vector2(0,0);fr.anchorMax=new Vector2(1,0);fr.pivot=new Vector2(.5f,0);
            fr.offsetMin=new Vector2(22,18);fr.offsetMax=new Vector2(-22,18+Touch);
            footer.interactable=card.Footer==VeilChecklistPolicy.Footer.Ready;
        }

        void GoTo(ChecklistGoTo go)
        {
            CloseModal(true);
            switch(go)
            {
                case ChecklistGoTo.Guide:Open(HudPage.Guide);break;
                case ChecklistGoTo.Eggs:OpenNest(0);break;
                case ChecklistGoTo.Care:Open(HudPage.Care);break;
                case ChecklistGoTo.Research:OpenGreenhouse(0);break;
                case ChecklistGoTo.Build:if(!hud.BuildModeOn)hud.ToggleBuild();break;
            }
        }

        /// <summary>"Vén mây": records the gate (cloud reveal plays), opens the Domain world when the stage has one, flies there.</summary>
        void ClearVeil(SanctuaryStage stage)
        {
            bool vi=ui.Vietnamese;
            var director=Object.FindAnyObjectByType<SanctuaryStageDirector>();
            var opened=director!=null?director.ClearNextGate():null;
            CloseModal(false);
            if(opened==null){Hint("Chưa đủ điều kiện để vén mây","Not ready to clear the clouds yet");return;}
            string zone=VeilChecklistPolicy.ZoneOf(opened.Value);
            var s=host.Session?.State;
            if(zone!=null && s!=null && s.FindZone(zone)?.Unlocked!=true)
            {
                var missing=WorldExpansion.MissingRequirements(s,zone);
                if(missing.Count==0)host.Session.Send(id=>new UnlockZoneCommand(id,zone));
                else Hint("Mây đã tan. Để đưa rồng sang: "+string.Join(", ",missing),"The clouds are gone. To move dragons there: "+string.Join(", ",missing));
            }
            var anchor=zone=="ocean"?DioramaAnchor.AquaticAbyss:zone=="sky"?DioramaAnchor.SkyAstral:
                opened.Value==SanctuaryStage.Act6_RuinsAndFullView?DioramaAnchor.RuinedPlateau:DioramaAnchor.Meadow;
            hud.Camera3D?.TryFocus(anchor);
        }

        // ---------------- 3.4 level 2: the passport book ----------------

        void OpenPassport(string uid)
        {
            var s=host.Session?.State;
            if(s==null)return;
            var uids=PassportPolicy.Browsable(s);
            if(uids.Count==0){Hint("Chưa có rồng nào","No dragons yet");return;}
            if(uid==null || !uids.Contains(uid))uid=uids[0];
            passportUid=uid;
            bool vi=ui.Vietnamese;
            var d=s.FindDragon(uid);
            var p=PassportPolicy.For(s,d,vi);
            var panel=OpenModal("Dragon passport",new Vector2(980,580));
            var ink=C(DravioUiTokens.TextInkPrimary);var ink2=C(DravioUiTokens.TextInkSecondary);
            // Spine of the open book.
            var spine=Node("Spine",panel);spine.anchorMin=new Vector2(.5f,0);spine.anchorMax=new Vector2(.5f,1);
            spine.offsetMin=new Vector2(-3,20);spine.offsetMax=new Vector2(3,-20);
            spine.gameObject.AddComponent<Image>().color=C(DravioUiTokens.BorderWoodLight,.8f);
            var left=Box(panel,new Vector2(0,0),new Vector2(.5f,1),new Vector2(24,72),new Vector2(-18,-20));
            var right=Box(panel,new Vector2(.5f,0),new Vector2(1,1),new Vector2(18,72),new Vector2(-24,-60));

            // Left page: portrait, name, stamp, profile.
            var portrait=Node("Portrait",left);Pin(portrait,new Vector2(0,1),new Vector2(0,0),new Vector2(132,132));
            var pi=portrait.gameObject.AddComponent<Image>();pi.sprite=circle;pi.color=Color.Lerp(ElementColor(p.MainElement),C(DravioUiTokens.SurfaceParchment),.55f);
            portrait.gameObject.AddComponent<Outline>().effectColor=C(DravioUiTokens.AccentAntiqueGold);
            // Portrait of the hero model (05_Dragons_Hero) rendered once per species and stage; storybook art, then the initial, as fallbacks.
            var stage=DragonPortraitStudio.StageOf(DragonLevels.StageOf(DragonLevels.LevelOf(s,d.Uid)));
            var shot=DragonPortraitStudio.Portrait(d.SpeciesId,stage);
            var art=Node("Picture",portrait);Stretch(art);art.offsetMin=new Vector2(6,6);art.offsetMax=new Vector2(-6,-6);
            if(shot!=null){var raw=art.gameObject.AddComponent<RawImage>();raw.texture=shot;raw.raycastTarget=false;}
            else if(SanctuaryIllustration.Art(d.SpeciesId) is Sprite story)
            {var img=art.gameObject.AddComponent<Image>();img.sprite=story;img.preserveAspect=true;img.raycastTarget=false;}
            else
            {
                pi.color=ElementColor(p.MainElement);
                var initial=Label(portrait,56,C(DravioUiTokens.SurfaceParchment),TextAnchor.MiddleCenter,FontStyle.Bold);
                initial.text=p.Name.Substring(0,1).ToUpperInvariant();
            }
            Write(left,p.Name,28,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(148,-50),new Vector2(0,0));
            Write(left,p.Species,16,ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(148,-80),new Vector2(0,-50));
            var stamp=Node("Stamp",left);Pin(stamp,new Vector2(0,1),new Vector2(150,-92),new Vector2(250,40));
            stamp.localRotation=Quaternion.Euler(0,0,-4);
            var si=stamp.gameObject.AddComponent<Image>();si.sprite=rounded;si.type=Image.Type.Sliced;si.color=new Color(0,0,0,0);
            var so=stamp.gameObject.AddComponent<Outline>();so.effectColor=C(DravioUiTokens.ActionWarmDanger);so.effectDistance=new Vector2(2,-2);
            var st=Label(stamp,16,C(DravioUiTokens.ActionWarmDanger),TextAnchor.MiddleCenter,FontStyle.Bold);st.text=p.Stamp.ToUpperInvariant();
            Write(left,p.Profile,17,ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,0),new Vector2(1,1),new Vector2(0,0),new Vector2(0,-150));
            if(p.Radiant)
            {
                // Cozy extras: gold star seal of a radiant dragon, top-right of the left page.
                var seal=Node("RadiantSeal",left);Pin(seal,new Vector2(1,1),new Vector2(-46,-46),new Vector2(84,84));
                seal.localRotation=Quaternion.Euler(0,0,8);
                var sealImg=seal.gameObject.AddComponent<Image>();sealImg.sprite=circle;sealImg.color=C(DravioUiTokens.AccentAntiqueGold);
                seal.gameObject.AddComponent<Outline>().effectColor=new Color(1f,.957f,.722f,1f);
                var star=Label(seal,46,new Color(1f,.957f,.722f,1f),TextAnchor.MiddleCenter,FontStyle.Bold);star.text="★";
                Write(left,p.RadiantSeal,14,C(DravioUiTokens.AccentAntiqueGold),FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(148,-150),new Vector2(0,-134));
            }

            // Right page, top half: genetics and lineage (compact).
            Write(right,vi?"Di truyền":"Genetics",20,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-28),new Vector2(0,0));
            Write(right,p.Genes,15,ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-96),new Vector2(0,-30));
            Write(right,vi?"Phả hệ":"Lineage",20,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-128),new Vector2(0,-100));
            Write(right,p.Lineage,14,ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-212),new Vector2(0,-130));

            // Right page, bottom half: the six stats (3 × 2 chips) and the four skill slots.
            Write(right,vi?"Chỉ số":"Stats",18,ink,FontStyle.Bold,TextAnchor.LowerLeft,new Vector2(0,0),new Vector2(1,0),new Vector2(0,196),new Vector2(0,220));
            for(int i=0;i<p.Stats.Count;i++)
            {
                var (label,value)=p.Stats[i];
                if(vi)label=label switch{"HP"=>"Máu","ATK"=>"Công","DEF"=>"Thủ","SPD"=>"Tốc độ","HARVEST"=>"Thu hoạch","BOND"=>"Gắn kết",_=>label};
                int col=i%3,row=i/3;
                var chip=Node("Stat "+label,right);
                chip.anchorMin=new Vector2(col/3f,0);chip.anchorMax=new Vector2((col+1)/3f,0);chip.pivot=new Vector2(.5f,0);
                chip.offsetMin=new Vector2(col==0?0:4,152-row*40);chip.offsetMax=new Vector2(col==2?0:-4,188-row*40);
                var ci=chip.gameObject.AddComponent<Image>();ci.sprite=rounded;ci.type=Image.Type.Sliced;ci.color=C(DravioUiTokens.SurfaceParchmentAlt);
                var ct=Label(chip,15,ink,TextAnchor.MiddleCenter,FontStyle.Bold);ct.text=label+"  "+value;
            }
            Write(right,vi?"Kỹ năng":"Skills",18,ink,FontStyle.Bold,TextAnchor.LowerLeft,new Vector2(0,0),new Vector2(1,0),new Vector2(0,88),new Vector2(0,110));
            for(int i=0;i<p.Skills.Count;i++)
            {
                var k=p.Skills[i];
                var card=Node("Skill "+i,right);
                card.anchorMin=new Vector2(i/4f,0);card.anchorMax=new Vector2((i+1)/4f,0);card.pivot=new Vector2(.5f,0);
                card.offsetMin=new Vector2(i==0?0:4,0);card.offsetMax=new Vector2(i==3?0:-4,84);
                var bg=card.gameObject.AddComponent<Image>();bg.sprite=rounded;bg.type=Image.Type.Sliced;
                bg.color=k.Open?C(DravioUiTokens.BorderWoodDark):C(DravioUiTokens.SurfaceLocked);
                var fg=k.Open?C(DravioUiTokens.SurfaceParchment):ink2;
                Write(card,k.Slot,12,k.Open?C(DravioUiTokens.AccentAntiqueGold):ink2,FontStyle.Bold,TextAnchor.UpperCenter,new Vector2(0,1),new Vector2(1,1),new Vector2(4,-22),new Vector2(-4,-4));
                Write(card,k.Name,14,fg,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(0,0),new Vector2(1,1),new Vector2(4,20),new Vector2(-4,-22));
                Write(card,k.Detail,12,fg,FontStyle.Normal,TextAnchor.LowerCenter,new Vector2(0,0),new Vector2(1,0),new Vector2(4,4),new Vector2(-4,22));
            }

            // Footer: page arrows, go to the dragon, full roster page (rename, move, observe).
            var prev=Pill(panel,"‹",C(DravioUiTokens.BorderWoodDark),C(DravioUiTokens.SurfaceParchment),()=>OpenPassport(PassportPolicy.Step(uids,passportUid,-1)));
            Pin((RectTransform)prev.transform,new Vector2(0,0),new Vector2(24,16),new Vector2(56,Touch));
            var next=Pill(panel,"›",C(DravioUiTokens.BorderWoodDark),C(DravioUiTokens.SurfaceParchment),()=>OpenPassport(PassportPolicy.Step(uids,passportUid,1)));
            Pin((RectTransform)next.transform,new Vector2(1,0),new Vector2(-24,16),new Vector2(56,Touch));
            var go=Pill(panel,d.Location.Kind==LocationKind.Storage?(vi?"Đưa ra đảo":"Place on island"):(vi?"Đến vị trí rồng":"Go to dragon"),C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),()=>{if(d.Location.Kind==LocationKind.Storage)OpenHabitatPicker(passportUid);else GoToDragon(passportUid);});
            Pin((RectTransform)go.transform,new Vector2(.5f,0),new Vector2(-130,16),new Vector2(240,Touch));
            var more=Pill(panel,vi?"Hồ sơ đầy đủ":"Full record",C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>OpenInventory(0,0));
            Pin((RectTransform)more.transform,new Vector2(.5f,0),new Vector2(130,16),new Vector2(220,Touch));
            if(uids.Count<2){prev.gameObject.SetActive(false);next.gameObject.SetActive(false);}
        }

        void GoToDragon(string uid)
        {
            CloseModal(false);
            var d=host.Session?.State?.FindDragon(uid);
            if(d==null)return;
            if(d.Location.Kind==LocationKind.Zone)
            {
                var anchor=DioramaPresentationConfig.AnchorForZone(d.Location.ZoneId);
                var points=new List<KeyValuePair<string,Vector3>>();living?.ResidentAnchors(points);
                bool framed=false;
                foreach(var p in points)if(p.Key==uid){framed=hud.Camera3D?.TryFocusPoint(anchor,p.Value)==true;break;}
                if(!framed)hud.Camera3D?.TryFocus(anchor);
            }
            if(living==null || !living.SelectResident(uid))
                Hint("Rồng này đang ở "+PassportPolicy.StampOf(d,true),"This dragon is in: "+PassportPolicy.StampOf(d,false));
        }

        static Color ElementColor(ElementType e)=>e switch
        {
            ElementType.Fire=>C(DravioPalette.Ember),
            ElementType.Water=>C(DravioPalette.Teal),
            ElementType.Sky=>C(DravioUiTokens.StatusAstral,.85f),
            ElementType.Astral=>C(DravioUiTokens.StatusAstral),
            _=>C(DravioPalette.Moss),
        };
    }
}
