using HollowLaws.Game.Presentation;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// What the context button acts on: the door within reach that is closest to where the player looks.
    /// Forgiving on purpose (a phone has no precise crosshair): any doorway within reach and inside a 40 degree cone,
    /// Ten times a second; allocation-free.
    /// </summary>
    public sealed class Interactor : MonoBehaviour
    {
        public float reach = 2.4f;
        public float coneDegrees = 40f;
        public DoorView Focus { get; private set; }

        private float _next;

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.1f;
            Vector3 eye = transform.position, fwd = transform.forward;
            float cosCone = Mathf.Cos(coneDegrees * Mathf.Deg2Rad), best = -1f;
            DoorView pick = null;
            var doors = DoorView.All;
            for (int i = 0; i < doors.Count; i++)
            {
                Vector3 to = doors[i].Centre - eye;
                float dist = to.magnitude;
                if (dist > reach + 0.5f || dist < 1e-3f) continue;
                float facing = Vector3.Dot(fwd, to / dist);
                if (facing < cosCone || facing <= best) continue;
                best = facing;
                pick = doors[i];
            }
            Focus = pick;
        }

        /// <summary>Uses the focused thing; returns false when there is nothing to use.</summary>
        public bool Use()
        {
            if (Focus == null) return false;
            Focus.Use();
            return true;
        }
    }
}
