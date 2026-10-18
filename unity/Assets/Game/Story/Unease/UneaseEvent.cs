using System.Globalization;
using HollowLaws.Sim.Core;

namespace HollowLaws.Game.Story.Unease
{
    /// <summary>
    /// One "unease" story event, as the sim writes it (Story/UneaseScheduler): actor = the Warden it plays for, detail =
    /// "id presentation room x y floor ref" (ref: a door, clock or lift stop id, or "-"). Parsed once when it lands.
    /// </summary>
    public struct UneaseEvent
    {
        public string Id, Presentation, Room, Ref, Target;
        public Vec2 At;

        public static bool TryParse(string actor, string detail, out UneaseEvent e)
        {
            e = default;
            if (string.IsNullOrEmpty(detail)) return false;
            var p = detail.Split(' ');
            if (p.Length != 7) return false;
            var inv = CultureInfo.InvariantCulture;
            if (!float.TryParse(p[3], NumberStyles.Float, inv, out var x) || !float.TryParse(p[4], NumberStyles.Float, inv, out var y)
                || !int.TryParse(p[5], NumberStyles.Integer, inv, out var floor)) return false;
            e = new UneaseEvent
            {
                Id = p[0], Presentation = p[1], Room = p[2], At = new Vec2(x, y, floor), Ref = p[6] == "-" ? null : p[6], Target = actor,
            };
            return true;
        }
    }
}
