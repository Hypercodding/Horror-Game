using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// What a Warden body's motion-captured clips measure on its own legs (blender/scripts/warden/mocap.py ->
    /// SK_&lt;Tag&gt;.json; WardenSetup copies it onto each prefab): the ground speed of every locomotion cycle, so the
    /// teammates' feet are played at exactly the speed they walk (no sliding), and the travel and turn of the one-shot
    /// clips (stopping, turning on the spot), which the body follows while they play. Data only.
    /// </summary>
    public sealed class WardenGait : MonoBehaviour
    {
        [System.Serializable]
        public sealed class OneShot
        {
            public string clip = "";
            public float seconds;
            /// <summary>Per frame at 30 fps from the clip's start: x = metres to the right, y = metres forward, z = degrees
            /// turned to the right, all in the body's frame at the start of the clip.</summary>
            public Vector3[] profile = new Vector3[0];

            /// <summary>The profile at time t (seconds), interpolated; clamped to the ends.</summary>
            public Vector3 At(float t)
            {
                if (profile.Length == 0) return Vector3.zero;
                float f = Mathf.Clamp(t * 30f, 0f, profile.Length - 1);
                int i = Mathf.Min((int)f, profile.Length - 2);
                return i < 0 ? profile[0] : Vector3.LerpUnclamped(profile[i], profile[i + 1], f - i);
            }

            public Vector3 End => profile.Length > 0 ? profile[profile.Length - 1] : Vector3.zero;
        }

        [Tooltip("Ground speed (m/s) of Warden_WalkCareful, Warden_Walk, Warden_Jog, Warden_Run on this body.")]
        public float[] moveSpeeds = { 0.57f, 1.27f, 2.86f, 3.42f };
        [Tooltip("Ground speed (m/s) of Warden_Crouch, Warden_CrouchFast on this body.")]
        public float[] crouchSpeeds = { 0.52f, 1.11f };
        [Tooltip("The animator's Move / Crouch blend thresholds (the first Warden's speeds: the controller is shared).")]
        public float[] moveThresholds = { 0.57f, 1.27f, 2.86f, 3.42f };
        public float[] crouchThresholds = { 0.52f, 1.11f };
        public OneShot walkStop = new OneShot();
        public OneShot turnLeft = new OneShot();
        public OneShot turnRight = new OneShot();
        public OneShot turn180Left = new OneShot();
        public OneShot turn180Right = new OneShot();

        /// <summary>The Move blend tree's thresholds (the first body's speeds; WardenSetup writes both).</summary>
        public static readonly string[] MoveClips = { "Warden_WalkCareful", "Warden_Walk", "Warden_Jog", "Warden_Run" };
        public static readonly string[] CrouchClips = { "Warden_Crouch", "Warden_CrouchFast" };
    }
}
