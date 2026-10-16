using UnityEngine;

namespace HollowLaws.Game.Story
{
    /// <summary>A name tag that turns to the camera (readable, never mirrored).</summary>
    public sealed class FaceCamera : MonoBehaviour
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
