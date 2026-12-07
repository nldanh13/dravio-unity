using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Dravio.Character;
using Dravio.Character.Integration;
using Dravio.EnvironmentArt;
using Dravio.Online;
using Dravio.Platform.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>Native, server-only pilot UI over the existing scenery. Never creates a local GameSession.
    /// Presentation frames are disposable; every gameplay command goes through SeoulSession.</summary>
    [DisallowMultipleComponent]
    public sealed class OnlineSanctuaryPilot : MonoBehaviour
    {
        public DragonVisualManager visuals;
        public SanctuaryLocationData locations;
        [HideInInspector] public string sourceFingerprint;
        IslandCamera island;
        RectTransform corner;
        Text walletLabel;
        bool drawerOpen;
        enum DrawerPage { Origin, Dragons, Eggs, Breed, Settings }
        DrawerPage page=DrawerPage.Dragons;
        RectTransform quickCare;
        Text quickName,quickFeedText,quickPetText,toastText;
        Button quickFeed,quickPet,collectCorner;
        float toastUntil;
        string lastFeedback="";
        readonly List<Action> timerRefresh=new List<Action>();
        bool visualStageOwned;
        int oldFps,oldVSync,appliedFps=int.MinValue,preferredFps=30;
        bool ownsFrameLimit,entryCameraSuppressed,opaqueTitle;
        Camera renderCamera;
        int savedMask;
        CameraClearFlags savedClear;
        Color savedBackground;
        float nextHudAt;
        string shownStatus="";
        bool forceHud=true;
        DravioQualityController graphicsQuality;
        SeoulSession session;
        OnlineDragonPresentation worldPresentation;
        RectTransform selectedMarker;
        Text selectedMarkerText;
        Canvas canvas;
        RectTransform safe,content,panel,frontVeil;
        Text title;
        bool admitted,lastCanProbe,lastCanSignIn,lastCanEnter,lastCanTakeover,bootStarted;
        float splashUntil;
        string loginEmail="";
        Font font;
        Sprite rounded,circle;
        RectTransform brand,modalShade;
        Text growthLabel;
        Image growthFill;
        Text status;
        ScrollRect scroll;
        ServerWorld displayed;
        OnlinePhase lastPhase=(OnlinePhase)(-1);
        bool lastBusy,lastCanAct,paused,dirty=true;
        string confirmation;
        Rect lastSafe;
        string selected,partner,visualWarning="";
        static Color C(DravioPalette.Rgb c,float alpha=1f)=>new Color(c.R/255f,c.G/255f,c.B/255f,alpha);
        static Color Dark=>C(DravioUiTokens.SurfaceParchment,.98f);
        static Color Cream=>C(DravioUiTokens.TextInkPrimary);
        static Color Gold=>C(DravioUiTokens.BorderWoodDark);
        static Color Green=>new Color(.11f,.38f,.36f,1f);
        static string G(long v)=>(v/1000000m).ToString("N2",CultureInfo.GetCultureInfo("vi-VN"))+" G";
        static string DragonName(ServerDragon d)=>d.Nickname??(d.Species=="emberling"?"Hỏa Long Nhí":d.Species=="sprout"?"Mầm Long Nhí":d.Species);
        static string Habitat(string h)=>h==null?"Kho":h=="origin_meadow"?"Đồng cỏ":h=="origin_warm_rocks"?"Đá ấm":"Bờ hồ";
        void Start()
        {
            if(FindAnyObjectByType<DravioSessionHost>(FindObjectsInactive.Include)!=null)
            {
                Debug.LogError("[Dravio Online] Refusing mixed local/online scene.");
                enabled=false;return;
            }
            if(visuals==null||visuals.catalog==null||locations==null)
            {
                Debug.LogError("[Dravio Online] Missing visual catalog or location data.");
                enabled=false;return;
            }
            worldPresentation=new OnlineDragonPresentation(visuals,locations);
            graphicsQuality=GetComponent<DravioQualityController>();
            island=Camera.main!=null?Camera.main.GetComponent<IslandCamera>():null;
            if(island!=null){island.showAnchorButtons=false;island.FrameWholeOrigin=true;island.enabled=false;}
            // Existing generated scenes also get the listener repair without needing a manual component edit.
            var camera=Camera.main;
            if(camera!=null)
            {
                foreach(var l in FindObjectsByType<AudioListener>(FindObjectsInactive.Include))l.enabled=false;
                var listener=camera.GetComponent<AudioListener>();if(listener==null)listener=camera.gameObject.AddComponent<AudioListener>();listener.enabled=true;
            }
            if(!string.IsNullOrEmpty(sourceFingerprint))
            {
                SanctuaryVisualStage.DebugOverride=null;SanctuaryVisualStage.ClearedGates.Clear();
                // Conservative visual-only cap: the server pilot has no realm/build progression.
                SanctuaryVisualStage.Current=SanctuaryStage.Act0B_FirstHome;visualStageOwned=true;
            }
            oldFps=Application.targetFrameRate;oldVSync=QualitySettings.vSyncCount;ownsFrameLimit=true;
            if(!Application.isMobilePlatform)QualitySettings.vSyncCount=0;
            renderCamera=camera;
            ApplyFrameLimit();
            if(Application.isMobilePlatform)
            {
                Screen.autorotateToPortrait=false;Screen.autorotateToPortraitUpsideDown=false;
                Screen.autorotateToLandscapeLeft=true;Screen.autorotateToLandscapeRight=true;Screen.orientation=ScreenOrientation.AutoRotation;
            }
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rounded=IslandHud.MakeSprite(48,14,14);circle=IslandHud.MakeSprite(128,64,0);
            if(FindAnyObjectByType<EventSystem>()==null)
            {
                var e=new GameObject("Online EventSystem",typeof(EventSystem));
                e.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var root=new GameObject("Dravio Online HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);
            canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=800;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            safe=Node("Safe area",root.transform);
            FitSafe();
            // Startup panels occupy the centre; the world HUD is shown only after a verified snapshot.
            frontVeil=Node("Entry backdrop",root.transform);Stretch(frontVeil);frontVeil.SetSiblingIndex(0);
            var veil=frontVeil.gameObject.AddComponent<Image>();veil.color=C(DravioUiTokens.BackdropDim,.80f);
            var art=Resources.Load<Sprite>("TitleScreen/T_Dravio_ScenicBackdrop_16x9");
            if(art!=null)
            {
                opaqueTitle=true;
                var backdrop=Node("Title art",frontVeil);Stretch(backdrop);
                var picture=backdrop.gameObject.AddComponent<Image>();picture.sprite=art;picture.color=Color.white;picture.raycastTarget=false;
                var fit=backdrop.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fit.aspectRatio=art.rect.width/art.rect.height;
                var shade=Node("Title shade",frontVeil);Stretch(shade);shade.gameObject.AddComponent<Image>().color=C(DravioUiTokens.BackdropDim,.35f);
            }
            brand=Node("Original title brand",safe);Stretch(brand);DravioTitleScreen.BuildBrandHeader(brand,font,true);
            BuildCorners();
            modalShade=Node("Modal backdrop",safe);Stretch(modalShade);
            var shadeImage=modalShade.gameObject.AddComponent<Image>();shadeImage.color=C(DravioUiTokens.BackdropDim,DravioUiTokens.BackdropAlpha);
            var dismiss=modalShade.gameObject.AddComponent<Button>();dismiss.targetGraphic=shadeImage;dismiss.onClick.AddListener(()=>{drawerOpen=false;dirty=true;});
            panel=Node("Online panel",safe);
            LayoutPanel(false);
            SanctuaryHudSkin.ReadableCard(panel.gameObject.AddComponent<Image>(),rounded,Dark,true);
            var layout=panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding=new RectOffset(26,26,24,24);layout.spacing=10;layout.childForceExpandHeight=false;layout.childForceExpandWidth=true;
            title=Label(panel,"DRAVIO",34,50,Gold);title.alignment=TextAnchor.MiddleCenter;
            status=Label(panel,"",20,60,Cream);
            var area=Node("Actions scroll",panel);var flex=area.gameObject.AddComponent<LayoutElement>();flex.flexibleHeight=1;flex.minHeight=80;
            scroll=area.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            var viewport=Node("Viewport",area);Stretch(viewport);viewport.gameObject.AddComponent<Image>().color=new Color(1,1,1,.015f);viewport.gameObject.AddComponent<RectMask2D>();
            content=Node("Content",viewport);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=Vector2.zero;
            var group=content.gameObject.AddComponent<VerticalLayoutGroup>();group.spacing=10;group.childForceExpandHeight=false;group.childForceExpandWidth=true;
            var fitter=content.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport=viewport;scroll.content=content;
            splashUntil=Time.realtimeSinceStartup+.7f;
            Rebuild();
        }
        void LayoutPanel(bool world)
        {
            SetEntryRendering(!world);
            ApplyFrameLimit();
            if(frontVeil!=null)frontVeil.gameObject.SetActive(!world);
            if(corner!=null)corner.gameObject.SetActive(world);
            if(brand!=null)brand.gameObject.SetActive(!world);
            if(modalShade!=null)modalShade.gameObject.SetActive(world&&drawerOpen);
            panel.gameObject.SetActive(!world||drawerOpen);
            // Original title logo above the login card, centered modals instead of a tall side panel.
            panel.anchorMin=world?new Vector2(.25f,.12f):new Vector2(.32f,.07f);
            panel.anchorMax=world?new Vector2(.75f,.88f):new Vector2(.68f,.66f);
            panel.offsetMin=new Vector2(4,8);panel.offsetMax=new Vector2(-8,-8);
            if(title!=null)title.text=world?"Khu bảo tồn · S01":"Kết nối thế giới";
        }
        void ApplyFrameLimit()
        {
            if(!ownsFrameLimit)return;
            int fps=OnlinePerformancePolicy.TargetFps(admitted,Application.isFocused&&!paused,Application.isMobilePlatform,preferredFps);
            if(appliedFps==fps)return;
            Application.targetFrameRate=fps;appliedFps=fps;
        }
        void SetEntryRendering(bool entry)
        {
            if(renderCamera==null)return;
            // Preserve the camera and AudioListener. No 3D draw from this camera behind the title art.
            if(entry&&opaqueTitle&&!entryCameraSuppressed)
            {
                savedMask=renderCamera.cullingMask;savedClear=renderCamera.clearFlags;savedBackground=renderCamera.backgroundColor;
                renderCamera.cullingMask=0;renderCamera.clearFlags=CameraClearFlags.SolidColor;
                renderCamera.backgroundColor=C(DravioUiTokens.BackdropDim);entryCameraSuppressed=true;
            }
            else if((!entry||!opaqueTitle)&&entryCameraSuppressed)
            {
                renderCamera.cullingMask=savedMask;renderCamera.clearFlags=savedClear;renderCamera.backgroundColor=savedBackground;
                entryCameraSuppressed=false;
            }
        }
        void BuildCorners()
        {
            corner=Node("Online corner HUD",safe);Stretch(corner);
            var left=Node("Sanctuary",corner);
            DravioSettingsPanel.Pin(left,new Vector2(0,1),new Vector2(16,-16),new Vector2(300,76));
            SanctuaryHudSkin.ReadableCard(left.gameObject.AddComponent<Image>(),rounded,Dark,false);
            var badge=Node("World badge",left);DravioSettingsPanel.Pin(badge,new Vector2(0,.5f),new Vector2(8,0),new Vector2(64,64));
            SanctuaryHudSkin.Disc(badge.gameObject.AddComponent<Image>(),circle,Gold);
            var badgeText=Label(badge,"S01",18,44,Color.white);Stretch(badgeText.rectTransform);badgeText.alignment=TextAnchor.MiddleCenter;badgeText.fontStyle=FontStyle.Bold;
            var label=Label(left,"Khu Khởi Nguyên",20,44,Gold);Stretch(label.rectTransform);label.rectTransform.offsetMin=new Vector2(80,0);label.fontStyle=FontStyle.Bold;
            var right=Node("Resources",corner);
            DravioSettingsPanel.Pin(right,Vector2.one,new Vector2(-16,-16),new Vector2(490,76));
            SanctuaryHudSkin.ReadableCard(right.gameObject.AddComponent<Image>(),rounded,Dark,true);
            walletLabel=Label(right,"",22,54,Cream);Stretch(walletLabel.rectTransform);walletLabel.rectTransform.offsetMax=new Vector2(-72,0);walletLabel.alignment=TextAnchor.MiddleCenter;walletLabel.fontStyle=FontStyle.Bold;
            // Same wood discs / V18 icons as CornerHud. Unimplemented actions are not counterfeit gameplay.
            var settings=DiscButton(right,"Cài đặt","settings",()=>OpenPage(DrawerPage.Settings),out _);
            DravioSettingsPanel.Pin((RectTransform)settings.transform,new Vector2(1,.5f),new Vector2(-8,0),new Vector2(56,56));
            CornerButton("Đồng cỏ",new Vector2(0,0),new Vector2(16,16),new Vector2(0,0),()=>island?.TryFocus(DioramaAnchor.Meadow));
            collectCorner=CornerButton("Thu vàng",new Vector2(0,0),new Vector2(190,16),new Vector2(0,0),()=>session?.Collect());
            Dock("Kho rồng","inventory",DrawerPage.Dragons,0);
            Dock("Ấp trứng","eggs",DrawerPage.Eggs,1);
            Dock("Lai tạo","bond",DrawerPage.Breed,2);
            Dock("Xây dựng","build",DrawerPage.Origin,3,false);
            Dock("Cửa hàng","gold",DrawerPage.Origin,4,false);
            Dock("Ký sự","quests",DrawerPage.Origin,5);
            quickCare=Node("Quick care",corner);
            DravioSettingsPanel.Pin(quickCare,new Vector2(.5f,0),new Vector2(0,110),new Vector2(640,112));
            SanctuaryHudSkin.ReadableCard(quickCare.gameObject.AddComponent<Image>(),rounded,Dark,true);
            quickName=Label(quickCare,"",19,38,Gold);
            quickName.rectTransform.anchorMin=new Vector2(0,.57f);quickName.rectTransform.anchorMax=new Vector2(.5f,1);
            quickName.rectTransform.offsetMin=new Vector2(16,0);quickName.rectTransform.offsetMax=new Vector2(-6,0);quickName.fontStyle=FontStyle.Bold;
            growthLabel=Label(quickCare,"",15,26,Cream);
            growthLabel.rectTransform.anchorMin=new Vector2(0,.28f);growthLabel.rectTransform.anchorMax=new Vector2(.5f,.57f);
            growthLabel.rectTransform.offsetMin=new Vector2(16,0);growthLabel.rectTransform.offsetMax=new Vector2(-12,0);
            var track=Node("Growth track",quickCare);track.anchorMin=new Vector2(0,.12f);track.anchorMax=new Vector2(.5f,.25f);track.offsetMin=new Vector2(16,0);track.offsetMax=new Vector2(-12,0);
            var trackImage=track.gameObject.AddComponent<Image>();trackImage.sprite=rounded;trackImage.type=Image.Type.Sliced;trackImage.color=C(DravioUiTokens.SurfaceLocked);
            var fill=Node("Growth",track);Stretch(fill);growthFill=fill.gameObject.AddComponent<Image>();growthFill.color=C(DravioUiTokens.StatusSuccess);
            quickFeed=CareButton("Cho ăn",new Vector2(.51f,.16f),new Vector2(.74f,.84f),false,out quickFeedText);
            quickPet=CareButton("Vuốt ve",new Vector2(.76f,.16f),new Vector2(.98f,.84f),true,out quickPetText);
            var toast=Node("Server feedback",corner);toast.anchorMin=toast.anchorMax=new Vector2(.5f,.82f);
            toast.sizeDelta=new Vector2(460,46);SanctuaryHudSkin.ReadableCard(toast.gameObject.AddComponent<Image>(),rounded,Dark,true);
            toastText=Label(toast,"",18,44,Gold);Stretch(toastText.rectTransform);toastText.alignment=TextAnchor.MiddleCenter;
            toast.gameObject.SetActive(false);
            selectedMarker=Node("Selected dragon",corner);
            selectedMarker.anchorMin=selectedMarker.anchorMax=new Vector2(.5f,.5f);
            selectedMarker.sizeDelta=new Vector2(164,32);
            var markerImage=selectedMarker.gameObject.AddComponent<Image>();
            SanctuaryHudSkin.ReadableCard(markerImage,rounded,Dark,false);markerImage.raycastTarget=false;
            selectedMarkerText=Label(selectedMarker,"",15,32,Gold);Stretch(selectedMarkerText.rectTransform);
            selectedMarkerText.alignment=TextAnchor.MiddleCenter;selectedMarkerText.raycastTarget=false;
            selectedMarker.gameObject.SetActive(false);
        }
        void OpenPage(DrawerPage choice){page=choice;drawerOpen=true;confirmation=null;dirty=true;}
        Button DiscButton(Transform parent,string text,string icon,Action click,out Text label)
        {
            var rt=Node(text,parent);var img=rt.gameObject.AddComponent<Image>();SanctuaryHudSkin.Disc(img,circle,Gold);
            var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=img;b.onClick.AddListener(()=>click());
            rt.gameObject.AddComponent<Dravio.UI.DravioPressFeedback>();
            label=Label(rt,text,14,40,Color.white);Stretch(label.rectTransform);label.alignment=TextAnchor.MiddleCenter;label.fontStyle=FontStyle.Bold;
            var sprite=GameplayAssetArt.Icon(icon);
            if(sprite!=null)
            {
                var iconRect=Node("V18 icon",rt);Stretch(iconRect);iconRect.offsetMin=new Vector2(10,10);iconRect.offsetMax=new Vector2(-10,-10);
                GameplayAssetArt.SetIcon(iconRect.gameObject.AddComponent<Image>(),icon);label.text="";
            }
            return b;
        }
        void Dock(string text,string icon,DrawerPage choice,int index,bool supported=true)
        {
            var cell=Node(text,corner);
            DravioSettingsPanel.Pin(cell,new Vector2(1,0),new Vector2(-16-(5-index)*78,16),new Vector2(74,86));
            var b=DiscButton(cell,text,icon,()=>OpenPage(choice),out _);
            DravioSettingsPanel.Pin((RectTransform)b.transform,new Vector2(.5f,1),Vector2.zero,new Vector2(62,62));
            b.interactable=supported;
            var plate=Node("Caption",cell);DravioSettingsPanel.Pin(plate,new Vector2(.5f,0),Vector2.zero,new Vector2(74,22));
            var image=plate.gameObject.AddComponent<Image>();image.sprite=rounded;image.type=Image.Type.Sliced;image.color=Gold;image.raycastTarget=false;
            var t=Label(plate,supported?text:text+" (khóa)",13,22,Color.white);Stretch(t.rectTransform);t.alignment=TextAnchor.MiddleCenter;t.fontStyle=FontStyle.Bold;
        }
        Button CareButton(string text,Vector2 min,Vector2 max,bool pet,out Text caption)
        {
            var rt=Node(text,quickCare);rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;
            var img=rt.gameObject.AddComponent<Image>();SanctuaryHudSkin.Pill(img,rounded,Green);
            var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=img;
            caption=Label(rt,text,16,42,Color.white);Stretch(caption.rectTransform);caption.alignment=TextAnchor.MiddleCenter;
            button.onClick.AddListener(()=>{if(admitted&&selected!=null)session?.Care(selected,pet);});
            return button;
        }
        Button CornerButton(string text,Vector2 anchor,Vector2 offset,Vector2 pivot,Action click)
        {
            var rt=Node(text,corner);rt.anchorMin=rt.anchorMax=anchor;rt.pivot=pivot;rt.anchoredPosition=offset;rt.sizeDelta=new Vector2(160,54);
            var image=rt.gameObject.AddComponent<Image>();SanctuaryHudSkin.Pill(image,rounded,Green);
            var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>click());
            var t=Label(rt,text,16,48,Color.white);Stretch(t.rectTransform);t.alignment=TextAnchor.MiddleCenter;
            return button;
        }
        static RectTransform Node(string name,Transform parent)
        {
            var obj=new GameObject(name,typeof(RectTransform));var rt=(RectTransform)obj.transform;rt.SetParent(parent,false);return rt;
        }
        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;}
        void FitSafe()
        {
            if(safe==null||Screen.width<=0||Screen.height<=0)return;
            lastSafe=Screen.safeArea;safe.anchorMin=new Vector2(lastSafe.xMin/Screen.width,lastSafe.yMin/Screen.height);
            safe.anchorMax=new Vector2(lastSafe.xMax/Screen.width,lastSafe.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;
        }
        Text Label(Transform parent,string value,int size,int height,Color color)
        {
            var t=Node("Label",parent).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.color=color;t.text=value;t.alignment=TextAnchor.MiddleLeft;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;
            t.gameObject.AddComponent<LayoutElement>().minHeight=height;return t;
        }
        void Info(string value,int height=38)=>Label(content,value,20,Mathf.Max(height,40),Cream);
        Button ActionButton(string title,Action click,bool enabled=true)
        {
            var rt=Node(title,content);var img=rt.gameObject.AddComponent<Image>();SanctuaryHudSkin.Pill(img,rounded,Green);
            var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=img;button.interactable=enabled;
            var colors=button.colors;colors.normalColor=Color.white;colors.disabledColor=new Color(.52f,.52f,.52f,.85f);button.colors=colors;
            rt.gameObject.AddComponent<LayoutElement>().minHeight=54;
            var label=Node("Text",rt).gameObject.AddComponent<Text>();Stretch(label.rectTransform);label.font=font;label.fontSize=20;label.color=Color.white;label.text=title;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
            button.onClick.AddListener(()=>click());return button;
        }
        void ConfirmButton(string title,string detail,Action click,bool enabled=true)
        {
            if(confirmation==title)
            {
                Info(detail,58);
                ActionButton("Xác nhận · "+title,()=>{confirmation=null;click();dirty=true;},enabled);
                ActionButton("Hủy",()=>{confirmation=null;dirty=true;});
            }
            else ActionButton(title,()=>{confirmation=title;dirty=true;},enabled);
        }
        InputField Field(string hint,bool secret=false,string initial="")
        {
            var go=DefaultControls.CreateInputField(new DefaultControls.Resources());
            go.name=hint;go.transform.SetParent(content,false);go.AddComponent<LayoutElement>().minHeight=48;
            var f=go.GetComponent<InputField>();f.textComponent.font=font;f.textComponent.fontSize=17;f.textComponent.color=Color.black;
            var p=f.placeholder as Text;if(p!=null){p.font=font;p.fontSize=16;p.text=hint;}
            f.contentType=secret?InputField.ContentType.Password:InputField.ContentType.Standard;f.text=initial;
            return f;
        }
        void Update()
        {
            if(canvas==null)return;
            ApplyFrameLimit();
            if(Screen.safeArea!=lastSafe)FitSafe();
            if(!bootStarted&&Time.realtimeSinceStartup>=splashUntil)
            {
                bootStarted=true;var config=Resources.Load<TextAsset>("DravioOnlineConfig");
                if(config!=null&&SeoulWire.ValidKey(config.text.Trim()))
                {
                    session=new SeoulSession(config.text.Trim());
                    session.SetReachable(Application.internetReachability!=NetworkReachability.NotReachable);
                    session.Probe();
                }
                Rebuild();
            }
            if(session==null)return;
            session.SetReachable(Application.internetReachability!=NetworkReachability.NotReachable);
            session.Tick(!paused&&Application.isFocused);
            var w=session.World;
            if((admitted?w:null)!=displayed||session.Phase!=lastPhase||session.Busy!=lastBusy||session.CanAct!=lastCanAct||session.CanProbe!=lastCanProbe||session.CanSignIn!=lastCanSignIn||session.CanEnterServer!=lastCanEnter||session.CanTakeover!=lastCanTakeover||dirty)
                Rebuild();
            if(forceHud||Time.unscaledTime>=nextHudAt)
            {
                nextHudAt=Time.unscaledTime+.2f;forceHud=false;
                var currentStatus=PhaseText(session.Phase)+" • "+session.Message+(session.Busy?"\nĐang xử lý…":"");
                if(shownStatus!=currentStatus){shownStatus=currentStatus;status.text=currentStatus;}
                UpdateLiveHud();
            }
            UpdateWorld();
        }
        void UpdateLiveHud()
        {
            if(!admitted||session==null||session.World==null)return;
            var w=session.World;bool can=session.CanAct;
            if(collectCorner!=null)collectCorner.interactable=can&&w.AvailableMicro>0;
            var d=w.Dragons.FirstOrDefault(x=>x.Id==selected);
            quickCare.gameObject.SetActive(!drawerOpen&&d!=null);
            if(d!=null)
            {
                quickName.text=DragonName(d)+" · Gắn kết "+d.Bond;
                growthLabel.text="Tăng trưởng "+d.Xp+"/"+d.Growth;
                growthFill.rectTransform.anchorMax=new Vector2(d.Growth>0?Mathf.Clamp01((float)((double)d.Xp/d.Growth)):0,1);
                var feed=OnlineHudPolicy.RemainingSeconds(d.FeedWait,session.SnapshotAgeMs);
                var pet=OnlineHudPolicy.RemainingSeconds(d.PetWait,session.SnapshotAgeMs);
                quickFeedText.text=feed==0?"Cho ăn":"Cho ăn · "+feed+"s";
                quickPetText.text=pet==0?"Vuốt ve":"Vuốt ve · "+pet+"s";
                quickFeed.interactable=can&&feed==0;quickPet.interactable=can&&pet==0;
            }
            foreach(var refresh in timerRefresh)refresh();
            var receipt=session.TakeCareReceipt();
            worldPresentation?.React(receipt);
            string message=OnlineHudPolicy.Feedback(session.LastAction);
            if(!session.Busy&&session.LastAction!=lastFeedback)
            {
                lastFeedback=session.LastAction;
                if(!string.IsNullOrEmpty(message)&&!session.Busy)
                {toastText.text=message;toastUntil=Time.unscaledTime+2.5f;}
            }
            toastText.transform.parent.gameObject.SetActive(Time.unscaledTime<toastUntil);
        }
        void OnApplicationPause(bool value){paused=value;worldPresentation?.CancelTap();ApplyFrameLimit();if(!value)session?.Resume();}
        void OnApplicationFocus(bool value){worldPresentation?.CancelTap();ApplyFrameLimit();if(value)session?.Resume();}
        void OnDestroy(){SetEntryRendering(false);if(ownsFrameLimit){Application.targetFrameRate=oldFps;QualitySettings.vSyncCount=oldVSync;ownsFrameLimit=false;}worldPresentation?.Clear();session?.Dispose();session=null;if(rounded!=null){var tex=rounded.texture;Destroy(rounded);Destroy(tex);}if(circle!=null){var tex=circle.texture;Destroy(circle);Destroy(tex);}if(visualStageOwned){SanctuaryVisualStage.Current=SanctuaryStageEvaluator.Last;SanctuaryVisualStage.DebugOverride=null;}}
        void Rebuild()
        {
            dirty=false;forceHud=true;shownStatus="";
            if(content==null)return;
            timerRefresh.Clear();
            foreach(Transform c in content){c.gameObject.SetActive(false);Destroy(c.gameObject);}
            if(session==null)
            {
                LayoutPanel(false);
                status.text=bootStarted?"Chưa có cấu hình kết nối client":"Đang khởi động";
                Info(bootStarted?"Bản cài đặt chưa được cấu hình. Nhà phát triển cần cấu hình S01 trong Unity và build lại.":"Khu bảo tồn rồng · Online Alpha",70);
                return;
            }
            var w=session.World;var phase=session.Phase;
            bool wasAdmitted=admitted;
            admitted=OnlineEntryPolicy.ShowWorld(admitted,phase==OnlinePhase.Ready,w!=null,phase==OnlinePhase.Reconnecting);
            if(admitted&&!wasAdmitted){drawerOpen=false;if(island!=null){island.enabled=true;island.FocusAnchor(DioramaAnchor.Meadow);}}
            if(!admitted){drawerOpen=false;toastUntil=0;lastFeedback="";if(island!=null)island.enabled=false;}
            if(w!=null&&!w.Dragons.Any(x=>x.Id==selected))selected=w.Dragons.FirstOrDefault()?.Id;
            if(walletLabel!=null&&w!=null)walletLabel.text=G(w.GoldMicro)+"   •   Rồng "+w.Occupied+"/"+w.Capacity+(phase==OnlinePhase.Reconnecting?"\nĐang kết nối lại":"");
            LayoutPanel(admitted);
            var visibleWorld=admitted?w:null;
            if(visibleWorld!=displayed){displayed=visibleWorld;Render(visibleWorld);confirmation=null;}
            if(lastPhase!=phase){confirmation=null;if(phase==OnlinePhase.Login){selected=partner=null;}}
            lastPhase=phase;lastBusy=session.Busy;lastCanAct=session.CanAct;lastCanProbe=session.CanProbe;lastCanSignIn=session.CanSignIn;lastCanEnter=session.CanEnterServer;lastCanTakeover=session.CanTakeover;
            status.text=PhaseText(phase)+" • "+session.Message;
            if(phase==OnlinePhase.Preflight)
            {
                Info("S01 · "+OnlineEntryPolicy.ServerName+"\n"+OnlineEntryPolicy.Region,52);
                Info("Phiên bản "+Application.version+" · Alpha. Kiểm tra dịch vụ xác thực; chính sách cập nhật từ máy chủ chưa được bật.",70);
                ActionButton("Kiểm tra lại",()=>session.Probe(),session.CanProbe);
                return;
            }
            if(phase==OnlinePhase.Login)
            {
                Info("Đăng nhập khu bảo tồn của bạn",40);
                var email=Field("Email đã xác minh",false,loginEmail);
                email.onValueChanged.AddListener(value=>loginEmail=value);
                var password=Field("Mật khẩu",true);
                ActionButton("Đăng nhập",()=>{session.SignIn(email.text,password.text);password.text="";},session.CanSignIn);
                Info("Alpha kín: dùng tài khoản đã xác minh. Đăng ký và quên mật khẩu qua email chưa bật.",60);
                return;
            }
            if(phase==OnlinePhase.ServerSelect)
            {
                Info("Chọn máy chủ",40);
                Info("S01 — "+OnlineEntryPolicy.ServerName+"\n"+OnlineEntryPolicy.Region,60);
                Info(session.HealthRoundTripMs.HasValue?"Kiểm tra Auth lúc khởi động: "+session.HealthRoundTripMs.Value+" ms (không phải ping gameplay).":"Đã xác thực tài khoản.",54);
                Info("Hiện chỉ có một thế giới Alpha. Không tạo nhân vật hoặc máy chủ giả.",52);
                ActionButton("Vào thế giới",()=>session.EnterServer(OnlineEntryPolicy.ServerId),session.CanEnterServer);
                ActionButton("Đăng xuất",()=>session.SignOut(),!session.Busy);
                return;
            }
            if(!admitted&&(phase==OnlinePhase.Checking||phase==OnlinePhase.Reconnecting))
            {
                Info("Đang tải khu bảo tồn",50);
                Info(phase==OnlinePhase.Reconnecting?"Đang kết nối lại. Chưa có quyền chơi hoặc dữ liệu xác nhận.":"Xác thực phiên chơi, tải vàng và rồng từ máy chủ…",78);
                ActionButton("Đăng xuất",()=>session.SignOut(),!session.Busy);
                return;
            }
            if(phase==OnlinePhase.Occupied||phase==OnlinePhase.SessionEnded)
            {
                Info("Tài khoản đang dùng ở phiên khác. Nhấn để chuyển quyền chơi.",64);
                ConfirmButton("Chuyển quyền chơi","Thiết bị cũ sẽ mất quyền chơi.",()=>session.Takeover(),session.CanTakeover);
            }
            if(admitted&&w!=null)
            {
                bool act=session.CanAct;
                if(!drawerOpen)return;
                ActionButton("Đóng",()=>{drawerOpen=false;dirty=true;});
                BuildPageTabs();
                Info("Vàng: "+G(w.GoldMicro)+" • "+w.Occupied+"/"+w.Capacity,42);
                Info("Có thể nhận: "+G(w.AvailableMicro));ActionButton("Thu hoạch",()=>session.Collect(),act&&w.AvailableMicro>0);
                if(!act)Info("Đang khóa lệnh. Chờ kết nối và dữ liệu xác nhận.",52);
                if(!string.IsNullOrEmpty(visualWarning))Info(visualWarning,56);
                if(page==DrawerPage.Origin)
                {
                Info("Khu Khởi Nguyên",32);
                if(!w.EmberProfile)ActionButton("Đọc hồ sơ Emberling",()=>session.Discover("origin_warm_rocks","profile"),act);
                if(!w.ThermalDiscovered)ActionButton("Khảo sát Đá ấm",()=>session.Discover("origin_warm_rocks","survey"),act&&w.EmberProfile);
                if(!w.WarmUnlocked)ActionButton("Mở Đá ấm",()=>session.Discover("origin_warm_rocks","unlock"),act&&w.ThermalDiscovered);
                if(!w.AquaticDiscovered)ActionButton("Khảo sát Bờ hồ",()=>session.Discover("origin_pondbank","survey"),act);
                if(!w.PondUnlocked)ActionButton("Mở Bờ hồ",()=>session.Discover("origin_pondbank","unlock"),act&&w.AquaticDiscovered);
                }
                var current=w.Dragons.FirstOrDefault(d=>d.Id==selected);
                if(page==DrawerPage.Dragons||page==DrawerPage.Breed)
                {
                Info("Rồng của bạn",34);
                if(!w.Dragons.Any(d=>d.Id==selected))selected=w.Dragons.FirstOrDefault()?.Id;
                foreach(var d in w.Dragons)
                {
                    string id=d.Id;ActionButton((id==selected?"✓ ":"")+DragonName(d)+" · "+Habitat(d.Habitat),()=>{selected=id;dirty=true;});
                }
                }
                if(page==DrawerPage.Dragons&&current!=null)
                {
                    string id=current.Id;
                    Info("Gắn kết "+current.Bond+" · Tăng trưởng "+current.Xp+"/"+current.Growth,42);
                    Info("Thế hệ "+current.Lineage+" · "+string.Join(" ",current.Genes.Values),35);
                    var name=Field("Tên rồng",false,current.Nickname??"");
                    ActionButton("Đổi tên",()=>session.Rename(id,name.text),act);
                    TimedButton("Vuốt ve",current.PetWait,()=>session.Care(id,true),true);
                    TimedButton("Cho ăn",current.FeedWait,()=>session.Care(id,false),true);
                    ActionButton("Đưa về kho",()=>session.Place(id,null,false),act&&current.Habitat!=null);
                    if(current.Habitat!=null)ActionButton(current.Producing?"Dừng sản xuất":"Bật sản xuất",()=>session.Place(id,current.Habitat,!current.Producing),act);
                    ActionButton("Đến Đồng cỏ",()=>session.Place(id,"origin_meadow",current.Producing),act&&current.Species!="magma");
                    ActionButton("Đến Đá ấm",()=>session.Place(id,"origin_warm_rocks",current.Producing),act&&w.WarmUnlocked&&current.Species!="sprout");
                    ActionButton("Đến Bờ hồ",()=>session.Place(id,"origin_pondbank",current.Producing),act&&w.PondUnlocked&&current.Species=="sprout");
                }
                if(page==DrawerPage.Eggs)
                {
                Info("Tổ ấp Starter",34);
                if(w.EggStatus=="available")ActionButton("Mua trứng Sproutling · 100 G",()=>session.BuyStarter(),act&&w.GoldMicro>=100000000);
                else if(w.EggStatus=="incubating")
                {
                    TimedButton("Nở vào Đồng cỏ",w.EggWait,()=>session.HatchStarter("origin_meadow"),w.Occupied<w.Capacity);
                    TimedButton("Nở vào kho",w.EggWait,()=>session.HatchStarter(null),true);
                }
                else Info("Đã nhận Sproutling");
                }
                if(page==DrawerPage.Breed)
                {
                Info("Lai tạo",34);
                if(w.BreedEggId!=null)
                {
                    Info("Trứng "+w.BreedSpecies);
                    TimedButton("Nhận rồng lai vào kho",w.BreedWait,()=>session.HatchBreed(null),true);
                }
                else if(current!=null)
                {
                    foreach(var d in w.Dragons.Where(d=>d.Id!=current.Id))
                    {
                        string id=d.Id;ActionButton((partner==id?"✓ ":"")+"Chọn bố/mẹ: "+DragonName(d),()=>{partner=id;dirty=true;});
                    }
                    var mate=w.Dragons.FirstOrDefault(d=>d.Id==partner&&d.Id!=current.Id);
                    if(mate!=null)
                    {
                        bool related=current.Parents.Contains(mate.Id)||current.Grandparents.Contains(mate.Id)||mate.Parents.Contains(current.Id)||mate.Grandparents.Contains(current.Id)||current.Parents.Intersect(mate.Parents).Any()||current.Grandparents.Intersect(mate.Grandparents).Any();
                        long fee=(current.Species=="amberhorn"||mate.Species=="amberhorn")?1500:current.Species=="magma"||mate.Species=="magma"?350:80;
                        Info(related?"Không thể lai do huyết thống.":"Phí lai: "+fee+" G",38);
                        TimedButton("Xác nhận lai tạo",Math.Max(current.BreedWait,mate.BreedWait),()=>session.Breed(current.Id,mate.Id),!related&&current.Xp==current.Growth&&mate.Xp==mate.Growth&&w.GoldMicro>=fee*1000000);
                    }
                }
                }
                ActionButton("Đồng bộ lại",()=>session.Refresh(),!session.Busy);
                if(page!=DrawerPage.Settings)return;
                if(graphicsQuality!=null&&graphicsQuality.Configured)
                {
                    Info("Chất lượng đồ họa · "+DravioQualityRuntime.Current);
                    ActionButton("Low · Tiết kiệm pin",()=>ChangeQuality(DravioQualityTier.Low));
                    ActionButton("Medium · Cân bằng",()=>ChangeQuality(DravioQualityTier.Medium));
                    ActionButton("High · Chi tiết cao",()=>ChangeQuality(DravioQualityTier.High));
                }
                else Info("Chưa có cấu hình đồ họa. Mở lại Dravio > Open Game.");
                Info("Giới hạn khung hình · "+preferredFps+" FPS");
                ActionButton("Tiết kiệm · 30 FPS",()=>{preferredFps=30;ApplyFrameLimit();dirty=true;});
                if(!Application.isMobilePlatform)ActionButton("Mượt · 60 FPS",()=>{preferredFps=60;ApplyFrameLimit();dirty=true;});
                ActionButton("Bật / tắt thống kê FPS (F3)",()=>DravioFpsOverlay.Toggle());
            }
            Info("Các chức năng Unity chưa có API (cửa hàng, xây dựng, thám hiểm, chiến đấu...) không xuất hiện trong Alpha này.",72);
            ActionButton("Đăng xuất",()=>session.SignOut(),!session.Busy);
            ConfirmButton("Đăng xuất mọi thiết bị","Các phiên đăng nhập khác cũng sẽ bị thu hồi.",()=>session.SignOut(true),!session.Busy);
        }
        void ChangeQuality(DravioQualityTier tier)
        {
            if(graphicsQuality==null||!graphicsQuality.Configured)return;
            graphicsQuality.SetTier(tier);dirty=true;
        }
        void BuildPageTabs()
        {
            var row=Node("Drawer tabs",content);row.gameObject.AddComponent<LayoutElement>().minHeight=46;
            var h=row.gameObject.AddComponent<HorizontalLayoutGroup>();h.spacing=3;h.childForceExpandWidth=true;h.childForceExpandHeight=true;
            string[] names={"Đảo","Rồng","Ấp","Lai","Cài đặt"};
            for(int i=0;i<names.Length;i++)
            {
                var choice=(DrawerPage)i;var rt=Node(names[i],row);
                var image=rt.gameObject.AddComponent<Image>();SanctuaryHudSkin.Pill(image,rounded,choice==page?Gold:Green);
                var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=image;
                button.onClick.AddListener(()=>{page=choice;confirmation=null;dirty=true;scroll.verticalNormalizedPosition=1;});
                var label=Label(rt,names[i],14,40,Color.white);Stretch(label.rectTransform);label.alignment=TextAnchor.MiddleCenter;
            }
        }
        void TimedButton(string title,long wait,Action click,bool allowed)
        {
            var button=ActionButton(title,click,false);var label=button.GetComponentInChildren<Text>();
            void Refresh()
            {
                long seconds=OnlineHudPolicy.RemainingSeconds(wait,session.SnapshotAgeMs);
                label.text=seconds==0?title:title+" · "+seconds+"s";
                button.interactable=allowed&&session.CanAct&&seconds==0;
            }
            timerRefresh.Add(Refresh);Refresh();
        }
        static string PhaseText(OnlinePhase phase)
        {
            switch(phase)
            {
                case OnlinePhase.Preflight:return "Kiểm tra kết nối";
                case OnlinePhase.Login:return "Đăng nhập";
                case OnlinePhase.ServerSelect:return "Chọn máy chủ";
                case OnlinePhase.Checking:return "Đang tải";
                case OnlinePhase.Occupied:return "Phiên đang sử dụng";
                case OnlinePhase.SessionEnded:return "Phiên đã kết thúc";
                case OnlinePhase.Reconnecting:return "Kết nối lại";
                default:return "S01 · Khởi Nguyên";
            }
        }
        void UpdateWorld()
        {
            if(worldPresentation==null||selectedMarker==null)return;
            bool visible=admitted&&session!=null&&session.World!=null&&!paused&&Application.isFocused;
            bool interacting=visible&&!drawerOpen;
            worldPresentation.Tick(interacting&&session.CanAct,Time.unscaledDeltaTime);
            if(!interacting||island==null||island.Dragging||island.Travelling)
            {
                worldPresentation.CancelTap();selectedMarker.gameObject.SetActive(false);return;
            }
            var camera=Camera.main;
            string tapped=worldPresentation.ReadTap(camera);
            if(tapped!=null&&session.World.Dragons.Any(d=>d.Id==tapped&&d.Habitat!=null)&&selected!=tapped)
            {selected=tapped;dirty=true;forceHud=true;}
            var d=session.World.Dragons.FirstOrDefault(x=>x.Id==selected);
            Vector3 point=default;
            bool show=camera!=null&&d!=null&&worldPresentation.TryAnchor(selected,out point);
            if(show)
            {
                var screen=camera.WorldToScreenPoint(point);
                show=screen.z>0&&Screen.safeArea.Contains(new Vector2(screen.x,screen.y));
                if(show&&RectTransformUtility.ScreenPointToLocalPointInRectangle(corner,screen,null,out var local))
                {selectedMarker.anchoredPosition=local;selectedMarkerText.text=DragonName(d);}
                else show=false;
            }
            selectedMarker.gameObject.SetActive(show);
        }
        void Render(ServerWorld w)
        {
            visualWarning=worldPresentation?.Apply(w)??"";
        }
    }
}
