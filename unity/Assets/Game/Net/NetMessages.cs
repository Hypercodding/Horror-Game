#nullable enable
using System;
using System.Collections.Generic;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;

namespace HollowLaws.Net
{
    /// <summary>
    /// Wire messages: one type byte, then a StateWriter body. Sizes are for five players (docs/netcode.md has the table).
    /// Change any layout -> bump <see cref="NetVersion.Protocol"/>.
    /// </summary>
    public enum NetMsg : byte
    {
        /// <summary>peer -> master, reliable: token, name, look (character, tint). Sent on joining, and again to reclaim a slot.</summary>
        Hello = 1,
        /// <summary>master -> all, reliable: quick-play countdown, room flags (AI fill), who is in the lobby (name, look,
        /// ready, ping). Also sent when a finished case returns the room to its lobby.</summary>
        Lobby = 2,
        /// <summary>peer -> master, reliable: ready or not.</summary>
        Ready = 3,
        /// <summary>master -> all, reliable: match options and seats (players see the briefing at once).</summary>
        Start = 4,
        /// <summary>master -> one peer, reliable: no seat for you, and why (a JoinFailure byte: Full, LeftThisCase).</summary>
        Refused = 5,
        /// <summary>peer -> master, unreliable, every tick: the last three inputs (seq, pos, facing, gait, voice level 0-15).</summary>
        Input = 6,
        /// <summary>peer -> master, reliable: a player action (seq, kind, args). Resent to a new master until acknowledged.</summary>
        Command = 7,
        /// <summary>master -> all, unreliable, every tick: epoch, per-player acks, TickDigest.</summary>
        Digest = 8,
        /// <summary>master -> all, reliable, per tick with events: the tick's sim events.</summary>
        Events = 9,
        /// <summary>master -> all (or a late joiner), reliable, every second: epoch, seats, MatchSnapshot.</summary>
        Keyframe = 10,
        /// <summary>peer -> master, reliable: my app is going to the background (an AI takes over).</summary>
        Away = 11,
        /// <summary>peer -> master, reliable, lobby only: my name and look changed, or my ping did (every few seconds).</summary>
        Profile = 12,
        /// <summary>peer -> master, reliable: I am leaving this case for good (LEAVE, or quitting): my Warden leaves.</summary>
        Bye = 13,
        // ---- Tomorrow's Files (protocol 4): the master runs a StoryMatch; NetMatchDriver.Story.cs
        /// <summary>master -> all (or one returning peer), reliable: epoch, room mode, seats, StorySnapshot (with the host's case save).</summary>
        StoryStart = 14,
        /// <summary>peer -> master, unreliable, every tick: the last three inputs, as Input.</summary>
        StoryInput = 15,
        /// <summary>peer -> master, reliable: a story action (seq, kind, A, B). Resent until a frame acknowledges it.</summary>
        StoryCommand = 16,
        /// <summary>master -> all, reliable, 4 Hz: epoch, seats (with the command acks), StorySnapshot.</summary>
        StoryFrame = 17,
        /// <summary>master -> all, reliable, per tick with events: the story's events (sounds, dialogue, interventions).</summary>
        StoryEvents = 18,
        /// <summary>master -> all, reliable, once: the stage is over; epoch and the host's case save (guests keep a copy).</summary>
        StoryEnd = 19,
    }

    /// <summary>A seat in the match: which player id a person (token) has, and on which peer they are now.</summary>
    public sealed class NetSlot
    {
        public string PlayerId = "";
        /// <summary>SHA-256 of the player's token (hex, 32 chars). The token itself never goes on the wire to peers:
        /// it is a reconnect credential, so only the master that receives a Hello ever sees one.</summary>
        public string SeatKey = "";
        public string Name = "";
        /// <summary>The body and uniform this player chose (the others draw them with it).</summary>
        public WardenLook Look;
        /// <summary>The peer driving this seat now (-1: nobody connected).</summary>
        public int PeerId = -1;
        public uint InputSeq;
        public uint CommandSeq;
        // master-side, not on the wire
        internal PlayerInput Pending;
        internal bool HasPending;
        internal float ReportedVoice;
        internal int LastAppliedTick = -1;
        /// <summary>Master: when this seat's last input arrived (-1: none yet, e.g. still loading the map).</summary>
        internal double LastInputAt = -1;
        /// <summary>Master: this seat went quiet and was marked away for it (its next input puts it back).</summary>
        internal bool SilentAway;
    }

