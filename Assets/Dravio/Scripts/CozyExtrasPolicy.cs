using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Domain.Progression;

namespace Dravio
{
    /// <summary>Which cozy view mode owns the camera and the HUD (Docs/DRAVIO_COZY_EXTRAS_SPEC.md sections 3–4).</summary>
    public enum CozyViewMode { None, Photo, Zen }

    /// <summary>Photo-mode moods: applied only while the photo mode is open, the real weather comes back on exit.</summary>
    public enum PhotoMood { WarmSun, PetalBreeze, DrizzleRainbow, LanternDusk }

    /// <summary>
    /// What a cozy view mode must give back on exit: the rig limits and pose, the real weather and light, and whether the
    /// HUD and dragon labels were shown. The modes never write these while open (the camera override is applied after
    /// <see cref="DioramaCameraRig.Step"/>, weather is forced through a temporary override), so exit restores them exactly.
    /// </summary>
    public readonly struct CozyViewSnapshot : IEquatable<CozyViewSnapshot>
    {
        public readonly DioramaStageLimits Limits;
        public readonly DioramaCameraPose Pose;
        public readonly int Weather,Lighting;
        public readonly bool HudVisible,LabelsVisible;
        public readonly SanctuaryStage Stage;
        public CozyViewSnapshot(DioramaStageLimits limits,DioramaCameraPose pose,int weather,int lighting,bool hudVisible,bool labelsVisible,SanctuaryStage stage)
        {Limits=limits;Pose=pose;Weather=weather;Lighting=lighting;HudVisible=hudVisible;LabelsVisible=labelsVisible;Stage=stage;}

        static bool Same(DioramaStageLimits a,DioramaStageLimits b)=>a.MinX==b.MinX && a.MaxX==b.MaxX && a.MinZ==b.MinZ && a.MaxZ==b.MaxZ
            && a.MaxDistance==b.MaxDistance && a.DefaultDistance==b.DefaultDistance;
        static bool Same(DioramaCameraPose a,DioramaCameraPose b)=>a.Target.X==b.Target.X && a.Target.Y==b.Target.Y && a.Target.Z==b.Target.Z
            && a.Distance==b.Distance && a.Pitch==b.Pitch && a.Yaw==b.Yaw && a.Fov==b.Fov;
        public bool Equals(CozyViewSnapshot o)=>Same(Limits,o.Limits) && Same(Pose,o.Pose) && Weather==o.Weather && Lighting==o.Lighting
            && HudVisible==o.HudVisible && LabelsVisible==o.LabelsVisible && Stage==o.Stage;
        public override bool Equals(object obj)=>obj is CozyViewSnapshot o && Equals(o);
        public override int GetHashCode()=>Weather*31+Lighting*7+(int)Stage;
    }

    /// <summary>One open cozy mode at a time. Enter keeps the snapshot; Exit hands it back once.</summary>
    public sealed class CozyViewSession
    {
        CozyViewSnapshot snapshot;
        public CozyViewMode Mode{get;private set;}
        public bool Active=>Mode!=CozyViewMode.None;
        public CozyViewSnapshot Snapshot=>snapshot;

        /// <summary>False when another mode is already open (switch by exiting first).</summary>
        public bool Enter(CozyViewMode mode,CozyViewSnapshot now)
        {
            if(mode==CozyViewMode.None || Active)return false;
            Mode=mode;snapshot=now;return true;
        }

        public bool Exit(out CozyViewSnapshot restore)
        {
            restore=snapshot;
            if(!Active)return false;
            Mode=CozyViewMode.None;return true;
        }
    }

    /// <summary>Photo-mode camera: wider pitch / yaw / FOV than gameplay, all temporary (spec 3).</summary>
    public static class PhotoModePolicy
    {
        public const float MinPitch=18f,MaxPitch=42f,MaxYawOffset=25f,MinFov=20f,MaxFov=36f;
        /// <summary>Background blur 0..1 maps to a gentle depth of field (URP Gaussian: start 4..40 m from the focus).</summary>
        public const float MaxBlur=1f;

