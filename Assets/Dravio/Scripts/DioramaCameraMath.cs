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

        public static DioramaCameraPose Lerp(DioramaCameraPose a,DioramaCameraPose b,float t)=>new DioramaCameraPose(
            DioramaPoint.Lerp(a.Target,b.Target,t),a.Distance+(b.Distance-a.Distance)*t,
            a.Pitch+(b.Pitch-a.Pitch)*t,a.Yaw+(b.Yaw-a.Yaw)*t,a.Fov+(b.Fov-a.Fov)*t);
    }

    /// <summary>
    /// Static diorama camera data. Anchor targets and distances mirror Phase1Layout.json (read-only source,
    /// checked by DioramaIntegrationTests); the gameplay FOV is a fixed 28° for every anchor.
    /// </summary>
    public static class DioramaCameraMath
    {
        public const float Fov=28f,Pitch=35.5f,Yaw=-38f,NearClip=.5f,FarClip=350f;
        public const float TransitionSeconds=.9f;
        public const float MinZoom=.7f,MaxZoom=1.35f;
        // Pan bounds for the look-at target on the ground plane: landmark extents (x -36.5..48, z -23..38) + 6 m.
        public const float BoundsMinX=-42.5f,BoundsMaxX=54f,BoundsMinZ=-29f,BoundsMaxZ=44f;

        public static readonly DioramaAnchor[] All={DioramaAnchor.Overview,DioramaAnchor.Meadow,DioramaAnchor.AquaticAbyss,DioramaAnchor.SkyAstral,DioramaAnchor.RuinedPlateau};

        public static DioramaPoint TargetOf(DioramaAnchor a)=>a switch
        {
            DioramaAnchor.Meadow=>new DioramaPoint(0f,.5f,1f),
            DioramaAnchor.AquaticAbyss=>new DioramaPoint(-28f,-10f,-14f),
            DioramaAnchor.SkyAstral=>new DioramaPoint(32f,17f,27f),
            DioramaAnchor.RuinedPlateau=>new DioramaPoint(28f,-8f,-20f),
            _=>new DioramaPoint(2f,0f,2f),
        };

        public static float DistanceOf(DioramaAnchor a)=>a switch
        {
            DioramaAnchor.Meadow=>36f,
            DioramaAnchor.AquaticAbyss=>40f,
            DioramaAnchor.SkyAstral=>42f,
            DioramaAnchor.RuinedPlateau=>38f,
            _=>64f,
        };

        public static DioramaCameraPose PoseOf(DioramaAnchor a)=>new DioramaCameraPose(TargetOf(a),DistanceOf(a),Pitch,Yaw,Fov);

        public static bool TryParse(string id,out DioramaAnchor anchor)
        {
            foreach(var a in All)if(string.Equals(a.ToString(),id,StringComparison.OrdinalIgnoreCase)){anchor=a;return true;}
            anchor=DioramaAnchor.Overview;return false;
        }

        /// <summary>Ease-in-out (smootherstep): zero velocity and acceleration at both ends.</summary>
        public static float Ease(float t)
        {
            t=t<0?0:t>1?1:t;
            return t*t*t*(t*(t*6f-15f)+10f);
        }

        public static float ClampZoom(float z)=>z<MinZoom?MinZoom:z>MaxZoom?MaxZoom:z;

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
    /// never snap; Step() advances by real time. Pan and zoom are applied on top of the settled anchor pose.
    /// </summary>
    public sealed class DioramaCameraRig
    {
        DioramaCameraPose from,to;
        float elapsed,duration;
        DioramaPoint panTarget;
        float zoom=1f;

        public DioramaAnchor Anchor{get;private set;}
        public bool Travelling=>elapsed<duration;
        public float Zoom=>zoom;
        public DioramaCameraPose Current{get;private set;}

        public DioramaCameraRig(DioramaAnchor start=DioramaAnchor.Overview)
        {
            Anchor=start;
            Current=from=to=DioramaCameraMath.PoseOf(start);
            panTarget=to.Target;elapsed=duration=0f;
        }

        public void Focus(DioramaAnchor anchor,float seconds=DioramaCameraMath.TransitionSeconds)
        {
            Anchor=anchor;
            from=Current;
            to=DioramaCameraMath.PoseOf(anchor);
            panTarget=to.Target;zoom=1f;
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
            Current=new DioramaCameraPose(panTarget,to.Distance*zoom,to.Pitch,to.Yaw,to.Fov);
            return Current;
        }

        /// <summary>Drag pan in screen pixels; ignored while travelling between anchors.</summary>
        public void Pan(float dxPixels,float dyPixels,float screenHeight)
        {
            if(Travelling)return;
            panTarget=DioramaCameraMath.Pan(panTarget,dxPixels,dyPixels,screenHeight,to.Distance*zoom,to.Fov,to.Pitch,to.Yaw);
        }

        /// <summary>Multiplies the anchor distance; factor &gt; 1 zooms out. Clamped to [MinZoom, MaxZoom].</summary>
        public void ZoomBy(float factor)
        {
            if(Travelling || factor<=0f)return;
            zoom=DioramaCameraMath.ClampZoom(zoom*factor);
        }
    }
}
