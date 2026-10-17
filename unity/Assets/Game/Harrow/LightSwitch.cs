using HollowLaws.Game.Presentation;
using UnityEngine;

namespace HollowLaws.Game.Harrow
{
    /// <summary>
    /// A room's light switch by its door (owner play test 2026-10-17: "there should never be complete darkness in any room;
    /// if there is, there should be a button to turn on the light"). Today and the Deadline only: the room's ceiling fitting
    /// with a cheap realtime lamp (no shadows) that the switch turns on and off. Presentation only; the sim is not told
    /// (no Today rule reads room light).
    /// </summary>
    public sealed class LightSwitch : MonoBehaviour
    {
        public Light lamp;
        public Renderer[] fitting = new Renderer[0];
        public Material litMaterial, offMaterial;
        public DoorView button;
        public bool on;

        private void Start()
        {
            if (button != null) button.onUse = Toggle;
            Apply();
        }

        private bool Toggle()
        {
            on = !on;
            Apply();
            return true;
        }

        private void Apply()
        {
            if (lamp != null) lamp.enabled = on;
            if (button != null) button.useLabel = on ? "LIGHT OFF" : "LIGHT ON";
            var want = on ? litMaterial : offMaterial;
            var other = on ? offMaterial : litMaterial;
            if (want == null || other == null) return;
            foreach (var r in fitting)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == other) { mats[i] = want; changed = true; }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }
}
