using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.LivingWorld;
using Dravio.Platform.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Cozy extras (Docs/DRAVIO_COZY_EXTRAS_SPEC.md): shared plumbing of the photo mode, the zen mode and the island
    /// decoration tray. Owns a separate overlay canvas (so the gameplay HUD can be hidden whole), the single
    /// <see cref="CozyViewSession"/>, the snapshot / restore of camera, weather, light and HUD, the toast, and the hotkeys
    /// (C photo, Z zen; P stays Pet). Added by <see cref="CornerHud"/>. Presentation only: commands go through GameSession.
    /// </summary>
    public sealed class CozyModeKit : MonoBehaviour
    {
        public DravioSessionHost Host{get;private set;}
        public FantasyPreviewUI Ui{get;private set;}
        public IslandHud Hud{get;private set;}
        public LivingSanctuaryPresentation Living{get;private set;}
        public IslandCamera Camera3D=>Hud!=null?Hud.Camera3D:null;
        public SanctuaryWeatherController Weather{get;private set;}
        public Font Font{get;private set;}
        public Sprite Rounded{get;private set;}
        public Sprite Circle{get;private set;}
        public RectTransform Root{get;private set;}
        public readonly CozyViewSession Session=new CozyViewSession();
        public bool Vietnamese=>Ui==null || Ui.Vietnamese;

        public SanctuaryPhotoMode Photo{get;private set;}
        public SanctuaryZenMode Zen{get;private set;}
        public IslandDecorationController Decorate{get;private set;}

        Canvas canvas;
        readonly List<Canvas> hidden=new List<Canvas>();
        RectTransform toast;Text toastText;float toastUntil;

        public static Color C(DravioPalette.Rgb c,float a=1f)=>new Color(c.R/255f,c.G/255f,c.B/255f,a);

        public void Init(DravioSessionHost host,FantasyPreviewUI ui,IslandHud hud,LivingSanctuaryPresentation living)
        {
            Host=host;Ui=ui;Hud=hud;Living=living;
            Font=hud.HudFont;Rounded=hud.RoundedSprite;Circle=hud.CircleSprite;
            var weathers=Object.FindObjectsByType<SanctuaryWeatherController>(FindObjectsInactive.Exclude);
            Weather=weathers.Length>0?weathers[0]:null;

            var go=new GameObject("Cozy modes",typeof(RectTransform));
            canvas=go.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=480;
            var scaler=go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=1f;
            go.AddComponent<GraphicRaycaster>();
            Root=(RectTransform)go.transform;
            var safe=Node("Safe area",Root);Stretch(safe);
            Root=safe;
            ApplySafeArea();

            toast=Panel("Cozy toast",Root,C(DravioUiTokens.SurfaceParchment,.97f));
            Pin(toast,new Vector2(.5f,1),new Vector2(0,-96),new Vector2(620,58));
            toastText=Label(toast,18,C(DravioUiTokens.TextInkPrimary),TextAnchor.MiddleCenter,FontStyle.Bold);
            toast.gameObject.SetActive(false);

            Photo=gameObject.AddComponent<SanctuaryPhotoMode>();Photo.Init(this);
            Zen=gameObject.AddComponent<SanctuaryZenMode>();Zen.Init(this);
            Decorate=gameObject.AddComponent<IslandDecorationController>();Decorate.Init(this);
            gameObject.AddComponent<RadiantDragonVisuals>().Init(this);
        }

        Rect lastSafe;
        void ApplySafeArea()
        {
            var sa=Screen.safeArea;lastSafe=sa;
            float w=Mathf.Max(1,Screen.width),h=Mathf.Max(1,Screen.height);
            Root.anchorMin=new Vector2(sa.xMin/w,sa.yMin/h);Root.anchorMax=new Vector2(sa.xMax/w,sa.yMax/h);
            Root.offsetMin=Root.offsetMax=Vector2.zero;
        }

        void OnDestroy()
        {
            if(Session.Active)ExitView();
            if(canvas!=null)Destroy(canvas.gameObject);
        }

        void Update()
        {
            if(Root==null)return;
            if(Screen.safeArea!=lastSafe)ApplySafeArea();
            if(toast.gameObject.activeSelf && Time.unscaledTime>toastUntil)toast.gameObject.SetActive(false);
            var keys=Keyboard.current;
            if(keys==null || Typing() || DravioTitleScreen.Open)return;
            if(keys.cKey.wasPressedThisFrame){if(Session.Mode==CozyViewMode.Photo)Photo.Exit();else if(!Session.Active)Photo.Enter();}
            else if(keys.zKey.wasPressedThisFrame){if(Session.Mode==CozyViewMode.Zen)Zen.Exit();else if(!Session.Active)Zen.Enter();}
            else if(keys.escapeKey.wasPressedThisFrame)
            {
                if(Session.Mode==CozyViewMode.Photo){Photo.Exit();MobileBack.Consume();}
                else if(Session.Mode==CozyViewMode.Zen){Zen.Exit();MobileBack.Consume();}
                else if(Decorate.On){Decorate.Toggle();MobileBack.Consume();}
            }
        }

        static bool Typing()
        {
            var sel=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            var field=sel!=null?sel.GetComponent<InputField>():null;
            return field!=null && field.isFocused;
        }

        /// <summary>True while the photo or zen mode is open, or the decoration tray is out.</summary>
        public bool Busy=>Session.Active || (Decorate!=null && Decorate.On);

        // ---------------- enter / exit a view mode ----------------

        /// <summary>Takes the snapshot, hides every other canvas and the IMGUI labels, and hands the camera to <paramref name="pose"/>.</summary>
        public bool EnterView(CozyViewMode mode,System.Func<DioramaCameraPose,float,DioramaCameraPose> pose)
        {
            var cam=Camera3D;
            if(cam==null || !cam.InDiorama){Toast("Chế độ này cần thế giới 3D (Dravio > Open Game)","This mode needs the 3D world (Dravio > Open Game)");return false;}
            if(Decorate.On)Decorate.Toggle();
            var snap=new CozyViewSnapshot(cam.RigLimits,cam.RigPose,Weather!=null?(int)Weather.Current:-1,Weather!=null?(int)Weather.lightingMode:-1,
                true,!CozyOverlay.Hidden,SanctuaryVisualStage.Effective);
            if(!Session.Enter(mode,snap))return false;
            if(!Ui.Collapsed)Ui.SetCollapsed(true);
            hidden.Clear();
            foreach(var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                if(c!=canvas && c.isRootCanvas && c.enabled){c.enabled=false;hidden.Add(c);}
            CozyOverlay.Hidden=true;
            cam.PoseOverride=pose;
            return true;
        }

        /// <summary>Gives everything back from the snapshot: camera (the rig was never written), weather, light, HUD, labels.</summary>
        public void ExitView()
        {
            if(!Session.Exit(out var snap))return;
            var cam=Camera3D;
            if(cam!=null)cam.PoseOverride=null;
            if(Weather!=null && snap.Weather>=0)
            {
                Weather.lightingMode=(SanctuaryLightingMode)snap.Lighting;
                if((int)Weather.Current!=snap.Weather)Weather.Force((WeatherState)snap.Weather);
            }
            foreach(var c in hidden)if(c!=null)c.enabled=true;
            hidden.Clear();
            CozyOverlay.Hidden=!snap.LabelsVisible;
        }

        // ---------------- commands, toast ----------------

        public GameState State=>Host!=null && Host.Session!=null?Host.Session.State:null;

        public DomainError Send(System.Func<string,GameCommand> build)
        {
            var session=Host!=null?Host.Session:null;
            if(session==null)return new DomainError(DomainErrorCode.InvalidCommand);
            return session.Send(build);
        }

        public void Toast(string vi,string en,float seconds=2.6f)
        {
            if(toast==null)return;
            toastText.text=Vietnamese?vi:en;
            toast.gameObject.SetActive(true);toast.SetAsLastSibling();
            toastUntil=Time.unscaledTime+seconds;
        }

        /// <summary>Hides the toast at once (photo mode keeps it out of the saved picture).</summary>
        public void HideToast(){if(toast!=null)toast.gameObject.SetActive(false);}

        // ---------------- widgets (same look as CornerHud) ----------------

        public static RectTransform Node(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform));
            go.transform.SetParent(parent,false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}

        public static void Pin(RectTransform r,Vector2 corner,Vector2 offset,Vector2 size)
        {
            r.anchorMin=r.anchorMax=r.pivot=corner;r.anchoredPosition=offset;r.sizeDelta=size;
        }

        public RectTransform Panel(string name,Transform parent,Color fill)
        {
            var r=Node(name,parent);
            var img=r.gameObject.AddComponent<Image>();img.sprite=Rounded;img.type=Image.Type.Sliced;img.color=fill;
            var o=r.gameObject.AddComponent<Outline>();o.effectColor=C(DravioUiTokens.BorderWoodDark,.8f);o.effectDistance=new Vector2(2,-2);
            return r;
        }

        public Text Label(Transform parent,int size,Color color,TextAnchor align,FontStyle style)
        {
            var r=Node("Text",parent);Stretch(r);r.offsetMin=new Vector2(6,2);r.offsetMax=new Vector2(-6,-2);
            var t=r.gameObject.AddComponent<Text>();
            t.font=Font;t.fontSize=size;t.color=color;t.alignment=align;t.fontStyle=style;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=10;t.resizeTextMaxSize=size;
            return t;
        }

        /// <summary>A rounded pill button with a label; <paramref name="width"/> 0 lets a layout group size it.</summary>
        public Button Pill(Transform parent,string name,Color fill,Color ink,UnityEngine.Events.UnityAction run,out Text label,float width=0f,float height=DravioUiTokens.MinTouch)
        {
            var r=Node(name,parent);
            var img=r.gameObject.AddComponent<Image>();img.sprite=Rounded;img.type=Image.Type.Sliced;img.color=fill;
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=img;b.onClick.AddListener(run);
            var colors=b.colors;colors.highlightedColor=new Color(1,1,1,.92f);colors.pressedColor=new Color(.85f,.85f,.85f);b.colors=colors;
            r.gameObject.AddComponent<Dravio.UI.DravioPressFeedback>();
            var le=r.gameObject.AddComponent<LayoutElement>();le.minHeight=le.preferredHeight=height;
            if(width>0f){le.minWidth=le.preferredWidth=width;r.sizeDelta=new Vector2(width,height);}
            label=Label(r,16,ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            return b;
        }

        public RectTransform Row(string name,Transform parent,float spacing=8f)
        {
            var r=Node(name,parent);
            var row=r.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing=spacing;row.padding=new RectOffset(10,10,8,8);row.childAlignment=TextAnchor.MiddleCenter;
            row.childControlWidth=row.childControlHeight=true;row.childForceExpandWidth=false;row.childForceExpandHeight=false;
            return r;
        }

        public Slider MakeSlider(Transform parent,string name,float min,float max,float value,UnityEngine.Events.UnityAction<float> changed,float width=180f)
        {
            var r=Node(name,parent);
            var le=r.gameObject.AddComponent<LayoutElement>();le.minWidth=le.preferredWidth=width;le.minHeight=le.preferredHeight=32;
            var bg=Node("Track",r);Stretch(bg);bg.offsetMin=new Vector2(0,12);bg.offsetMax=new Vector2(0,-12);
            var bgi=bg.gameObject.AddComponent<Image>();bgi.sprite=Rounded;bgi.type=Image.Type.Sliced;bgi.color=C(DravioUiTokens.BorderWoodLight);
            var area=Node("Fill area",r);Stretch(area);area.offsetMin=new Vector2(4,12);area.offsetMax=new Vector2(-4,-12);
            var fill=Node("Fill",area);Stretch(fill);
            var fi=fill.gameObject.AddComponent<Image>();fi.sprite=Rounded;fi.type=Image.Type.Sliced;fi.color=C(DravioUiTokens.ActionTealPrimary);
            var handleArea=Node("Handle area",r);Stretch(handleArea);handleArea.offsetMin=new Vector2(10,0);handleArea.offsetMax=new Vector2(-10,0);
            var handle=Node("Handle",handleArea);handle.sizeDelta=new Vector2(26,26);
            var hi=handle.gameObject.AddComponent<Image>();hi.sprite=Circle;hi.color=C(DravioUiTokens.AccentAntiqueGold);
            var s=r.gameObject.AddComponent<Slider>();
            s.fillRect=fill;s.handleRect=handle;s.targetGraphic=hi;s.direction=UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue=min;s.maxValue=max;s.value=value;s.onValueChanged.AddListener(changed);
            return s;
        }

        /// <summary>True when the pointer is over this canvas' buttons (camera drags and placement taps ignore it).</summary>
        public static bool PointerOverUi(Vector2 screen)
        {
            if(EventSystem.current==null)return false;
            var data=new PointerEventData(EventSystem.current){position=screen};
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(data,hits);
            return hits.Count>0;
        }

        /// <summary>Pointer state shared by the modes: one finger or the mouse.</summary>
        public static bool Pointer(out Vector2 position,out bool down,out float scroll)
        {
            scroll=0f;
            var touch=Touchscreen.current;
            if(touch!=null)
                foreach(var f in touch.touches)
                    if(f.press.isPressed){position=f.position.ReadValue();down=true;return true;}
            var mouse=Mouse.current;
            if(mouse==null){position=default;down=false;return false;}
            position=mouse.position.ReadValue();down=mouse.leftButton.isPressed;scroll=mouse.scroll.ReadValue().y;
            return true;
        }
    }
}
