using System;

namespace Dravio
{
    /// <summary>The five approved diorama camera anchors (Environment/WorldDiorama/Phase1Layout.json "anchors").</summary>
    public enum DioramaAnchor { Overview=0, Meadow=1, AquaticAbyss=2, SkyAstral=3, RuinedPlateau=4 }

    /// <summary>Plain 3D point so the camera/integration math stays testable without UnityEngine.</summary>
    public readonly struct DioramaPoint
    {
        public readonly float X,Y,Z;
        public DioramaPoint(float x,float y,float z){X=x;Y=y;Z=z;}
        public static DioramaPoint Lerp(DioramaPoint a,DioramaPoint b,float t)=>new DioramaPoint(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t,a.Z+(b.Z-a.Z)*t);
        public override string ToString()=>$"({X:0.##},{Y:0.##},{Z:0.##})";
    }

    /// <summary>Orbit pose: the camera looks at Target from Distance along (Pitch, Yaw), with a vertical FOV.</summary>
    public readonly struct DioramaCameraPose
    {
        public readonly DioramaPoint Target;
        public readonly float Distance,Pitch,Yaw,Fov;
        public DioramaCameraPose(DioramaPoint target,float distance,float pitch,float yaw,float fov)
        {Target=target;Distance=distance;Pitch=pitch;Yaw=yaw;Fov=fov;}

        /// <summary>Unit forward of Euler(pitch, yaw, 0), matching Unity's Quaternion.Euler convention.</summary>
        public DioramaPoint Forward
        {
            get
            {
                double p=Pitch*Math.PI/180,y=Yaw*Math.PI/180;
                return new DioramaPoint((float)(Math.Sin(y)*Math.Cos(p)),(float)-Math.Sin(p),(float)(Math.Cos(y)*Math.Cos(p)));
            }
        }

        public DioramaPoint Position
        {
            get{var f=Forward;return new DioramaPoint(Target.X-f.X*Distance,Target.Y-f.Y*Distance,Target.Z-f.Z*Distance);}
        }

        public static DioramaCameraPose Lerp(DioramaCameraPose a,DioramaCameraPose b,float t)
        {
            if(t<=0f)return a;
            if(t>=1f)return b;
            // Bound each interpolation against float rounding at the ends of travel.
            float Blend(float x,float y)=>Math.Max(Math.Min(x,y),Math.Min(Math.Max(x,y),x+(y-x)*t));
            return new DioramaCameraPose(
                new DioramaPoint(Blend(a.Target.X,b.Target.X),Blend(a.Target.Y,b.Target.Y),Blend(a.Target.Z,b.Target.Z)),
                Blend(a.Distance,b.Distance),Blend(a.Pitch,b.Pitch),Blend(a.Yaw,b.Yaw),Blend(a.Fov,b.Fov));
        }
    }

    /// <summary>
    /// Static diorama camera data, DRAVIO_VISUAL_AND_WORLD_SPEC.md section 4. Anchor targets and distances also
    /// mirror Phase1Layout.json (checked by DioramaIntegrationTests). Scenic Overview uses FOV 34° and pitch 23.5°; Meadow 26°, the rest 28°.
    /// </summary>
    public static class DioramaCameraMath
    {
        public const float Fov=28f,MinFov=20f,MaxFov=34f;
        public const float Pitch=35.5f,PitchNear=29f,Yaw=-38f,NearClip=.5f,FarClip=350f;
        public const float DefaultDistance=58f,MinDistance=26f,MaxDistance=72f;
        // Full-view framing leaves room above and below the landmarks for the HUD at 16:9.
        public const float OverviewDistance=148f,OverviewMaxDistance=220f,OverviewPitch=23.5f,OverviewFov=34f;
        /// <summary>Below this distance the pitch eases from 35.5° down to 29° at MinDistance (dragon faces, cottage).</summary>
        public const float PitchLowerStart=36f;
        public const float RuinsMaxDistance=120f;
        public const float TransitionSeconds=.9f,SmoothTime=.14f;
        // Pan bounds for the look-at target on the ground plane (spec 4: X ∈ [-38, 44], Z ∈ [-26, 36]).
        public const float BoundsMinX=-38f,BoundsMaxX=44f,BoundsMinZ=-26f,BoundsMaxZ=36f;

        public static readonly DioramaAnchor[] All={DioramaAnchor.Overview,DioramaAnchor.Meadow,DioramaAnchor.AquaticAbyss,DioramaAnchor.SkyAstral,DioramaAnchor.RuinedPlateau};

