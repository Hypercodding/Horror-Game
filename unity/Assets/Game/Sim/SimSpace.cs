using HollowLaws.Sim.Core;
using UnityEngine;

namespace HollowLaws.Game.Sim
{
    /// <summary>
    /// Converts between sim space (metres; X east, Y north, integer floor; facing in radians, 0 = east, counter-clockwise)
    /// and Unity space (X east, Y up, Z north; yaw in degrees, 0 = +Z, clockwise).
    /// </summary>
    public static class SimSpace
    {
        public const float FloorHeight = 4f;

        public static Vector3 ToUnity(Vec2 v) => new Vector3(v.X, v.Floor * FloorHeight, v.Y);

        public static Vec2 ToSim(Vector3 p) => new Vec2(p.x, p.z, Mathf.RoundToInt(p.y / FloorHeight));

        public static float YawToFacing(float yawDegrees) => (90f - yawDegrees) * Mathf.Deg2Rad;

        public static float FacingToYaw(float facingRadians) => Mathf.Repeat(90f - facingRadians * Mathf.Rad2Deg, 360f);
    }
}
