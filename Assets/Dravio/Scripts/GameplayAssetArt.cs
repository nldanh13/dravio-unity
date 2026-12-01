using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    // Existing VIS4 masters pinned by Origin_VIS14_Release. Lazy loading, no scene or save references.
    // Never turn a missing icon into an invisible hit target: leave the original label/skin intact.
    internal static class GameplayAssetArt
    {
        static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        public static Sprite Icon(string id,bool item=false)=>Load((item?"ui_item_":"ui_icon_")+id,0);
        public static Sprite Load(string name,int border=0)
        {
            string key=name+"|"+border;
            if(sprites.TryGetValue(key,out var existing) && existing!=null)return existing;
            var tex=Resources.Load<Texture2D>("V18Art/"+name);
            if(tex==null || tex.width<=2*border || tex.height<=2*border)return null;
            var sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,Vector4.one*border);
            sprite.name=name;sprites[key]=sprite;return sprite;
        }
        public static bool Surface(Image image,string name,int border,float units=16)
        {
            if(image==null)return false;
            var sprite=Load(name,border);if(sprite==null)return false;
            var vector=image.GetComponent<DravioVectorSkin>();if(vector!=null)vector.enabled=false;
            image.sprite=sprite;image.overrideSprite=null;image.type=border>0?Image.Type.Sliced:Image.Type.Simple;
            image.color=Color.white;
            if(border>0)image.pixelsPerUnitMultiplier=border/Mathf.Max(1f,units);
            return true;
        }
        public static bool SetIcon(Image image,string id,bool item=false)
        {
            var sprite=Icon(id,item);if(sprite==null||image==null)return false;
            image.sprite=sprite;image.type=Image.Type.Simple;image.preserveAspect=true;image.color=Color.white;image.raycastTarget=false;
            return true;
        }
        public static void ButtonIcon(Button button,Text label,string id,bool item=false,bool stacked=false)
        {
            if(button==null||label==null||button.transform.Find("V18 icon")!=null)return;
            var sprite=Icon(id,item);if(sprite==null)return;
            var go=new GameObject("V18 icon",typeof(RectTransform),typeof(Image));go.transform.SetParent(button.transform,false);
            var rt=(RectTransform)go.transform;
            if(stacked)
            {
                rt.anchorMin=rt.anchorMax=new Vector2(.5f,1);rt.pivot=new Vector2(.5f,1);
                rt.anchoredPosition=new Vector2(0,-7);rt.sizeDelta=new Vector2(34,34);
                label.rectTransform.offsetMax=new Vector2(-4,-43);label.rectTransform.offsetMin=new Vector2(4,3);
            }
            else
            {
                // Icon sized to the button (22..40) with the label starting right after it; wide list buttons read
                // left to right instead of a tiny icon at the edge and the text far away in the middle.
                var box=((RectTransform)button.transform).rect;
                float size=Mathf.Clamp(box.height>1f?box.height*.62f:22f,22f,40f);
                rt.anchorMin=rt.anchorMax=new Vector2(0,.5f);rt.pivot=new Vector2(0,.5f);
                rt.anchoredPosition=new Vector2(12,0);rt.sizeDelta=new Vector2(size,size);
                label.rectTransform.offsetMin=new Vector2(size+22,2);
                if(box.width>=220f)label.alignment=TextAnchor.MiddleLeft;
            }
            var img=go.GetComponent<Image>();img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;
        }
    }
}