        public static DioramaPoint TargetOf(DioramaAnchor a)=>a switch
        {
            DioramaAnchor.Meadow=>new DioramaPoint(0f,.5f,1f),
            DioramaAnchor.AquaticAbyss=>new DioramaPoint(-28f,-10f,-14f),
            DioramaAnchor.SkyAstral=>new DioramaPoint(32f,17f,27f),
            DioramaAnchor.RuinedPlateau=>new DioramaPoint(28f,-8f,-20f),
            _=>new DioramaPoint(20f,10f,-4f),
        };

        public static float DistanceOf(DioramaAnchor a)=>a switch
        {
            DioramaAnchor.Meadow=>36f,
            DioramaAnchor.AquaticAbyss=>40f,
            DioramaAnchor.SkyAstral=>42f,
            DioramaAnchor.RuinedPlateau=>38f,
            _=>OverviewDistance,
        };

        public static float FovOf(DioramaAnchor a)=>a switch
        {
            DioramaAnchor.Overview=>OverviewFov,
            DioramaAnchor.Meadow=>26f,
            _=>Fov,
        };

        public static DioramaCameraPose PoseOf(DioramaAnchor a)=>new DioramaCameraPose(TargetOf(a),DistanceOf(a),a==DioramaAnchor.Overview?OverviewPitch:Pitch,Yaw,FovOf(a));

        public static float PitchFor(DioramaAnchor anchor,float distance)=>anchor==DioramaAnchor.Overview?OverviewPitch:PitchFor(distance);

        // Fit a translated/scaled scene landmark and its island, reserving room for the HUD.
        // The target is already clamped to the active stage by the caller. Keep pitch at 35.5°
        // by never choosing a distance below PitchLowerStart.
        public static float RuinsFitDistance(DioramaPoint min,DioramaPoint max,DioramaPoint target,float aspect,float fov=Fov)
        {
            double p=Pitch*Math.PI/180,y=Yaw*Math.PI/180;
            double fx=Math.Sin(y)*Math.Cos(p),fy=-Math.Sin(p),fz=Math.Cos(y)*Math.Cos(p);
            double rx=Math.Cos(y),rz=-Math.Sin(y);
            double ux=Math.Sin(y)*Math.Sin(p),uy=Math.Cos(p),uz=Math.Cos(y)*Math.Sin(p);
            double slope=Math.Tan(fov*Math.PI/360);
            double d=PitchLowerStart;
            for(int ix=0;ix<2;ix++)for(int iy=0;iy<2;iy++)for(int iz=0;iz<2;iz++)
            {
                double x=(ix==0?min.X:max.X)-target.X;
                double h=(iy==0?min.Y:max.Y)-target.Y;
                double z=(iz==0?min.Z:max.Z)-target.Z;
                double forward=x*fx+h*fy+z*fz;
                // Safe viewport x=.10..90 and y=.18..82, at the normal ruins FOV.
                d=Math.Max(d,Math.Abs(x*rx+z*rz)/(.80*slope*Math.Max(.1,aspect))-forward);
                d=Math.Max(d,Math.Abs(x*ux+h*uy+z*uz)/(.64*slope)-forward);
                d=Math.Max(d,NearClip+.25-forward);
            }
            return (float)d;
        }

        // Prefer the ordinary lens for small islands; use the approved maximum FOV
        // if that framing needs more than the ordinary camera distance cap.
        public static float RuinsFitFov(DioramaPoint min,DioramaPoint max,DioramaPoint target,float aspect)
            =>RuinsFitDistance(min,max,target,aspect)>MaxDistance?MaxFov:Fov;

        // Perspective fit of actual scene bounds, rather than the empty corners of one giant world AABB.
        public static float FitScenePoints(System.Collections.Generic.IEnumerable<DioramaPoint> points,DioramaPoint target,
            float aspect,float pitch,float fov,float horizontalFraction=.88f,float verticalFraction=.80f)
        {
            double p=pitch*Math.PI/180,y=Yaw*Math.PI/180;
            double fx=Math.Sin(y)*Math.Cos(p),fy=-Math.Sin(p),fz=Math.Cos(y)*Math.Cos(p);
            double rx=Math.Cos(y),rz=-Math.Sin(y);
            double ux=Math.Sin(y)*Math.Sin(p),uy=Math.Cos(p),uz=Math.Cos(y)*Math.Sin(p);
            double slope=Math.Tan(fov*Math.PI/360),d=PitchLowerStart;
            foreach(var v in points)
            {
                double x=v.X-target.X,h=v.Y-target.Y,z=v.Z-target.Z;
                double forward=x*fx+h*fy+z*fz;
                d=Math.Max(d,Math.Abs(x*rx+z*rz)/(Math.Max(.1,horizontalFraction)*slope*Math.Max(.1,aspect))-forward);
                d=Math.Max(d,Math.Abs(x*ux+h*uy+z*uz)/(Math.Max(.1,verticalFraction)*slope)-forward);
                d=Math.Max(d,NearClip+.25-forward);
            }
            return (float)(d+.03);
        }

