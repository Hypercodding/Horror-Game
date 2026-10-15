#nullable enable
using System;
using System.Collections.Generic;
using HollowLaws.Net.Voice;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;

namespace HollowLaws.Net
{
    /// <summary>The master's side: seats, the authoritative step, and what it sends.</summary>
    public sealed partial class NetMatchDriver
    {
        private readonly Queue<MatchCommand> _commands = new Queue<MatchCommand>();
        private float _accumulator;
        private int _eventCursor;

        /// <summary>
        /// Master: start the match with everyone in the lobby (join order = p1, p2...) and AI up to the team size.
        /// Quick play calls this itself after the search window.
        /// </summary>
        public void StartMatch()
        {
            if (!Session.IsMaster || Phase != NetPhase.Lobby) return;
            var o = Settings.BaseOptions;
            var options = new MatchOptions
            {
                Seed = Settings.NewSeed(), MapId = o.MapId, BodyId = o.BodyId, DirectorId = o.DirectorId, ControllerId = o.ControllerId,
                Laws = o.Laws, Humans = Math.Min(Lobby.Count, Match.MaxPlayers), LogTransitions = o.LogTransitions,
            };
            options.Bots = Math.Max(0, Math.Min(Match.MaxPlayers, Settings.TeamSize) - options.Humans);
            Slots.Clear();
            for (int i = 0; i < options.Humans; i++)
                Slots.Add(new NetSlot { PlayerId = "p" + (i + 1), Token = Lobby[i].Token, Name = Lobby[i].Name, PeerId = Lobby[i].PeerId });
            Match = new Match(Content, options);
            Acting = true;
            _epoch = 1;
            _author = Session.LocalPeerId;
            LocalPlayerId = SlotOfPeer(Session.LocalPeerId)?.PlayerId;
            _eventCursor = 0;
            _accumulator = 0f;
            QuickPlayCountdown = -1f;
            Phase = NetPhase.Playing;

            _w.Reset();
            _w.Byte((byte)NetMsg.Start);
            _w.Int(_epoch);
            MatchSnapshot.WriteOptions(_w, options);
            NetCodec.Slots(_w, Slots);
            Send(NetTarget.Others, NetChannel.Reliable);
            SendKeyframe(NetTarget.Others);
            Note("match_start", $"{options.Humans} humans + {options.Bots} AI, seed {options.Seed}");
            MatchStarted?.Invoke();
        }

        private NetSlot? SlotOfPeer(int peer)
        {
            foreach (var s in Slots) if (s.PeerId == peer) return s;
            return null;
        }

        private NetSlot? SlotOfToken(string token)
        {
            foreach (var s in Slots) if (s.Token == token) return s;
            return null;
        }

        private NetSlot? SlotOfPlayer(string id)
        {
            foreach (var s in Slots) if (s.PlayerId == id) return s;
            return null;
        }

        private void OnHello(int sender, StateReader r)
        {
            string token = r.StrNotNull(), name = r.StrNotNull();
            if (Phase == NetPhase.Lobby && Session.IsMaster)
            {
                bool known = false;
                for (int i = 0; i < Lobby.Count; i++)
                    if (Lobby[i].PeerId == sender) { known = true; var e = Lobby[i]; e.Name = name; e.Token = token; Lobby[i] = e; }
                if (!known) Lobby.Add(new LobbyEntry { PeerId = sender, Name = name, Token = token });
                BroadcastLobby();
                return;
            }
            if (Phase != NetPhase.Playing || !Acting || Match == null) return;

            // a seat for someone arriving mid-match: their own (reconnect), else an AI's (late join), else a new one
            var slot = SlotOfToken(token);
            if (slot != null)
            {
                foreach (var s in Slots) if (s != slot && s.PeerId == sender) s.PeerId = -1;
                slot.PeerId = sender;
                slot.Name = name;
                var p = Match.PlayerById(slot.PlayerId);
                if (p != null && p.Away) Match.Return(p.Id);
                else if (p != null && p.IsBot) Match.ClaimSlot(p.Id);
                Note("reconnect", $"{name} back as {slot.PlayerId}");
            }
            else
            {
                var id = Match.ClaimSlot(null);
                if (id == null)
                {
                    _w.Reset();
                    _w.Byte((byte)NetMsg.Refused);
                    Send(sender, NetChannel.Reliable);
                    return;
                }
                Slots.Add(new NetSlot { PlayerId = id, Token = token, Name = name, PeerId = sender });
                Note("late_join", $"{name} takes {id}");
            }
            PublishEvents();
            SendKeyframe(NetTarget.Others);
        }

