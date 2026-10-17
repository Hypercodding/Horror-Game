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
        /// Master: start the match with everyone in the lobby (join order = p1, p2...) and, if the room fills with AI, AI
        /// Wardens in the empty seats up to the team size (at the start only: never later). Quick play calls this itself
        /// after the search window.
        /// </summary>
        public void StartMatch()
        {
            if (!Session.IsMaster || Phase != NetPhase.Lobby) return;
            if (Mode.IsStory) { StartStory(); return; }
            Story = null;
            var o = Settings.BaseOptions;
            var options = new MatchOptions
            {
                Seed = Settings.NewSeed(), MapId = o.MapId, BodyId = o.BodyId, DirectorId = o.DirectorId, ControllerId = o.ControllerId,
                Laws = o.Laws, Humans = Math.Min(Lobby.Count, Match.MaxPlayers), LogTransitions = o.LogTransitions,
            };
            options.Bots = AiSeatsAtStart(options.Humans);
            Slots.Clear();
            for (int i = 0; i < options.Humans; i++)
                Slots.Add(new NetSlot { PlayerId = "p" + (i + 1), SeatKey = Lobby[i].SeatKey, Name = Lobby[i].Name, Look = Lobby[i].Look, PeerId = Lobby[i].PeerId });
            SlotsVersion++;
            Match = new Match(Content, options);
            Acting = true;
            _wasMaster = true;
            _epoch++;                                    // a later case in the same room is a new epoch everywhere
            _endedAt = -1;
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
            Note("match_start", $"{options.Humans} humans + {options.Bots} AI (AI fill {(AiFill ? "on" : "off")}), seed {options.Seed}");
            MatchStarted?.Invoke();
        }

        /// <summary>The phone to hand the master role to: the lowest-numbered other seated phone still connected.</summary>
        private int Successor()
        {
            int best = -1;
            foreach (var s in Slots)
            {
                if (s.PeerId < 0 || s.PeerId == Session.LocalPeerId) continue;
                bool here = false;
                foreach (var p in Session.Peers) if (p.Id == s.PeerId) here = true;
                if (here && (best < 0 || s.PeerId < best)) best = s.PeerId;
            }
            return best;
        }

        private NetSlot? SlotOfPeer(int peer)
        {
            foreach (var s in Slots) if (s.PeerId == peer) return s;
            return null;
        }

        private NetSlot? SlotOfKey(string key)
        {
            foreach (var s in Slots) if (s.SeatKey == key) return s;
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
            var look = WardenLooks.Sanitize(r.Byte(), r.Byte());
            string key = NetCodec.SeatKey(token);            // only the hash is kept and shared
            name = PlayerNames.Sanitize(name, FallbackFor(key));
            if (Phase == NetPhase.Lobby && Session.IsMaster)
            {
                bool known = false;
                for (int i = 0; i < Lobby.Count; i++)
                    if (Lobby[i].PeerId == sender) { known = true; var e = Lobby[i]; e.Name = name; e.SeatKey = key; e.Look = look; Lobby[i] = e; }
                if (!known) Lobby.Add(new LobbyEntry { PeerId = sender, Name = name, SeatKey = key, Look = look, PingMs = -1 });
                BroadcastLobby();
                return;
            }
            if (Phase == NetPhase.Playing && StoryHello(sender, key, name, look)) return;
            if (Phase != NetPhase.Playing || !Acting || Match == null) return;

            // a seat for someone arriving mid-match: their own (reconnect), else an AI's (late join), else a new one
            var slot = SlotOfKey(key);
            if (slot != null)
            {
                // a live seat is never taken over by another connection (a stolen token); the owner's own peer may re-hello
                if (slot.PeerId >= 0 && slot.PeerId != sender && PeerHere(slot.PeerId)) return;
                foreach (var s in Slots) if (s != slot && s.PeerId == sender) s.PeerId = -1;
                bool newConnection = slot.PeerId != sender;
                slot.PeerId = sender;
                // a new connection counts its inputs and commands from 1 again
                if (newConnection) { slot.InputSeq = 0; slot.CommandSeq = 0; slot.HasPending = false; slot.LastInputAt = -1; }
                slot.SilentAway = false;
                slot.Name = name;
                slot.Look = look;
                SlotsVersion++;
                var p = Match.PlayerById(slot.PlayerId);
                if (p != null && p.Life == LifeState.Left)
                {
                    // they left this case for good (or were away past the hold): never back into it
                    slot.PeerId = -1;
                    Refuse(sender, JoinFailure.LeftThisCase);
                    Note("hello_refused", $"{name} left this case");
                    return;
                }
                if (p != null && p.Away) Match.Return(p.Id);
                Note("reconnect", $"{name} back as {slot.PlayerId}");
            }
            else
            {
                // one seat per connection: a phone that already has one cannot take another with a new token
                if (SlotOfPeer(sender) != null) { Note("hello_refused", $"peer {sender} already has a seat"); return; }
                var id = Match.ClaimSlot(null);
                if (id == null) { Refuse(sender, JoinFailure.Full); return; }
                Slots.Add(new NetSlot { PlayerId = id, SeatKey = key, Name = name, Look = look, PeerId = sender });
                SlotsVersion++;
                Note("late_join", $"{name} takes {id}");
            }
            PublishEvents();
            SendKeyframe(NetTarget.Others);
        }

        /// <summary>
        /// Any packet from a seated peer is a sign of life (lead QA 2026-10-16: "away" means the link or the app is silent,
        /// never that the player stands still). The clock starts at the peer's first input, so loading the map never counts.
        /// </summary>
        private void HeardFrom(int peer)
        {
            foreach (var s in Slots)
                if (s.PeerId == peer && s.LastInputAt >= 0) { s.LastInputAt = _now; return; }
        }

        private void Refuse(int peer, JoinFailure why)
        {
            _w.Reset();
            _w.Byte((byte)NetMsg.Refused);
            _w.Byte((byte)why);
            Send(peer, NetChannel.Reliable);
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
                    slot.LastInputAt = _now;
                    if (slot.SilentAway && Match != null)
                    {
                        // the phone is back (a pause longer than the grace, no rejoin needed): its Warden returns to play
                        slot.SilentAway = false;
                        if (Match.PlayerById(slot.PlayerId)?.Away == true) Match.Return(slot.PlayerId);
                    }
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
            if (slot == null) return;
            if (Story != null) Story.Background(slot.PlayerId, "away");      // D-21 in a story stage too
            else if (Match != null) Match.Background(slot.PlayerId, "away");
            else return;
            slot.PeerId = -1;                 // its connection is going away; the rejoin brings a new one
            slot.HasPending = false;
        }

        /// <summary>A person left the case on purpose: their Warden leaves for good (never an AI in their place).</summary>
        private void OnBye(int sender)
        {
            var slot = SlotOfPeer(sender);
            if (slot == null) return;
            if (Story != null) Story.Leave(slot.PlayerId, "left");
            else if (Match != null) Match.Leave(slot.PlayerId, "left");
            else return;
            slot.PeerId = -1;
            slot.HasPending = false;
            Note("left", $"{slot.Name} left the case");
        }

        private bool PeerHere(int peer)
        {
            foreach (var p in Session.Peers) if (p.Id == peer) return true;
            return false;
        }

        /// <summary>
        /// A peer is gone without a Bye (timed out, the app killed, the stalled old master): their Warden is out of play and
        /// the seat is held 120 s (owner 2026-10-15: never an AI in their place).
        /// </summary>
        private void SeatLost(int peer)
        {
            var slot = SlotOfPeer(peer);
            if (slot == null || (Match == null && Story == null)) return;
            slot.PeerId = -1;
            slot.HasPending = false;
            slot.SilentAway = false;
            if (Story != null)
            {
                if (!Story.Background(slot.PlayerId, "disconnected") && StoryAway(slot.PlayerId))
                    Story.Emit("away", slot.PlayerId, "disconnected");
                return;
            }
            if (Match == null) return;
            // already away because it went quiet: now it is known that the link is gone (the crew list says so)
            if (!Match.Background(slot.PlayerId, "disconnected") && Match.PlayerById(slot.PlayerId)?.Away == true)
                Match.Emit("away", slot.PlayerId, "disconnected");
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
            // a seat that went quiet (its app paused, or froze) is out of play until its inputs come back
            foreach (var s in Slots)
            {
                if (s.PeerId < 0 || s.PeerId == Session.LocalPeerId || s.SilentAway || s.LastInputAt < 0 || _now - s.LastInputAt < Settings.SilentAwaySeconds) continue;
                if (m.Background(s.PlayerId, "away")) { s.SilentAway = true; s.HasPending = false; Note("silent", $"{s.Name}: no packet for {_now - s.LastInputAt:0.0} s: away"); }
            }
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
                    input.Ticks = s.LastAppliedTick < 0 ? 1 : Math.Max(1, Math.Min(10, m.Tick - s.LastAppliedTick));
                    s.LastAppliedTick = m.Tick;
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
            if (m.Outcome != MatchOutcome.Running)
            {
                if (_endedAt < 0) _endedAt = _now;
                else if (_now - _endedAt >= Settings.BackToLobbySeconds) BackToLobby();
            }
        }

        private double _endedAt = -1;

        /// <summary>
        /// The case is over: the room goes back to its lobby with everyone still connected (the host ready, the others to
        /// tap READY), open again for friends. The finished match stays readable for the end screens.
        /// </summary>
        private void BackToLobby()
        {
            if (!Session.IsMaster) return;
            Lobby.Clear();
            Lobby.Add(new LobbyEntry { PeerId = Session.LocalPeerId, Name = MyName(), SeatKey = _myKey, Ready = true, IsMaster = true, Look = MyLook(), PingMs = Session.RttMs });
            foreach (var s in Slots)
            {
                if (s.PeerId < 0 || s.PeerId == Session.LocalPeerId || !PeerHere(s.PeerId)) continue;
                var p = Match?.PlayerById(s.PlayerId);
                if (p != null && p.Life == LifeState.Left) continue;
                Lobby.Add(new LobbyEntry { PeerId = s.PeerId, Name = s.Name, SeatKey = s.SeatKey, Look = s.Look, PingMs = -1 });
            }
            Phase = NetPhase.Lobby;
            Acting = false;
            LocalReady = true;
            QuickPlayCountdown = -1f;
            _endedAt = -1;
            CasesPlayed++;
            Session.SetRoomOpen(true);
            Note("back_to_lobby", $"{Lobby.Count} in the lobby");
            BroadcastLobby();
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
        private bool _wasMaster;

        /// <summary>
        /// The digest being overlaid acknowledged inputs and commands later than the keyframe's seats: adopt them, so a
        /// command the old master applied (and the client stopped resending) is not applied twice, nor one lost.
        /// </summary>
        private void SeedAcksFromDigest()
        {
            _r.Begin(_digest, 0, _digestLen);
            _r.Byte(); _r.Int();
            int n = _r.Count(Match.MaxPlayers * 2);
            for (int i = 0; i < n && i < Match!.Players.Count; i++)
            {
                uint ia = (uint)_r.VarU(), ca = (uint)_r.VarU();
                var s = SlotOfPlayer(Match.Players[i].Id);
                if (s == null) continue;
                if (ia > s.InputSeq) s.InputSeq = ia;
                if (ca > s.CommandSeq) s.CommandSeq = ca;
            }
        }

        /// <summary>
        /// The cloud made this phone the master mid-match: restore the newest keyframe, overlay the newest digest (poses
        /// and tick, so nothing visibly jumps back), hand the seats of anyone gone to the AI, and carry on.
        /// </summary>
        private void BecomeMaster()
        {
            if (Story != null) { StoryBecomeMaster(); return; }
            // nothing to run from (just joined): stay a replica; the others' handover timeout passes master on
            if (Match == null || (_keyframeLen == 0 && !_wasMaster))
            {
                // nothing to run from: pass the role on now rather than leave the room without a master
                int next = Successor();
                Note("master_declined", $"no keyframe yet; passing to peer {next}");
                if (next >= 0) Session.HandOverMaster(next);
                return;
            }
            int previous = _author;
            try
            {
                if (_keyframeLen > 0)                         // a host that stepped down and never got a keyframe keeps its own match
                {
                    _r.Begin(_keyframe, 0, _keyframeLen);
                    MatchSnapshot.Restore(Match, _r);
                }
                if (_digestLen > 0 && _digestTick > Match.Tick)
                {
                    _r.Begin(_digest, _digestBody, _digestLen - _digestBody);
                    TickDigest.Apply(Match, _r, overlay: true);
                    SeedAcksFromDigest();
                }
            }
            catch (Exception e) { Note("master_declined", e.Message); return; }
            // never reuse a tick this phone already showed events for: the new timeline starts after the old one
            if (Match.Tick <= _lastEventTick) Match.SetTickForReplica(_lastEventTick + 1);
            Acting = true;
            _epoch++;
            _author = Session.LocalPeerId;
            _accumulator = 0f;
            _eventCursor = Match.Events.Count;
            _commands.Clear();
            foreach (var s in Slots)
            {
                s.HasPending = false;
                if (s.SeatKey == _myKey)                          // my own seat, by key (after a rejoin the peer id is new)
                {
                    s.PeerId = Session.LocalPeerId;
                    if (Match.PlayerById(s.PlayerId)?.Away == true) Match.Return(s.PlayerId);
                    LocalPlayerId = s.PlayerId;
                    continue;
                }
                bool here = false;
                foreach (var p in Session.Peers) if (p.Id == s.PeerId) here = true;
                if (here && s.PeerId != previous) continue;
                s.PeerId = -1;                                   // gone, or the master that stalled: out of play, seat held
                Match.Background(s.PlayerId, "disconnected");
            }
            // my own actions the state I restored may not hold yet
            var me = LocalPlayerId != null ? SlotOfPlayer(LocalPlayerId) : null;
            foreach (var (seq, c) in _pendingCommands)
                if (me == null || seq > me.CommandSeq) { _commands.Enqueue(c); if (me != null) me.CommandSeq = seq; }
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
            _wasMaster = true;
            // carry on numbering from what the new master has for this seat (it saw our master-side counters)
            var mine = LocalPlayerId != null ? SlotOfPlayer(LocalPlayerId) : null;
            if (mine != null) { _inputSeq = mine.InputSeq; _commandSeq = mine.CommandSeq; }
            _commands.Clear();
            _lastDigestAt = _now;
            Note("master_step_down", $"peer {Session.MasterPeerId} is master");
        }
    }
}
