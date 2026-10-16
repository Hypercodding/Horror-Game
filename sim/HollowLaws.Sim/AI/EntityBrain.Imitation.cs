using System;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;

namespace HollowLaws.Sim.AI
{
    /// <summary>
    /// The imitation scare (research/31 §6, body.imitation): once a session, out of everyone's sight, the Echo "wears" a
    /// Warden and walks a stretch of the route that Warden really walked a while ago (Match.Trails: the recorded samples,
    /// the only source), at no more than its own top speed, a few ticks late, with the radio bursts recorded on it
    /// ("imitation_line"). It can only repeat what was recorded. Co-op: it wears someone who is far from it now (the copy is
    /// out of place). Solo: it wears the player's own past (their echo: decided for solo, documented in docs/tomorrow/echo.md).
    /// It starts within a couple of metres of where it stands (it walks the rest), drops the mask when anyone comes close,
    /// and never attacks while masked: the mask comes off first ("imitation_end"), then the usual windups apply.
    /// Events: "imitation_start" (actor = the Warden worn, detail = "&lt;from tick&gt; &lt;to tick&gt;" of the recording),
    /// "imitation_line" (actor = the Warden worn, detail = the recorded tick), "imitation_end" (detail = why).
    /// </summary>
    public sealed partial class EntityBrain
    {
        private bool TryStartImitation()
        {
            var im = E.Body.Imitation;
            if (im == null || E.ImitationsDone >= im.PerSession || E.InStructure || _m.Time < im.AfterS || _m.Tick % 10 != 0) return false;
            foreach (var p in _m.Players) if (_m.SeesEntity(p, 40f)) return false;       // never starts in anyone's sight
            int active = 0;
            foreach (var p in _m.Players) if (p.Active) active++;
            if (active == 0) return false;
            bool solo = active == 1;
            foreach (var p in _m.Players)
            {
                if (!p.Active) continue;
                if (!solo && p.Pos.Floor == E.Pos.Floor && Vec2.Distance(p.Pos, E.Pos) < im.WornFarM) continue;
                var trail = _m.FindTrail(p.Id);
                if (trail == null || !FindStretch(trail, im, solo, out int from, out int to)) continue;
                E.ImitatingId = p.Id;
                E.ImitFromTick = from;
                E.ImitToTick = to;
                E.ImitClock = from - Math.Max(0, im.LagTicks);
                E.ImitBursts = 0;
                E.ImitationsDone++;
                E.Path = null;
                E.PathEdges.Clear();
                _m.Emit("imitation_start", p.Id, from + " " + to);
                ChangeTo(EntityState.Imitate, "wears " + p.Id);
                return true;
            }
            return false;
        }

        /// <summary>
        /// A recorded stretch of this trail that starts near the Echo, on its floor, old enough, walked without a jump (no
        /// stairs, no wake-up at the entry), long enough: [from, to] in recorded ticks.
        /// </summary>
        private bool FindStretch(Trail t, ImitationDef im, bool solo, out int from, out int to)
        {
            from = to = 0;
            int minAge = SimTime.Seconds(solo ? im.SoloMinAgeS : im.MinAgeS);
            int maxAge = SimTime.Seconds(im.RecordS) - SimTime.Seconds(3) - Math.Max(0, im.LagTicks);
            int minLen = SimTime.Seconds(im.MinLengthS), maxLen = SimTime.Seconds(im.MaxLengthS);
            float maxStep = E.Body.Speeds.ChaseMax * SimTime.Dt * Math.Max(1, im.SampleTicks) * 1.6f + 0.05f;
            for (int k = 0; k < t.Count; k++)
            {
                var s = t.At(k);
                int age = _m.Tick - s.Tick;
                if (age > maxAge || age < minAge + minLen) continue;
                if (s.Floor != E.Pos.Floor || Vec2.Distance(s.Pos, E.Pos) > im.StartWithinM || _m.RoomOf(s.Pos) != _m.RoomOf(E.Pos)) continue;
                int j = k;
                while (j + 1 < t.Count)
                {
                    var a = t.At(j);
                    var b = t.At(j + 1);
                    if (b.Floor != a.Floor || Vec2.Distance(a.Pos, b.Pos) > maxStep) break;
                    if (b.Tick - s.Tick > maxLen || _m.Tick - b.Tick < minAge) break;
                    j++;
                }
                var end = t.At(j);
                if (end.Tick - s.Tick < minLen) continue;
                from = s.Tick;
                to = end.Tick;
                return true;
            }
            return false;
        }