        private void OnInput(int sender, StateReader r)
        {
            var slot = SlotOfPeer(sender);
            if (slot == null) return;
            int n = r.Count(4);
            bool saidName = false;
            for (int k = 0; k < n; k++)
            {
                uint seq = NetCodec.ReadInput(r, out var input, out var voice);
                saidName |= input.SaidName && seq > slot.InputSeq;
                if (k == 0 && seq > slot.InputSeq)
                {
                    slot.InputSeq = seq;
                    slot.Pending = input;
                    slot.HasPending = true;
                    slot.ReportedVoice = VoiceLevels.Dequantise(voice);
                }
            }
            if (saidName && slot.HasPending) slot.Pending.SaidName = true;   // a keyword flag is never lost to a dropped packet
        }

        private void OnCommand(int sender, StateReader r)
        {
            var slot = SlotOfPeer(sender);
            if (slot == null) return;
            uint seq = NetCodec.ReadCommand(r, out var c);
            if (seq <= slot.CommandSeq || !NetCodec.ClientMayIssue(c.Kind)) return;   // a resend we already applied, or not theirs to ask
            slot.CommandSeq = seq;
            c.PlayerId = slot.PlayerId;                                                 // never trust an id from the wire
            _commands.Enqueue(c);
        }

        private void OnAway(int sender)
        {
            var slot = SlotOfPeer(sender);
            if (slot != null && Match != null) Match.Background(slot.PlayerId);
        }

        /// <summary>A peer is gone (left, timed out, or the stalled old master): an AI holds their seat (rule 6).</summary>
        private void SeatLost(int peer)
        {
            var slot = SlotOfPeer(peer);
            if (slot == null || Match == null) return;
            slot.PeerId = -1;
            slot.HasPending = false;
            Match.Background(slot.PlayerId);
        }

        private void MasterUpdate(float dt)
        {
            var m = Match!;
            var local = LocalPlayerId != null ? SlotOfPlayer(LocalPlayerId) : null;
            if (local != null && _hasLocalInput && !_backgrounded)
            {
                local.Pending = _localInput;
                local.HasPending = true;
                local.ReportedVoice = VoiceLevels.ForSim(_localInput.VoiceLevel);
                local.InputSeq++;
            }
            _hasLocalInput = false;
            _accumulator += dt;
            int steps = 0;
            while (_accumulator >= SimTime.Dt && steps < Settings.MaxStepsPerUpdate)
            {
                foreach (var s in Slots)
                {
                    if (!s.HasPending) continue;
                    var input = s.Pending;
                    float voice = s.ReportedVoice;
                    if (VoiceMeter != null && VoiceMeter.TryGetLevel(s.PlayerId, out var measured)) voice = measured;
                    input.VoiceLevel = VoiceLevels.ForSim(voice);
                    m.SetInput(s.PlayerId, input);
                    s.HasPending = false;
                    s.Pending.SaidName = false;
                }
                while (_commands.Count > 0) m.Apply(_commands.Dequeue());   // player actions land between ticks, in order
                var before = m.Outcome;
                m.Step();
                if (before == MatchOutcome.Running && m.Outcome != MatchOutcome.Running) Session.SetRoomOpen(false);   // the case is over: nobody new joins
                PublishEvents();
                if (m.Tick % Settings.DigestEveryTicks == 0) SendDigest();
                if (m.Tick % Settings.KeyframeEveryTicks == 0) SendKeyframe(NetTarget.Others);
                _accumulator -= SimTime.Dt;
                steps++;
            }
            if (steps == Settings.MaxStepsPerUpdate) _accumulator = 0f;   // a long hitch drops sim time rather than spiralling
        }

