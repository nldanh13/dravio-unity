using UnityEngine;
using UnityEngine.UI;
namespace Dravio
{
    // Cosmetic reveal after a successful claim, never changes simulation or save.
    public sealed class HatchPortraitReveal:MonoBehaviour
    {
        CanvasGroup portrait,egg;
        RectTransform shell;
        float start;
        void Start()
        {
            portrait=gameObject.AddComponent<CanvasGroup>();portrait.blocksRaycasts=false;portrait.interactable=false;portrait.alpha=0;
            var sprite=GameplayAssetArt.Icon("egg",true);
            if(sprite!=null)
            {
                var go=new GameObject("Egg reveal",typeof(RectTransform),typeof(Image),typeof(CanvasGroup));
                shell=(RectTransform)go.transform;shell.SetParent(transform.parent,false);
                var rt=(RectTransform)transform;shell.anchorMin=rt.anchorMin;shell.anchorMax=rt.anchorMax;shell.pivot=rt.pivot;shell.anchoredPosition=rt.anchoredPosition;shell.sizeDelta=rt.sizeDelta;
                var img=go.GetComponent<Image>();img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;
                egg=go.GetComponent<CanvasGroup>();egg.blocksRaycasts=false;egg.interactable=false;
            }
            start=Time.unscaledTime;
        }
        void Update()
        {
            float t=Mathf.Clamp01((Time.unscaledTime-start)/.85f);
            if(shell!=null){shell.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*35f)*8f*(1f-t));egg.alpha=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.35f,.7f,t));}
            float reveal=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.25f,.85f,t));
            portrait.alpha=reveal;transform.localScale=Vector3.one*Mathf.Lerp(.83f,1f,reveal);
            if(t>=1f){portrait.alpha=1f;transform.localScale=Vector3.one;if(shell!=null)Destroy(shell.gameObject);Destroy(this);}
        }
        void OnDestroy(){if(shell!=null)Destroy(shell.gameObject);if(portrait!=null)portrait.alpha=1f;transform.localScale=Vector3.one;}
    }
}
