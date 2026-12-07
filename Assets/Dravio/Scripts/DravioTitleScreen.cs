using System.Collections.Generic;
using Dravio.Platform;
using Dravio.Platform.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// The first thing a player sees: the Dravio title over the 3D island (camera drifting slowly), with
    /// Continue / Start, New game (confirmed), Settings and, on desktop, Quit. When the save cannot be used
    /// (<see cref="TitleScreenPolicy"/>: unreadable, newer version, read-only, conflict) the title explains it and offers the
    /// only safe actions instead of leaving a blank screen. Added at scene load to the 3D game scene (a session host and a
    /// perspective main camera); shown once per app launch. Presentation only: the session decides, this asks.
    /// </summary>
    public sealed class DravioTitleScreen : MonoBehaviour
    {
        /// <summary>Set before reloading the scene after "New game": go straight into the new sanctuary.</summary>
        public static bool SkipOnce;
        static bool shownThisLaunch;

        DravioSessionHost host;
        FantasyPreviewUI ui;
        IslandHud hud;
        Canvas canvas;
        RectTransform root, content;
        readonly List<Canvas> hidden = new List<Canvas>();
        TitleMode shownMode = (TitleMode)(-1);
        bool shownVi, closing, settingsOpen;
        float seconds;

        public static bool Open { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSceneInstall()
        {
            shownThisLaunch=false; SkipOnce=false; Open=false; CozyOverlay.Hidden=false;
            SceneManager.sceneLoaded -= OnSingleSceneLoaded;
            SceneManager.sceneLoaded += OnSingleSceneLoaded;
        }
        static void OnSingleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if(mode==LoadSceneMode.Single) Install();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (SkipOnce) { SkipOnce = false; shownThisLaunch = true; Open=false; CozyOverlay.Hidden=false; return; }
            if (shownThisLaunch || FindAnyObjectByType<DravioTitleScreen>() != null) return;
            var hosts = FindObjectsByType<DravioSessionHost>(FindObjectsInactive.Exclude);
            var cam = Camera.main;
            if (hosts.Length != 1 || cam == null || cam.orthographic) return; // only the 3D game scene
            shownThisLaunch = true;
            var go = new GameObject("Dravio Title Screen");
            var t = go.AddComponent<DravioTitleScreen>();
            t.host = hosts[0];
        }

        void Start()
        {
            ui = FindAnyObjectByType<FantasyPreviewUI>();
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 700;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            // Use the supplied scenic background when present. Keep the 3D island fallback.
            var art=Resources.Load<Sprite>("TitleScreen/T_Dravio_ScenicBackdrop_16x9");
            if(art!=null)
            {
                var background=DravioSettingsPanel.Node("Scenic backdrop",transform);DravioSettingsPanel.Stretch(background);
                var img=background.gameObject.AddComponent<Image>();img.sprite=art;img.raycastTarget=false;
                var fitter=background.gameObject.AddComponent<AspectRatioFitter>();fitter.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio=art.rect.width/art.rect.height;
            }
            // Soft vignette so the island reads as a backdrop: full screen, under the notch too.
            var vignette = DravioSettingsPanel.Node("Vignette", transform); DravioSettingsPanel.Stretch(vignette);
            vignette.gameObject.AddComponent<Image>().color = C(DravioUiTokens.BackdropDim, .46f);
            root = DravioSettingsPanel.Node("Title", transform); DravioSettingsPanel.Stretch(root);
            FitSafeArea();
            Open = true;
            CozyOverlay.Hidden = true;
            HideOtherCanvases();
        }

        void Update()
        {
            if (closing) return;
            seconds += Time.unscaledDeltaTime;
            if (Screen.safeArea != safe) FitSafeArea();
            // Android Back: closes the settings / confirm card first; on the bare title screen it falls through to MobileBack,
            // which sends the app to the background like every Android app's first screen.
            if (MobileBack.Pressed && !MobileBack.ConsumedThisFrame && DravioSettingsPanel.CloseTopmost()) MobileBack.Consume();
            HideOtherCanvases();
            DriftCamera();
            if (hud == null) hud = FindAnyObjectByType<IslandHud>();
            var session = host != null ? host.Session : null;
            var mode = session != null ? TitleScreenPolicy.ModeOf(session.Status) : TitleMode.Loading;
            bool vi = ui == null || ui.Vietnamese;
            if ((mode != shownMode || vi != shownVi) && !settingsOpen) Build(mode, vi, session);
        }

        // ---------------- layout ----------------

        DravioSettingsPanel.Context Ctx() => new DravioSettingsPanel.Context
        {
            Parent = root, Font = FontOf(), Rounded = hud != null ? hud.RoundedSprite : null, Circle = hud != null ? hud.CircleSprite : null,
            Host = host, Ui = ui,
            OnClose = () => { settingsOpen = false; shownMode = (TitleMode)(-1); },
            OnNewGame = ReloadIntoNewGame,
        };

        Font FontOf()
        {
            if (hud != null && hud.HudFont != null) return hud.HudFont;
            if (ui != null && ui.SafeRoot != null) foreach (var t in ui.SafeRoot.GetComponentsInChildren<Text>(true)) if (t.font != null) return t.font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Color C(DravioPalette.Rgb c, float a = 1f) => new Color(c.R / 255f, c.G / 255f, c.B / 255f, a);

        internal static void BuildBrandHeader(Transform content,Font font,bool vi)
        {
            var title = DravioSettingsPanel.Node("Logo", content);
            DravioSettingsPanel.Pin(title, new Vector2(.5f, 1f), new Vector2(0, -94), new Vector2(900, 148));
            var logo = title.gameObject.AddComponent<Text>();
            logo.font = font; logo.fontSize = 112; logo.fontStyle = FontStyle.Bold; logo.alignment = TextAnchor.MiddleCenter;
            logo.color = C(DravioUiTokens.SurfaceParchment); logo.text = "DRAVIO"; logo.raycastTarget = false;
            var shadow = title.gameObject.AddComponent<Outline>(); shadow.effectColor = C(DravioUiTokens.BorderWoodDark); shadow.effectDistance = new Vector2(5, -5);
            var sub = DravioSettingsPanel.Node("Tagline", content);
            DravioSettingsPanel.Pin(sub, new Vector2(.5f, 1f), new Vector2(0, -246), new Vector2(900, 48));
            var tagline = sub.gameObject.AddComponent<Text>();
            tagline.font = font; tagline.fontSize = 28; tagline.alignment = TextAnchor.MiddleCenter; tagline.raycastTarget = false;
            tagline.color = C(DravioUiTokens.SurfaceParchment, .95f);
            tagline.text = vi ? "Khu bảo tồn rồng ấm áp" : "A cozy dragon sanctuary";

        }
        void Build(TitleMode mode, bool vi, GameSession session)
        {
            shownMode = mode; shownVi = vi;
            if (content != null) Destroy(content.gameObject);
            var ctx = Ctx();
            content = DravioSettingsPanel.Node("Content", root); DravioSettingsPanel.Stretch(content);

            BuildBrandHeader(content,ctx.Font,vi);

            var menu = DravioSettingsPanel.Panel(ctx, "Menu", content, C(DravioUiTokens.SurfaceParchment, .96f));
            DravioSettingsPanel.Pin(menu, new Vector2(.5f, 0f), new Vector2(0, 70), new Vector2(570, 400));
            var col = menu.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(32, 32, 24, 24); col.spacing = 12; col.childAlignment = TextAnchor.MiddleCenter;
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;
            var parchment = C(DravioUiTokens.SurfaceParchment); var ink = C(DravioUiTokens.TextInkPrimary);
            bool mobile = Application.isMobilePlatform, web = Application.platform == RuntimePlatform.WebGLPlayer;

            switch (mode)
            {
                case TitleMode.Loading:
                    DravioSettingsPanel.Label(ctx, menu, TitleScreenPolicy.Message(mode, vi), 22, ink, FontStyle.Italic, 300);
                    break;
                case TitleMode.Menu:
                    DravioSettingsPanel.Pill(ctx, menu, TitleScreenPolicy.PlayLabel(session.LoadedFrom, vi), C(DravioUiTokens.ActionTealPrimary), parchment, Close, 520);
                    if (TitleScreenPolicy.ShowNewGame(mode, session.LoadedFrom))
                        DravioSettingsPanel.Pill(ctx, menu, vi ? "Chơi mới" : "New game", C(DravioUiTokens.BorderWoodDark), parchment,
                            () => DravioSettingsPanel.Confirm(ctx, content, TitleScreenPolicy.NewGameConfirm(vi), () => { if (session.ResetToNewGame()) ReloadIntoNewGame(); }), 520);
                    DravioSettingsPanel.Pill(ctx, menu, vi ? "Cài đặt" : "Settings", C(DravioUiTokens.BorderWoodLight), parchment, OpenSettings, 520);
                    if (TitleScreenPolicy.ShowQuit(mobile, web))
                        DravioSettingsPanel.Pill(ctx, menu, vi ? "Thoát" : "Quit", C(DravioUiTokens.SurfaceLocked), ink, Quit, 520);
                    break;
                default:
                    DravioSettingsPanel.Label(ctx, menu, TitleScreenPolicy.Message(mode, vi), 19, ink, FontStyle.Normal, 170);
                    if (mode == TitleMode.Recover)
                        DravioSettingsPanel.Pill(ctx, menu, vi ? "Bắt đầu lại" : "Start over", C(DravioUiTokens.ActionWarmDanger), parchment,
                            () => DravioSettingsPanel.Confirm(ctx, content, vi ? "Bắt đầu một khu bảo tồn mới?" : "Start a new sanctuary?", () => session.StartFresh()), 520);
                    else if (mode == TitleMode.ReadOnly)
                        DravioSettingsPanel.Pill(ctx, menu, vi ? "Chỉ xem" : "Look around", C(DravioUiTokens.ActionTealPrimary), parchment, Close, 520);
                    else if (mode == TitleMode.Conflict)
                        DravioSettingsPanel.Pill(ctx, menu, vi ? "Tải lại" : "Reload", C(DravioUiTokens.ActionTealPrimary), parchment, ReloadScene, 520);
                    if (TitleScreenPolicy.ShowQuit(mobile, web) || mode == TitleMode.NeedsUpdate)
                        DravioSettingsPanel.Pill(ctx, menu, vi ? "Thoát" : "Quit", C(DravioUiTokens.SurfaceLocked), ink, Quit, 520);
                    break;
            }
            var version = DravioSettingsPanel.Node("Version", content);
            DravioSettingsPanel.Pin(version, new Vector2(1f, 0f), new Vector2(-24, 16), new Vector2(400, 30));
            var vt = version.gameObject.AddComponent<Text>();
            vt.font = ctx.Font; vt.fontSize = 16; vt.alignment = TextAnchor.LowerRight; vt.raycastTarget = false;
            vt.color = C(DravioUiTokens.SurfaceParchment, .8f); vt.text = "v" + Application.version;
        }

        Rect safe;

        /// <summary>Keeps the logo, menu and version label out of the notch / rounded corners / gesture bar.</summary>
        void FitSafeArea()
        {
            safe = Screen.safeArea;
            if (root == null || Screen.width <= 0 || Screen.height <= 0) return;
            root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            root.offsetMin = root.offsetMax = Vector2.zero;
        }

        void OpenSettings()
        {
            settingsOpen = true;
            DravioSettingsPanel.Open(Ctx());
        }

        // ---------------- actions ----------------

        void Close()
        {
            closing = true; Open = false;
            foreach (var c in hidden) if (c != null) c.enabled = true;
            hidden.Clear();
            CozyOverlay.Hidden = false;
            var cam = hud != null ? hud.Camera3D : FindAnyObjectByType<IslandCamera>();
            if (cam != null && cam.PoseOverride == (System.Func<DioramaCameraPose, float, DioramaCameraPose>)Drift) cam.PoseOverride = null;
            Destroy(gameObject);
        }

        void ReloadIntoNewGame()
        {
            SkipOnce = true;
            ReloadScene();
        }

        static void ReloadScene()
        {
            if (!SkipOnce) shownThisLaunch=false;
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------------- background ----------------

        void HideOtherCanvases()
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                if (c != canvas && c.isRootCanvas && c.enabled) { c.enabled = false; hidden.Add(c); }
        }

        DioramaCameraPose Drift(DioramaCameraPose pose, float dt) => ZenModePolicy.Drift(pose, seconds);

        void DriftCamera()
        {
            var cam = hud != null ? hud.Camera3D : null;
            if (cam != null && cam.InDiorama && cam.PoseOverride == null) cam.PoseOverride = Drift;
        }

        void OnDestroy()
        {
            if (!closing) { foreach (var c in hidden) if (c != null) c.enabled = true; CozyOverlay.Hidden = false; Open = false; }
        }
    }
}
