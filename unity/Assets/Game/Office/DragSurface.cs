using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HollowLaws.Game.Office
{
    /// <summary>An invisible touch area: drags report their horizontal travel (screen pixels), quick flicks a direction.</summary>
    public sealed class DragSurface : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<float> Dragged;
        /// <summary>-1 flick left, +1 flick right.</summary>
        public Action<int> Flicked;

        private float _startTime, _travel;

        public void OnBeginDrag(PointerEventData e)
        {
            _startTime = Time.unscaledTime;
            _travel = 0f;
        }

        public void OnDrag(PointerEventData e)
        {
            _travel += e.delta.x;
            Dragged?.Invoke(e.delta.x);
        }

        public void OnEndDrag(PointerEventData e)
        {
            float dt = Time.unscaledTime - _startTime;
            if (dt < 0.25f && Mathf.Abs(_travel) > Screen.width * 0.12f) Flicked?.Invoke(_travel > 0 ? 1 : -1);
        }
    }
}
