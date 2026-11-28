using System.Collections.Generic;
using Dravio.Domain.Core;
using Dravio.Domain.World;
using Dravio.Platform;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    public sealed partial class IslandHud
    {
        RectTransform atlas;
        Text atlasLauncher,atlasBack,atlasNotice;
        readonly Dictionary<string,Text> atlasNames=new Dictionary<string,Text>();

        void BuildAtlas()
        {
            var art=Resources.Load<Texture2D>("IslandScenery/WorldAtlas");
            if(art==null || worlds==null)return;
            var launch=AtlasButton(zoomPad,"World map",OpenAtlas,out atlasLauncher);
            var size=launch.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth=size.minWidth=66;
            size.preferredHeight=size.minHeight=48;

            atlas=Node("World atlas",ui.SafeRoot);
            Stretch(atlas);
            atlas.gameObject.AddComponent<Image>().color=new Color(.07f,.13f,.18f);
            var painting=Node("Realm landscape",atlas);
            var picture=painting.gameObject.AddComponent<RawImage>();
            picture.texture=art;
            var fit=painting.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio=(float)art.width/art.height;
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            // Normalized positions on the artwork, measured from the bottom left.
            AtlasRegion(painting,"origin",new Vector2(.50f,.51f),new Vector2(.34f,.28f));
            AtlasRegion(painting,"ocean",new Vector2(.19f,.29f),new Vector2(.29f,.32f));
            AtlasRegion(painting,"sky",new Vector2(.77f,.80f),new Vector2(.33f,.24f));

            var back=AtlasButton(atlas,"Close atlas",()=>atlas.gameObject.SetActive(false),out atlasBack);
            back.anchorMin=back.anchorMax=back.pivot=Vector2.one;
            back.anchoredPosition=new Vector2(-12,-12);
            back.sizeDelta=new Vector2(108,46);

            atlasNotice=Label(atlas,17,Ivory,FontStyle.Bold);
            atlasNotice.alignment=TextAnchor.MiddleCenter;
            var notice=atlasNotice.rectTransform;
            notice.anchorMin=new Vector2(.06f,0);
            notice.anchorMax=new Vector2(.94f,0);
            notice.pivot=new Vector2(.5f,0);
            notice.offsetMin=new Vector2(0,10);
            notice.offsetMax=new Vector2(0,90);
            atlasNotice.gameObject.AddComponent<Outline>().effectColor=Color.black;
            AtlasLanguage();
            atlas.gameObject.SetActive(false);
        }

        void AtlasLanguage()
        {
            if(atlas==null)return;
            atlasLauncher.text=ui.Vietnamese?"Bản đồ":"Map";
            atlasBack.text=ui.Vietnamese?"Quay lại":"Back";
            foreach(var pair in atlasNames)
                pair.Value.text=ResearchDiscoveryView.ZoneName(pair.Key,ui.Vietnamese);
        }

        RectTransform AtlasButton(RectTransform parent,string name,UnityEngine.Events.UnityAction action,out Text caption)
        {
            var node=Node(name,parent);
            var bg=node.gameObject.AddComponent<Image>();
            bg.sprite=rounded;bg.type=Image.Type.Sliced;bg.color=Ink;
            var button=node.gameObject.AddComponent<Button>();
            button.targetGraphic=bg;button.onClick.AddListener(action);
            caption=Label(node,16,Ivory,FontStyle.Bold);
            caption.alignment=TextAnchor.MiddleCenter;
            Stretch(caption.rectTransform);
            return node;
        }

        void AtlasRegion(RectTransform art,string zone,Vector2 point,Vector2 size)
        {
            var region=Node(zone+" landscape",art);
            region.anchorMin=point-size*.5f;
            region.anchorMax=point+size*.5f;
            region.offsetMin=region.offsetMax=Vector2.zero;
            var hitArea=region.gameObject.AddComponent<Image>();
            hitArea.color=Color.clear;
            var tap=region.gameObject.AddComponent<Button>();
            tap.targetGraphic=hitArea;
            tap.onClick.AddListener(()=>EnterFromAtlas(zone));
            var button=AtlasButton(region,zone,()=>EnterFromAtlas(zone),out var caption);
            button.anchorMin=button.anchorMax=new Vector2(.5f,.12f);
            button.sizeDelta=new Vector2(135,46);
            atlasNames.Add(zone,caption);
        }

        void OpenAtlas()
        {
            if(atlas==null || BuildModeOn)return;
            atlasNotice.text="";
            atlas.gameObject.SetActive(true);
            atlas.SetAsLastSibling();
        }

        void EnterFromAtlas(string zone)
        {
            if(subscribed?.State==null || subscribed.Status!=SessionStatus.Ready || subscribed.Hidden)return;
            bool vi=ui.Vietnamese;
            if(subscribed.State.FindZone(zone)?.Unlocked!=true)
            {
                var missing=WorldExpansion.MissingRequirements(subscribed.State,zone);
                if(missing.Count>0)
                {
                    atlasNotice.text=string.Join(" · ",missing.ConvertAll(id=>ResearchDiscoveryView.Missing(id,vi)));
                    return;
                }
                var error=subscribed.Send(id=>new UnlockZoneCommand(id,zone));
                if(error!=null){atlasNotice.text=error.WireCode;return;}
            }
            if(!worlds.TryVisitFromMap(zone))
            {
                atlasNotice.text=vi?"Vùng này chưa sẵn sàng.":"This realm is unavailable.";
                return;
            }
            atlas.gameObject.SetActive(false);
        }
    }
}
