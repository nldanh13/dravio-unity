using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dravio
{
    /// <summary>
    /// Switches between the three URP assets (URP_Dravio_Low / Medium / High, made by Dravio &gt; Công cụ &gt; Quality &gt; Create URP
    /// Quality Tiers) and applies the tier's Bloom and VFX/cloud density. The choice is a device setting kept in
    /// PlayerPrefs, never in the save. Default Medium. The settings menu calls <see cref="SetTier"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DravioQualityController : MonoBehaviour
    {
        public UniversalRenderPipelineAsset low,medium,high;
        [Tooltip("Global Volume whose Bloom follows the tier (found automatically when empty).")]
        public Volume volume;
        float bloomScatter=-1f;
        public bool restoreOnDestroy;
        RenderPipelineAsset previousPipeline;
        DravioQualityTier previousTier;
        bool ownsPipeline;
        const string OnlinePreference="Dravio.Online.QualityTier";
        string Preference=>restoreOnDestroy?OnlinePreference:DravioQualityTiers.PrefKey;
        public bool Configured=>low!=null&&medium!=null&&high!=null;

        void Start()
        {
            int fallback=(int)DravioQualityTiers.DefaultFor(Application.isMobilePlatform,SystemInfo.systemMemorySize);
            if(restoreOnDestroy){previousPipeline=QualitySettings.renderPipeline;previousTier=DravioQualityRuntime.Current;ownsPipeline=true;}
            int saved=PlayerPrefs.GetInt(Preference,fallback);
            if(saved<0 || saved>2)saved=fallback;
            SetTier((DravioQualityTier)saved,false);
        }

        public void SetTier(DravioQualityTier tier)=>SetTier(tier,true);

        void SetTier(DravioQualityTier tier,bool remember)
        {
            var asset=tier==DravioQualityTier.Low?low:tier==DravioQualityTier.High?high:medium;
            if(asset!=null)QualitySettings.renderPipeline=asset;
            else {Debug.LogWarning($"Dravio quality: no URP asset for {tier}; run Dravio > Công cụ > Quality > Create URP Quality Tiers.");return;}
            ApplyBloom(DravioQualityTiers.Of(tier));
            DravioQualityRuntime.Current=tier;
            if(remember){PlayerPrefs.SetInt(Preference,(int)tier);PlayerPrefs.Save();}
        }

        void OnDestroy()
        {
            if(!ownsPipeline)return;
            QualitySettings.renderPipeline=previousPipeline;
            DravioQualityRuntime.Current=previousTier;
            ownsPipeline=false;
        }
        void ApplyBloom(DravioQualityProfile p)
        {
            if(volume==null)
                foreach(var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))if(v.isGlobal && v.sharedProfile!=null){volume=v;break;}
            if(volume==null || volume.profile==null || !volume.profile.TryGet<Bloom>(out var bloom))return;
            // volume.profile is a runtime copy, so the asset on disk is never changed.
            if(bloomScatter<0f)bloomScatter=bloom.scatter.value;
            bloom.highQualityFiltering.Override(p.BloomHighQuality);
            bloom.scatter.Override(Mathf.Min(bloomScatter,p.BloomScatterCap));
        }
    }
}