        public struct View
        {
            public float Pitch,YawOffset,Fov,Blur;
            public View(float pitch,float yawOffset,float fov,float blur){Pitch=pitch;YawOffset=yawOffset;Fov=fov;Blur=blur;}
        }

        static float Clamp(float v,float lo,float hi)=>v<lo?lo:v>hi?hi:v;

        public static View Clamp(View v)=>new View(Clamp(v.Pitch,MinPitch,MaxPitch),Clamp(v.YawOffset,-MaxYawOffset,MaxYawOffset),Clamp(v.Fov,MinFov,MaxFov),Clamp(v.Blur,0f,MaxBlur));

        /// <summary>Starting view: the gameplay pose, pulled inside the photo limits.</summary>
        public static View From(DioramaCameraPose pose)=>Clamp(new View(pose.Pitch,0f,pose.Fov,0f));

        /// <summary>Drag: horizontal turns the yaw, vertical tilts the pitch (degrees per screen height).</summary>
        public static View Drag(View v,float dxPixels,float dyPixels,float screenHeight)
        {
            float k=60f/Math.Max(1f,screenHeight);
            return Clamp(new View(v.Pitch-dyPixels*k,v.YawOffset+dxPixels*k,v.Fov,v.Blur));
        }

        /// <summary>The gameplay pose with the photo pitch / yaw / FOV; target and distance stay those of the rig.</summary>
        public static DioramaCameraPose Apply(DioramaCameraPose rigPose,View v)
        {
            v=Clamp(v);
            return new DioramaCameraPose(rigPose.Target,rigPose.Distance,v.Pitch,rigPose.Yaw+v.YawOffset,v.Fov);
        }

        /// <summary>Gaussian depth-of-field start distance for a blur 0..1 (far = less blur).</summary>
        public static float BlurStart(float distance,float blur)=>distance+40f*(1f-Clamp(blur,0f,1f))+4f;

        public static string MoodName(PhotoMood m,bool vi)=>m switch
        {
            PhotoMood.WarmSun=>vi?"Nắng ấm":"Warm sun",
            PhotoMood.PetalBreeze=>vi?"Gió cánh hoa":"Petal breeze",
            PhotoMood.DrizzleRainbow=>vi?"Mưa phùn cầu vồng":"Rainbow drizzle",
            _=>vi?"Hoàng hôn đèn lồng":"Lantern dusk",
        };

        public static readonly PhotoMood[] Moods={PhotoMood.WarmSun,PhotoMood.PetalBreeze,PhotoMood.DrizzleRainbow,PhotoMood.LanternDusk};

        /// <summary>"Dravio_20261129_143005.png": sortable, no characters a file system rejects.</summary>
        public static string FileName(DateTime local)=>"Dravio_"+local.ToString("yyyyMMdd_HHmmss",CultureInfo.InvariantCulture)+".png";

        /// <summary>Bottom-left line of the postcard frame.</summary>
        public static string PostcardTitle(string sanctuaryName,bool vi)=>string.IsNullOrWhiteSpace(sanctuaryName)
            ?(vi?"Khu bảo tồn của tôi":"My sanctuary"):sanctuaryName.Trim();
    }

    /// <summary>Zen mode: very slow drift around the gameplay pose, or a dragon follow; the Pomodoro widget text (spec 4).</summary>
    public static class ZenModePolicy
    {
        /// <summary>One full drift loop takes four minutes; the yaw sways ±10° and the camera breathes ±6% in distance.</summary>
        public const float DriftPeriodSeconds=240f,DriftYaw=10f,DriftBreath=.06f;

        public static DioramaCameraPose Drift(DioramaCameraPose rigPose,float seconds)
        {
            double a=2*Math.PI*seconds/DriftPeriodSeconds;
            float yaw=rigPose.Yaw+(float)(Math.Sin(a)*DriftYaw);
            float dist=rigPose.Distance*(1f+(float)(Math.Sin(a*.5)*DriftBreath));
            return new DioramaCameraPose(rigPose.Target,dist,rigPose.Pitch,yaw,rigPose.Fov);
        }

