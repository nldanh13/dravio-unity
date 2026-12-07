using Unity.Profiling;
using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// Small FPS box at the top centre, for testing on real phones: FPS, frame ms, 1% low, slowest frame, and when the
    /// player exposes them, triangles / batches / SetPass / memory, plus the quality tier. Colour follows the target
    /// (30 FPS on phones, 60 on PC). Toggle with F3 or the settings card; remembered per device. Off by default and
    /// costs nothing while hidden (counters stop).
    /// </summary>
    public sealed class DravioFpsOverlay : MonoBehaviour
    {
        const string PrefKey="dravio.fps.overlay";
        static DravioFpsOverlay instance;

        readonly FpsMeter meter=new FpsMeter(240);
        ProfilerRecorder tris,batches,draws,setPass,memory;
        bool recording;
        string line1="",line2="";
        float nextText;
        GUIStyle style;
        Texture2D back;

        public static bool Shown
        {
            get{try{return PlayerPrefs.GetInt(PrefKey,0)!=0;}catch{return false;}}
            set{try{PlayerPrefs.SetInt(PrefKey,value?1:0);PlayerPrefs.Save();}catch{}if(instance!=null)instance.Apply();}
        }

        public static void Toggle()=>Shown=!Shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(instance!=null)return;
            var go=new GameObject("Dravio FPS"){hideFlags=HideFlags.DontSave};
            DontDestroyOnLoad(go);
            instance=go.AddComponent<DravioFpsOverlay>();
        }

        void Awake(){Apply();}
        void OnDestroy(){Stop();if(instance==this)instance=null;if(back!=null)Destroy(back);}

        void Apply()
        {
            bool on=Shown;
            if(on && !recording)
            {
                tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
                batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
                draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
                setPass=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
                memory=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"System Used Memory");
                recording=true;meter.Clear();
            }
            else if(!on)Stop();
        }

        void Stop()
        {
            if(!recording)return;
            tris.Dispose();batches.Dispose();draws.Dispose();setPass.Dispose();memory.Dispose();
            recording=false;
        }

        void Update()
        {
            if(UnityEngine.InputSystem.Keyboard.current!=null && UnityEngine.InputSystem.Keyboard.current.f3Key.wasPressedThisFrame)Toggle();
            if(!recording)return;
            meter.Push(Time.unscaledDeltaTime);
            if(Time.unscaledTime<nextText)return;
            nextText=Time.unscaledTime+.5f;
            line1="FPS "+Mathf.RoundToInt(meter.AverageFps)+" · "+meter.AverageMs.ToString("0.0")+" ms · 1% thấp "+Mathf.RoundToInt(meter.OnePercentLowFps)+
                " · chậm nhất "+Mathf.RoundToInt(meter.WorstMs)+" ms";
            line2=(tris.Valid?"Tam giác "+PerfBudgetPolicy.Compact(tris.LastValue)+" · ":"")+
                // "Batches Count" reads 0 in the Editor with the SRP Batcher: fall back to draw calls.
                (batches.Valid && batches.LastValue>0?"Batches "+batches.LastValue+" · ":draws.Valid?"Lượt vẽ "+draws.LastValue+" · ":"")+
                (setPass.Valid?"SetPass "+setPass.LastValue+" · ":"")+
                (memory.Valid?"RAM "+(memory.LastValue/(1024*1024))+" MB · ":"")+
                "Đồ họa "+DravioQualityRuntime.Current;
        }

        void OnGUI()
        {
            if(!recording)return;
            if(style==null)
            {
                style=new GUIStyle(GUI.skin.label){fontSize=Mathf.Max(13,Screen.height/52),fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=false};
                back=new Texture2D(1,1);back.SetPixel(0,0,new Color(0f,0f,0f,.55f));back.Apply();
            }
            float target=Application.targetFrameRate>0&& (Application.isMobilePlatform||QualitySettings.vSyncCount==0)?Application.targetFrameRate:Application.isMobilePlatform?30f:60f;
            var v=PerfBudgetPolicy.FpsVerdict(meter.AverageFps,target);
            style.normal.textColor=v==PerfBudgetPolicy.Verdict.Ok?new Color(.55f,1f,.55f):v==PerfBudgetPolicy.Verdict.Near?new Color(1f,.85f,.35f):new Color(1f,.45f,.4f);
            // Width fits the longer line (it was cut at both ends on 16:9 screens).
            float h=style.fontSize*1.5f;
            float w=Mathf.Max(style.CalcSize(new GUIContent(line1)).x,style.CalcSize(new GUIContent(line2)).x)+style.fontSize*2f;
            w=Mathf.Min(Screen.width-20f,w);
            var rect=new Rect((Screen.width-w)*.5f,Screen.safeArea.yMin+4f,w,h*2f+6f);
            GUI.DrawTexture(rect,back);
            GUI.Label(new Rect(rect.x,rect.y+2f,w,h),line1,style);
            var c=style.normal.textColor;style.normal.textColor=Color.white;
            GUI.Label(new Rect(rect.x,rect.y+2f+h,w,h),line2,style);
            style.normal.textColor=c;
        }
    }
}
