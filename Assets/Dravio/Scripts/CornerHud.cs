using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Core;
using Dravio.Platform;
using Dravio.Platform.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Four-corner HUD of Docs/DRAVIO_UI_UX_DESIGN_SPEC.md (3.1) plus the quick care bar (3.4 level 1), for the 3D diorama game.
    /// The centre of the screen stays free; buttons appear only once their feature is unlocked (<see cref="CornerHudPolicy"/>).
    /// - top-left: sanctuary level badge with EXP ring, name, Passport (from Act1A);
    /// - top-centre: the journey banner as a ribbon;
    /// - top-right: food, gold, dragons/room, settings (language);
    /// - bottom-left: realm pills (from Act2A; clouded ones dim);
    /// - bottom-right: Build, Greenhouse (Act1B), Chronicle, Expedition (Act6);
    /// - bottom-centre when a dragon is selected: name, level, three vitals bars, Feed / Pet / Passport.
    /// The existing drawer pages are the modals: one at a time, on a soft backdrop; tap outside or ESC closes.
    /// Presentation only: reads GameState, actions reuse the existing buttons and commands. 2D scenes are untouched.
    /// </summary>
    public sealed partial class CornerHud : MonoBehaviour
    {
        static readonly string[] Replaced={"Sanctuary name","Header","Field journal","Hatchery","World action feedback"};
        const float Margin=16f,Touch=DravioUiTokens.MinTouch;

        FantasyPreviewUI ui;
        DravioSessionHost host;
        IslandHud hud;
        JourneyBanner banner;
        LivingSanctuaryPresentation living;
        Font font;
        Sprite rounded,circle;
        RectTransform root,topLeft,topRight,realmBar,actions,careBar,settings,backdrop;
        Text levelText,nameText,hintText,careTitle,feedText;
        Image ring;
        readonly List<(Text text,System.Func<GameState,string> value,string vi,string en)> resources=new List<(Text,System.Func<GameState,string>,string,string)>();
        readonly List<(DioramaAnchor anchor,Image bg,Text label,string vi,string en)> realms=new List<(DioramaAnchor,Image,Text,string,string)>();
        readonly List<(GameObject go,Text label,string vi,string en,System.Func<SanctuaryStage,bool> shown)> buttons=new List<(GameObject,Text,string,string,System.Func<SanctuaryStage,bool>)>();
        readonly List<(Text label,Image fill)> bars=new List<(Text,Image)>();
        GameObject passport;
        CozyModeKit cozy;
        Button feedButton,petButton;
        string dismissed;
        float hintUntil;
        bool built;

        /// <summary>Escape hatch (Dravio > Công cụ > UI > Corner HUD on/off): off brings back the previous HUD.</summary>
        public const string PrefKey="dravio.hud.corner";
        public static bool Enabled{get{try{return PlayerPrefs.GetInt(PrefKey,1)!=0;}catch{return true;}}}

        static Color C(DravioPalette.Rgb c,float a=1f)=>new Color(c.R/255f,c.G/255f,c.B/255f,a);
        static Color Parchment=>C(DravioUiTokens.SurfaceParchment,.96f);
        static Color Ink=>C(DravioUiTokens.TextInkPrimary);
        static Color Ink2=>C(DravioUiTokens.TextInkSecondary);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSceneInstall()
        {
            SceneManager.sceneLoaded -= OnSingleSceneLoaded;
            SceneManager.sceneLoaded += OnSingleSceneLoaded;
        }
        static void OnSingleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Install();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(Object.FindObjectsByType<CornerHud>(FindObjectsInactive.Include).Length>0)return;
            var hosts=Object.FindObjectsByType<DravioSessionHost>(FindObjectsInactive.Exclude);
            var huds=Object.FindObjectsByType<FantasyPreviewUI>(FindObjectsInactive.Exclude);
            if(hosts.Length!=1 || huds.Length!=1 || huds[0].SafeRoot==null || huds[0].Panel==null)return;
            var c=huds[0].gameObject.AddComponent<CornerHud>();
            c.ui=huds[0];c.host=hosts[0];
        }

        void Update()
        {
            if(ui==null || host==null){enabled=false;return;}
            if(hud==null){hud=GetComponent<IslandHud>();if(hud==null)return;}
            bool on=Enabled && hud.InDioramaMode && hud.HudFont!=null;
            hud.CornerMode=on;
            if(!on){hud.OverlayHidden=false;Dravio.LivingWorld.DragonLifeCues.HiddenByModal=false;if(root!=null)root.gameObject.SetActive(false);if(backdrop!=null)backdrop.gameObject.SetActive(false);return;}
            if(!built)Build();
            root.gameObject.SetActive(true);
            escHandled=false;
            UpdateModals();
            if(!escHandled && !DravioTitleScreen.Open && !MobileBack.ConsumedThisFrame && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if(DravioSettingsPanel.CloseTopmost())MobileBack.Consume();
                else if(settings.gameObject.activeSelf){settings.gameObject.SetActive(false);MobileBack.Consume();}
                else if(!ui.Collapsed){ui.SetCollapsed(true);MobileBack.Consume();}
                else if(hud.BuildModeOn){hud.ToggleBuild();MobileBack.Consume();}
            }
            Refresh();
            // A modal or the drawer covers the island: hide its labels and the OnGUI emotes that would draw on top.
            bool covered=ModalOpen || !ui.Collapsed;
            hud.OverlayHidden=covered;
            Dravio.LivingWorld.DragonLifeCues.HiddenByModal=covered;
            RefreshActiveTasks();
            RefreshLiveNest();
            RefreshLiveExpedition();
            RefreshInboxBadge();
            TickArena();
            UpdateBuildTray();
        }

        void LateUpdate()
        {
            if(!built || hud==null || !hud.CornerMode)return;
            // The drawer re-enables its own corner shortcuts when it closes: keep what this HUD replaces hidden.
            foreach(var name in Replaced)
            {
                var t=ui.SafeRoot.Find(name);
                if(t!=null && t.gameObject.activeSelf)t.gameObject.SetActive(false);
            }
            if(banner==null)banner=GetComponent<JourneyBanner>();
            if(banner!=null && banner.Card!=null)
            {
                banner.ApplyParchmentSkin(rounded,Parchment,C(DravioUiTokens.BorderWoodDark),Ink,Ink2,C(DravioUiTokens.BorderWoodLight));
                // Both expanded and compact cards share the same top edge below resources.
                float top=Margin+topRight.rect.height+8f;
                if(banner.Card.anchorMin.x!=1f || Mathf.Abs(banner.Card.anchoredPosition.y+top)>.5f)banner.PinUnderResources(top,Margin);
                // Hide the journey ribbon when the old drawer is open: do not cover its title.
                bool showRibbon=ui.Collapsed && !ModalOpen && !settings.gameObject.activeSelf && banner.Current!=null;
                if(banner.Card.gameObject.activeSelf!=showRibbon)banner.Card.gameObject.SetActive(showRibbon);
            }
            // Single modal: the drawer page sits on a soft backdrop just under it.
            bool drawer=!ui.Collapsed;
            backdrop.gameObject.SetActive(drawer);
            if(drawer && ui.Panel.parent==backdrop.parent)backdrop.SetSiblingIndex(Mathf.Max(0,ui.Panel.GetSiblingIndex()-1));
        }

        // ---------------- build ----------------

        void Build()
        {
            built=true;
            font=hud.HudFont;rounded=hud.RoundedSprite;circle=hud.CircleSprite;
            var all=Object.FindObjectsByType<LivingSanctuaryPresentation>(FindObjectsInactive.Include);
            living=all.Length>0?all[0]:null;
            root=Node("Corner HUD",ui.SafeRoot);Stretch(root);
            root.SetAsFirstSibling(); // drawer, journey modal and toasts stay above (spec 2: sort order)
            root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=true;

            backdrop=Node("Modal backdrop",ui.Panel.parent);Stretch(backdrop);
            var dim=backdrop.gameObject.AddComponent<Image>();dim.color=C(DravioUiTokens.BackdropDim,DravioUiTokens.BackdropAlpha);
            backdrop.gameObject.AddComponent<Button>().onClick.AddListener(()=>ui.SetCollapsed(true));
            backdrop.gameObject.SetActive(false);

            cozy=gameObject.AddComponent<CozyModeKit>();
            cozy.Init(host,ui,hud,living);
            BuildTopLeft();
            BuildTopRight();
            BuildRealmBar();
            BuildActions();
            BuildCareBar();
            BuildSettings();
            BuildActiveTasks();
            hud.PageOverride=PageOverride;

            hintPlate=Panel("Hint",root,Parchment);
            // Bottom centre above the care bar: at the top right it covered the journey ribbon and modal Close buttons.
            Pin(hintPlate,new Vector2(.5f,0),new Vector2(0,CareBottom+112+10),new Vector2(420,44));
            hintText=Label(hintPlate,15,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            hintPlate.gameObject.SetActive(false);
            // Island name plates and dragon bubbles keep off the corner panels (inactive ones are skipped).
            hud.ReservedControls.AddRange(new[]{topLeft,topRight,(RectTransform)passport.transform,taskPanel,careBar,actions,settings,hintPlate});
        }

        void BuildTopLeft()
        {
            topLeft=Panel("Sanctuary level",root,Parchment);
            Pin(topLeft,new Vector2(0,1),new Vector2(Margin,-Margin),new Vector2(300,76));
            var ringNode=Node("EXP ring",topLeft);Pin(ringNode,new Vector2(0,.5f),new Vector2(8,0),new Vector2(64,64));
            var ringBg=ringNode.gameObject.AddComponent<Image>();ringBg.sprite=circle;ringBg.color=C(DravioUiTokens.SurfaceLocked);
            var fillNode=Node("Fill",ringNode);Stretch(fillNode);
            ring=fillNode.gameObject.AddComponent<Image>();ring.sprite=circle;ring.color=C(DravioUiTokens.AccentAntiqueGold);
            ring.type=Image.Type.Filled;ring.fillMethod=Image.FillMethod.Radial360;ring.fillOrigin=(int)Image.Origin360.Top;ring.fillClockwise=true;
            var inner=Node("Badge",ringNode);Pin(inner,new Vector2(.5f,.5f),Vector2.zero,new Vector2(50,50));
            var innerImg=inner.gameObject.AddComponent<Image>();innerImg.sprite=circle;innerImg.color=C(DravioUiTokens.BorderWoodDark);
            levelText=Label(inner,18,C(DravioUiTokens.SurfaceParchment),TextAnchor.MiddleCenter,FontStyle.Bold);
            nameText=Label(topLeft,17,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            var n=nameText.rectTransform;n.anchorMin=new Vector2(0,0);n.anchorMax=new Vector2(1,1);
            n.offsetMin=new Vector2(82,6);n.offsetMax=new Vector2(-70,-6);
            // Inside the badge (right end) so the top row fits a 960-wide phone canvas next to the resources.
            passport=RoundButton(topLeft,"Passport","Hộ chiếu","Passport",C(DravioUiTokens.BorderWoodDark),
                ()=>OpenPassport(living!=null?living.SelectedUid:null),out var passportLabel).gameObject;
            Pin((RectTransform)passport.transform,new Vector2(1,.5f),new Vector2(-8,0),new Vector2(58,58));passportLabel.fontSize=12;
            IconOnly(passport.GetComponent<Button>(),passportLabel,"research");
        }

        void BuildTopRight()
        {
            topRight=Panel("Resources",root,Parchment);
            Pin(topRight,new Vector2(1,1),new Vector2(-Margin,-Margin),new Vector2(630,56));
            var row=topRight.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding=new RectOffset(10,8,6,6);row.spacing=8;row.childControlWidth=row.childControlHeight=true;
            row.childForceExpandWidth=false;row.childForceExpandHeight=true;
            Resource("Food","Thức ăn","Food",CornerHudPolicy.Food,"Mua ở Sạp chợ (Chăm sóc) · rồng cần để lên nấc","Buy at the Market (Care) · dragons need it to level up");
            Resource("Gold","Vàng","Gold",CornerHudPolicy.Gold,"Rồng trong habitat sinh vàng theo thời gian","Dragons in habitats earn gold over time");
            Resource("Dragons","Trên đảo","On island",s=>{var (u,c)=CornerHudPolicy.Dragons(s);return u+"/"+c;},
                "Rồng trong habitat / chỗ trống · nâng bậc habitat để thêm chỗ","Dragons in habitats / room · upgrade habitats for more");
            // Mailbox: everything waiting to be claimed (CornerHud.Bag), with the claimable count on the label.
            // Round icon buttons on wood discs (V18 icons): mailbox with a count bubble, photo (C), zen (Z), settings.
            var mail=TopIcon("Mail","Thư","Mail","reward",OpenInbox,out inboxLabel);
            inboxCount=CountBadge(mail);
            TopIcon("Photo","Ảnh","Photo","inspect",()=>cozy.Photo.Toggle(),out _);
            TopIcon("Zen","Zen","Zen","rest",()=>cozy.Zen.Toggle(),out _);
            TopIcon("Settings","Cài đặt","Settings","settings",()=>settings.gameObject.SetActive(!settings.gameObject.activeSelf),out _);
        }
        Text inboxCount;

        Button TopIcon(string name,string vi,string en,string icon,UnityEngine.Events.UnityAction run,out Text label)
        {
            var b=RoundButton(topRight,name,vi,en,C(DravioUiTokens.BorderWoodDark),run,out label);
            var le=b.gameObject.AddComponent<LayoutElement>();le.minWidth=le.preferredWidth=44;le.flexibleWidth=0;
            IconOnly(b,label,icon);
            return b;
        }

        void Resource(string name,string vi,string en,System.Func<GameState,string> value,string tipVi,string tipEn)
        {
            var chip=Node(name,topRight);
            chip.gameObject.AddComponent<LayoutElement>().flexibleWidth=1;
            var bg=chip.gameObject.AddComponent<Image>();bg.sprite=rounded;bg.type=Image.Type.Sliced;bg.color=C(DravioUiTokens.SurfaceParchmentAlt);
            var click=chip.gameObject.AddComponent<Button>();
            click.onClick.AddListener(()=>{if(name=="Dragons")OpenInventory(0,0);else if(name=="Food")OpenMarket();else Hint(tipVi,tipEn);});
            var t=Label(chip,16,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            resources.Add((t,value,vi,en));
        }

        void BuildRealmBar()
        {
            realmBar=Node("Realm bar",root);
            Pin(realmBar,Vector2.zero,new Vector2(Margin,Margin),new Vector2(0,Touch));
            var row=realmBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing=8;row.childControlWidth=row.childControlHeight=true;row.childForceExpandWidth=row.childForceExpandHeight=false;
            var fit=realmBar.gameObject.AddComponent<ContentSizeFitter>();fit.horizontalFit=ContentSizeFitter.FitMode.PreferredSize;
            foreach(var (anchor,vi,en) in CornerHudPolicy.Realms)
            {
                var pill=Node(en,realmBar);
                var le=pill.gameObject.AddComponent<LayoutElement>();le.minHeight=le.preferredHeight=Touch;le.minWidth=le.preferredWidth=112;
                var bg=pill.gameObject.AddComponent<Image>();bg.sprite=rounded;bg.type=Image.Type.Sliced;
                pill.gameObject.AddComponent<Outline>().effectColor=C(DravioUiTokens.AccentAntiqueGold,.8f);
                var a=anchor;
                pill.gameObject.AddComponent<Button>().onClick.AddListener(()=>
                {
                    if(CornerHudPolicy.RealmOpen(a,SanctuaryVisualStage.Effective))FocusRealm(a);
                    else OpenVeilCard(VeilOfRealm(a));
                });
                pill.gameObject.AddComponent<Dravio.UI.DravioPressFeedback>();
                var t=Label(pill,15,C(DravioUiTokens.SurfaceParchment),TextAnchor.MiddleCenter,FontStyle.Bold);
                realms.Add((anchor,bg,t,vi,en));
            }
        }

        void BuildActions()
        {
            // Spec 3.1: round wood-rimmed action buttons in the bottom-right corner; the centre stays free for the island.
            actions=Node("Actions",root);
            Pin(actions,new Vector2(1,0),new Vector2(-Margin,Margin),new Vector2(0,DockCell+DockCaption));
            var row=actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing=DravioUiTokens.Gap;row.childControlWidth=row.childControlHeight=true;row.childForceExpandWidth=row.childForceExpandHeight=false;
            row.childAlignment=TextAnchor.LowerRight;
            var fit=actions.gameObject.AddComponent<ContentSizeFitter>();fit.horizontalFit=ContentSizeFitter.FitMode.PreferredSize;
            Action("Inventory","Kho rồng","Dragons",()=>OpenInventory(0,0),s=>true);
            Action("Nest","Ấp trứng","Hatch",()=>OpenNest(0),s=>true);
            Action("Breeding","Lai tạo","Breed",()=>OpenGreenhouse(1),s=>true);
            Action("Build","Xây dựng","Build",OpenBuildingHub,s=>true);
            Action("Market","Cửa hàng","Market",OpenMarket,s=>true);
            Action("Chronicle","Ký sự","Journal",()=>Open(HudPage.Guide),s=>true);
            Action("More","Khác","More",OpenMore,s=>true);
        }

        const float DockCell=62f,DockCaption=24f,DockWidth=74f;
        /// <summary>Care bar bottom edge: above the dock row (Margin + cell + caption) with a small gap.</summary>
        const float CareBottom=Margin+DockCell+DockCaption+8f;

        /// <summary>One dock button: a wood disc with the V18 icon and a small caption plate under it.</summary>
        void Action(string name,string vi,string en,UnityEngine.Events.UnityAction run,System.Func<SanctuaryStage,bool> shown)
        {
            var cell=Node(name,actions);
            var le=cell.gameObject.AddComponent<LayoutElement>();le.minWidth=le.preferredWidth=DockWidth;le.minHeight=le.preferredHeight=DockCell+DockCaption;
            var b=RoundButton(cell,name,vi,en,C(DravioUiTokens.BorderWoodDark),run,out var label);
            Pin((RectTransform)b.transform,new Vector2(.5f,1),Vector2.zero,new Vector2(DockCell,DockCell));
            var o=b.GetComponent<Outline>();if(o!=null){o.effectColor=C(DravioUiTokens.AccentAntiqueGold);o.effectDistance=new Vector2(3,-3);}
            string icon=name switch{"Inventory"=>"inventory","Nest"=>"eggs","Breeding"=>"bond","Build"=>"build","Market"=>"gold","Chronicle"=>"quests",_=>"world"};
            IconOnly(b,label,icon,name=="Market");
            var plate=Node("Caption",cell);Pin(plate,new Vector2(.5f,0),Vector2.zero,new Vector2(DockWidth,DockCaption-2));
            var pi=plate.gameObject.AddComponent<Image>();pi.sprite=rounded;pi.type=Image.Type.Sliced;pi.color=new Color(.30f,.20f,.10f,.9f);pi.raycastTarget=false;
            var caption=Label(plate,13,C(DravioUiTokens.SurfaceParchment),TextAnchor.MiddleCenter,FontStyle.Bold);
            caption.text=ui.Vietnamese?vi:en;
            buttons.Add((cell.gameObject,caption,vi,en,shown));
        }

        void BuildCareBar()
        {
            careBar=Panel("Quick care bar",root,Parchment);
            Pin(careBar,new Vector2(.5f,0),new Vector2(0,CareBottom),new Vector2(640,112));
            careTitle=Label(careBar,19,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            var title=careTitle.rectTransform;
            title.anchorMin=new Vector2(0,1);title.anchorMax=new Vector2(.5f,1);title.pivot=new Vector2(0,1);
            title.offsetMin=new Vector2(16,-38);title.offsetMax=new Vector2(0,-8);
            for(int i=0;i<3;i++)
            {
                float y=-44-i*20;
                var label=Label(careBar,13,Ink2,TextAnchor.MiddleLeft,FontStyle.Normal);
                var lr=label.rectTransform;
                lr.anchorMin=lr.anchorMax=lr.pivot=new Vector2(0,1);lr.anchoredPosition=new Vector2(16,y);lr.sizeDelta=new Vector2(86,18);
                // Best fit + truncate drew nothing when the Vietnamese line ("Năng lượng") was taller than the 18 px box,
                // leaving three unnamed bars. One fixed-size line that may overflow its box is always visible.
                label.resizeTextForBestFit=false;label.verticalOverflow=VerticalWrapMode.Overflow;label.horizontalOverflow=HorizontalWrapMode.Overflow;
                var track=Node("Bar",careBar);track.anchorMin=track.anchorMax=track.pivot=new Vector2(0,1);
                track.anchoredPosition=new Vector2(104,y-2);track.sizeDelta=new Vector2(180,14);
                var tb=track.gameObject.AddComponent<Image>();tb.sprite=rounded;tb.type=Image.Type.Sliced;tb.color=C(DravioUiTokens.SurfaceLocked);
                GameplayAssetArt.Surface(tb,"ui_progress_frame",48,5); // V18 bar frame; the coloured fill sits inside it
                var fill=Node("Fill",track);Stretch(fill);fill.offsetMin=new Vector2(3,3);fill.offsetMax=new Vector2(-3,-3);
                var fi=fill.gameObject.AddComponent<Image>();fi.sprite=rounded;fi.type=Image.Type.Sliced;fi.color=C(DravioUiTokens.StatusSuccess);
                fill.anchorMax=new Vector2(1,1);
                bars.Add((label,fi));
            }
            var buttonsRow=Node("Care actions",careBar);
            buttonsRow.anchorMin=new Vector2(.5f,0);buttonsRow.anchorMax=new Vector2(1,1);
            buttonsRow.offsetMin=new Vector2(0,12);buttonsRow.offsetMax=new Vector2(-44,-12);
            var row=buttonsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing=8;row.childControlWidth=row.childControlHeight=true;row.childForceExpandWidth=row.childForceExpandHeight=true;
            var careContent=CareContent();
            feedButton=FindButton(careContent,"Feed");petButton=FindButton(careContent,"Pet");
            CareAction(buttonsRow,"Feed",()=>{if(feedButton!=null&&feedButton.interactable)feedButton.onClick.Invoke();else Hint("Chưa thể cho ăn lúc này","Feeding is unavailable right now");},out feedText);
            CareAction(buttonsRow,"Pet",()=>{if(petButton!=null&&petButton.interactable)petButton.onClick.Invoke();else Hint("Rồng chưa thể được vuốt ve","Petting is unavailable right now");},out var petText);
            petText.text="Vuốt ve";
            CareAction(buttonsRow,"Passport",()=>OpenPassport(living!=null?living.SelectedUid:null),out var passText);
            passText.text="Hộ chiếu";
            careTexts=new[]{feedText,petText,passText};
            // Small corner buttons: more care (the Care page) and close.
            var more=RoundButton(careBar,"More care","Thêm","More",C(DravioUiTokens.BorderWoodLight),()=>Open(HudPage.Care),out moreText);
            Pin((RectTransform)more.transform,new Vector2(1,1),new Vector2(-6,-6),new Vector2(34,34));moreText.fontSize=20;
            var close=RoundButton(careBar,"Close care","x","x",C(DravioUiTokens.ActionWarmDanger),()=>dismissed=living!=null?living.SelectedUid:null,out var closeText);
            Pin((RectTransform)close.transform,new Vector2(1,0),new Vector2(-6,6),new Vector2(34,34));closeText.fontSize=14;
            if(GameplayAssetArt.Surface((Image)close.targetGraphic,"ui_btn_close",0)){((Image)close.targetGraphic).preserveAspect=true;closeText.enabled=false;}
            IconOnly(more,moreText,"care");
            careBar.gameObject.SetActive(false);
        }
        Text[] careTexts;
        RectTransform hintPlate;
        Text moreText;

        void CareAction(Transform parent,string name,UnityEngine.Events.UnityAction run,out Text label)
        {
            var b=RoundButton(parent,name,name,name,C(DravioUiTokens.ActionTealPrimary),run,out label);
            b.GetComponent<Image>().sprite=rounded;b.GetComponent<Image>().type=Image.Type.Sliced;
            label.fontSize=15;
            GameplayAssetArt.Surface((Image)b.targetGraphic,"ui_btn_primary",88,12);
            GameplayAssetArt.ButtonIcon(b,label,name=="Feed"?"feed":name=="Pet"?"pet":"biology",false,true);
        }

        void BuildSettings()
        {
            settings=Panel("Settings",root,Parchment);
            Pin(settings,new Vector2(1,1),new Vector2(-Margin,-Margin-64),new Vector2(260,232));
            var col=settings.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding=new RectOffset(14,14,12,12);col.spacing=8;col.childControlWidth=col.childControlHeight=true;col.childForceExpandWidth=true;col.childForceExpandHeight=false;
            var lang=RoundButton(settings,"Language","English","Tiếng Việt",C(DravioUiTokens.ActionTealPrimary),()=>ui.ToggleLanguage(),out langText);
            lang.GetComponent<Image>().sprite=rounded;lang.GetComponent<Image>().type=Image.Type.Sliced;
            lang.gameObject.AddComponent<LayoutElement>().preferredHeight=Touch;Skin(lang,Look.Primary);
            // Full settings card: volume, graphics, language, new game (DravioSettingsPanel), on the cozy overlay canvas.
            var more=RoundButton(settings,"More settings","Cài đặt khác…","More settings…",C(DravioUiTokens.BorderWoodDark),OpenFullSettings,out moreSettingsText);
            more.GetComponent<Image>().sprite=rounded;more.GetComponent<Image>().type=Image.Type.Sliced;
            more.gameObject.AddComponent<LayoutElement>().preferredHeight=44;Skin(more,Look.Secondary);
            // FPS box for testing on real phones (F3 on desktop); DravioFpsOverlay remembers the choice per device.
            var fps=RoundButton(settings,"FPS","Hiện FPS","Show FPS",C(DravioUiTokens.BorderWoodLight),DravioFpsOverlay.Toggle,out fpsText);
            fps.GetComponent<Image>().sprite=rounded;fps.GetComponent<Image>().type=Image.Type.Sliced;
            fps.gameObject.AddComponent<LayoutElement>().preferredHeight=44;Skin(fps,Look.Secondary);
            var closeSettings=RoundButton(settings,"Close settings","Đóng","Close",C(DravioUiTokens.BorderWoodLight),()=>settings.gameObject.SetActive(false),out closeSettingsText);
            closeSettings.GetComponent<Image>().sprite=rounded;closeSettings.GetComponent<Image>().type=Image.Type.Sliced;
            closeSettings.gameObject.AddComponent<LayoutElement>().preferredHeight=44;Skin(closeSettings,Look.Secondary);
            settings.gameObject.SetActive(false);
        }
        Text langText,closeSettingsText,moreSettingsText,fpsText;

        void OpenFullSettings()
        {
            settings.gameObject.SetActive(false);
            DravioSettingsPanel.Open(new DravioSettingsPanel.Context
            {
                Parent=cozy.Root,Font=font,Rounded=rounded,Circle=circle,Host=host,Ui=ui,
                OnNewGame=()=>{DravioTitleScreen.SkipOnce=true;var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                    if(sc.buildIndex>=0)UnityEngine.SceneManagement.SceneManager.LoadScene(sc.buildIndex);else UnityEngine.SceneManagement.SceneManager.LoadScene(sc.name);},
            });
        }

        // ---------------- refresh ----------------

        void Refresh()
        {
            var s=host.Session?.State;
            bool vi=ui.Vietnamese;
            var stage=SanctuaryVisualStage.Effective;
            bool modal=!ui.Collapsed || ModalOpen,build=hud.BuildModeOn;
            // Spec 3.6: build mode keeps only the top-right resources; a modal keeps the top bar only.
            topLeft.gameObject.SetActive(!build);
            passport.SetActive(!build && !modal && s!=null && PassportPolicy.Browsable(s).Count>0);
            realmBar.gameObject.SetActive(false); // realm access moves into the More menu; no overlap with the main dock
            actions.gameObject.SetActive(!modal && !build && !cozy.Busy); // build mode / decoration tray carry their own Done button
            if(s==null){levelText.text="–";nameText.text=vi?"Đang mở khu bảo tồn…":"Opening the sanctuary…";careBar.gameObject.SetActive(false);return;}

            int lv=CornerHudPolicy.Level(s);
            levelText.text=lv.ToString();
            ring.fillAmount=CornerHudPolicy.LevelProgress(s);
            // Two short lines: the passport button now shares the badge, so the long name wrapped to three.
            nameText.text="Dravio\n"+(vi?"Cấp ":"Level ")+lv+" · "+Mathf.RoundToInt(ring.fillAmount*100)+"%";
            passport.GetComponentInChildren<Text>(true).text=vi?"Hộ chiếu":"Passport";
            foreach(var r in resources)r.text.text=(vi?r.vi:r.en)+"\n"+r.value(s);
            // Resources share the top row with the badge: shrink on narrow canvases (960 on phones) instead of overlapping it.
            float row=Mathf.Clamp(root.rect.width-Margin-300-DravioUiTokens.Gap-Margin,480f,630f);
            if(Mathf.Abs(topRight.sizeDelta.x-row)>.5f)topRight.sizeDelta=new Vector2(row,56);
            foreach(var r in realms)
            {
                bool open=CornerHudPolicy.RealmOpen(r.anchor,stage);
                bool current=open && hud.Camera3D!=null && hud.Camera3D.InDiorama && hud.Camera3D.Anchor==r.anchor;
                r.bg.color=current?C(DravioUiTokens.ActionUnlockGold):open?C(DravioUiTokens.BorderWoodDark):C(DravioUiTokens.SurfaceLocked);
                r.label.color=current?Ink2:open?C(DravioUiTokens.SurfaceParchment):Ink2;
                r.label.text=(vi?r.vi:r.en)+(open?"":(vi?" · mây":" · cloud"));
            }
            foreach(var b in buttons)
            {
                b.go.SetActive(b.shown(stage));
                b.label.text=(vi?b.vi:b.en);
                if(b.go.name=="Build" && !hud.CanBuild)b.label.text+=(vi?" · khóa":" · locked");
            }
            langText.text=vi?"English":"Tiếng Việt";
            moreSettingsText.text=vi?"Cài đặt khác…":"More settings…";
            closeSettingsText.text=vi?"Đóng":"Close";
            fpsText.text=DravioFpsOverlay.Shown?(vi?"Ẩn FPS":"Hide FPS"):(vi?"Hiện FPS":"Show FPS");
            moreText.text="+";

            // Quick care bar: a selected dragon, nothing else open.
            string uid=living!=null?living.SelectedUid:null;
            if(uid!=dismissed && dismissed!=null && uid==null)dismissed=null;
            var d=uid!=null?s.FindDragon(uid):null;
            bool care=d!=null && d.Location.Kind==LocationKind.Zone && uid!=dismissed && !modal && !build;
            careBar.gameObject.SetActive(care);
            if(care)
            {
                careTitle.text=CornerHudPolicy.Title(s,d,vi);
                var values=CornerHudPolicy.Bars(d);
                for(int i=0;i<bars.Count && i<values.Count;i++)
                {
                    bars[i].label.text=vi?values[i].vi:values[i].en;
                    var f=(RectTransform)bars[i].fill.transform;f.anchorMax=new Vector2(Mathf.Clamp01(values[i].value),1);
                    bars[i].fill.color=values[i].value<.4f?C(DravioUiTokens.ActionWarmDanger):C(DravioUiTokens.StatusSuccess);
                }
                careTexts[0].text=CornerHudPolicy.FeedLabel(s,vi);
                careTexts[1].text=vi?"Vuốt ve":"Pet";
                careTexts[2].text=vi?"Hộ chiếu":"Passport";
            }
            if(hintPlate!=null && Time.unscaledTime>hintUntil)hintPlate.gameObject.SetActive(false);
        }

        // ---------------- actions ----------------

        void OnDestroy(){ResetCloudBackup();Dravio.LivingWorld.DragonLifeCues.HiddenByModal=false;}

        void Open(HudPage page)
        {
            CloseModal(true);
            settings.gameObject.SetActive(false);
            if(!ui.Collapsed && ui.CurrentPage==(int)page){ui.SetCollapsed(true);return;}
            ui.SelectPage((int)page);
        }

        void FocusRealm(DioramaAnchor a)
        {
            var cam=hud.Camera3D;
            bool vi=ui.Vietnamese;
            if(cam==null || !cam.TryFocus(a))
            {
                Hint("Mây còn che vùng này: hoàn thành điều kiện để vén mây","Clouds still cover this realm: meet its requirements first");
                return;
            }
            // Short orientation hints describe existing activities, not promised new mechanics.
            switch(a)
            {
                case DioramaAnchor.Meadow:Hint("Sân Rồng · chăm sóc, ấp trứng, Nhà kính","Dragon courtyard · care, hatch, greenhouse");break;
                case DioramaAnchor.AquaticAbyss:Hint("Thủy Vực · Bãi Cát → San Hô → Vực Pha Lê","Aquatic · coast → reef → crystal abyss");break;
                case DioramaAnchor.SkyAstral:Hint("Tầng Gió · Cối Xay → Đảo Đôi → Tinh Tú","Sky · windmill → twins → astral portal");break;
                case DioramaAnchor.RuinedPlateau:Hint("Phế Tích · dấu tích cổ xưa","Ruins · ancient remains");break;
                default:Hint("Sân Rồng ở giữa · Thủy Vực trái · Tinh Tú sau phải","Courtyard centre · aquatic left · astral upper right");break;
            }
        }

        void Hint(string vi,string en)
        {
            hintText.text=ui.Vietnamese?vi:en;
            hintPlate.SetAsLastSibling();
            hintPlate.gameObject.SetActive(true);
            hintUntil=Time.unscaledTime+3.5f;
        }

        Transform CareContent()
        {
            var stack=new Stack<Transform>();stack.Push(ui.Panel);
            while(stack.Count>0)
            {
                var t=stack.Pop();
                if(t.name=="Care" && t.Find("Viewport/Content") is Transform c)return c;
                for(int i=0;i<t.childCount;i++)stack.Push(t.GetChild(i));
            }
            return null;
        }

        static Button FindButton(Transform content,string name)
        {
            if(content==null)return null;
            foreach(var b in content.GetComponentsInChildren<Button>(true))if(b.name==name)return b;
            return null;
        }

        // ---------------- widgets ----------------

        static RectTransform Node(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform));
            go.transform.SetParent(parent,false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}

        static void Pin(RectTransform r,Vector2 corner,Vector2 offset,Vector2 size)
        {
            r.anchorMin=r.anchorMax=r.pivot=corner;r.anchoredPosition=offset;r.sizeDelta=size;
        }

        RectTransform Panel(string name,Transform parent,Color fill)
        {
            var r=Node(name,parent);
            var img=r.gameObject.AddComponent<Image>();img.sprite=rounded;img.type=Image.Type.Sliced;img.color=fill;
            // Main panels retain readable parchment fallback; use authored header/card skins where appropriate.
            if(name=="Resources" || name=="Quick care bar")GameplayAssetArt.Surface(img,"ui_card",88,16);
            var o=r.gameObject.AddComponent<Outline>();o.effectColor=C(DravioUiTokens.BorderWoodDark);o.effectDistance=new Vector2(3,-3);
            return r;
        }

        Text Label(Transform parent,int size,Color color,TextAnchor align,FontStyle style)
        {
            var r=Node("Text",parent);Stretch(r);r.offsetMin=new Vector2(6,2);r.offsetMax=new Vector2(-6,-2);
            var t=r.gameObject.AddComponent<Text>();
            t.font=font;t.fontSize=size;t.color=color;t.alignment=align;t.fontStyle=style;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=11;t.resizeTextMaxSize=size;
            return t;
        }

        Button RoundButton(Transform parent,string name,string vi,string en,Color fill,UnityEngine.Events.UnityAction run,out Text label)
        {
            var r=Node(name,parent);
            var img=r.gameObject.AddComponent<Image>();img.sprite=circle;img.color=fill;
            var o=r.gameObject.AddComponent<Outline>();o.effectColor=C(DravioUiTokens.AccentAntiqueGold,.9f);o.effectDistance=new Vector2(2,-2);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=img;b.onClick.AddListener(run);
            var colors=b.colors;colors.highlightedColor=new Color(1,1,1,.92f);colors.pressedColor=new Color(.85f,.85f,.85f);b.colors=colors;
            r.gameObject.AddComponent<Dravio.UI.DravioPressFeedback>();
            label=Label(r,14,C(DravioUiTokens.SurfaceParchment),TextAnchor.MiddleCenter,FontStyle.Bold);
            label.text=ui.Vietnamese?vi:en;
            return b;
        }
    }
}
