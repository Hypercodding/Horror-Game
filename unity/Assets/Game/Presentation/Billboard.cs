using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>A glow card that always faces the camera (the halo round a bulb). Presentation only; no allocations.</summary>
    public sealed class Billboard : MonoBehaviour
    {
        private static Camera _cam;

        private void LateUpdate()
        {
            if (_cam == null || !_cam.isActiveAndEnabled) _cam = Camera.main;
            if (_cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - _cam.transform.position, Vector3.up);
        }
    }
}