        /// <summary>New sim events go out in one reliable batch per tick.</summary>
        private void PublishEvents()
        {
            var events = Match!.Events;
            while (_eventCursor < events.Count)
            {
                int tick = events[_eventCursor].Tick;
                int end = _eventCursor;
                while (end < events.Count && events[end].Tick == tick) end++;
                _w.Reset();
                _w.Byte((byte)NetMsg.Events);
                _w.Int(_epoch);
                _w.Int(tick);
                _w.VarU((ulong)(end - _eventCursor));
                for (int i = _eventCursor; i < end; i++) { _w.Str(events[i].Kind); _w.Str(events[i].Actor); _w.Str(events[i].Detail); }
                Send(NetTarget.Others, NetChannel.Reliable);
                _eventCursor = end;
            }
        }

        private void SendDigest()
        {
            var m = Match!;
            _w.Reset();
            _w.Byte((byte)NetMsg.Digest);
            _w.Int(_epoch);
            _w.VarU((ulong)m.Players.Count);
            foreach (var p in m.Players)
            {
                var s = SlotOfPlayer(p.Id);
                _w.VarU(s?.InputSeq ?? 0);
                _w.VarU(s?.CommandSeq ?? 0);
            }
            TickDigest.Write(m, _w);
            LastDigestBytes = _w.Length;
            Send(NetTarget.Others, NetChannel.Unreliable);
        }

        private void SendKeyframe(int target)
        {
            _w.Reset();
            _w.Byte((byte)NetMsg.Keyframe);
            _w.Int(_epoch);
            NetCodec.Slots(_w, Slots);
            // the snapshot writes into its own writer (it resets); append its bytes
            MatchSnapshot.Write(Match!, _snap);
            _w.Bytes(_snap.Buffer, 0, _snap.Length);
            LastKeyframeBytes = _w.Length;
            Send(target, NetChannel.Reliable);
        }

        private readonly StateWriter _snap = new StateWriter();

        /// <summary>
        /// The cloud made this phone the master mid-match: restore the newest keyframe, overlay the newest digest (poses
        /// and tick, so nothing visibly jumps back), hand the seats of anyone gone to the AI, and carry on.
        /// </summary>
        private void BecomeMaster()
        {
            if (_keyframeLen == 0 || Match == null) return;   // nothing to run from yet (just joined): the next in line will
            int previous = _author;
            try
            {
                _r.Begin(_keyframe, 0, _keyframeLen);
                MatchSnapshot.Restore(Match, _r);
                if (_digestLen > 0 && _digestTick > Match.Tick)
                {
                    _r.Begin(_digest, _digestBody, _digestLen - _digestBody);
                    TickDigest.Apply(Match, _r, overlay: true);
                }
            }
            catch (StateException) { return; }
            Acting = true;
            _epoch++;
            _author = Session.LocalPeerId;
            _accumulator = 0f;
            _eventCursor = Match.Events.Count;
            _commands.Clear();
            foreach (var s in Slots)
            {
                s.HasPending = false;
                if (s.PeerId == Session.LocalPeerId)
                {
                    if (Match.PlayerById(s.PlayerId)?.Away == true) Match.Return(s.PlayerId);
                    continue;
                }
                bool here = false;
                foreach (var p in Session.Peers) if (p.Id == s.PeerId) here = true;
                if (here && s.PeerId != previous) continue;
                s.PeerId = -1;                                   // gone, or the master that stalled: an AI holds the seat
                Match.Background(s.PlayerId);
            }
            foreach (var (seq, c) in _pendingCommands) _commands.Enqueue(c);   // my own unacknowledged actions
            _pendingCommands.Clear();
            Migrations++;
            Note("master_change", $"{previous} -> {Session.LocalPeerId} (this phone) at tick {Match.Tick}");
            MasterMigrated?.Invoke(previous, Session.LocalPeerId);
            PublishEvents();
            SendKeyframe(NetTarget.Others);
            SendDigest();
        }

        /// <summary>Another phone is master now (this one stalled and came back): become a replica again.</summary>
        private void StepDown()
        {
            Acting = false;
            _commands.Clear();
            _lastDigestAt = _now;
            Note("master_step_down", $"peer {Session.MasterPeerId} is master");
        }
    }
}