        public static float ClampDistance(float d)=>d<MinDistance?MinDistance:d>MaxDistance?MaxDistance:d;

        /// <summary>35.5° from PitchLowerStart outwards, easing to 29° at MinDistance.</summary>
        public static float PitchFor(float distance)
        {
            if(distance>=PitchLowerStart)return Pitch;
            float t=(PitchLowerStart-distance)/(PitchLowerStart-MinDistance);
            return Pitch+(PitchNear-Pitch)*Ease(t);
        }

        /// <summary>The anchor FOV narrows a little when zooming in and widens when zooming out, inside [20°, 34°].</summary>
        public static float FovFor(float anchorFov,float anchorDistance,float distance)
        {
            float f=anchorDistance>0f?anchorFov*(float)Math.Pow(distance/anchorDistance,.25):anchorFov;
            return f<MinFov?MinFov:f>MaxFov?MaxFov:f;
        }

        /// <summary>Critically damped spring, the same formula as Unity's Mathf.SmoothDamp (no max speed).</summary>
        public static float SmoothDamp(float current,float target,ref float velocity,float smoothTime,float dt)
        {
            if(dt<=0f)return current;
            smoothTime=Math.Max(1e-4f,smoothTime);
            float omega=2f/smoothTime,x=omega*dt;
            float exp=1f/(1f+x+.48f*x*x+.235f*x*x*x);
            float change=current-target,temp=(velocity+omega*change)*dt;
            velocity=(velocity-omega*temp)*exp;
            float output=target+(change+temp)*exp;
            if((target-current>0f)==(output>target)){output=target;velocity=0f;}
            return output;
        }

        public static bool TryParse(string id,out DioramaAnchor anchor)
        {
            foreach(var a in All)if(string.Equals(a.ToString(),id,StringComparison.OrdinalIgnoreCase)){anchor=a;return true;}
            anchor=DioramaAnchor.Overview;return false;
        }

        /// <summary>Ease-in-out (smootherstep): zero velocity and acceleration at both ends.</summary>
        public static float Ease(float t)
        {
            if(t<=0f)return 0f;
            if(t>=1f)return 1f;
            // Evaluate in double precision: float cancellation near t=1 can overshoot.
            double x=t;
            return (float)Math.Max(0d,Math.Min(1d,x*x*x*(x*(x*6d-15d)+10d)));
        }

        public static DioramaPoint ClampTarget(DioramaPoint p)=>new DioramaPoint(
            p.X<BoundsMinX?BoundsMinX:p.X>BoundsMaxX?BoundsMaxX:p.X,p.Y,
            p.Z<BoundsMinZ?BoundsMinZ:p.Z>BoundsMaxZ?BoundsMaxZ:p.Z);

        public static bool InBounds(DioramaPoint p)=>p.X>=BoundsMinX-1e-4f && p.X<=BoundsMaxX+1e-4f && p.Z>=BoundsMinZ-1e-4f && p.Z<=BoundsMaxZ+1e-4f;

        /// <summary>
        /// Moves the look-at target so the ground under the finger follows the finger: dragging right moves the
        /// view left. Units per pixel are measured at the target; screen-vertical motion is stretched by 1/sin(pitch)
        /// because the ground is foreshortened. Result is clamped to the pan bounds.
        /// </summary>
        public static DioramaPoint Pan(DioramaPoint target,float dxPixels,float dyPixels,float screenHeight,float distance,float fov=Fov,float pitch=Pitch,float yaw=Yaw)
        {
            if(screenHeight<1f)return ClampTarget(target);
            double k=2.0*distance*Math.Tan(fov*Math.PI/360.0)/screenHeight;
            double y=yaw*Math.PI/180,sp=Math.Max(.2,Math.Sin(pitch*Math.PI/180));
            double rx=Math.Cos(y),rz=-Math.Sin(y),fx=Math.Sin(y),fz=Math.Cos(y);
            double mx=-(rx*dxPixels*k)-(fx*dyPixels*k/sp);
            double mz=-(rz*dxPixels*k)-(fz*dyPixels*k/sp);
            return ClampTarget(new DioramaPoint((float)(target.X+mx),target.Y,(float)(target.Z+mz)));
        }
    }

    /// <summary>
    /// Smooth anchor-to-anchor travel. Focus() starts from the current (possibly mid-flight) pose so repeated taps
    /// never snap; Step() advances by real time. Once settled, pan and zoom set a goal that the camera follows with
    /// SmoothDamp (0.14 s). Stage and anchor limit the distance; pitch lowers toward 29° and FOV narrows when close.
    /// </summary>
    public sealed class DioramaCameraRig
    {
        DioramaCameraPose from,to;
        float elapsed,duration;
        DioramaPoint goalTarget,target;
        float goalDistance,distance;
        float vx,vz,vd;
        bool fixedPitch;
        DioramaStageLimits limits=DioramaStageLimits.Full;

