using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Character;
using Dravio.Character.Integration;
using Dravio.EnvironmentArt;
using Dravio.Online;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dravio
{
    // Disposable visual state. Positions are never sent to the server or stored as progress.
    internal sealed class OnlineDragonPresentation
    {
        sealed class Resident
        {
            public string habitat,spawnId;
            public Vector3 home,position,target;
            public Quaternion rotation;
            public float nextMove;
            public bool moving;
        }
        readonly DragonVisualManager visuals;
        readonly SanctuaryLocationData locations;
        readonly SanctuaryDragonSync sync;
        readonly Dictionary<string,Resident> residents=new Dictionary<string,Resident>(StringComparer.Ordinal);
        readonly List<RaycastResult> uiHits=new List<RaycastResult>();
        bool tapPending,touchTap;
        Vector2 tapStart;
        public OnlineDragonPresentation(DragonVisualManager visuals,SanctuaryLocationData locations)
        {this.visuals=visuals;this.locations=locations;sync=new SanctuaryDragonSync(visuals);}
        static bool Ground(SanctuaryLocationData.SpawnPoint p)=>p!=null&&(string.IsNullOrEmpty(p.medium)||p.medium=="ground");
        bool Safe(Vector3 p,string habitat)
            =>locations.IsWalkable(p,habitat)&&locations.TryGroundHeight(p,out float y)&&Mathf.Abs(y-p.y)<.12f;
        bool ClearOfOthers(string id,Vector3 point)
        {
            foreach(var pair in residents)
                if(pair.Key!=id&&((pair.Value.position-point).sqrMagnitude<.81f||(pair.Value.home-point).sqrMagnitude<.81f))return false;
            return true;
        }
        bool Segment(string id,Resident r,Vector3 from,Vector3 to)
        {
            // Short ground paths only; no navigation through obstacles, water or other habitats.
            int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(from,to)/.15f));
            for(int i=0;i<=steps;i++)
            {
                var p=Vector3.Lerp(from,to,i/(float)steps);
                if(!Safe(p,r.habitat)||!ClearOfOthers(id,p))return false;
            }
            return true;
        }
        public string Apply(ServerWorld w)
        {
            if(w==null){Clear();return "";}
            var ordered=w.Dragons.Where(d=>d.Habitat!=null).OrderBy(d=>d.Id,StringComparer.Ordinal).ToArray();
            var ids=new HashSet<string>(ordered.Select(d=>d.Id),StringComparer.Ordinal);
            foreach(var id in residents.Keys.Where(id=>!ids.Contains(id)).ToArray())residents.Remove(id);
            var used=new HashSet<string>(StringComparer.Ordinal);
            // Reserve unchanged valid placements first, so new dragons cannot displace existing ones.
            foreach(var d in ordered)
                if(residents.TryGetValue(d.Id,out var r))
                {
                    var point=locations.SpawnPointsIn(d.Habitat).FirstOrDefault(p=>Ground(p)&&p.id==r.spawnId);
                    if(!OnlineWorldInteractionPolicy.RetainSpawn(r.habitat,d.Habitat,point!=null&&locations.IsWalkable(r.home,d.Habitat))||!used.Add(r.spawnId))
                        residents.Remove(d.Id);
                }
            bool missing=false;
            foreach(var d in ordered)
            {
                if(residents.ContainsKey(d.Id))continue;
                var p=locations.SpawnPointsIn(d.Habitat).FirstOrDefault(x=>Ground(x)&&!used.Contains(x.id)&&locations.IsWalkable(x.Position,d.Habitat));
                if(p==null){missing=true;continue;}
                used.Add(p.id);
                residents[d.Id]=new Resident{habitat=d.Habitat,spawnId=p.id,home=p.Position,position=p.Position,target=p.Position,rotation=p.Rotation,nextMove=Time.unscaledTime+UnityEngine.Random.Range(4f,9f)};
            }
            var frames=new List<SanctuaryDragonFrame>();
            foreach(var d in ordered)
            {
                if(!residents.TryGetValue(d.Id,out var r))continue;
                var stage=d.Xp>=d.Growth?DragonVisualStage.Adult:d.Xp*100>=d.Growth*35?DragonVisualStage.Juvenile:DragonVisualStage.Baby;
                frames.Add(new SanctuaryDragonFrame{uid=d.Id,speciesId=d.Species,variantId=d.Mutation,stage=stage,
                    genotype=d.Genes.Select(g=>new GenotypeEntry(g.Key,g.Value)).ToArray(),visible=true,position=r.position,rotation=r.rotation,
                    locomotion=r.moving?DragonLocomotion.Walk:DragonLocomotion.Idle,speed=r.moving?.35f:0f});
            }
            var report=sync.Sync(frames);
            return missing||report.failed>0?"Một số rồng chưa có model hoặc vị trí 3D phù hợp. Dữ liệu máy chủ vẫn nguyên vẹn.":"";
        }
        public void Tick(bool ready,float delta)
        {
            float now=Time.unscaledTime;
            float dt=Mathf.Clamp(delta,0,.05f);
            foreach(var pair in residents)
            {
                string id=pair.Key;var r=pair.Value;
                if(!visuals.TryGet(id,out var live))continue;
                bool interacting=live.CurrentInteraction!=DragonInteraction.None;
                if(!OnlineWorldInteractionPolicy.CanWander(ready,true,interacting,Safe(r.position,r.habitat)))
                {
                    r.moving=false;r.nextMove=now+3f;
                    if(!interacting&&live.State.locomotion!=DragonLocomotion.Idle)visuals.ApplyState(id,DragonVisualState.At(r.position,r.rotation));
                    continue;
                }
                if(!r.moving)
                {
                    if(now<r.nextMove)continue;
                    var offset=UnityEngine.Random.insideUnitCircle*.8f;
                    var target=r.home+new Vector3(offset.x,0,offset.y);
                    r.nextMove=now+UnityEngine.Random.Range(4f,9f);
                    if(Vector3.Distance(target,r.position)<.2f||!Segment(id,r,r.position,target))continue;
                    r.target=target;r.moving=true;
                }
                var next=Vector3.MoveTowards(r.position,r.target,.35f*dt);
                if(!Safe(next,r.habitat)||!ClearOfOthers(id,next))
                {r.moving=false;visuals.ApplyState(id,DragonVisualState.At(r.position,r.rotation));continue;}
                var direction=r.target-r.position;direction.y=0;
                if(direction.sqrMagnitude>.0001f)r.rotation=Quaternion.RotateTowards(r.rotation,Quaternion.LookRotation(direction),160f*dt);
                r.position=next;
                if((r.position-r.target).sqrMagnitude<.0001f)r.moving=false;
                visuals.ApplyState(id,new DragonVisualState{position=r.position,rotation=r.rotation,locomotion=r.moving?DragonLocomotion.Walk:DragonLocomotion.Idle,speed=r.moving?.35f:0f});
            }
        }
        bool WorldPoint(Vector2 p)
        {
            if(p.x<0||p.y<0||p.x>Screen.width||p.y>Screen.height)return false;
            if(EventSystem.current==null)return true;
            uiHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=p},uiHits);
            return !uiHits.Any(x=>x.module is GraphicRaycaster);
        }
        public void CancelTap()=>tapPending=false;
        public string ReadTap(Camera camera)
        {
            if(camera==null){CancelTap();return null;}
            var touch=Touchscreen.current;var mouse=Mouse.current;
            if(touch!=null&&touch.touches.Count(t=>t.press.isPressed)>1){CancelTap();return null;}
            bool useTouch=touch!=null&&(touch.primaryTouch.press.isPressed||touch.primaryTouch.press.wasReleasedThisFrame);
            var button=useTouch?touch.primaryTouch.press:mouse?.leftButton;
            if(button==null){CancelTap();return null;}
            var point=useTouch?touch.primaryTouch.position.ReadValue():mouse.position.ReadValue();
            if(button.wasPressedThisFrame){tapStart=point;touchTap=useTouch;tapPending=WorldPoint(point);}
            if(!tapPending)return null;
            float slop=Mathf.Max(8f,Mathf.Min(Screen.width,Screen.height)*.012f);
            if(!OnlineWorldInteractionPolicy.AcceptTap(true,true,touchTap==useTouch,true,(point-tapStart).sqrMagnitude,slop)){CancelTap();return null;}
            if(!button.wasReleasedThisFrame)return null;
            CancelTap();if(!WorldPoint(point))return null;
            Ray ray=camera.ScreenPointToRay(point);float nearest=float.PositiveInfinity;string hit=null;
            foreach(var id in residents.Keys)
                if(visuals.TryGet(id,out var live)&&!live.Hidden&&live.WorldBounds().IntersectRay(ray,out float distance)&&distance<nearest)
                {nearest=distance;hit=id;}
            if(hit!=null&&Physics.Raycast(ray,out var obstruction,nearest)&&obstruction.collider!=null)
            {
                var model=obstruction.collider.GetComponentInParent<DragonVisualInstance>();
                if(model==null||model.Uid!=hit)return null;
            }
            return hit;
        }
        public bool TryAnchor(string id,out Vector3 point)
        {
            point=default;
            if(id==null||!residents.ContainsKey(id)||!visuals.TryGet(id,out var live)||live.Hidden)return false;
            var b=live.WorldBounds();point=new Vector3(b.center.x,b.max.y+.18f,b.center.z);
            return !float.IsNaN(point.x+point.y+point.z)&&!float.IsInfinity(point.x+point.y+point.z);
        }
        public void React(CareReceipt receipt)
        {
            if(receipt==null||!residents.TryGetValue(receipt.DragonId,out var r)||!visuals.IsLive(receipt.DragonId))return;
            r.moving=false;r.nextMove=Time.unscaledTime+4f;
            visuals.ApplyState(receipt.DragonId,DragonVisualState.At(r.position,r.rotation));
            visuals.Trigger(receipt.DragonId,receipt.Pet?DragonInteraction.Happy:DragonInteraction.Eat);
        }
        public void Clear(){CancelTap();residents.Clear();sync.Clear();}
    }
}
