using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// The ward stair in Saltmarsh (data/maps/saltmarsh_slice.yaml: room.stairwell, doors door.ward_stair [40,1.5] and
    /// door.stair_upper [40,9]). The Matron's office sits over the stairwell, so the stair is a steep service flight
    /// along the stairwell's west wall, rising north from just past the ward opening (door.ward_stair, moved to the stair's foot after the owner's
    /// test: the flight used to start in front of the doorway) to the upper-ward opening, with a stairwell
    /// opening cut in the office floor. Shared by the scene builder (geometry) and by presentation (her height on it).
    /// Sim space: x east, y north, metres.
    /// </summary>
    public static class SaltmarshStairs
    {
        public const float X0 = 40.1f, X1 = 41.7f;      // flight width (inside the stairwell's west wall)
        public const float Y0 = 2.6f, Y1 = 8.6f;        // foot (just past the ward opening at y 1.5) and head of the flight
        public const float TopY = 10f;                   // the landing runs to the stairwell's north wall
        public const float Rise = 4f;                    // one storey (SimSpace.FloorHeight)
        public const int Steps = 20;

        public static bool OnFlight(float x, float y) => x > 39.8f && x < X1 + 0.3f && y > Y0 - 0.2f && y < TopY;

        /// <summary>On the steps themselves (between the stairwell's west wall and the rail, foot to landing): a person
        /// here is on floor 0's stairwell in the sim, like the sim's own walkers (data solids: solid.stair_rail).</summary>
        public static bool OnFlightProper(float x, float y) => x > 39.9f && x < RailX && y > Y0 - 0.2f && y < Y1;

        /// <summary>The guard rail on the flight's open side, and the hole in the office floor (data/maps/saltmarsh_slice.yaml
        /// solids; the scene builder builds them from these, an EditMode test keeps both in step).</summary>
        public const float RailX = 41.75f;
        public static readonly Rect OfficeHole = Rect.MinMaxRect(40.0f, 2.55f, 41.8f, 8.0f);

        /// <summary>Floor height under a point on the flight (0 at the foot, Rise on the landing).</summary>
        public static float HeightAt(float y) => Mathf.Clamp01((y - Y0) / (Y1 - Y0)) * Rise;
    }
}