    public static class NetCodec
    {
        public static void Slots(StateWriter w, List<NetSlot> slots)
        {
            w.VarU((ulong)slots.Count);
            foreach (var s in slots)
            {
                w.Str(s.PlayerId); w.Str(s.SeatKey); w.Str(s.Name);
                w.Byte(s.Look.Character); w.Byte(s.Look.Tint);
                w.Int(s.PeerId);
                w.VarU(s.InputSeq); w.VarU(s.CommandSeq);
            }
        }

        /// <summary>Read the seats; true when who sits where, or their name or look, changed (views rebuild then).</summary>
        public static bool ReadSlots(StateReader r, List<NetSlot> into)
        {
            int n = r.Count(Match.MaxPlayers * 2);
            bool changed = into.Count != n;
            while (into.Count > n) into.RemoveAt(into.Count - 1);
            for (int i = 0; i < n; i++)
            {
                if (i == into.Count) into.Add(new NetSlot());
                var s = into[i];
                string id = r.StrNotNull(), key = r.StrNotNull();
                // names and looks are checked on receipt everywhere: a modified master could send anything
                string name = PlayerNames.SanitizeOrNull(r.StrNotNull()) ?? FallbackName(id);
                var look = WardenLooks.Sanitize(r.Byte(), r.Byte());
                changed |= s.PlayerId != id || s.SeatKey != key || s.Name != name || s.Look.Character != look.Character || s.Look.Tint != look.Tint;
                s.PlayerId = id; s.SeatKey = key; s.Name = name; s.Look = look;
                s.PeerId = r.Int();
                s.InputSeq = (uint)r.VarU(); s.CommandSeq = (uint)r.VarU();
            }
            return changed;
        }

        /// <summary>The name shown for a seat whose name was refused ("Warden 2" for p2).</summary>
        public static string FallbackName(string playerId) =>
            playerId.Length > 1 && playerId[0] == 'p' ? "Warden " + playerId.Substring(1) : "Warden";

        /// <summary>Round trip in ms as one byte (4 ms steps; 255 = unknown).</summary>
        public static byte PingByte(int rttMs) => rttMs < 0 ? (byte)255 : (byte)Math.Min(254, (rttMs + 2) / 4);
        public static int PingMs(byte b) => b == 255 ? -1 : b * 4;

        /// <summary>The public form of a reconnect token: peers can match a seat to it but cannot recover the token.</summary>
        public static string SeatKey(string token)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var h = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token ?? ""));
                var sb = new System.Text.StringBuilder(32);
                for (int i = 0; i < 16; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public static void Input(StateWriter w, uint seq, in PlayerInput i, byte voice)
        {
            w.VarU(seq);
            w.Float(i.Pos.X); w.Float(i.Pos.Y); w.Int(i.Pos.Floor);
            w.Float(i.Facing);
            w.Byte((byte)((i.Sprinting ? 1 : 0) | (i.Crouching ? 2 : 0) | (i.SaidName ? 4 : 0)));
            w.Byte(voice);
        }

        public static uint ReadInput(StateReader r, out PlayerInput i, out byte voice)
        {
            uint seq = (uint)r.VarU();
            i = default;
            float x = r.Float(), y = r.Float();
            i.Pos = new Vec2(x, y, r.Int());
            i.Facing = r.Float();
            if (!Finite(x) || !Finite(y) || !Finite(i.Facing) || Math.Abs(x) > 1e5f || Math.Abs(y) > 1e5f || i.Pos.Floor < -8 || i.Pos.Floor > 8)
                throw new StateException("input out of range");
            byte f = r.Byte();
            i.Sprinting = (f & 1) != 0; i.Crouching = (f & 2) != 0; i.SaidName = (f & 4) != 0;
            voice = r.Byte();
            return seq;
        }

        private static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);

        public static void Command(StateWriter w, uint seq, in MatchCommand c)
        {
            w.VarU(seq);
            w.Byte((byte)c.Kind);
            w.Int(c.Index);
            w.Str(c.A); w.Str(c.B);
        }

        public static uint ReadCommand(StateReader r, out MatchCommand c)
        {
            uint seq = (uint)r.VarU();
            c = default;
            c.Kind = (CommandKind)r.Byte();
            c.Index = r.Int();
            c.A = r.Str(); c.B = r.Str();
            c.PlayerId = "";
            return seq;
        }

        /// <summary>Only these may come from a client; Background/Return/ClaimSlot are the master's to decide.</summary>
        public static bool ClientMayIssue(CommandKind k) =>
            k == CommandKind.Inspect || k == CommandKind.Hide || k == CommandKind.Unhide || k == CommandKind.UseCounter || k == CommandKind.MarkLaw;
    }
}
