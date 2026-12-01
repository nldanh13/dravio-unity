using System;

namespace Dravio
{
    /// <summary>
    /// Ambient flights of winged dragons in every realm (owner decision 2026-12; presentation only, no Domain state).
    /// A flight is a closed loop: take off on the spot, climb, circle once around a point beside the take-off spot,
    /// glide down and land exactly where it started, so the ground route and placement never change.
    /// Everything here is deterministic from a seed so it is testable outside Unity.
    /// </summary>
    public static class AmbientFlightPolicy
    {
        public enum Phase { Climb, Cruise, Descend, Done }

        public struct Plan
        {
            public float Duration,Radius,Height,StartAngleRad;
            public bool Clockwise;
        }

        public struct Sample
        {
            /// <summary>Offset from the take-off point (x, up, z).</summary>
            public float X,Y,Z;
            /// <summary>Heading in degrees (Unity yaw: 0 = +z, 90 = +x).</summary>
            public float YawDeg;
            /// <summary>Climb rate (+ up), for pitch.</summary>
            public float Vertical;
            /// <summary>Horizontal speed along the path.</summary>
            public float Speed;
            public Phase Phase;
            /// <summary>Wings flapping (climb and part of the cruise) or gliding (descent and the calm half of the loop).</summary>
            public bool Gliding;
        }

        public const float ClimbShare=.22f,DescendShare=.22f;
        /// <summary>One flight at a time keeps it special and cheap; next one after this wait (seconds, seeded).</summary>
        public const float MinWait=45f,MaxWait=120f;

        static float Unit(int seed,int salt)
        {
            unchecked
            {
                uint h=(uint)seed*2654435761u^(uint)salt*2246822519u;
                h^=h>>15;h*=2246822519u;h^=h>>13;h*=3266489917u;h^=h>>16;
                return (h&0xFFFFFF)/(float)0x1000000;
            }
        }

        /// <summary>Flight shape from a seed: 10–14 s, radius 2.4–3.6, height 1.8–2.6, random start direction and turn.</summary>
        public static Plan PlanFor(int seed)=>new Plan
        {
            Duration=10f+4f*Unit(seed,1),
            Radius=2.4f+1.2f*Unit(seed,2),
            Height=1.8f+.8f*Unit(seed,3),
            StartAngleRad=(float)(Unit(seed,4)*Math.PI*2),
            Clockwise=Unit(seed,5)<.5f,
        };

        public static float NextWait(int seed)=>MinWait+(MaxWait-MinWait)*Unit(seed,6);

        static float Smooth(float x){x=Math.Max(0f,Math.Min(1f,x));return x*x*(3f-2f*x);}

        /// <summary>Altitude share 0..1 at normalised time u: smooth climb, hold, smooth descent.</summary>
        public static float Altitude(float u)=>u<ClimbShare?Smooth(u/ClimbShare):u>1f-DescendShare?Smooth((1f-u)/DescendShare):1f;

        public static Sample At(Plan p,float t)
        {
            if(p.Duration<=0f || t>=p.Duration)return new Sample{Phase=Phase.Done,YawDeg=0f};
            t=Math.Max(0f,t);
            float u=t/p.Duration;
            // One full loop around a centre one radius away from the take-off point; starts and ends at the take-off point.
            float dir=p.Clockwise?-1f:1f;
            float a=p.StartAngleRad+(float)Math.PI+dir*u*(float)(Math.PI*2);
            float cx=(float)Math.Cos(p.StartAngleRad)*p.Radius,cz=(float)Math.Sin(p.StartAngleRad)*p.Radius;
            float x=cx+(float)Math.Cos(a)*p.Radius,z=cz+(float)Math.Sin(a)*p.Radius;
            // Tangent of the loop gives the heading.
            float tx=-(float)Math.Sin(a)*dir,tz=(float)Math.Cos(a)*dir;
            float yaw=(float)(Math.Atan2(tx,tz)*180.0/Math.PI);
            const float h=.001f;
            float vertical=(Altitude(Math.Min(1f,u+h))-Altitude(Math.Max(0f,u-h)))/(2f*h)*p.Height/p.Duration;
            var phase=u<ClimbShare?Phase.Climb:u>=1f-DescendShare?Phase.Descend:Phase.Cruise;
            return new Sample
            {
                X=x,Y=Altitude(u)*p.Height,Z=z,YawDeg=yaw,Vertical=vertical,
                Speed=(float)(Math.PI*2*p.Radius/p.Duration),Phase=phase,
                Gliding=phase==Phase.Descend || (phase==Phase.Cruise && u>.5f),
            };
        }

        /// <summary>Tapped or needed on the ground: skip straight to the descent (never teleports).</summary>
        public static float Hurry(Plan p,float t)=>Math.Max(t,p.Duration*(1f-DescendShare)+1e-3f);

        /// <summary>Who may take off now: a winged ground dragon that is idle or wandering, not selected, not in a pair act.</summary>
        public static bool MayTakeOff(bool winged,bool onGround,bool selected,bool social,bool busyPose)=>
            winged && onGround && !selected && !social && !busyPose;
    }
}
