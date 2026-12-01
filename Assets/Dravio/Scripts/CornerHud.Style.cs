using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Button look of the corner HUD, built from the V18 UI kit (Resources/V18Art) instead of one green bar everywhere:
    /// primary (green, main action), secondary (parchment, navigation and options), reward (gold, claims and unlocks),
    /// danger (red, close/cancel). Each look also swaps to its _pressed / _disabled art. When the art is missing the
    /// flat token colour stays, so a button never turns invisible.
    /// </summary>
    public sealed partial class CornerHud
    {
        enum Look { Primary, Secondary, Reward, Danger }

        static string ButtonArt(Look look)=>look switch
        {
            Look.Primary=>"ui_btn_primary",
            Look.Reward=>"ui_btn_reward",
            Look.Danger=>"ui_btn_danger",
            _=>"ui_btn_secondary",
        };

        /// <summary>Pill colours used across the HUD map to a look (callers keep passing their token colour).</summary>
        static Look LookOf(Color fill)
        {
            if(Near(fill,C(DravioUiTokens.ActionWarmDanger)))return Look.Danger;
            if(Near(fill,C(DravioUiTokens.ActionUnlockGold)) || Near(fill,C(DravioUiTokens.AccentAntiqueGold)))return Look.Reward;
            if(Near(fill,C(DravioUiTokens.ActionTealPrimary)) || Near(fill,C(DravioUiTokens.ActionTealHover)) || Near(fill,C(DravioUiTokens.StatusSuccess)))return Look.Primary;
            return Look.Secondary;
        }
        static bool Near(Color a,Color b)=>Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)<.06f;

        /// <summary>Applies a look: 9-sliced V18 art with pressed/disabled sprites, label ink that reads on it.</summary>
        void Skin(Button b,Look look)
        {
            if(b==null)return;
            var img=b.targetGraphic as Image;
            string art=ButtonArt(look);
            if(img!=null && GameplayAssetArt.Surface(img,art,88,12))
            {
                var st=b.spriteState;
                st.pressedSprite=GameplayAssetArt.Load(art+"_pressed",88);
                st.disabledSprite=GameplayAssetArt.Load(art+"_disabled",88);
                st.highlightedSprite=null;st.selectedSprite=null;
                b.spriteState=st;
                if(st.pressedSprite!=null || st.disabledSprite!=null)b.transition=Selectable.Transition.SpriteSwap;
                var outline=b.GetComponent<Outline>();if(outline!=null)outline.enabled=false;
            }
            var label=b.GetComponentInChildren<Text>(true);
            if(label!=null)label.color=look==Look.Secondary || look==Look.Reward?Ink:C(DravioUiTokens.SurfaceParchment);
        }

        /// <summary>Notebook tab: V18 tab art, the active one raised and bold. Tapping the active tab does nothing.</summary>
        Button Tab(RectTransform panel,string text,float x,float y,float w,float h,bool active,System.Action action)
        {
            var b=Pill(panel,text,C(DravioUiTokens.SurfaceParchmentAlt),Ink,()=>{if(!active)action();});
            Pin((RectTransform)b.transform,new Vector2(0,1),new Vector2(x,y),new Vector2(w,h));
            var img=(Image)b.targetGraphic;
            if(GameplayAssetArt.Surface(img,active?"ui_tab_active":"ui_tab",60,14))
            {
                b.transition=Selectable.Transition.ColorTint;
                var outline=b.GetComponent<Outline>();if(outline!=null)outline.enabled=false;
            }
            var label=b.GetComponentInChildren<Text>(true);
            if(label!=null){label.color=Ink;label.fontStyle=active?FontStyle.Bold:FontStyle.Normal;label.fontSize=17;}
            return b;
        }

        /// <summary>Round icon-only button (top bar, passport): icon centred on a wood disc; the label text is hidden.</summary>
        void IconOnly(Button b,Text label,string icon,bool item=false)
        {
            if(b==null)return;
            var node=Node("Icon",b.transform);Stretch(node);node.offsetMin=new Vector2(7,7);node.offsetMax=new Vector2(-7,-7);
            var img=node.gameObject.AddComponent<Image>();img.raycastTarget=false;
            if(GameplayAssetArt.SetIcon(img,icon,item)){if(label!=null)label.enabled=false;}
            else Destroy(node.gameObject); // keep the text when the icon is missing
        }

        /// <summary>
        /// Round portrait: a square disc (fits the parent) masked to a circle, the picture inset, and the V18 portrait
        /// frame on top. Returns the inner rect to draw the picture into.
        /// </summary>
        RectTransform PortraitDisc(RectTransform parent,Color background)
        {
            var disc=Node("Disc",parent);Stretch(disc);
            var fit=disc.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1f;
            var bg=disc.gameObject.AddComponent<Image>();bg.sprite=circle;bg.color=background;bg.raycastTarget=false;
            disc.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            var art=Node("Art",disc);art.anchorMin=new Vector2(.1f,.1f);art.anchorMax=new Vector2(.9f,.9f);art.offsetMin=art.offsetMax=Vector2.zero;
            var frameNode=Node("Frame",parent);Stretch(frameNode);
            var ffit=frameNode.gameObject.AddComponent<AspectRatioFitter>();ffit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;ffit.aspectRatio=1f;
            var frame=frameNode.gameObject.AddComponent<Image>();frame.raycastTarget=false;
            if(!GameplayAssetArt.Surface(frame,"ui_portrait_frame",0))Destroy(frameNode.gameObject);
            else frame.preserveAspect=true;
            return art;
        }

        /// <summary>Item-slot art on a cell (V18 ui_slot_*), dimmed when empty; keeps the flat colour if the art is missing.</summary>
        void SlotArt(Image img,string rarity,bool dim)
        {
            if(img==null || !GameplayAssetArt.Surface(img,"ui_slot_"+rarity,60,14))return;
            var o=img.GetComponent<Outline>();if(o!=null)o.enabled=false;
            if(dim)img.color=new Color(1f,1f,1f,.55f);
        }

        /// <summary>Small count bubble on the top-right of a button (mailbox), hidden at 0.</summary>
        Text CountBadge(Button b)
        {
            var bubble=Node("Badge",b.transform);
            bubble.anchorMin=bubble.anchorMax=new Vector2(1,1);bubble.pivot=new Vector2(.5f,.5f);
            bubble.anchoredPosition=new Vector2(-6,-6);bubble.sizeDelta=new Vector2(22,22);
            var bg=bubble.gameObject.AddComponent<Image>();bg.sprite=circle;bg.color=C(DravioUiTokens.ActionWarmDanger);bg.raycastTarget=false;
            var t=Label(bubble,12,C(DravioUiTokens.SurfaceParchment),TextAnchor.MiddleCenter,FontStyle.Bold);
            t.rectTransform.offsetMin=t.rectTransform.offsetMax=Vector2.zero;
            bubble.gameObject.SetActive(false);
            return t;
        }
    }
}
