using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Character;
using UnityEngine;

namespace Dravio
{
    /// <summary>
    /// Ambient flights (owner decision 2026-12: winged dragons fly in every realm). Presentation only: one winged
    /// ground dragon at a time takes off on the spot, loops once around a point beside it and lands where it started
    /// (<see cref="AmbientFlightPolicy"/>), so its ground position, route and Domain state never change.
    /// Selecting the dragon or a pair act sends it straight into the descent. Dust bursts on take-off and landing.
    /// </summary>
    public sealed partial class LivingSanctuaryPresentation
    {
        sealed class Flight{public AmbientFlightPolicy.Plan plan;public float t;public bool hurried;}

        readonly Dictionary<string,Flight> flights=new(StringComparer.Ordinal);
        float nextFlightAt=-1f;
        int flightSeed=1;

        /// <summary>True while the dragon is in an ambient flight.</summary>
        public bool Flying(string uid)=>uid!=null && flights.ContainsKey(uid);

        static bool BusyPose(DragonBehaviorIntent i)=>i==DragonBehaviorIntent.Sleep || i==DragonBehaviorIntent.Rest ||
            i==DragonBehaviorIntent.Recover || i==DragonBehaviorIntent.Eat || i==DragonBehaviorIntent.Drink || i==DragonBehaviorIntent.Bask;

        void ScheduleFlight()
        {
            if(flights.Count>0)return;
            float now=Time.time;
            // The first flight comes sooner so a new player sees one.
            if(nextFlightAt<0f){nextFlightAt=now+AmbientFlightPolicy.NextWait(flightSeed++)*.35f;return;}
            if(now<nextFlightAt)return;
            nextFlightAt=now+AmbientFlightPolicy.NextWait(flightSeed++);
            var ready=residents.Values
                .Where(r=>AmbientFlightPolicy.MayTakeOff(r.canFly,!r.Spatial,r.uid==selected,Social!=null && Social.Contains(r.uid),BusyPose(r.shownIntent))
                    && manager.IsLive(r.uid))
                .OrderBy(r=>r.uid,StringComparer.Ordinal).ToList();
            if(ready.Count==0)return;
            var pick=ready[flightSeed%ready.Count];
            flights[pick.uid]=new Flight{plan=AmbientFlightPolicy.PlanFor(flightSeed*7919+ready.Count)};
            if(DragonFx.Instance!=null)DragonFx.Instance.Burst(DragonFxPolicy.Burst.TakeOff,pick.position);
        }

        /// <summary>Advances the dragon's flight; false when it is not flying (the ground step then runs as usual).</summary>
        bool FlightStep(Resident r,float dt,out Vector3 position,out Quaternion rotation,out float speed,out float turn,
            out float vertical,out DragonBehaviorIntent intent)
        {
            position=r.position;rotation=r.rotation;speed=turn=vertical=0f;intent=DragonBehaviorIntent.None;
            if(!flights.TryGetValue(r.uid,out var f))return false;
            if(r.Spatial || !manager.IsLive(r.uid)){flights.Remove(r.uid);return false;}
            if(!f.hurried && (r.uid==selected || (Social!=null && Social.Contains(r.uid))))
            {f.t=AmbientFlightPolicy.Hurry(f.plan,f.t);f.hurried=true;}
            float yawBefore=AmbientFlightPolicy.At(f.plan,f.t).YawDeg;
            f.t+=dt;
            var s=AmbientFlightPolicy.At(f.plan,f.t);
            if(s.Phase==AmbientFlightPolicy.Phase.Done)
            {
                flights.Remove(r.uid);
                if(DragonFx.Instance!=null)DragonFx.Instance.Burst(DragonFxPolicy.Burst.Land,r.position);
                return false;
            }
            position=r.position+new Vector3(s.X,s.Y,s.Z);
            rotation=Quaternion.Euler(0f,s.YawDeg,0f);
            speed=s.Speed;vertical=s.Vertical;
            turn=dt>0f?Mathf.DeltaAngle(yawBefore,s.YawDeg)/dt:0f;
            intent=s.Gliding?DragonBehaviorIntent.Glide:DragonBehaviorIntent.Fly;
            return true;
        }
    }
}