        /// <summary>
        /// Progression limits (pan box and max distance) of the current <see cref="SanctuaryStage"/>. Setting it pulls the
        /// goal back inside at once; the SmoothDamp then eases the camera there.
        /// </summary>
        public DioramaStageLimits Limits
        {
            get=>limits;
            set{limits=value;goalTarget=limits.Clamp(goalTarget);goalDistance=limits.ClampDistance(goalDistance,Anchor);}
        }

        public DioramaAnchor Anchor{get;private set;}
        public bool Travelling=>elapsed<duration;
        /// <summary>Goal distance divided by the anchor distance (1 = anchor framing).</summary>
        public float Zoom=>to.Distance>0f?goalDistance/to.Distance:1f;
        public float GoalDistance=>goalDistance;
        public DioramaPoint GoalTarget=>goalTarget;
        public DioramaCameraPose Current{get;private set;}

        public DioramaCameraRig(DioramaAnchor start=DioramaAnchor.Overview)
        {
            Anchor=start;
            Current=from=to=DioramaCameraMath.PoseOf(start);
            Settle();elapsed=duration=0f;
        }

        void Settle()
        {
            goalTarget=target=to.Target;
            goalDistance=distance=to.Distance;
            vx=vz=vd=0f;
        }

        public void Focus(DioramaAnchor anchor,float seconds=DioramaCameraMath.TransitionSeconds)
        {
            FocusAt(anchor,DioramaCameraMath.TargetOf(anchor),DioramaCameraMath.DistanceOf(anchor),seconds);
        }

        // Scene-resolved framing uses the same transition, zoom reset and stage limits as a preset.
        public void FocusAt(DioramaAnchor anchor,DioramaPoint target,float requestedDistance,float seconds=DioramaCameraMath.TransitionSeconds,float? requestedFov=null,float? requestedPitch=null)
        {
            Anchor=anchor;
            fixedPitch=requestedPitch.HasValue || anchor==DioramaAnchor.Overview;
            from=Current;
            var pose=DioramaCameraMath.PoseOf(anchor);
            float d=limits.ClampDistance(requestedDistance,anchor);
            to=new DioramaCameraPose(limits.Clamp(target),d,requestedPitch.HasValue?Math.Max(24f,Math.Min(38f,requestedPitch.Value)):DioramaCameraMath.PitchFor(anchor,d),pose.Yaw,Math.Max(DioramaCameraMath.MinFov,Math.Min(DioramaCameraMath.MaxFov,requestedFov??pose.Fov)));
            Settle();
            elapsed=0f;duration=seconds>0f?seconds:0f;
            if(duration<=0f)Current=to;
        }

        public DioramaCameraPose Step(float dt)
        {
            if(Travelling)
            {
                elapsed+=dt>0f?dt:0f;
                float t=duration>0f?DioramaCameraMath.Ease(elapsed/duration):1f;
                Current=DioramaCameraPose.Lerp(from,to,t);
                return Current;
            }
            float st=DioramaCameraMath.SmoothTime;
            target=new DioramaPoint(
                DioramaCameraMath.SmoothDamp(target.X,goalTarget.X,ref vx,st,dt),goalTarget.Y,
                DioramaCameraMath.SmoothDamp(target.Z,goalTarget.Z,ref vz,st,dt));
            distance=DioramaCameraMath.SmoothDamp(distance,goalDistance,ref vd,st,dt);
            Current=new DioramaCameraPose(target,distance,fixedPitch?to.Pitch:DioramaCameraMath.PitchFor(Anchor,distance),to.Yaw,
                DioramaCameraMath.FovFor(to.Fov,to.Distance,distance));
            return Current;
        }

        /// <summary>Drag pan in screen pixels; ignored while travelling between anchors.</summary>
        public void Pan(float dxPixels,float dyPixels,float screenHeight)
        {
            if(Travelling)return;
            goalTarget=limits.Clamp(DioramaCameraMath.Pan(goalTarget,dxPixels,dyPixels,screenHeight,distance,Current.Fov,Current.Pitch,to.Yaw));
        }

        /// <summary>Multiplies the goal distance; factor &gt; 1 zooms out. Clamped to the active stage and anchor.</summary>
        public void ZoomBy(float factor)
        {
            if(Travelling || factor<=0f)return;
            goalDistance=limits.ClampDistance(goalDistance*factor,Anchor);
        }
    }
}
