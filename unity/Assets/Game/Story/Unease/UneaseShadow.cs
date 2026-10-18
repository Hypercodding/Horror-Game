using HollowLaws.Sim.Core;
using HollowLaws.Sim.World;
using UnityEngine;

namespace HollowLaws.Game.Story.Unease
{
    /// <summary>
    /// unease.shadow_under_door: the line of lamp light under a shut door (the Harrow builder's LightUnderDoors gap and
    /// spill on the dark side) is crossed by a shadow: it comes in from one side, stops in the middle as if someone stood
    /// right behind the door, then goes on. Nobody is there (the scheduler only picks a door whose lit room is empty). A
    /// thin black slab just over the gap and the spill, built once, no collider. No allocation per frame.
    /// </summary>
    public sealed class UneaseShadow : MonoBehaviour
    {
        public StoryStage stage;
        private const float Half = 0.43f, In = 0.6f, Hold = 0.9f, Out = 0.55f;
        private Transform _slab;
        private Vector3 _centre, _side;
        private float _start = -1f;

        public bool Running => _start >= 0f;

        public bool Cross(Door door, Room dark)
        {
            if (door == null || dark == null) return false;
            var c = new Vec2(door.Def.Pos[0], door.Def.Pos[1], dark.Floor);
            var p = door.PointIn(dark);
            var into = new Vector3(p.X - c.X, 0f, p.Y - c.Y);
            if (into.sqrMagnitude < 1e-4f) return false;
            into.Normalize();
            if (_slab == null)
                _slab = HollowLaws.Game.Echo.EchoKit.Part(PrimitiveType.Cube, transform, Vector3.zero, Vector3.one,
                    HollowLaws.Game.Echo.EchoKit.Mat(new Color(0.004f, 0.004f, 0.005f), 0f, 0f), "UneaseShadow");
            var floor = stage.ToUnity(c);
            _side = Vector3.Cross(Vector3.up, into);
            _centre = floor + into * 0.2f + Vector3.up * 0.007f;
            _slab.rotation = Quaternion.LookRotation(into, Vector3.up);
            _slab.localScale = new Vector3(0.3f, 0.008f, 0.38f);                 // as wide as two feet, over the gap and spill
            _slab.gameObject.SetActive(true);
            _start = Time.time;
            Place(-1f);
            return true;
        }

        private void Place(float u) => _slab.position = _centre + _side * (u * Half * 1.6f);

        private void Update()
        {
            if (_start < 0f) return;
            float t = Time.time - _start;
            if (t < In) Place(Mathf.Lerp(-1f, 0f, Mathf.SmoothStep(0f, 1f, t / In)));
            else if (t < In + Hold) Place(0f);
            else if (t < In + Hold + Out) Place(Mathf.Lerp(0f, 1f, Mathf.SmoothStep(0f, 1f, (t - In - Hold) / Out)));
            else { _slab.gameObject.SetActive(false); _start = -1f; }
        }
    }
}
