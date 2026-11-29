using System.Collections.Generic;
using Dravio.Domain;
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

        sealed class Modal
        {
            public RectTransform root,panel;public CanvasGroup group;public float startedAt;public bool closing;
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
            m.group=m.root.gameObject.AddComponent<CanvasGroup>();m.group.alpha=0;
            var dim=m.root.gameObject.AddComponent<Image>();dim.color=C(DravioUiTokens.BackdropDim,DravioUiTokens.BackdropAlpha);
            m.root.gameObject.AddComponent<Button>().onClick.AddListener(()=>CloseModal(false));
            m.panel=Panel("Panel",m.root,C(DravioUiTokens.SurfaceParchment));
            Pin(m.panel,new Vector2(.5f,.5f),Vector2.zero,size);
            m.panel.gameObject.AddComponent<Button>().transition=Selectable.Transition.None; // taps on the card do not close it
            var close=RoundButton(m.panel,"Close","Đóng","Close",C(DravioUiTokens.ActionWarmDanger),()=>CloseModal(false),out var cl);
            ((Image)close.targetGraphic).sprite=rounded;((Image)close.targetGraphic).type=Image.Type.Sliced;
            Pin((RectTransform)close.transform,new Vector2(1,1),new Vector2(-12,-12),new Vector2(86,40));
            cl.text=ui.Vietnamese?"Đóng":"Close";
            m.startedAt=Time.unscaledTime;
            modal=m;
            Animate(m);
            return m.panel;
        }

        void CloseModal(bool instant)
        {
            if(modal==null)return;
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
                m.panel.localScale=Vector3.one*Mathf.LerpUnclamped(.92f,1f,EaseOutBack(k));
            }
            else
            {
                float k=Mathf.Clamp01(t/CloseSeconds);
                m.group.alpha=1f-k;
                m.panel.localScale=Vector3.one*Mathf.Lerp(1f,.95f,k*k);
                if(k>=1f){Destroy(m.root.gameObject);if(closingModal==m)closingModal=null;}
            }
        }

        static float EaseOutBack(float x){const float c1=1.70158f,c3=c1+1f;return 1f+c3*Mathf.Pow(x-1f,3)+c1*Mathf.Pow(x-1f,2);}

        /// <summary>Called every frame from Update: animation, ESC, world taps on cloud veils.</summary>
        void UpdateModals()
        {
            Animate(modal);Animate(closingModal);
            if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame && modal!=null){CloseModal(false);escHandled=true;}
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
            var pi=portrait.gameObject.AddComponent<Image>();pi.sprite=circle;pi.color=ElementColor(p.MainElement);
            portrait.gameObject.AddComponent<Outline>().effectColor=C(DravioUiTokens.AccentAntiqueGold);
            var initial=Label(portrait,56,C(DravioUiTokens.SurfaceParchment),TextAnchor.MiddleCenter,FontStyle.Bold);
            initial.text=p.Name.Substring(0,1).ToUpperInvariant();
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

            // Right page: genetics and lineage.
            Write(right,vi?"Di truyền":"Genetics",22,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-34),new Vector2(0,0));
            Write(right,p.Genes,17,ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-150),new Vector2(0,-40));
            Write(right,vi?"Phả hệ":"Lineage",22,ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-190),new Vector2(0,-156));
            Write(right,p.Lineage,16,ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,0),new Vector2(1,1),new Vector2(0,0),new Vector2(0,-196));

            // Footer: page arrows, go to the dragon, full roster page (rename, move, observe).
            var prev=Pill(panel,"‹",C(DravioUiTokens.BorderWoodDark),C(DravioUiTokens.SurfaceParchment),()=>OpenPassport(PassportPolicy.Step(uids,passportUid,-1)));
            Pin((RectTransform)prev.transform,new Vector2(0,0),new Vector2(24,16),new Vector2(56,Touch));
            var next=Pill(panel,"›",C(DravioUiTokens.BorderWoodDark),C(DravioUiTokens.SurfaceParchment),()=>OpenPassport(PassportPolicy.Step(uids,passportUid,1)));
            Pin((RectTransform)next.transform,new Vector2(1,0),new Vector2(-24,16),new Vector2(56,Touch));
            var go=Pill(panel,vi?"Đến vị trí rồng":"Go to dragon",C(DravioUiTokens.ActionTealPrimary),C(DravioUiTokens.SurfaceParchment),()=>GoToDragon(passportUid));
            Pin((RectTransform)go.transform,new Vector2(.5f,0),new Vector2(-130,16),new Vector2(240,Touch));
            var more=Pill(panel,vi?"Hồ sơ đầy đủ":"Full record",C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>{CloseModal(true);Open(HudPage.Dragons);});
            Pin((RectTransform)more.transform,new Vector2(.5f,0),new Vector2(130,16),new Vector2(220,Touch));
            if(uids.Count<2){prev.gameObject.SetActive(false);next.gameObject.SetActive(false);}
        }

        void GoToDragon(string uid)
        {
            CloseModal(false);
            var d=host.Session?.State?.FindDragon(uid);
            if(d==null)return;
            if(d.Location.Kind==LocationKind.Zone)hud.Camera3D?.TryFocus(DioramaPresentationConfig.AnchorForZone(d.Location.ZoneId));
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