        /// <summary>Where the recording has the worn Warden at this recorded tick (between two samples: on the line).</summary>
        public static bool RecordedPose(Trail t, int tick, out Vec2 pos, out float facing)
        {
            pos = default; facing = 0f;
            if (t.Count == 0) return false;
            var first = t.At(0);
            if (tick <= first.Tick) { pos = first.Pos; facing = first.FacingRad; return true; }
            for (int k = 0; k + 1 < t.Count; k++)
            {
                var a = t.At(k);
                var b = t.At(k + 1);
                if (tick > b.Tick) continue;
                float u = (tick - a.Tick) / (float)Math.Max(1, b.Tick - a.Tick);
                pos = new Vec2(a.Pos.X + (b.Pos.X - a.Pos.X) * u, a.Pos.Y + (b.Pos.Y - a.Pos.Y) * u, a.Floor);
                facing = u < 0.5f ? a.FacingRad : b.FacingRad;
                return true;
            }
            var last = t.At(t.Count - 1);
            pos = last.Pos; facing = last.FacingRad;
            return true;
        }

        private void TickImitation()
        {
            var im = E.Body.Imitation;
            var worn = _m.PlayerById(E.ImitatingId);
            if (im == null || worn == null) { ChangeTo(EntityState.Patrol, "the mask slips"); return; }
            if (E.ForcedGoalRoom != null) { ChangeTo(EntityState.Patrol, "called away"); return; }
            foreach (var p in _m.Players)
            {
                if (!p.Active || p.Pos.Floor != E.Pos.Floor || Vec2.Distance(p.Pos, E.Pos) > im.UnmaskM) continue;
                bool sees = E.MemoryOf(p.Id).SeenNow;
                ChangeTo(sees ? EntityState.Chase : EntityState.Search, "unmasked: " + p.Id + " came close");
                if (sees) { E.TargetId = p.Id; E.TargetSinceTick = _m.Tick; }
                else E.SearchCenter = E.Pos;
                return;
            }
            if (E.ImitClock > E.ImitToTick) ChangeTo(EntityState.Patrol, "the stretch is walked");
        }

        /// <summary>
        /// Walk the recording: toward where it has the worn Warden at the replay clock, no faster than the Echo's top speed;
        /// the clock moves on only once that point is reached, so it follows the recorded line exactly and, when the
        /// Warden ran, falls behind (the wrong timing). Recorded radio bursts are replayed as the clock passes them.
        /// </summary>
        private void MoveImitation(float speed)
        {
            var trail = _m.FindTrail(E.ImitatingId);
            if (trail == null) return;
            int clock = Math.Max(E.ImitFromTick, Math.Min(E.ImitToTick, E.ImitClock));
            if (!RecordedPose(trail, clock, out var target, out var facing)) return;
            if (target.Floor != E.Pos.Floor || !_m.EntityCanMove()) return;
            float d = Vec2.Distance(E.Pos, target);
            float step = speed * SimTime.Dt;
            if (d > step)
            {
                var dir = (target - E.Pos).Normalized();
                E.Pos = new Vec2(E.Pos.X + dir.X * step, E.Pos.Y + dir.Y * step, E.Pos.Floor);
                E.Facing = (float)Math.Atan2(dir.Y, dir.X);
                return;
            }
            E.Pos = target;
            E.Facing = facing;
            int before = E.ImitClock;
            E.ImitClock++;
            for (int k = 0; k < trail.Count; k++)
            {
                var s = trail.At(k);
                if (s.Spoke && s.Tick > before && s.Tick <= E.ImitClock && s.Tick >= E.ImitFromTick && s.Tick <= E.ImitToTick)
                {
                    E.ImitBursts++;
                    _m.Emit("imitation_line", E.ImitatingId, s.Tick.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
            }
        }
    }
}
