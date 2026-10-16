using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim
{
    /// <summary>One recorded moment of a Warden (the imitation can only repeat these): quantised to centimetres.</summary>
    public struct TrailSample
    {
        public int Tick;
        public int Xcm, Ycm;
        public int Floor;
        /// <summary>Facing in 1/256 turns.</summary>
        public byte Facing;
        /// <summary>1 torch on, 2 crouching, 4 spoke (voice level over the burst threshold since the last sample).</summary>
        public byte Flags;

        public Vec2 Pos => new Vec2(Xcm / 100f, Ycm / 100f, Floor);
        public float FacingRad => Facing * (float)(2 * Math.PI / 256.0);
        public bool Torch => (Flags & 1) != 0;
        public bool Spoke => (Flags & 4) != 0;
    }

    /// <summary>The last minute or so of one Warden's movement, sampled at a fixed rate (a ring, no allocation once built).</summary>
    public sealed class Trail
    {
        public string PlayerId { get; }
        public TrailSample[] Buf { get; }
        public int Head;
        public int Count;
        /// <summary>The loudest voice level since the last sample (a burst between samples is not missed).</summary>
        public float VoicePeak;

        public Trail(string playerId, int capacity) { PlayerId = playerId; Buf = new TrailSample[Math.Max(2, capacity)]; }

        /// <summary>The k-th oldest sample (0 = oldest).</summary>
        public TrailSample At(int k) => Buf[(Head - Count + k + Buf.Length * 2) % Buf.Length];

        public void Add(TrailSample s)
        {
            Buf[Head] = s;
            Head = (Head + 1) % Buf.Length;
            if (Count < Buf.Length) Count++;
        }
    }

    /// <summary>
    /// The Echo's world inside the match (Tomorrow's Files, research/31 §6): the building's state (lights, the stuck lift),
    /// its vertical links and who may use them (<see cref="LinkState"/>), the fixtures the Echo Laws read, and the Wardens'
    /// recorded trails for the imitation. All of it is inert for Hollow Laws maps and bodies (no links, no fixtures).
    /// </summary>
    public sealed partial class Match
    {
        /// <summary>Doors, links, lift cars as things stand (maps with vertical links; null elsewhere).</summary>
        public LinkState? Links { get; private set; }
        /// <summary>The body travels the structure (shafts) instead of the stairs, and this map has the links for it.</summary>
        public bool StructureBody => Links != null && Body.Moves == "structure";
        public List<Trail> Trails { get; } = new List<Trail>();
        /// <summary>Voice level a recorded moment counts as speech from (a "radio line" the imitation may replay as a burst).</summary>
        public const float SpokeLevel = 0.25f;

        private void SetupEcho()
        {
            World.PlaceFixtures(Options.Fixtures);
            if (Map.Links.Count == 0) return;
            string? state = Options.MapState != null && Map.Def.States.Exists(s => s.Id == Options.MapState) ? Options.MapState : null;
            Links = new LinkState(Map, state);
            if (Links.State == null) return;
            foreach (var d in Links.State.LockedDoors) World.LockedDoors.Add(d);
            if (Links.State.Lights == "off")
                foreach (var r in Map.Rooms)
                {
                    if (Links.State.DimRooms.Contains(r.Id)) World.DimRooms.Add(r.Id);
                    else World.LightsOff.Add(r.Id);
                }
        }

        /// <summary>May the entity use this link edge now (its openings, the Laws)?</summary>
        public bool EntityLinkPassable(LinkEdge e)
        {
            if (Links == null || !Links.EdgePassable(e, Walker.Echo)) return false;
            foreach (var l in Laws) if (!l.LinkPassable(this, e)) return false;
            return true;
        }

        /// <summary>A door on the Echo's way: the usual entity rule plus the building's (no stairs, locked doors).</summary>
        public bool EchoDoorPassable(Door d, bool backstage) =>
            EntityDoorPassable(d, backstage) && (Links == null || Links.DoorForRoute(d, Walker.Echo));

        /// <summary>The entity's route to a point, with the shaft (if any) entered at each waypoint.</summary>
        public List<Vec2>? EntityRoute(Vec2 from, Vec2 to, bool backstage, List<int> edgesOut)
        {
            edgesOut.Clear();
            if (!StructureBody)
            {
                var p = Map.FindPath(from, to, d => EntityDoorPassable(d, backstage));
                if (p != null) for (int i = 0; i < p.Count; i++) edgesOut.Add(-1);
                return p;
            }
            _routeEdges.Clear();
            var path = Map.FindRoute(from, to, Walker.Echo, d => EchoDoorPassable(d, backstage), EntityLinkPassable, out _, _routeEdges);
            if (path != null) foreach (var e in _routeEdges) edgesOut.Add(Map.EdgeIndex(e));
            return path;
        }
        private readonly List<LinkEdge?> _routeEdges = new List<LinkEdge?>();

        // ---------------- trails (the imitation's only source) ----------------

        private void RecordTrails()
        {
            var im = Body.Imitation;
            if (im == null || Options.ScenarioMode) return;
            int every = Math.Max(1, im.SampleTicks);
            foreach (var p in Players)
            {
                var t = TrailOf(p.Id, im);
                if (p.Present) t.VoicePeak = Math.Max(t.VoicePeak, p.VoiceLevel);
                if (Tick % every != 0 || !p.Active || p.HiddenIn != null) continue;
                float turns = (float)(p.Facing / (2 * Math.PI));
                turns -= (float)Math.Floor(turns);
                t.Add(new TrailSample
                {
                    Tick = Tick,
                    Xcm = (int)Math.Round(p.Pos.X * 100f), Ycm = (int)Math.Round(p.Pos.Y * 100f), Floor = p.Pos.Floor,
                    Facing = (byte)((int)Math.Round(turns * 256f) & 255),
                    Flags = (byte)((p.FlashlightOn ? 1 : 0) | (p.Crouching ? 2 : 0) | (t.VoicePeak >= SpokeLevel ? 4 : 0)),
                });
                t.VoicePeak = 0f;
            }
        }

        public Trail TrailOf(string playerId, ImitationDef im)
        {
            foreach (var t in Trails) if (t.PlayerId == playerId) return t;
            var nt = new Trail(playerId, (int)Math.Ceiling(im.RecordS * SimTime.TicksPerSecond / Math.Max(1, im.SampleTicks)) + 1);
            Trails.Add(nt);
            return nt;
        }

        public Trail? FindTrail(string? playerId)
        {
            foreach (var t in Trails) if (t.PlayerId == playerId) return t;
            return null;
        }

        internal void WriteTrails(State.StateWriter w)
        {
            w.VarU((ulong)Trails.Count);
            foreach (var t in Trails)
            {
                w.Str(t.PlayerId); w.Int(t.Buf.Length); w.Float(t.VoicePeak); w.VarU((ulong)t.Count);
                for (int k = 0; k < t.Count; k++)
                {
                    var s = t.At(k);
                    w.Int(s.Tick); w.Int(s.Xcm); w.Int(s.Ycm); w.Int(s.Floor); w.Byte(s.Facing); w.Byte(s.Flags);
                }
            }
        }

        internal void ReadTrails(State.StateReader r)
        {
            Trails.Clear();
            for (int n = r.Count(16); n > 0; n--)
            {
                var id = r.StrNotNull();
                int cap = r.Int();
                if (cap < 2 || cap > 100000) throw new State.StateException("bad trail size");
                var t = new Trail(id, cap) { VoicePeak = r.Float() };
                int count = r.Count(cap);
                for (int k = 0; k < count; k++)
                    t.Add(new TrailSample { Tick = r.Int(), Xcm = r.Int(), Ycm = r.Int(), Floor = r.Int(), Facing = r.Byte(), Flags = r.Byte() });
                Trails.Add(t);
            }
        }

        // ---------------- the Wardens' hands on the Echo's world ----------------

        /// <summary>
        ///   wind_clock  at a stopped clock (target = its id, or the room's clock): it ticks for a while, then stops again
        ///   safelight   in the darkroom: the red safelight comes on for a while
        /// </summary>
        private bool UseFixture(Player p, Room room, string kind, string? target)
        {
            switch (kind)
            {
                case "wind_clock":
                {
                    var f = World.Fixture(target) ?? World.FirstIn(room, "clock");
                    if (f == null || f.Kind != "clock" || f.Pos.Floor != p.Pos.Floor) return false;
                    if (f.Room != room && Vec2.Distance(f.Pos, p.Pos) > 1.6f) return false;
                    if (!World.WindClock(f.Id, SimTime.Seconds(LawParam("law.cannot_cross_ticking_clock", "wind_s", 75)))) return false;
                    MakeNoise(p.Pos, 0.3f, "clock_wind", p.Id);
                    Emit("clock_wound", p.Id, f.Id);
                    return true;
                }
                case "safelight":
                {
                    var f = World.Fixture(target) ?? World.FirstIn(room, "safelight");
                    if (f == null || f.Kind != "safelight" || f.Room != room) return false;
                    if (!World.SafelightOn(f.Id, SimTime.Seconds(LawParam("law.blind_in_reflected_light", "safelight_s", 90)))) return false;
                    Emit("safelight_on", p.Id, f.Id);
                    return true;
                }
            }
            return false;
        }
    }
}
