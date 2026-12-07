using System.Collections;
using System.IO;
using Dravio.LivingWorld;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Cozy extras 3 (Docs/DRAVIO_COZY_EXTRAS_SPEC.md): photo mode with a postcard frame. Hides the whole HUD and the
    /// labels over the dragons, shows one faded toolbar at the bottom (gone while the shot is taken), widens the camera
    /// to <see cref="PhotoModePolicy"/> limits (pitch 18–42°, yaw ±25°, FOV 20–36°) with a light depth of field, offers four
    /// temporary moods and saves a PNG at screen resolution with a toast. Exit gives back camera, weather, light and HUD.
    /// Hotkey C (P is Pet). Presentation only; the rig is never written, see <see cref="IslandCamera.PoseOverride"/>.
    /// </summary>
    public sealed class SanctuaryPhotoMode : MonoBehaviour
    {
        CozyModeKit kit;
        RectTransform bar,frame,namePlate;
        CanvasGroup barGroup;
        Text moodText,frameText,fovText,blurText,titleText;
        PhotoModePolicy.View view;
        PhotoMood mood=PhotoMood.WarmSun;
        bool frameOn=true,capturing;
        Volume volume;DepthOfField dof;
        bool hadPost;
        bool pressed,dragging;Vector2 pressAt,last;
        float pinch;

        public bool On=>kit!=null && kit.Session.Mode==CozyViewMode.Photo;

        public void Init(CozyModeKit k){kit=k;Build();}

        void Build()
        {
            var ink=CozyModeKit.C(DravioUiTokens.TextInkPrimary);
            var parchment=CozyModeKit.C(DravioUiTokens.SurfaceParchment);

            // Postcard frame: aged paper border, sanctuary name bottom-left, "Dravio Sanctuary" stamp bottom-right.
            frame=CozyModeKit.Node("Postcard frame",kit.Root);CozyModeKit.Stretch(frame);
            var paper=CozyModeKit.C(DravioUiTokens.SurfaceParchmentAlt,.97f);
            Strip(frame,new Vector2(0,0),new Vector2(1,0),new Vector2(0,0),new Vector2(0,40),paper);
            Strip(frame,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-40),new Vector2(0,0),paper);
            Strip(frame,new Vector2(0,0),new Vector2(0,1),new Vector2(0,0),new Vector2(40,0),paper);
            Strip(frame,new Vector2(1,0),new Vector2(1,1),new Vector2(-40,0),new Vector2(0,0),paper);
            var inner=CozyModeKit.Node("Gold line",frame);CozyModeKit.Stretch(inner);inner.offsetMin=new Vector2(46,46);inner.offsetMax=new Vector2(-46,-46);
            var gold=CozyModeKit.C(DravioUiTokens.AccentAntiqueGold);
            Strip(inner,new Vector2(0,0),new Vector2(1,0),new Vector2(0,0),new Vector2(0,3),gold);
            Strip(inner,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-3),new Vector2(0,0),gold);
            Strip(inner,new Vector2(0,0),new Vector2(0,1),new Vector2(0,0),new Vector2(3,0),gold);
            Strip(inner,new Vector2(1,0),new Vector2(1,1),new Vector2(-3,0),new Vector2(0,0),gold);
            var name=CozyModeKit.Node("Name",frame);CozyModeKit.Pin(name,new Vector2(0,0),new Vector2(60,52),new Vector2(640,60));namePlate=name;
            var plate=name.gameObject.AddComponent<Image>();plate.sprite=kit.Rounded;plate.type=Image.Type.Sliced;plate.color=paper;plate.raycastTarget=false;
            titleText=kit.Label(name,26,ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            // The stamp sits on the paper border's corner, so it does not cover the picture.
            var stamp=CozyModeKit.Node("Stamp",frame);CozyModeKit.Pin(stamp,new Vector2(1,0),new Vector2(-8,6),new Vector2(96,96));
            stamp.localRotation=Quaternion.Euler(0,0,-12);
            var si=stamp.gameObject.AddComponent<Image>();si.sprite=kit.Circle;si.color=CozyModeKit.C(DravioUiTokens.ActionWarmDanger,.16f);si.raycastTarget=false;
            var st=kit.Label(stamp,14,CozyModeKit.C(DravioUiTokens.ActionWarmDanger,.85f),TextAnchor.MiddleCenter,FontStyle.Bold);
            st.text="DRAVIO\nSANCTUARY\n*";
            frame.gameObject.SetActive(false);

            // Faded toolbar along the bottom edge.
            bar=kit.Panel("Photo toolbar",kit.Root,CozyModeKit.C(DravioUiTokens.SurfaceParchment,.82f));
            CozyModeKit.Pin(bar,new Vector2(.5f,0),new Vector2(0,128),new Vector2(1500,76));
            barGroup=bar.gameObject.AddComponent<CanvasGroup>();
            var row=kit.Row("Row",bar);CozyModeKit.Stretch(row);
            var teal=CozyModeKit.C(DravioUiTokens.ActionTealPrimary);var wood=CozyModeKit.C(DravioUiTokens.BorderWoodDark);
            kit.Pill(row,"Mood",wood,parchment,NextMood,out moodText,230);
            kit.Pill(row,"Frame",wood,parchment,()=>{frameOn=!frameOn;Refresh();},out frameText,170);
            var fov=SliderColumn(row,"FOV controls",ink,out fovText);
            kit.MakeSlider(fov,"FOV",PhotoModePolicy.MinFov,PhotoModePolicy.MaxFov,28f,v=>{view.Fov=v;view=PhotoModePolicy.Clamp(view);Refresh();},220);
            var blur=SliderColumn(row,"Blur controls",ink,out blurText);
            kit.MakeSlider(blur,"Blur",0f,PhotoModePolicy.MaxBlur,0f,v=>{view.Blur=v;view=PhotoModePolicy.Clamp(view);Refresh();},220);
            kit.Pill(row,"Shoot",teal,parchment,()=>{if(!capturing)StartCoroutine(Capture());},out var shoot,170);
            shoot.text=(kit.Vietnamese?"Chụp":"Shoot");
            kit.Pill(row,"Exit photo",CozyModeKit.C(DravioUiTokens.BorderWoodLight),ink,Exit,out var exit,130);
            exit.text=kit.Vietnamese?"Thoát":"Exit";
            bar.gameObject.SetActive(false);
        }

        RectTransform SliderColumn(Transform parent,string name,Color ink,out Text label)
        {
            var col=CozyModeKit.Node(name,parent);
            var size=col.gameObject.AddComponent<LayoutElement>();
            size.minWidth=size.preferredWidth=220;size.minHeight=size.preferredHeight=56;
            var stack=col.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.childControlWidth=stack.childControlHeight=true;
            stack.childForceExpandWidth=true;stack.childForceExpandHeight=false;stack.spacing=2;
            var caption=CozyModeKit.Node("Slider caption",col);
            var captionSize=caption.gameObject.AddComponent<LayoutElement>();
            captionSize.minHeight=captionSize.preferredHeight=22;
            label=kit.Label(caption,15,ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            return col;
        }

        static void Strip(RectTransform parent,Vector2 min,Vector2 max,Vector2 offMin,Vector2 offMax,Color c)
        {
            var r=CozyModeKit.Node("Paper",parent);r.anchorMin=min;r.anchorMax=max;r.offsetMin=offMin;r.offsetMax=offMax;
            var i=r.gameObject.AddComponent<Image>();i.color=c;i.raycastTarget=false;
        }

        public void Toggle(){if(On)Exit();else Enter();}

        public void Enter()
        {
            if(kit.Session.Active)return;
            var cam=kit.Camera3D;
            if(cam==null)return;
            view=PhotoModePolicy.From(cam.RigPose);
            pressed=dragging=false;pinch=0f;
            if(!kit.EnterView(CozyViewMode.Photo,Pose))return;
            mood=PhotoMood.WarmSun;
            ApplyMood();
            BuildDof();
            bar.gameObject.SetActive(true);barGroup.alpha=1f;
            var s=kit.State;
            int lv=s!=null?CornerHudPolicy.Level(s):1;
            titleText.text=PhotoModePolicy.PostcardTitle(kit.Vietnamese?"Khu bảo tồn Dravio":"Dravio Sanctuary",kit.Vietnamese)+" · "+(kit.Vietnamese?"Cấp ":"Level ")+lv;
            // The plate hugs its line instead of a fixed 640 px bar that was mostly empty.
            namePlate.sizeDelta=new Vector2(Mathf.Clamp(titleText.preferredWidth+40f,220f,640f),namePlate.sizeDelta.y);
            foreach(var sl in bar.GetComponentsInChildren<Slider>(true))
                if(sl.name=="FOV")sl.SetValueWithoutNotify(view.Fov);else if(sl.name=="Blur")sl.SetValueWithoutNotify(view.Blur);
            Refresh();
            kit.Toast("Kéo để xoay góc · cuộn / chụm để zoom","Drag to turn · scroll / pinch to zoom");
        }

        public void Exit()
        {
            if(!On)return;
            StopAllCoroutines();capturing=false;
            bar.gameObject.SetActive(false);frame.gameObject.SetActive(false);
            DropDof();
            kit.ExitView();
        }

        void OnDisable(){if(On)Exit();}

        DioramaCameraPose Pose(DioramaCameraPose rigPose,float dt)
        {
            ReadInput();
            if(dof!=null)
            {
                volume.weight=view.Blur>.01f?1f:0f;
                float start=PhotoModePolicy.BlurStart(rigPose.Distance,view.Blur);
                dof.gaussianStart.Override(start);dof.gaussianEnd.Override(start+30f);
            }
            return PhotoModePolicy.Apply(rigPose,view);
        }

        void ReadInput()
        {
            if(capturing)return;
            var touch=UnityEngine.InputSystem.Touchscreen.current;
            if(touch!=null)
            {
                int n=0;Vector2 a=default,b=default;
                foreach(var f in touch.touches)if(f.press.isPressed){if(n==0)a=f.position.ReadValue();else if(n==1)b=f.position.ReadValue();n++;}
                if(n>=2)
                {
                    float d=Vector2.Distance(a,b);
                    if(pinch>8f && d>8f){view.Fov*=Mathf.Clamp(pinch/d,.9f,1.1f);view=PhotoModePolicy.Clamp(view);Refresh();}
                    pinch=d;pressed=dragging=false;return;
                }
                pinch=0f;
            }
            if(!CozyModeKit.Pointer(out var p,out bool down,out float scroll))return;
            if(Mathf.Abs(scroll)>.01f && !CozyModeKit.PointerOverUi(p))
            {
                view.Fov-=Mathf.Clamp(IslandViewMath.WheelNotches(scroll),-3f,3f)*1.5f;view=PhotoModePolicy.Clamp(view);Refresh();
            }
            if(!down){pressed=dragging=false;return;}
            if(!pressed){pressed=true;dragging=false;pressAt=last=p;if(CozyModeKit.PointerOverUi(p))pressAt=new Vector2(-9999,-9999);return;}
            if(pressAt.x<-9000)return; // started on the toolbar
            if(!dragging && (p-pressAt).sqrMagnitude>100f)dragging=true;
            if(dragging){var d=p-last;view=PhotoModePolicy.Drag(view,d.x,d.y,Screen.height);}
            last=p;
        }

        void NextMood()
        {
            int i=System.Array.IndexOf(PhotoModePolicy.Moods,mood);
            mood=PhotoModePolicy.Moods[(i+1)%PhotoModePolicy.Moods.Length];
            ApplyMood();Refresh();
        }

        /// <summary>Temporary: the snapshot taken on enter puts the real weather and light back on exit.</summary>
        void ApplyMood()
        {
            var w=kit.Weather;
            if(w==null)return;
            switch(mood)
            {
                case PhotoMood.WarmSun: w.lightingMode=SanctuaryLightingMode.FixedDay;w.Force(WeatherState.SunnyMeadow);break;
                case PhotoMood.PetalBreeze: w.lightingMode=SanctuaryLightingMode.FixedDay;w.Force(WeatherState.PetalBreeze);break;
                case PhotoMood.DrizzleRainbow: w.lightingMode=SanctuaryLightingMode.FixedDay;w.Force(WeatherState.CozySunshower);break;
                default: w.lightingMode=SanctuaryLightingMode.SoftDusk;w.Force(WeatherState.SunnyMeadow);break;
            }
        }

        void Refresh()
        {
            bool vi=kit.Vietnamese;
            moodText.text=PhotoModePolicy.MoodName(mood,vi);
            frameText.text=(vi?"Khung: ":"Frame: ")+(frameOn?(vi?"Bật":"On"):(vi?"Tắt":"Off"));
            fovText.text=(vi?"Góc nhìn ":"FOV ")+Mathf.RoundToInt(view.Fov)+"°";
            blurText.text=(vi?"Mờ nền ":"Blur ")+Mathf.RoundToInt(view.Blur*100)+"%";
            frame.gameObject.SetActive(On && frameOn);
        }

        void BuildDof()
        {
            var cam=Camera.main;
            if(cam!=null){var data=cam.GetUniversalAdditionalCameraData();hadPost=data.renderPostProcessing;data.renderPostProcessing=true;}
            var go=new GameObject("Photo depth of field"){hideFlags=HideFlags.DontSave};
            volume=go.AddComponent<Volume>();volume.isGlobal=true;volume.priority=200f;volume.weight=0f;
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            dof=profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianMaxRadius.Override(1.2f);
            dof.highQualitySampling.Override(true);
            volume.sharedProfile=profile;
        }

        void DropDof()
        {
            if(volume!=null){var profile=volume.sharedProfile;Destroy(volume.gameObject);if(profile!=null)Destroy(profile);}
            volume=null;dof=null;
            var cam=Camera.main;
            if(cam!=null)cam.GetUniversalAdditionalCameraData().renderPostProcessing=hadPost;
        }

        IEnumerator Capture()
        {
            capturing=true;
            barGroup.alpha=0f;
            kit.HideToast(); // the "drag to turn" hint must not end up in the postcard
            yield return new WaitForEndOfFrame();
            var tex=ScreenCapture.CaptureScreenshotAsTexture();
            byte[] png=tex!=null?tex.EncodeToPNG():null;
            if(tex!=null)Destroy(tex);
            barGroup.alpha=1f;
            capturing=false;
            if(png==null){kit.Toast("Chưa chụp được ảnh","Could not take the photo");yield break;}
            string path=null;
            try
            {
                string dir=PhotoFolder();
                Directory.CreateDirectory(dir);
                path=Path.Combine(dir,PhotoModePolicy.FileName(System.DateTime.Now));
                File.WriteAllBytes(path,png);
            }
            catch(System.Exception e){Debug.LogWarning("Dravio photo: "+e.Message);path=null;}
            if(path==null)kit.Toast("Không lưu được ảnh","Could not save the photo");
            else kit.Toast("Đã lưu bưu thiếp: "+path,"Postcard saved: "+path,4f);
        }

        /// <summary>Desktop: Pictures/Dravio. Mobile: the app's Photos folder (a native gallery plugin can move it to the camera roll).</summary>
        static string PhotoFolder()
        {
            if(!Application.isMobilePlatform)
            {
                string pictures=System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures);
                if(!string.IsNullOrEmpty(pictures))return Path.Combine(pictures,"Dravio");
            }
            return Path.Combine(Application.persistentDataPath,"Photos");
        }
    }
}