        /// <summary>Follow a dragon: the rig pose looking at the dragon, closer, still drifting slowly.</summary>
        public static DioramaCameraPose Follow(DioramaCameraPose rigPose,DioramaPoint dragon,float seconds)
        {
            var near=new DioramaCameraPose(dragon,Math.Max(DioramaCameraMath.MinDistance,rigPose.Distance*.6f),DioramaCameraMath.PitchNear,rigPose.Yaw,rigPose.Fov);
            return Drift(near,seconds);
        }

        public enum Phase { Idle, Focus, Ready, Break }

        public static string Clock(long ms)
        {
            long sec=Math.Max(0,(ms+999)/1000);
            return (sec/60).ToString("00",CultureInfo.InvariantCulture)+":"+(sec%60).ToString("00",CultureInfo.InvariantCulture);
        }

        /// <summary>Widget state from the Domain session (focus) and the local 5-minute break that follows a claim.</summary>
        public static Phase PhaseOf(bool running,long remainingMs,long breakEndsAtMs,long nowMs)
        {
            if(running)return remainingMs>0?Phase.Focus:Phase.Ready;
            return breakEndsAtMs>nowMs?Phase.Break:Phase.Idle;
        }

        public static string Widget(Phase phase,long remainingMs,long breakLeftMs,int rewardsLeft,bool vi)=>phase switch
        {
            Phase.Focus=>(vi?"Tập trung ":"Focus ")+Clock(remainingMs),
            Phase.Ready=>vi?"Xong phiên! Nhận giỏ quà":"Session done! Claim basket",
            Phase.Break=>(vi?"Nghỉ ":"Break ")+Clock(breakLeftMs),
            _=>rewardsLeft>0?(vi?"Bắt đầu 25 phút · +30 thức ăn":"Start 25 min · +30 food"):(vi?"Bắt đầu 25 phút":"Start 25 min"),
        };
    }

    /// <summary>
    /// Free island props (spec 2): 0.5 m snap, 45° turns, no prop on a habitat plot, on the main path to the Sun Gate or
    /// on water (aquatic props excepted). The Domain re-checks the grid, rotation, unlock and occupied cell.
    /// </summary>
    public static class IslandPropPlacementPolicy
    {
        public enum Block { None, HabitatPlot, MainPath, Water, Locked, CellTaken }

        /// <summary>Half the footprint of a prop: the plot square grows by this much.</summary>
        public const float PropRadius=.5f;
        /// <summary>Main path from the dragon nest to the Sun Archway (Phase1Layout landmarks), 3 m wide.</summary>
        public static readonly DioramaPoint PathFrom=new DioramaPoint(-4.5f,0f,-4f),PathTo=new DioramaPoint(4f,.2f,11f);
        public const float PathHalfWidth=1.5f;
        /// <summary>Ground below this height is sea; the lotus pond (Phase1Layout LM_LotusPond) is water too.</summary>
        public const float SeaLevel=-1f;
        public static readonly DioramaPoint PondCentre=new DioramaPoint(9.5f,-.4f,-7.5f);
        public const float PondHalfX=5f,PondHalfZ=4.25f;

        public static int SnapMm(float metres)=>(int)Math.Round(metres*2f,MidpointRounding.AwayFromZero)*IslandPropRules.GridMm;
        public static int ToMm(float metres)=>(int)Math.Round(metres*1000f,MidpointRounding.AwayFromZero);
        public static float ToMetres(int mm)=>mm/1000f;
        public static int Rotate(int rotY,int steps=1)=>(((rotY+steps*IslandPropRules.RotStep)%360)+360)%360;

