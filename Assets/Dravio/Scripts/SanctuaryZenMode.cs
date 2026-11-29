using System.Collections.Generic;
using System.Linq;
using Dravio.Audio;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Cozy extras 4 (Docs/DRAVIO_COZY_EXTRAS_SPEC.md): zen mode and the Pomodoro focus timer. Hides the HUD (one faded
    /// "Leave zen" button top-right and an optional timer widget stay), lets the camera drift very slowly or follow a
    /// dragon, keeps the music and ambience playing. A finished 25-minute session (Domain <see cref="FocusRules"/>) rings
    /// a soft bell and gives a +30 food basket; leaving early cancels the session at no cost. Hotkey Z.
    /// </summary>
    public sealed class SanctuaryZenMode : MonoBehaviour
    {
        CozyModeKit kit;
        RectTransform corner,widget;
        Text timerText,followText,widgetToggleText;
        Button timerButton;
        bool widgetOn=true;
        float seconds;
        string followUid;
        long breakEndsAtMs;
        AudioSource bell;
        float nextTick;

        public bool On=>kit!=null && kit.Session.Mode==CozyViewMode.Zen;
        static long NowMs=>System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public void Init(CozyModeKit k){kit=k;Build();}

        void Build()
        {
            var ink=CozyModeKit.C(DravioUiTokens.TextInkPrimary);
            var parchment=CozyModeKit.C(DravioUiTokens.SurfaceParchment);
            corner=CozyModeKit.Node("Zen corner",kit.Root);
            CozyModeKit.Pin(corner,new Vector2(1,1),new Vector2(-16,-16),new Vector2(560,64));
            var row=kit.Row("Row",corner,8);CozyModeKit.Stretch(row);row.GetComponent<HorizontalLayoutGroup>().childAlignment=TextAnchor.MiddleRight;
            var group=corner.gameObject.AddComponent<CanvasGroup>();group.alpha=.55f;
            var wood=CozyModeKit.C(DravioUiTokens.BorderWoodDark,.9f);
            kit.Pill(row,"Follow",wood,parchment,NextFollow,out followText,190);
            kit.Pill(row,"Timer toggle",wood,parchment,()=>{widgetOn=!widgetOn;Refresh();},out widgetToggleText,150);
            kit.Pill(row,"Leave zen",CozyModeKit.C(DravioUiTokens.BorderWoodLight,.9f),ink,Exit,out var leave,170);
            leave.text=(kit.Vietnamese?"Thoát Zen":"Leave zen");
            corner.gameObject.SetActive(false);

            widget=kit.Panel("Pomodoro",kit.Root,CozyModeKit.C(DravioUiTokens.SurfaceParchment,.78f));
            CozyModeKit.Pin(widget,new Vector2(1,1),new Vector2(-16,-90),new Vector2(320,64));
            timerButton=widget.gameObject.AddComponent<Button>();timerButton.onClick.AddListener(TimerTap);
            timerText=kit.Label(widget,18,ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            widget.gameObject.SetActive(false);

            var go=new GameObject("Zen bell"){hideFlags=HideFlags.DontSave};
            go.transform.SetParent(transform,false);
            bell=go.AddComponent<AudioSource>();bell.playOnAwake=false;bell.spatialBlend=0f;bell.volume=.5f;bell.clip=BellClip();
            bell.outputAudioMixerGroup=DravioAudioMixerBridge.GroupOf(AudioBus.SfxUi);
        }

        public void Toggle(){if(On)Exit();else Enter();}

        public void Enter()
        {
            if(kit.Session.Active)return;
            seconds=0f;followUid=null;
            if(!kit.EnterView(CozyViewMode.Zen,Pose))return;
            corner.gameObject.SetActive(true);
            Refresh();
        }

        /// <summary>Leaving early cancels the focus session with no penalty; a finished one is claimed first.</summary>
        public void Exit()
        {
            if(!On)return;
            var s=kit.State;
            if(s!=null && FocusRules.IsRunning(s))
            {
                if(FocusRules.CheckClaim(s,NowMs)==null)Claim();
                else kit.Send(id=>new CancelFocusSessionCommand(id));
            }
            corner.gameObject.SetActive(false);widget.gameObject.SetActive(false);
            kit.ExitView();
        }

        void OnDisable(){if(On)Exit();}

        DioramaCameraPose Pose(DioramaCameraPose rigPose,float dt)
        {
            seconds+=dt;
            if(followUid!=null && kit.Living!=null && kit.Living.TryGetDragonTransform(followUid,out var t) && t!=null)
            {
                var p=t.position;
                return ZenModePolicy.Follow(rigPose,new DioramaPoint(p.x,p.y+.8f,p.z),seconds);
            }
            return ZenModePolicy.Drift(rigPose,seconds);
        }

        void Update()
        {
            if(!On || Time.unscaledTime<nextTick)return;
            nextTick=Time.unscaledTime+.25f;
            var s=kit.State;
            // Bell and basket as soon as the 25 minutes are up (the widget also offers the claim).
            if(s!=null && FocusRules.IsRunning(s) && FocusRules.CheckClaim(s,NowMs)==null)Claim();
            Refresh();
        }

        void TimerTap()
        {
            var s=kit.State;
            if(s==null)return;
            if(!FocusRules.IsRunning(s))
            {
                breakEndsAtMs=0;
                var err=kit.Send(id=>new StartFocusSessionCommand(id));
                if(err==null)kit.Toast("Bắt đầu 25 phút tập trung · thoát lúc nào cũng được","25 minutes of focus · leave any time");
            }
            else if(FocusRules.CheckClaim(s,NowMs)==null)Claim();
            else kit.Toast("Cứ thong thả nhé, rồng đang ngủ trưa","Take your time, the dragons are napping");
            Refresh();
        }

        void Claim()
        {
            long before=FoodRules.FoodOf(kit.State);
            var err=kit.Send(id=>new ClaimFocusSessionCommand(id));
            if(err!=null)return;
            if(bell!=null && bell.clip!=null)bell.Play();
            breakEndsAtMs=NowMs+FocusRules.BreakMs;
            bool gotFood=FoodRules.FoodOf(kit.State)>before;
            kit.Toast(gotFood?"Hoàn thành phiên! Giỏ quà +30 thức ăn · nghỉ 5 phút":"Hoàn thành phiên! Nghỉ 5 phút nhé",
                gotFood?"Session done! Basket +30 food · 5-minute break":"Session done! Take a 5-minute break",4f);
        }

        void NextFollow()
        {
            var uids=kit.Living!=null?kit.Living.ResidentUids.OrderBy(u=>u,System.StringComparer.Ordinal).ToList():new List<string>();
            if(uids.Count==0){followUid=null;Refresh();return;}
            int i=followUid==null?-1:uids.IndexOf(followUid);
            followUid=i+1<uids.Count?uids[i+1]:null; // after the last dragon: back to the slow drift
            Refresh();
        }

        void Refresh()
        {
            if(!On)return;
            bool vi=kit.Vietnamese;
            var s=kit.State;
            string name=null;
            if(followUid!=null && s!=null){var d=s.FindDragon(followUid);name=d!=null?PassportPolicy.NameOf(d):null;}
            followText.text=name!=null?(vi?"Theo: ":"Follow: ")+name:(vi?"Trôi chậm":"Slow drift");
            widgetToggleText.text=(vi?"Đồng hồ: ":"Timer: ")+(widgetOn?(vi?"Bật":"On"):(vi?"Tắt":"Off"));
            widget.gameObject.SetActive(widgetOn);
            if(!widgetOn || s==null)return;
            long now=NowMs;
            bool running=FocusRules.IsRunning(s);
            long remaining=FocusRules.RemainingMs(s,now);
            var phase=ZenModePolicy.PhaseOf(running,remaining,breakEndsAtMs,now);
            timerText.text=ZenModePolicy.Widget(phase,remaining,breakEndsAtMs-now,FocusRules.RewardsLeftToday(s,now),vi);
        }

        /// <summary>A short soft bell (two sine partials with a slow decay), made once at start.</summary>
        static AudioClip BellClip()
        {
            const int rate=44100;const float length=2.2f;
            int n=(int)(rate*length);
            var data=new float[n];
            for(int i=0;i<n;i++)
            {
                float t=i/(float)rate;
                float env=Mathf.Exp(-t*2.4f)*Mathf.Min(1f,t*80f);
                data[i]=env*(.55f*Mathf.Sin(2*Mathf.PI*880f*t)+.3f*Mathf.Sin(2*Mathf.PI*1320f*t)+.15f*Mathf.Sin(2*Mathf.PI*2217f*t))*.6f;
            }
            var clip=AudioClip.Create("Zen bell",n,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
    }
}
