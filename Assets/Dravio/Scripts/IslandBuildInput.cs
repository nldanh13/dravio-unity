using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dravio
{
    /// <summary>U6.6: transparent overlay input while the island build mode is open (see IslandHud.Build).</summary>
    public sealed class IslandBuildInput : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IPointerUpHandler, IScrollHandler
    {
        public Action<PointerEventData> down,drag,up;
        public Action<float> scroll;
        public void OnPointerDown(PointerEventData e)=>down?.Invoke(e);
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e)=>drag?.Invoke(e);
        public void OnPointerUp(PointerEventData e)=>up?.Invoke(e);
        public void OnScroll(PointerEventData e)=>scroll?.Invoke(e.scrollDelta.y);
    }
}