        public static bool InPlot(DioramaPresentationConfig.PlotSlot plot,float x,float z,float margin=PropRadius)
        {
            double yaw=plot.Yaw*Math.PI/180; // Unity yaw: world = (l.x cos + l.z sin, -l.x sin + l.z cos)
            float dx=x-plot.Centre.X,dz=z-plot.Centre.Z;
            float lx=(float)(dx*Math.Cos(yaw)-dz*Math.Sin(yaw)),lz=(float)(dx*Math.Sin(yaw)+dz*Math.Cos(yaw));
            float h=plot.Size*.5f+margin;
            return Math.Abs(lx)<=h && Math.Abs(lz)<=h;
        }

        public static bool OnMainPath(float x,float z)
        {
            float vx=PathTo.X-PathFrom.X,vz=PathTo.Z-PathFrom.Z;
            float t=((x-PathFrom.X)*vx+(z-PathFrom.Z)*vz)/(vx*vx+vz*vz);
            t=t<0f?0f:t>1f?1f:t;
            float px=PathFrom.X+vx*t-x,pz=PathFrom.Z+vz*t-z;
            return px*px+pz*pz<=(PathHalfWidth+PropRadius)*(PathHalfWidth+PropRadius);
        }

        public static bool OnWater(float x,float y,float z)=>y<SeaLevel
            || (Math.Abs(x-PondCentre.X)<=PondHalfX && Math.Abs(z-PondCentre.Z)<=PondHalfZ);

        /// <summary>Why a prop cannot go at (x, y, z) metres, or <see cref="Block.None"/>.</summary>
        public static Block Check(float x,float y,float z,bool aquatic)
        {
            foreach(var plot in DioramaPresentationConfig.Plots)if(InPlot(plot,x,z))return Block.HabitatPlot;
            if(OnMainPath(x,z))return Block.MainPath;
            if(!aquatic && OnWater(x,y,z))return Block.Water;
            return Block.None;
        }

        /// <summary>Full check with the save: presentation rules first, then the unlock and the occupied cell.</summary>
        public static Block Check(Dravio.Domain.GameState s,string propId,float x,float y,float z)
        {
            bool aquatic=IslandPropCatalog.TryGet(propId,out var def) && def.Aquatic;
            var b=Check(x,y,z,aquatic);
            if(b!=Block.None)return b;
            if(def==null || s==null || !IslandPropCatalog.IsUnlocked(s,def))return Block.Locked;
            int xm=SnapMm(x),zm=SnapMm(z);
            if(s.PlayerProgress!=null)foreach(var p in s.PlayerProgress.IslandProps)if(p.XMm==xm && p.ZMm==zm)return Block.CellTaken;
            return Block.None;
        }

        public static string Reason(Block b,bool vi)=>b switch
        {
            Block.HabitatPlot=>vi?"Không đặt lên ô habitat":"Not on a habitat plot",
            Block.MainPath=>vi?"Giữ trống đường tới Cổng Mặt Trời":"Keep the Sun Gate path clear",
            Block.Water=>vi?"Chỉ đồ thủy sinh mới đặt trên nước":"Only aquatic props go on water",
            Block.Locked=>vi?"Món này chưa mở":"This prop is still locked",
            Block.CellTaken=>vi?"Ô này đã có đồ":"This spot is taken",
            _=>vi?"Đặt được":"OK",
        };

        /// <summary>Tray cards: every prop, unlocked first, with its unlock hint.</summary>
        public static List<(IslandPropDef def,bool unlocked,string label)> Tray(Dravio.Domain.GameState s,bool vi)
        {
            var list=new List<(IslandPropDef,bool,string)>();
            for(int pass=0;pass<2;pass++)
                foreach(var d in IslandPropCatalog.All)
                {
                    bool open=s!=null && IslandPropCatalog.IsUnlocked(s,d);
                    if(open!=(pass==0))continue;
                    list.Add((d,open,(vi?d.NameVi:d.NameEn)+(open?"":"\n"+(vi?d.HintVi:d.HintEn))));
                }
            return list;
        }
    }
}
