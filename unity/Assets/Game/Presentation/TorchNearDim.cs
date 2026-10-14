using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// The torch held to a wall must not burn the picture white (owner: at the top of the stair, facing the wall, the
    /// screen went glitchy). A real eye stops down close up; here the beam's colour dims with the square of the distance
    /// to what it hits inside 2 m. Works on colour, not intensity, so the capture's torch stutter (CaughtView) still
    /// owns intensity. One raycast a frame, no allocations.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class TorchNearDim : MonoBehaviour
    {
        public float fullAtM = 2f;
        public float minScale = 0.14f;

        private Light _light;
        private Color _base;
        private float _k = 1f;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _base = _light.color;
        }

        private void LateUpdate()
        {
            float target = 1f;
            var t = transform;
            // start a hand's length out, clear of the player's own capsule
            if (Physics.Raycast(t.position + t.forward * 0.3f, t.forward, out var hit, fullAtM - 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                float d = (hit.distance + 0.3f) / fullAtM;
                target = Mathf.Max(minScale, d * d);
            }
            _k = Mathf.MoveTowards(_k, target, Time.deltaTime * 4f);
            _light.color = _base * _k;
        }
    }
}
