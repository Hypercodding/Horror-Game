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
        /// <summary>peer -> master, reliable: token, name. Sent on joining, and again to reclaim a slot.</summary>
        Hello = 1,
        /// <summary>master -> all, reliable: who is in the lobby and ready; quick-play countdown.</summary>
        Lobby = 2,
        /// <summary>peer -> master, reliable: ready or not.</summary>
        Ready = 3,
        /// <summary>master -> all, reliable: match options and seats (players see the briefing at once).</summary>
        Start = 4,
        /// <summary>master -> one peer, reliable: no seat for you (full of people).</summary>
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
    }

    /// <summary>A seat in the match: which player id a person (token) has, and on which peer they are now.</summary>
    public sealed class NetSlot
    {
        public string PlayerId = "";
        /// <summary>SHA-256 of the player's token (hex, 32 chars). The token itself never goes on the wire to peers:
        /// it is a reconnect credential, so only the master that receives a Hello ever sees one.</summary>
        public string SeatKey = "";
        public string Name = "";
        /// <summary>The peer driving this seat now (-1: nobody connected).</summary>
        public int PeerId = -1;
        public uint InputSeq;
        public uint CommandSeq;
        // master-side, not on the wire
        internal PlayerInput Pending;
        internal bool HasPending;
        internal float ReportedVoice;
        internal int LastAppliedTick = -1;
    }

    public static class NetCodec
    {
        public static void Slots(StateWriter w, List<NetSlot> slots)
        {
            w.VarU((ulong)slots.Count);
            foreach (var s in slots)
            {
                w.Str(s.PlayerId); w.Str(s.SeatKey); w.Str(s.Name);
                w.Int(s.PeerId);
                w.VarU(s.InputSeq); w.VarU(s.CommandSeq);
            }
        }

        public static void ReadSlots(StateReader r, List<NetSlot> into)
        {
            int n = r.Count(Match.MaxPlayers * 2);
            while (into.Count > n) into.RemoveAt(into.Count - 1);
            for (int i = 0; i < n; i++)
            {
                if (i == into.Count) into.Add(new NetSlot());
                var s = into[i];
                s.PlayerId = r.StrNotNull(); s.SeatKey = r.StrNotNull(); s.Name = r.StrNotNull();
                s.PeerId = r.Int();
                s.InputSeq = (uint)r.VarU(); s.CommandSeq = (uint)r.VarU();
            }
        }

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
