using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    // Shared Open Game / Online skin. Art and layout are presentation, never progression.
    internal static class SanctuaryHudSkin
    {
        internal static Color C(DravioPalette.Rgb c,float a=1f)=>new Color(c.R/255f,c.G/255f,c.B/255f,a);
        internal static void Card(Image image,Sprite rounded,Color fill,bool authored)
        {
            image.sprite=rounded;image.type=Image.Type.Sliced;image.color=fill;
            if(authored)GameplayAssetArt.Surface(image,"ui_card",88,16);
            var o=image.gameObject.AddComponent<Outline>();
            o.effectColor=C(DravioUiTokens.BorderWoodDark);o.effectDistance=new Vector2(3,-3);
        }
        // Authored V18 ui_card has a dark wood centre; use it as a frame, not a text surface.
        internal static void ReadableCard(Image image,Sprite rounded,Color fill,bool authored)
        {
            Card(image,rounded,fill,authored);
            if(!authored)return;
            var go=new GameObject("Parchment inset",typeof(RectTransform),typeof(Image),typeof(LayoutElement));
            var rt=(RectTransform)go.transform;rt.SetParent(image.transform,false);rt.SetAsFirstSibling();
            rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;
            rt.offsetMin=new Vector2(10,10);rt.offsetMax=new Vector2(-10,-10);
            go.GetComponent<LayoutElement>().ignoreLayout=true;
            var inset=go.GetComponent<Image>();inset.sprite=rounded;inset.type=Image.Type.Sliced;
            inset.color=new Color(fill.r,fill.g,fill.b,1);inset.raycastTarget=false;
        }
        internal static void Disc(Image image,Sprite circle,Color fill)
        {
            image.sprite=circle;image.color=fill;
            var o=image.gameObject.AddComponent<Outline>();
            o.effectColor=C(DravioUiTokens.AccentAntiqueGold,.9f);o.effectDistance=new Vector2(2,-2);
        }
        internal static void Pill(Image image,Sprite rounded,Color fill)
        {
            image.sprite=rounded;image.type=Image.Type.Sliced;image.color=fill;
            var o=image.gameObject.AddComponent<Outline>();o.effectColor=C(DravioUiTokens.BorderWoodDark,.7f);o.effectDistance=new Vector2(2,-2);
        }
    }
}
