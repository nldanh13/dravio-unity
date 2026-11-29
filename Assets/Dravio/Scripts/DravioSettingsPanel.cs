using System;
using Dravio.Audio;
using Dravio.Platform;
using Dravio.Platform.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Full settings card shared by the title screen and the HUD gear: master / music / ambience / effects volume (saved by
    /// <see cref="DravioAudioMixerBridge"/>), graphics tier (<see cref="DravioQualityController"/>), language, and
    /// "New game" (confirmed; the old progress moves to backup1, see <see cref="GameSession.ResetToNewGame"/>).
    /// Built from code on any canvas; colours from <see cref="DravioUiTokens"/>.
    /// </summary>
    public static class DravioSettingsPanel
    {
        public sealed class Context
        {
            public Transform Parent;
            public Font Font;
            public Sprite Rounded, Circle;
            public DravioSessionHost Host;
            public FantasyPreviewUI Ui;
            public Action OnClose;
            /// <summary>Called after a confirmed new game (the caller reloads the scene).</summary>
            public Action OnNewGame;
            public bool Vietnamese => Ui == null || Ui.Vietnamese;
        }

        static Color C(DravioPalette.Rgb c, float a = 1f) => new Color(c.R / 255f, c.G / 255f, c.B / 255f, a);

        static readonly System.Collections.Generic.List<(GameObject go, Action close)> open = new System.Collections.Generic.List<(GameObject, Action)>();

        /// <summary>Android Back / Escape: closes the topmost settings or confirm card. False when none is open.</summary>
        public static bool CloseTopmost()
        {
            for (int i = open.Count - 1; i >= 0; i--)
            {
                var (go, close) = open[i];
                open.RemoveAt(i);
                if (go != null) { close(); return true; }
            }
            return false;
        }

        /// <summary>Opens the card (and a dim backdrop) under <see cref="Context.Parent"/>. Returns its root, destroyed on close.</summary>
        public static GameObject Open(Context ctx)
        {
            var root = Node("Settings (full)", ctx.Parent); Stretch(root);
            var dim = root.gameObject.AddComponent<Image>(); dim.color = C(DravioUiTokens.BackdropDim, DravioUiTokens.BackdropAlpha);
            void Close() { if (root != null) UnityEngine.Object.Destroy(root.gameObject); ctx.OnClose?.Invoke(); }
            open.Add((root.gameObject, Close));
            root.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            Build(ctx, root, Close);
            return root.gameObject;
        }

        static void Build(Context ctx, RectTransform root, Action close)
        {
            bool vi = ctx.Vietnamese;
            var card = Panel(ctx, "Card", root, C(DravioUiTokens.SurfaceParchment));
            Pin(card, new Vector2(.5f, .5f), Vector2.zero, new Vector2(720, 660));
            card.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // taps on the card stay on it
            var col = card.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(36, 36, 28, 28); col.spacing = 12; col.childAlignment = TextAnchor.UpperCenter;
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;
            var ink = C(DravioUiTokens.TextInkPrimary);

            Label(ctx, card, vi ? "Cài đặt" : "Settings", 30, ink, FontStyle.Bold, 44);

            // Volume
            var bridge = DravioAudioMixerBridge.Instance;
            if (bridge == null) Label(ctx, card, vi ? "Âm thanh chưa sẵn sàng." : "Audio is not ready yet.", 16, C(DravioUiTokens.TextInkSecondary), FontStyle.Italic, 28);
            else
            {
                VolumeRow(ctx, card, vi ? "Tổng" : "Master", bridge, AudioBus.Master);
                VolumeRow(ctx, card, vi ? "Nhạc nền" : "Music", bridge, AudioBus.Music);
                VolumeRow(ctx, card, vi ? "Môi trường" : "Ambience", bridge, AudioBus.Ambience);
                VolumeRow(ctx, card, vi ? "Hiệu ứng" : "Effects", bridge, AudioBus.SfxGameplay, AudioBus.SfxDragons, AudioBus.SfxUi);
            }

            // Graphics tier
            var quality = UnityEngine.Object.FindAnyObjectByType<DravioQualityController>();
            var tiers = Row(card, 56);
            Label(ctx, tiers, vi ? "Đồ họa" : "Graphics", 18, ink, FontStyle.Bold, 56, 150);
            foreach (var (tier, nvi, nen) in new[] { (DravioQualityTier.Low, "Thấp", "Low"), (DravioQualityTier.Medium, "Vừa", "Medium"), (DravioQualityTier.High, "Cao", "High") })
            {
                var t = tier;
                bool on = DravioQualityRuntime.Current == tier;
                var b = Pill(ctx, tiers, vi ? nvi : nen, on ? C(DravioUiTokens.ActionTealPrimary) : C(DravioUiTokens.SurfaceParchmentAlt),
                    on ? C(DravioUiTokens.SurfaceParchment) : ink, () => { if (quality != null) quality.SetTier(t); Rebuild(ctx, root, close); }, 150);
                b.interactable = quality != null;
            }

            // Language
            var lang = Row(card, 56);
            Label(ctx, lang, vi ? "Ngôn ngữ" : "Language", 18, ink, FontStyle.Bold, 56, 150);
            Pill(ctx, lang, vi ? "Tiếng Việt ✓" : "Tiếng Việt", vi ? C(DravioUiTokens.ActionTealPrimary) : C(DravioUiTokens.SurfaceParchmentAlt),
                vi ? C(DravioUiTokens.SurfaceParchment) : ink, () => { if (ctx.Ui != null && !ctx.Ui.Vietnamese) ctx.Ui.ToggleLanguage(); Rebuild(ctx, root, close); }, 220);
            Pill(ctx, lang, vi ? "English" : "English ✓", !vi ? C(DravioUiTokens.ActionTealPrimary) : C(DravioUiTokens.SurfaceParchmentAlt),
                !vi ? C(DravioUiTokens.SurfaceParchment) : ink, () => { if (ctx.Ui != null && ctx.Ui.Vietnamese) ctx.Ui.ToggleLanguage(); Rebuild(ctx, root, close); }, 220);

            // New game, close
            var session = ctx.Host != null ? ctx.Host.Session : null;
            var bottom = Row(card, 64);
            if (session != null && session.Status == SessionStatus.Ready && TitleScreenPolicy.HasProgress(session.LoadedFrom) && ctx.OnNewGame != null)
                Pill(ctx, bottom, vi ? "Chơi mới…" : "New game…", C(DravioUiTokens.ActionWarmDanger), C(DravioUiTokens.SurfaceParchment),
                    () => Confirm(ctx, root, TitleScreenPolicy.NewGameConfirm(vi), () => { if (session.ResetToNewGame()) ctx.OnNewGame(); }), 260);
            Pill(ctx, bottom, vi ? "Đóng" : "Close", C(DravioUiTokens.BorderWoodLight), C(DravioUiTokens.SurfaceParchment), () => close(), 200);
        }

        static void Rebuild(Context ctx, RectTransform root, Action close)
        {
            for (int i = root.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(root.GetChild(i).gameObject);
            Build(ctx, root, close);
        }

        static void VolumeRow(Context ctx, Transform card, string name, DravioAudioMixerBridge bridge, params AudioBus[] buses)
        {
            var row = Row(card, 44);
            var label = Label(ctx, row, "", 17, C(DravioUiTokens.TextInkPrimary), FontStyle.Bold, 44, 190);
            float v = bridge.Volume(buses[0]);
            label.text = TitleScreenPolicy.VolumeLabel(name, v);
            MakeSlider(ctx, row, v, x => { foreach (var b in buses) bridge.SetVolume(b, x); label.text = TitleScreenPolicy.VolumeLabel(name, x); });
        }

        /// <summary>Small yes / no card on top of the settings card.</summary>
        public static void Confirm(Context ctx, Transform parent, string message, Action yes)
        {
            bool vi = ctx.Vietnamese;
            var root = Node("Confirm", parent); Stretch(root);
            open.Add((root.gameObject, () => { if (root != null) UnityEngine.Object.Destroy(root.gameObject); }));
            root.gameObject.AddComponent<Image>().color = C(DravioUiTokens.BackdropDim, .35f);
            var card = Panel(ctx, "Card", root, C(DravioUiTokens.SurfaceParchment));
            Pin(card, new Vector2(.5f, .5f), Vector2.zero, new Vector2(620, 270));
            var col = card.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(30, 30, 26, 22); col.spacing = 16; col.childControlWidth = col.childControlHeight = true;
            col.childForceExpandWidth = true; col.childForceExpandHeight = false;
            Label(ctx, card, message, 18, C(DravioUiTokens.TextInkPrimary), FontStyle.Normal, 130);
            var row = Row(card, 60);
            Pill(ctx, row, vi ? "Đồng ý" : "Yes", C(DravioUiTokens.ActionWarmDanger), C(DravioUiTokens.SurfaceParchment), () => { UnityEngine.Object.Destroy(root.gameObject); yes(); }, 220);
            Pill(ctx, row, vi ? "Thôi" : "Cancel", C(DravioUiTokens.BorderWoodLight), C(DravioUiTokens.SurfaceParchment), () => UnityEngine.Object.Destroy(root.gameObject), 200);
        }

        // ---------------- widgets ----------------

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        public static void Pin(RectTransform r, Vector2 corner, Vector2 offset, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = corner; r.anchoredPosition = offset; r.sizeDelta = size; }

        public static RectTransform Panel(Context ctx, string name, Transform parent, Color fill)
        {
            var r = Node(name, parent);
            var img = r.gameObject.AddComponent<Image>(); img.color = fill;
            if (ctx.Rounded != null) { img.sprite = ctx.Rounded; img.type = Image.Type.Sliced; }
            var o = r.gameObject.AddComponent<Outline>(); o.effectColor = C(DravioUiTokens.BorderWoodDark); o.effectDistance = new Vector2(3, -3);
            return r;
        }

        static RectTransform Row(Transform parent, float height)
        {
            var r = Node("Row", parent);
            r.gameObject.AddComponent<LayoutElement>().minHeight = height;
            var row = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10; row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = false; row.childForceExpandHeight = false;
            return r;
        }

        public static UnityEngine.UI.Text Label(Context ctx, Transform parent, string text, int size, Color color, FontStyle style, float height, float width = 0f)
        {
            var r = Node("Text", parent);
            var le = r.gameObject.AddComponent<LayoutElement>(); le.minHeight = le.preferredHeight = height;
            if (width > 0f) le.minWidth = le.preferredWidth = width;
            var t = r.gameObject.AddComponent<UnityEngine.UI.Text>();
            t.font = ctx.Font; t.fontSize = size; t.color = color; t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 11; t.resizeTextMaxSize = size;
            t.text = text;
            return t;
        }

        public static Button Pill(Context ctx, Transform parent, string text, Color fill, Color ink, Action run, float width)
        {
            var r = Node(text, parent);
            var img = r.gameObject.AddComponent<Image>(); img.color = fill;
            if (ctx.Rounded != null) { img.sprite = ctx.Rounded; img.type = Image.Type.Sliced; }
            var o = r.gameObject.AddComponent<Outline>(); o.effectColor = C(DravioUiTokens.BorderWoodDark, .7f); o.effectDistance = new Vector2(2, -2);
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(() => run());
            var le = r.gameObject.AddComponent<LayoutElement>(); le.minWidth = le.preferredWidth = width; le.minHeight = le.preferredHeight = DravioUiTokens.MinTouch;
            var t = Node("Label", r); Stretch(t);
            var label = t.gameObject.AddComponent<UnityEngine.UI.Text>();
            label.font = ctx.Font; label.fontSize = 18; label.color = ink; label.fontStyle = FontStyle.Bold; label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false; label.resizeTextForBestFit = true; label.resizeTextMinSize = 11; label.resizeTextMaxSize = 18; label.text = text;
            return b;
        }

        static Slider MakeSlider(Context ctx, Transform parent, float value, Action<float> changed)
        {
            var r = Node("Slider", parent);
            var le = r.gameObject.AddComponent<LayoutElement>(); le.minWidth = le.preferredWidth = 380; le.minHeight = le.preferredHeight = 40;
            var track = Node("Track", r); Stretch(track); track.offsetMin = new Vector2(0, 15); track.offsetMax = new Vector2(0, -15);
            var ti = track.gameObject.AddComponent<Image>(); ti.color = C(DravioUiTokens.BorderWoodLight);
            if (ctx.Rounded != null) { ti.sprite = ctx.Rounded; ti.type = Image.Type.Sliced; }
            var area = Node("Fill area", r); Stretch(area); area.offsetMin = new Vector2(4, 15); area.offsetMax = new Vector2(-4, -15);
            var fill = Node("Fill", area); Stretch(fill);
            var fi = fill.gameObject.AddComponent<Image>(); fi.color = C(DravioUiTokens.ActionTealPrimary);
            var handleArea = Node("Handle area", r); Stretch(handleArea); handleArea.offsetMin = new Vector2(12, 0); handleArea.offsetMax = new Vector2(-12, 0);
            var handle = Node("Handle", handleArea); handle.sizeDelta = new Vector2(30, 30);
            var hi = handle.gameObject.AddComponent<Image>(); hi.color = C(DravioUiTokens.AccentAntiqueGold);
            if (ctx.Circle != null) hi.sprite = ctx.Circle;
            var s = r.gameObject.AddComponent<Slider>();
            s.fillRect = fill; s.handleRect = handle; s.targetGraphic = hi; s.minValue = 0f; s.maxValue = 1f;
            s.SetValueWithoutNotify(value);
            s.onValueChanged.AddListener(x => changed(x));
            return s;
        }
    }
}
