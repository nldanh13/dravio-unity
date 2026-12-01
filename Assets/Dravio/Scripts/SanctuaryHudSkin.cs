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
