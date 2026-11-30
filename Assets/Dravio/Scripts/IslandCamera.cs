using System.Collections.Generic;
using System.Linq;
using Dravio.EnvironmentArt;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// U6.3 — island camera: starts closer than the fitted overview (dragons read at a glance), drag to look
    /// around, pinch or mouse wheel to zoom between <see cref="IslandViewMath.MinZoom"/> and the full overview.
    /// It only feeds <see cref="SanctuaryCameraFit.SetView"/>; the fitted framing, the drawer inset and the
    /// dragon follow camera (which disables the fit while it runs) are unchanged. Presentation only.
    /// Added next to the journey banner by <see cref="IslandHud"/>.
    /// Diorama 3D (perspective main camera, see <see cref="DioramaPresentationConfig"/>): instead drives a
    /// <see cref="DioramaCameraRig"/> that travels smoothly between the five anchors (Overview, Meadow, AquaticAbyss,
    /// SkyAstral, RuinedPlateau) at a fixed 28° FOV; drag pans the look-at target inside the diorama pan bounds and
    /// pinch / wheel / zoom buttons scale the anchor distance. Keys 1-5 focus the anchors in the Editor and on desktop.
    /// </summary>
    public sealed class IslandCamera : MonoBehaviour
    {
        const float DragThresholdPx=12f;
        readonly HashSet<SanctuaryCameraFit> seen=new HashSet<SanctuaryCameraFit>();
        readonly List<RaycastResult> hits=new List<RaycastResult>();
        SanctuaryCameraFit fit;
        Camera view;
        float zoom=1f;
        Vector2 offset;
        bool pressed,onWorld,dragging;
        Vector2 pressAt,lastPoint;
        float pinchDistance;
        DioramaCameraRig rig;
        Camera rigCamera;

        /// <summary>True while a drag is panning the island (taps on dragons are not drags).</summary>
        public bool Dragging=>dragging;

        /// <summary>Current presentation mode for the main camera (orthographic gameplay stays Legacy2D).</summary>
        public static WorldPresentationMode ModeFor(Camera cam)=>DioramaPresentationConfig.Resolve(cam!=null && !cam.orthographic);

        /// <summary>Diorama anchor the camera is at or travelling to (Overview when not in diorama mode).</summary>
        public DioramaAnchor Anchor=>rig!=null?rig.Anchor:DioramaAnchor.Overview;
        public bool Travelling=>rig!=null && rig.Travelling;

        /// <summary>Living World audio: the diorama look-at target (ground plane x,z) while the anchor camera drives the view.</summary>
        public bool TryLookTarget(out Vector3 target)
        {
            if(rig==null || rigCamera==null){target=default;return false;}
            var t=rig.Current.Target;target=new Vector3(t.X,t.Y,t.Z);return true;
        }

        /// <summary>Smoothly travel to a diorama anchor. No effect in the orthographic 2D presentation.</summary>
        public void FocusAnchor(DioramaAnchor anchor)
        {
            if(rig==null)rig=new DioramaCameraRig(DioramaAnchor.Overview);
            FocusResolved(anchor);
        }

        /// <summary>Focus the anchor that frames a sanctuary zone ("origin", "ocean", "sky", "ruins").</summary>
        public void FocusZone(string zoneId)=>FocusAnchor(DioramaPresentationConfig.AnchorForZone(zoneId));

        void Update()
        {
            var cam=Camera.main;
            if(cam!=null && DioramaPresentationConfig.UseAnchorCamera(ModeFor(cam))){UpdateDiorama(cam);return;}
            if(rigCamera!=null){rigCamera=null;pressed=dragging=false;pinchDistance=0f;}
            var f=cam!=null?cam.GetComponent<SanctuaryCameraFit>():null;
            if(f!=fit){fit=f;view=cam;pressed=dragging=false;pinchDistance=0f;if(fit!=null){zoom=fit.ViewZoom;offset=fit.ViewOffset;}}
            if(fit==null || !fit.enabled || view==null || !view.orthographic){pressed=dragging=false;pinchDistance=0f;return;}
            if(fit.FittedSize<=0f)return; // not applied yet
            var free=fit.FreeViewport;
            float halfH=fit.FittedSize,halfW=fit.FittedSize*Mathf.Max(.1f,view.aspect);
            if(seen.Add(fit) && Mathf.Approximately(fit.ViewZoom,1f))
            {
                zoom=IslandViewMath.DefaultZoom;
                IslandViewMath.Centre(zoom,free.xMin,free.xMax,free.yMin,free.yMax,halfW,halfH,out float cx,out float cy);
                offset=new Vector2(cx,cy);
            }
            ReadInput(free,halfW,halfH);
            float ox=offset.x,oy=offset.y;
            IslandViewMath.Clamp(ref ox,ref oy,zoom,free.xMin,free.xMax,free.yMin,free.yMax,halfW,halfH);
            offset=new Vector2(ox,oy);
            fit.SetView(zoom,offset);
        }

        void ReadInput(Rect free,float halfW,float halfH)
        {
            var touch=Touchscreen.current;
            int fingers=0;Vector2 p=default,q=default;
            if(touch!=null)
                foreach(var finger in touch.touches)
                {
                    if(!finger.press.isPressed)continue;
                    if(fingers==0)p=finger.position.ReadValue();else if(fingers==1)q=finger.position.ReadValue();
                    fingers++;
                }
            if(fingers>=2)
            {
                pressed=dragging=false;
                float d=Vector2.Distance(p,q);
                var mid=(p+q)*.5f;
                if(d>8f && pinchDistance>8f && OnWorld(mid,free))
                    ZoomAt(zoom*Mathf.Clamp(pinchDistance/d,.8f,1.25f),mid,free,halfW,halfH);
                pinchDistance=d;
                return;
            }
            pinchDistance=0f;
            bool down;Vector2 point;
            if(fingers==1){down=true;point=p;}
            else
            {
                var mouse=Mouse.current;
                if(mouse==null){pressed=dragging=false;return;}
                point=mouse.position.ReadValue();
                down=mouse.leftButton.isPressed;
                float scroll=mouse.scroll.ReadValue().y;
                if(!Mathf.Approximately(scroll,0f) && OnWorld(point,free))
                    ZoomAt(zoom*Mathf.Exp(-Mathf.Clamp(IslandViewMath.WheelNotches(scroll),-3f,3f)*.2f),point,free,halfW,halfH);
            }
            if(!down){pressed=dragging=false;return;}
            if(!pressed){pressed=true;onWorld=OnWorld(point,free);pressAt=lastPoint=point;dragging=false;return;}
            if(!onWorld)return;
            if(!dragging && (point-pressAt).sqrMagnitude>=DragThresholdPx*DragThresholdPx)dragging=true;
            if(dragging)
            {
                var delta=point-lastPoint;
                float ox=offset.x,oy=offset.y;
                IslandViewMath.Drag(ref ox,ref oy,delta.x,delta.y,Screen.height,zoom,halfH);
                offset=new Vector2(ox,oy);
            }
            lastPoint=point;
        }

        /// <summary>U6.5: on-screen zoom buttons; factor &gt; 1 zooms out. Zooms about the centre of the free area.</summary>
        public void ZoomStep(float factor)
        {
            if(rigCamera!=null){rig.ZoomBy(factor);return;}
            if(fit==null || !fit.enabled || view==null || fit.FittedSize<=0f)return;
            var free=fit.FreeViewport;
            float halfH=fit.FittedSize,halfW=fit.FittedSize*Mathf.Max(.1f,view.aspect);
            var centre=view.ViewportToScreenPoint(new Vector3(free.center.x,free.center.y,0f));
            ZoomAt(zoom*factor,centre,free,halfW,halfH);
            float ox=offset.x,oy=offset.y;
            IslandViewMath.Clamp(ref ox,ref oy,zoom,free.xMin,free.xMax,free.yMin,free.yMax,halfW,halfH);
            offset=new Vector2(ox,oy);
            fit.SetView(zoom,offset);
        }

        /// <summary>U6.6 build mode: pan by a screen delta (the build overlay takes the pointer, not this component).</summary>
        public void PanPixels(Vector2 delta)
        {
            if(rigCamera!=null){rig.Pan(delta.x,delta.y,Screen.height);return;}
            if(fit==null || !fit.enabled || view==null || fit.FittedSize<=0f)return;
            var free=fit.FreeViewport;
            float halfH=fit.FittedSize,halfW=fit.FittedSize*Mathf.Max(.1f,view.aspect);
            float ox=offset.x,oy=offset.y;
            IslandViewMath.Drag(ref ox,ref oy,delta.x,delta.y,Screen.height,zoom,halfH);
            IslandViewMath.Clamp(ref ox,ref oy,zoom,free.xMin,free.xMax,free.yMin,free.yMax,halfW,halfH);
            offset=new Vector2(ox,oy);
            fit.SetView(zoom,offset);
        }

        /// <summary>
        /// Cozy extras (photo / zen): while set, the final pose is this function of the rig pose and the frame time, and
        /// player input does not move the rig. The rig itself (limits, anchor, pan, zoom) is never written, so clearing
        /// the override gives back exactly the gameplay camera.
        /// </summary>
        public System.Func<DioramaCameraPose,float,DioramaCameraPose> PoseOverride;
        /// <summary>Rig state for <see cref="CozyViewSnapshot"/> (default when not in diorama mode).</summary>
        public DioramaStageLimits RigLimits=>rig!=null?rig.Limits:DioramaStageLimits.Full;
        public DioramaCameraPose RigPose=>rig!=null?rig.Current:DioramaCameraMath.PoseOf(DioramaAnchor.Overview);
        public bool InDiorama=>rigCamera!=null;

        public bool Active=>(fit!=null && fit.enabled && view!=null && view.orthographic) || rigCamera!=null;

        void UpdateDiorama(Camera cam)
        {
            if(rigCamera!=cam)
            {
                rigCamera=cam;view=cam;fit=null;pressed=dragging=false;pinchDistance=0f;
                if(rig==null)rig=new DioramaCameraRig(DioramaAnchor.Overview);
                if(SectCompoundScene.IsApplied(cam.gameObject.scene) && SanctuaryStageEvaluator.AnchorUnlocked(rig.Anchor,SanctuaryVisualStage.Effective))
                {
                    rig.Limits=SanctuaryStageEvaluator.Limits(SanctuaryVisualStage.Effective);
                    FocusResolved(rig.Anchor,0f);
                }
                cam.nearClipPlane=DioramaCameraMath.NearClip;cam.farClipPlane=DioramaCameraMath.FarClip;
            }
            ApplyStage();
            float dt=Time.unscaledDeltaTime;
            if(PoseOverride!=null){pressed=dragging=false;pinchDistance=0f;Apply(cam,PoseOverride(rig.Step(dt),dt));return;}
            ReadDioramaInput();
            Apply(cam,rig.Step(dt));
        }

        SanctuaryStage? rigStage;

        /// <summary>Progression: pan box, max distance and open anchors follow <see cref="SanctuaryVisualStage.Effective"/>.</summary>
        void ApplyStage()
        {
            var stage=SanctuaryVisualStage.Effective;
            if(rigStage==stage)return;
            bool first=rigStage==null;
            rigStage=stage;
            rig.Limits=SanctuaryStageEvaluator.Limits(stage);
            if(!SanctuaryStageEvaluator.AnchorUnlocked(rig.Anchor,stage))FocusResolved(DioramaAnchor.Meadow,first?0f:DioramaCameraMath.TransitionSeconds);
        }

        /// <summary>Focus an anchor if the current stage has opened it; returns false (no move) for a locked anchor.</summary>
        public bool TryFocus(DioramaAnchor anchor)
        {
            if(Hybrid25DWorld.Active && (anchor==DioramaAnchor.Overview || anchor==DioramaAnchor.Meadow))
            {
                if(fit==null || !fit.enabled)return false;
                zoom=anchor==DioramaAnchor.Overview?2.3f:IslandViewMath.DefaultZoom;
                offset=Vector2.zero;fit.SetView(zoom,offset);return true;
            }
            if(rig==null || !SanctuaryStageEvaluator.AnchorUnlocked(anchor,SanctuaryVisualStage.Effective))return false;
            FocusResolved(anchor);
            return true;
        }

        void FocusResolved(DioramaAnchor anchor,float seconds=DioramaCameraMath.TransitionSeconds)
        {
            pressed=dragging=false;pinchDistance=0f;
            var cam=rigCamera!=null?rigCamera:Camera.main;
            if(anchor==DioramaAnchor.Meadow && SanctuaryVisualStage.Effective==SanctuaryStage.Act0_FirstEgg && cam!=null)
            {
                var meadow=SectCompoundScene.Root(cam.gameObject.scene,SectCompoundScene.Zones[0]);
                var nest=meadow!=null?meadow.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="LM_DragonNest"):null;
                if(nest!=null)
                {
                    var p=nest.position;
                    rig.FocusAt(anchor,new DioramaPoint(p.x,p.y,p.z),DioramaCameraMath.MinDistance,seconds,20f,35f);
                    return;
                }
            }
            if(SectCompoundScene.TryFrame(cam,anchor,rig.Limits,SanctuaryVisualStage.Effective,out var target,out float distance,out float fov,out float pitch))
            {
                bool fixedScenePitch=anchor==DioramaAnchor.Overview ||
                    SectCompoundScene.Root(cam.gameObject.scene,SectCompoundScene.Zones[0])?.Find(SectCompoundScene.ReadabilityMarker)!=null;
                rig.FocusAt(anchor,target,distance,seconds,fov,fixedScenePitch?(float?)pitch:null);
            }
            else if(anchor==DioramaAnchor.RuinedPlateau && TryRuinsFrame(out target,out distance,out fov))
                rig.FocusAt(anchor,target,distance,seconds,requestedFov:fov);
            else rig.Focus(anchor,seconds);
        }

        public bool TryFocusPoint(DioramaAnchor anchor,Vector3 point)
        {
            if(Hybrid25DWorld.Active && anchor==DioramaAnchor.Meadow && fit!=null && fit.enabled && view!=null && fit.FittedSize>0f)
            {
                zoom=IslandViewMath.DefaultZoom;
                var delta=point-fit.anchorPosition;
                float ox=Vector3.Dot(delta,view.transform.right),oy=Vector3.Dot(delta,view.transform.up);
                var free=fit.FreeViewport;
                IslandViewMath.Clamp(ref ox,ref oy,zoom,free.xMin,free.xMax,free.yMin,free.yMax,fit.FittedSize*Mathf.Max(.1f,view.aspect),fit.FittedSize);
                offset=new Vector2(ox,oy);fit.SetView(zoom,offset);return true;
            }
            if(rig==null || !SanctuaryStageEvaluator.AnchorUnlocked(anchor,SanctuaryVisualStage.Effective))return false;
            pressed=dragging=false;pinchDistance=0f;
            rig.FocusAt(anchor,new DioramaPoint(point.x,point.y,point.z),DioramaCameraMath.MinDistance,.65f,20f,32f);
            return true;
        }

        bool TryRuinsFrame(out DioramaPoint target,out float distance,out float fov)
        {
            target=default;distance=0;fov=DioramaCameraMath.Fov;
            var cam=rigCamera!=null?rigCamera:Camera.main;
            if(cam==null || cam.orthographic || !cam.gameObject.scene.IsValid())return false;
            var root=cam.gameObject.scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="06_Zone4_RuinedPlateau");
            if(root==null)return false;
            // The preview builder translates Zone 4 after the authored layout is loaded.
            // Resolve world-space geometry in the playable scene, not the obsolete layout coordinates.
            var cap=root.transform.Find("Ruined_Plateau");
            if(cap==null)return false;
            var core=root.transform.Find("TerrainBeautySeams_v5/V5_Closed_Ruined_Plateau");
            var gate=root.transform.Find("LM_RuinedGates");
            if(gate==null)gate=root.transform.Find("Landmarks/LM_RuinedGates");
            Bounds bounds=default;bool found=false;
            void Include(Transform t,bool visibleOnly)
            {
                if(t==null)return;
                foreach(var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if(visibleOnly && (!r.enabled || !r.gameObject.activeInHierarchy))continue;
                    var b=r.bounds;
                    if(b.size.sqrMagnitude<.001f)continue;
                    if(!found){bounds=b;found=true;}else bounds.Encapsulate(b);
                }
            }
            Include(core,true);
            if(!found)Include(cap,false); // original cap is retained even when its renderer is disabled
            Include(gate,true);
            if(!found)return false;
            var center=bounds.center;
            target=rig.Limits.Clamp(new DioramaPoint(center.x,center.y,center.z));
            var lo=bounds.min;var hi=bounds.max;
            var min=new DioramaPoint(lo.x,lo.y,lo.z);var max=new DioramaPoint(hi.x,hi.y,hi.z);
            fov=DioramaCameraMath.RuinsFitFov(min,max,target,cam.aspect);
            distance=DioramaCameraMath.RuinsFitDistance(min,max,target,cam.aspect,fov);
            return true;
        }

        static void Apply(Camera cam,DioramaCameraPose pose)
        {
            var p=pose.Position;
            cam.fieldOfView=pose.Fov;
            cam.transform.SetPositionAndRotation(new Vector3(p.X,p.Y,p.Z),Quaternion.Euler(pose.Pitch,pose.Yaw,0f));
        }

        void ReadDioramaInput()
        {
            var keys=Keyboard.current;
            if(keys!=null)
            {
                // Top-row digits and the numeric keypad both work.
                if(keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame)TryFocus(DioramaAnchor.Overview);
                else if(keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame)TryFocus(DioramaAnchor.Meadow);
                else if(keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame)TryFocus(DioramaAnchor.AquaticAbyss);
                else if(keys.digit4Key.wasPressedThisFrame || keys.numpad4Key.wasPressedThisFrame)TryFocus(DioramaAnchor.SkyAstral);
                else if(keys.digit5Key.wasPressedThisFrame || keys.numpad5Key.wasPressedThisFrame)TryFocus(DioramaAnchor.RuinedPlateau);
            }
            var whole=new Rect(0f,0f,1f,1f);
            var touch=Touchscreen.current;
            int fingers=0;Vector2 p=default,q=default;
            if(touch!=null)
                foreach(var finger in touch.touches)
                {
                    if(!finger.press.isPressed)continue;
                    if(fingers==0)p=finger.position.ReadValue();else if(fingers==1)q=finger.position.ReadValue();
                    fingers++;
                }
            if(fingers>=2)
            {
                pressed=dragging=false;
                float d=Vector2.Distance(p,q);
                if(d>8f && pinchDistance>8f && OnWorld((p+q)*.5f,whole))rig.ZoomBy(Mathf.Clamp(pinchDistance/d,.8f,1.25f));
                pinchDistance=d;
                return;
            }
            pinchDistance=0f;
            bool down;Vector2 point;
            if(fingers==1){down=true;point=p;}
            else
            {
                var mouse=Mouse.current;
                if(mouse==null){pressed=dragging=false;return;}
                point=mouse.position.ReadValue();
                down=mouse.leftButton.isPressed || mouse.middleButton.isPressed; // spec 4: left or middle drag pans
                float scroll=mouse.scroll.ReadValue().y;
                if(!Mathf.Approximately(scroll,0f) && OnWorld(point,whole))
                    rig.ZoomBy(Mathf.Exp(-Mathf.Clamp(IslandViewMath.WheelNotches(scroll),-3f,3f)*.2f));
            }
            if(!down){pressed=dragging=false;return;}
            if(!pressed){pressed=true;onWorld=OnWorld(point,whole) && !InButtonArea(point);pressAt=lastPoint=point;dragging=false;return;}
            if(!onWorld)return;
            if(!dragging && (point-pressAt).sqrMagnitude>=DragThresholdPx*DragThresholdPx)dragging=true;
            if(dragging){var delta=point-lastPoint;rig.Pan(delta.x,delta.y,Screen.height);}
            lastPoint=point;
        }

        [Tooltip("Diorama mode: show the five anchor buttons and the current anchor in the top-left corner.")]
        public bool showAnchorButtons=true;
        static readonly string[] AnchorLabels={"1 Overview","2 Meadow","3 Aquatic Abyss","4 Sky Astral","5 Ruined Plateau"};
        Rect buttonArea;

        // Debug/preview overlay (IMGUI, works with the Input System only setting). Buttons give a way to switch
        // anchors that does not depend on keyboard focus; clicks inside the bar never start a pan.
        void OnGUI()
        {
            if(CozyOverlay.Hidden || !showAnchorButtons || rigCamera==null || rig==null)return;
            float scale=Mathf.Max(1f,Screen.height/720f);
            float w=150f*scale,h=34f*scale,pad=8f*scale;
            buttonArea=new Rect(pad,pad,w,(h+4f*scale)*5f+24f*scale);
            var old=GUI.matrix;
            var style=new GUIStyle(GUI.skin.button){fontSize=Mathf.RoundToInt(14*scale)};
            var label=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(13*scale)};
            GUI.Label(new Rect(pad,pad,w*2f,22f*scale),rig.Travelling?$"→ {rig.Anchor}":$"Camera: {rig.Anchor}",label);
            for(int i=0;i<5;i++)
            {
                var r=new Rect(pad,pad+24f*scale+i*(h+4f*scale),w,h);
                var a=DioramaCameraMath.All[i];
                bool open=SanctuaryStageEvaluator.AnchorUnlocked(a,SanctuaryVisualStage.Effective);
                GUI.enabled=open && !(a==rig.Anchor && !rig.Travelling);
                if(GUI.Button(r,open?AnchorLabels[i]:AnchorLabels[i]+" (locked)",style))TryFocus(a);
            }
            GUI.enabled=true;
            GUI.matrix=old;
        }

        bool InButtonArea(Vector2 screen)
        {
            if(!showAnchorButtons || buttonArea.width<=0f)return false;
            // IMGUI uses a top-left origin; input positions use bottom-left.
            return buttonArea.Contains(new Vector2(screen.x,Screen.height-screen.y));
        }

        void ZoomAt(float z2,Vector2 screen,Rect free,float halfW,float halfH)
        {
            var v=view.ScreenToViewportPoint(screen);
            float ox=offset.x,oy=offset.y;
            z2=IslandViewMath.ClampZoom(z2);
            IslandViewMath.ZoomAt(ref ox,ref oy,zoom,z2,v.x,v.y,free.xMin,free.xMax,free.yMin,free.yMax,halfW,halfH);
            zoom=z2;offset=new Vector2(ox,oy);
        }

        bool OnWorld(Vector2 screen,Rect free)
        {
            var v=view.ScreenToViewportPoint(screen);
            if(!free.Contains(new Vector2(v.x,v.y)))return false;
            if(EventSystem.current==null)return true;
            hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=screen},hits);
            return !hits.Any(h=>h.module is GraphicRaycaster);
        }
    }
}
