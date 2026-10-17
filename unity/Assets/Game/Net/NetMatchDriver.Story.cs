#nullable enable
using System;
using System.Collections.Generic;
using HollowLaws.Net.Voice;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;
using HollowLaws.Sim.Story;

namespace HollowLaws.Net
{
    /// <summary>What a room plays next (the host's lobby choice; protocol 4).</summary>
    public enum RoomModeKind : byte { HollowLaws = 0, TomorrowsFiles = 1 }

    /// <summary>The room's mode: Hollow Laws, or Tomorrow's Files with a case and the stage to play (Tomorrow or Today).</summary>
    public struct RoomMode
    {
        public RoomModeKind Kind;
        public string CaseId;
        public Stage Stage;
        public int CaseNumber;

        public bool IsStory => Kind == RoomModeKind.TomorrowsFiles && !string.IsNullOrEmpty(CaseId);

        public static RoomMode Story(string caseId, int caseNumber, Stage stage) =>
            new RoomMode { Kind = RoomModeKind.TomorrowsFiles, CaseId = caseId, CaseNumber = caseNumber, Stage = stage == Stage.Tomorrow ? Stage.Tomorrow : Stage.Today };

        /// <summary>For the room card and the seat cards: "HOLLOW LAWS" or "TOMORROW'S FILES · CASE 1 · TODAY".</summary>
        public string Label => IsStory ? $"TOMORROW'S FILES  ·  CASE {CaseNumber}  ·  {(Stage == Stage.Tomorrow ? "TOMORROW" : "TODAY")}" : "HOLLOW LAWS";

        public bool SameAs(in RoomMode o) => Kind == o.Kind && (CaseId ?? "") == (o.CaseId ?? "") && Stage == o.Stage && CaseNumber == o.CaseNumber;

        public void Write(StateWriter w)
        {
            w.Byte((byte)Kind);
            w.Str(IsStory ? CaseId : null);
            w.Byte((byte)Stage);
            w.Int(CaseNumber);
        }

        public static RoomMode Read(StateReader r)
        {
            byte k = r.Byte();
            var m = new RoomMode { Kind = k == 1 ? RoomModeKind.TomorrowsFiles : RoomModeKind.HollowLaws, CaseId = r.Str() ?? "" };
            byte st = r.Byte();
            m.Stage = st == (byte)Stage.Tomorrow ? Stage.Tomorrow : Stage.Today;
            m.CaseNumber = Math.Max(0, Math.Min(99, r.Int()));
            if (m.Kind == RoomModeKind.TomorrowsFiles && (m.CaseId.Length == 0 || m.CaseId.Length > 64)) m = default;   // never trust the wire
            return m;
        }
    }

    /// <summary>
    /// Tomorrow's Files online (research/31 §9): the same room, seats and master as Hollow Laws, but the master runs a
    /// <see cref="StoryMatch"/>. Snapshot replication, no lockstep: each phone moves its own Warden and sends its inputs and
    /// story actions; the master steps the story at 20 Hz and sends its events every tick and a full StorySnapshot four
    /// times a second, which the others restore in place (people, the timeline, the Echo). When the master leaves, the next
    /// phone carries on from the newest frame. At the end of the stage the master sends its case save (guests keep a copy
    /// for their own office) and takes the room back to the lobby with the next stage chosen.
    /// </summary>
    public sealed partial class NetMatchDriver
    {
        /// <summary>The room's mode (host's choice in the lobby; everyone sees it).</summary>
        public RoomMode Mode { get; private set; }
        /// <summary>The story session: the master's own, a replica elsewhere. Null in Hollow Laws.</summary>
        public StoryMatch? Story { get; private set; }
        /// <summary>The case save the last stage ended with (host's), for this phone's office. Null until a stage ends.</summary>
        public CaseProgress? StoryResult { get; private set; }
        /// <summary>The story's events as this phone saw them (the master's own log; on a replica the received ones).</summary>
        public List<SimEvent> StoryEvents { get; } = new List<SimEvent>();
        public int LastStoryFrameBytes { get; private set; }
        /// <summary>Ticks between full story frames from the master.</summary>
        public int StoryFrameEveryTicks = 5;

        public event Action? StoryStarted;
        /// <summary>The stage is over: (the host's case save). Raised on every phone.</summary>
        public event Action<CaseProgress>? StoryEnded;

        /// <summary>The host's save for a case (the game reads its own; null: a new case). Set by the app.</summary>
        public Func<string, CaseProgress?>? StoryProgressOf;

        private readonly Queue<StoryCommand> _storyCommands = new Queue<StoryCommand>();
        private readonly List<(uint seq, StoryCommand cmd)> _pendingStory = new List<(uint, StoryCommand)>();
        private readonly StateWriter _storySnap = new StateWriter();
        private byte[] _storyFrame = new byte[16384];
        private int _storyFrameLen;
        private double _lastStoryFrameAt = -1;
        private int _storyEventCursor;
        private int _storyLastEventTick = -1;
        private bool _storyEndSent;

        /// <summary>Host, in the lobby: what the room plays next.</summary>
        public void SetMode(RoomMode mode)
        {
            if (!Session.IsMaster || Phase != NetPhase.Lobby || mode.SameAs(Mode)) return;
            if (Session.IsQuickPlayRoom && mode.IsStory) return;           // quick play is Hollow Laws with strangers
            Mode = mode;
            BroadcastLobby();
        }

        // ---------------------------------------------------------------- start

        /// <summary>Master: start the story stage with everyone in the lobby (no AI in the story yet).</summary>
        private void StartStory()
        {
            var progress = StoryProgressOf?.Invoke(Mode.CaseId)?.Clone() ?? new CaseProgress(Mode.CaseId);
            progress.Resume = null;                                         // online, a stage starts fresh
            var options = new StoryOptions
            {
                Seed = Settings.NewSeed(), ScenarioId = Mode.CaseId, Stage = Mode.Stage,
                Humans = Math.Min(Lobby.Count, HollowLaws.Sim.Match.MaxPlayers), Bots = 0,
            };
            Story = new StoryMatch(Content, options, progress);
            Slots.Clear();
            for (int i = 0; i < options.Humans; i++)
                Slots.Add(new NetSlot { PlayerId = "p" + (i + 1), SeatKey = Lobby[i].SeatKey, Name = Lobby[i].Name, Look = Lobby[i].Look, PeerId = Lobby[i].PeerId });
            SlotsVersion++;
            Acting = true;
            _wasMaster = true;
            _epoch++;
            _endedAt = -1;
            _author = Session.LocalPeerId;
            LocalPlayerId = SlotOfPeer(Session.LocalPeerId)?.PlayerId;
            _accumulator = 0f;
            _storyCommands.Clear();
            StoryEvents.Clear();
            _storyEventCursor = 0;
            _storyEndSent = false;
            StoryResult = null;
            QuickPlayCountdown = -1f;
            Phase = NetPhase.Playing;
            SendStoryStart(NetTarget.Others);
            Note("story_start", $"{Mode.Label}: {options.Humans} players, seed {options.Seed}");
            StoryStarted?.Invoke();
        }

        private void SendStoryStart(int target)
        {
            _w.Reset();
            _w.Byte((byte)NetMsg.StoryStart);
            _w.Int(_epoch);
            Mode.Write(_w);
            NetCodec.Slots(_w, Slots);
            StorySnapshot.Write(Story!, _storySnap);
            _w.Bytes(_storySnap.Buffer, 0, _storySnap.Length);
            Send(target, NetChannel.Reliable);
        }

        private void OnStoryStart(int sender, ArraySegment<byte> data)
        {
            int epoch = _r.Int();
            if (!FromAuthority(sender, epoch)) return;
            Mode = RoomMode.Read(_r);
            NetCodec.ReadSlots(_r, Slots);
            SlotsVersion++;
            int at = _r.Position, len = data.Offset + data.Count - at;
            var bytes = new byte[len];
            Buffer.BlockCopy(data.Array!, at, bytes, 0, len);
            var opts = StorySnapshot.PeekOptions(bytes, 0, len);
            if (opts.ScenarioId != Mode.CaseId) throw new StateException("story start for another case");
            Story = StorySnapshot.Create(Content, bytes);
            KeepFrame(bytes, 0, len);
            bool returning = Phase == NetPhase.Playing;
            LocalPlayerId = MySeat();
            Phase = NetPhase.Playing;
            Acting = false;
            StoryEvents.Clear();
            _storyLastEventTick = Story.Tick - 1;
            _pendingStory.Clear();
            _lastStoryFrameAt = _now;
            StoryResult = null;
            if (!returning) StoryStarted?.Invoke();
        }

        private void KeepFrame(byte[] src, int offset, int len)
        {
            if (_storyFrame.Length < len) _storyFrame = new byte[len * 2];
            Buffer.BlockCopy(src, offset, _storyFrame, 0, len);
            _storyFrameLen = len;
        }

        // ---------------------------------------------------------------- actions

        /// <summary>A story action (read a clue, talk, intervene, release, leave the scene); the player id is filled in.</summary>
        public void SendStoryCommand(StoryCommand c)
        {
            if (LocalPlayerId == null || Story == null) return;
            c.PlayerId = LocalPlayerId;
            if (Acting) { _storyCommands.Enqueue(c); return; }
            uint seq = ++_commandSeq;
            _pendingStory.Add((seq, c));
            SendStoryCommandMsg(seq, c);
        }

        private void SendStoryCommandMsg(uint seq, in StoryCommand c)
        {
            _w.Reset();
            _w.Byte((byte)NetMsg.StoryCommand);
            _w.VarU(seq);
            _w.Byte((byte)c.Kind);
            _w.Str(c.A); _w.Str(c.B);
            Send(NetTarget.Master, NetChannel.Reliable);
        }

        /// <summary>Only these come from a phone; the player id is the sender's seat, never the wire's.</summary>
        public static bool ClientMayIssue(StoryCommandKind k) =>
            k == StoryCommandKind.InspectClue || k == StoryCommandKind.Talk || k == StoryCommandKind.Intervene
            || k == StoryCommandKind.Release || k == StoryCommandKind.LeaveScene || k == StoryCommandKind.UseCounter
            || k == StoryCommandKind.PickUp || k == StoryCommandKind.Wait;

        private void OnStoryCommand(int sender, StateReader r)
        {
            var slot = SlotOfPeer(sender);
            if (slot == null || Story == null) return;
            uint seq = (uint)r.VarU();
            var kind = (StoryCommandKind)r.Byte();
            string? a = r.Str(), b = r.Str();
            if (seq <= slot.CommandSeq || !ClientMayIssue(kind)) return;
            if ((a != null && a.Length > 96) || (b != null && b.Length > 96)) return;
            slot.CommandSeq = seq;
            _storyCommands.Enqueue(new StoryCommand(kind, slot.PlayerId, a, b));
        }

        private void OnStoryInput(int sender, StateReader r)
        {
            var slot = SlotOfPeer(sender);
            if (slot == null) return;
            int n = r.Count(4);
            for (int k = 0; k < n; k++)
            {
                uint seq = NetCodec.ReadInput(r, out var input, out var voice);
                if (k != 0 || seq <= slot.InputSeq) continue;
                slot.LastInputAt = _now;
                if (slot.SilentAway)
                {
                    // the phone is back (a pause longer than the grace, no rejoin needed): its Warden returns to play
                    slot.SilentAway = false;
                    if (Story != null && StoryAway(slot.PlayerId)) Story.Return(slot.PlayerId);
                }
                slot.InputSeq = seq;
                slot.Pending = input;
                slot.HasPending = true;
                slot.ReportedVoice = VoiceLevels.Dequantise(voice);
            }
        }

        // ---------------------------------------------------------------- master

        /// <summary>Set by the presentation while this phone's world is still streaming in (start, Today's time jump): the
        /// master holds the story clock, so nobody is caught or loses a window while their screen is black (QA C2). It keeps
        /// sending frames so guests do not take it for stalled.</summary>
        public bool PauseStory { get; set; }
        private double _lastPausedFrame;

        private void StoryMasterUpdate(float dt)
        {
            var m = Story!;
            if (PauseStory && !m.Finished)
            {
                _accumulator = 0f;
                _hasLocalInput = false;
                if (_now - _lastPausedFrame >= 0.25) { _lastPausedFrame = _now; SendStoryFrame(NetTarget.Others); }
                return;
            }
            var local = LocalPlayerId != null ? SlotOfPlayer(LocalPlayerId) : null;
            if (local != null && _hasLocalInput && !_backgrounded)
            {
                local.Pending = _localInput;
                local.HasPending = true;
                local.ReportedVoice = VoiceLevels.ForSim(_localInput.VoiceLevel);
                local.InputSeq++;
            }
            _hasLocalInput = false;
            // D-21: a seat that went quiet (its app paused, or froze) is out of play until its inputs come back
            foreach (var s in Slots)
            {
                if (s.PeerId < 0 || s.PeerId == Session.LocalPeerId || s.SilentAway || s.LastInputAt < 0 || _now - s.LastInputAt < Settings.SilentAwaySeconds) continue;
                if (m.Background(s.PlayerId, "away")) { s.SilentAway = true; s.HasPending = false; Note("silent", $"{s.Name}: no packet for {_now - s.LastInputAt:0.0} s: away (story)"); }
            }
            _accumulator += dt;
            int steps = 0;
            while (_accumulator >= SimTime.Dt && steps < Settings.MaxStepsPerUpdate && !m.Finished)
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
                }
                while (_storyCommands.Count > 0) { var c = _storyCommands.Dequeue(); m.Apply(c); }
                m.Step();
                PublishStoryEvents();
                if (m.Tick % StoryFrameEveryTicks == 0 || m.Finished) SendStoryFrame(NetTarget.Others);
                _accumulator -= SimTime.Dt;
                steps++;
            }
            if (steps == Settings.MaxStepsPerUpdate) _accumulator = 0f;
            if (!m.Finished) return;
            if (!_storyEndSent)
            {
                _storyEndSent = true;
                Session.SetRoomOpen(false);
                StoryResult = m.Progress.Clone();
                _w.Reset();
                _w.Byte((byte)NetMsg.StoryEnd);
                _w.Int(_epoch);
                var save = StoryResult.Save();
                _w.Bytes(save, 0, save.Length);
                Send(NetTarget.Others, NetChannel.Reliable);
                Note("story_end", $"{StoryResult.Stage} {StoryResult.OutcomeId}");
                StoryEnded?.Invoke(StoryResult);
            }
            if (_endedAt < 0) _endedAt = _now;
            else if (_now - _endedAt >= Settings.BackToLobbySeconds)
            {
                // the next stage is the room's next choice: after Tomorrow, Today; after the Deadline, Today again (a replay)
                Mode = RoomMode.Story(Mode.CaseId, Mode.CaseNumber, Stage.Today);
                BackToLobby();
            }
        }

        private void PublishStoryEvents()
        {
            var events = Story!.Events;
            if (_storyEventCursor > events.Count) _storyEventCursor = events.Count;
            while (_storyEventCursor < events.Count)
            {
                int tick = events[_storyEventCursor].Tick;
                int end = _storyEventCursor;
                while (end < events.Count && events[end].Tick == tick) end++;
                _w.Reset();
                _w.Byte((byte)NetMsg.StoryEvents);
                _w.Int(_epoch);
                _w.Int(tick);
                _w.VarU((ulong)(end - _storyEventCursor));
                for (int i = _storyEventCursor; i < end; i++)
                {
                    _w.Str(events[i].Kind); _w.Str(events[i].Actor); _w.Str(events[i].Detail);
                    StoryEvents.Add(events[i]);
                }
                Send(NetTarget.Others, NetChannel.Reliable);
                _storyEventCursor = end;
                _storyLastEventTick = tick;
            }
        }

        private void SendStoryFrame(int target)
        {
            _w.Reset();
            _w.Byte((byte)NetMsg.StoryFrame);
            _w.Int(_epoch);
            NetCodec.Slots(_w, Slots);
            StorySnapshot.Write(Story!, _storySnap);
            _w.Bytes(_storySnap.Buffer, 0, _storySnap.Length);
            LastStoryFrameBytes = _w.Length;
            Send(target, NetChannel.Reliable);
        }

        // ---------------------------------------------------------------- replica

        private void OnStoryFrame(int sender, ArraySegment<byte> data)
        {
            int epoch = _r.Int();
            if (!FromAuthority(sender, epoch) || Acting || Story == null) return;
            if (NetCodec.ReadSlots(_r, Slots)) SlotsVersion++;
            foreach (var s in Slots)
                if (s.SeatKey == _myKey)
                    for (int i = _pendingStory.Count - 1; i >= 0; i--)
                        if (_pendingStory[i].seq <= s.CommandSeq) _pendingStory.RemoveAt(i);
            int at = _r.Position, len = data.Offset + data.Count - at;
            KeepFrame(data.Array!, at, len);
            LastStoryFrameBytes = data.Count;
            StorySnapshot.Restore(Story, _storyFrame, 0, len);
            _lastStoryFrameAt = _now;
            LocalPlayerId = MySeat();
        }

        private void OnStoryEvents(int sender, StateReader r)
        {
            int epoch = r.Int();
            if (!FromAuthority(sender, epoch) || Acting) return;
            int tick = r.Int();
            if (tick <= _storyLastEventTick) return;                        // a new master repeats nothing we showed
            _storyLastEventTick = tick;
            for (int n = r.Count(4096); n > 0; n--)
                StoryEvents.Add(new SimEvent { Tick = tick, Kind = r.StrNotNull(), Actor = r.Str(), Detail = r.Str() });
        }

        private void OnStoryEnd(int sender, ArraySegment<byte> data)
        {
            int epoch = _r.Int();
            if (!FromAuthority(sender, epoch) || Acting) return;
            int at = _r.Position, len = data.Offset + data.Count - at;
            var bytes = new byte[len];
            Buffer.BlockCopy(data.Array!, at, bytes, 0, len);
            StoryResult = CaseProgress.Load(bytes);
            Note("story_end", $"host's save: {StoryResult.Stage} {StoryResult.OutcomeId}");
            StoryEnded?.Invoke(StoryResult);
        }

        private void StoryClientUpdate(float dt)
        {
            _inputAccumulator += dt;
            if (_inputAccumulator > 0.25f) _inputAccumulator = 0.25f;
            while (_inputAccumulator >= SimTime.Dt)
            {
                _inputAccumulator -= SimTime.Dt;
                if (LocalPlayerId == null || _backgrounded || !_hasLocalInput) continue;
                uint seq = ++_inputSeq;
                _sent[2] = _sent[1]; _sentSeq[2] = _sentSeq[1];
                _sent[1] = _sent[0]; _sentSeq[1] = _sentSeq[0];
                _sent[0] = _localInput; _sentSeq[0] = seq;
                _w.Reset();
                _w.Byte((byte)NetMsg.StoryInput);
                int k = seq >= 3 ? 3 : (int)seq;
                _w.VarU((ulong)k);
                for (int i = 0; i < k; i++) NetCodec.Input(_w, _sentSeq[i], _sent[i], VoiceLevels.Quantise(_sent[i].VoiceLevel));
                Send(NetTarget.Master, NetChannel.Unreliable);
            }
            // the master went quiet (frames are 4 Hz): ask to carry on from the newest frame
            if (_storyFrameLen > 0 && Story != null && !Story.Finished && _now - _lastStoryFrameAt > Settings.StallSeconds && _now - _lastTakeoverAsk >= 0.25)
            {
                _lastTakeoverAsk = _now;
                Note("master_stall", $"no story frame for {_now - _lastStoryFrameAt:0.0} s; asking to take over");
                Session.RequestMasterTakeover();
            }
            if (_pendingStory.Count > 0 && _now - _lastResend > 1.0)
            {
                _lastResend = _now;
                foreach (var (seq, c) in _pendingStory) SendStoryCommandMsg(seq, c);
            }
        }

        /// <summary>The cloud made this phone the master mid-stage: the replica is the newest frame; carry on from it.</summary>
        private void StoryBecomeMaster()
        {
            int previous = _author;
            Acting = true;
            _epoch++;
            _author = Session.LocalPeerId;
            _accumulator = 0f;
            _storyCommands.Clear();
            _storyEventCursor = Story!.Events.Count;                        // the restored session's log starts empty
            foreach (var s in Slots)
            {
                s.HasPending = false;
                s.SilentAway = false;
                if (s.SeatKey == _myKey)
                {
                    s.PeerId = Session.LocalPeerId;
                    LocalPlayerId = s.PlayerId;
                    if (StoryAway(s.PlayerId)) Story!.Return(s.PlayerId);
                    continue;
                }
                bool here = false;
                foreach (var p in Session.Peers) if (p.Id == s.PeerId) here = true;
                if (here && s.PeerId != previous) continue;
                s.PeerId = -1;                                   // gone, or the master that stalled: out of play, seat held (D-21)
                Story!.Background(s.PlayerId, "disconnected");
            }
            var me = LocalPlayerId != null ? SlotOfPlayer(LocalPlayerId) : null;
            foreach (var (seq, c) in _pendingStory)
                if (me == null || seq > me.CommandSeq) { _storyCommands.Enqueue(c); if (me != null) me.CommandSeq = seq; }
            _pendingStory.Clear();
            Migrations++;
            Note("master_change", $"{previous} -> {Session.LocalPeerId} (this phone), story tick {Story.Tick}");
            MasterMigrated?.Invoke(previous, Session.LocalPeerId);
            SendStoryFrame(NetTarget.Others);
        }

        /// <summary>D-21: this seat's Warden is out of play now (in Tomorrow, the scene match's player).</summary>
        private bool StoryAway(string id)
        {
            var m = Story;
            if (m == null) return false;
            if (m.Tomorrow != null) return m.Tomorrow.PlayerById(id)?.Away == true;
            return m.PlayerById(id)?.Away == true;
        }

        /// <summary>D-21: this seat's Warden has left the case for good.</summary>
        private bool StoryLeft(string id)
        {
            var m = Story;
            if (m == null) return false;
            if (m.Tomorrow != null) return m.Tomorrow.PlayerById(id)?.Life == LifeState.Left;
            return m.PlayerById(id)?.Left == true;
        }

        /// <summary>A seated phone came back (same token) mid-stage: it gets the start again and carries on.</summary>
        private bool StoryHello(int sender, string key, string name, WardenLook look)
        {
            if (Story == null || !Acting) return false;
            var slot = SlotOfKey(key);
            if (slot == null) { Refuse(sender, JoinFailure.Full); return true; }     // no late joining a story stage
            if (slot.PeerId >= 0 && slot.PeerId != sender && PeerHere(slot.PeerId)) return true;
            if (StoryLeft(slot.PlayerId))
            {
                // they left this case for good (or were away past the hold): never back into it (D-21)
                if (slot.PeerId == sender) slot.PeerId = -1;
                Refuse(sender, JoinFailure.LeftThisCase);
                Note("hello_refused", $"{name} left this case (story)");
                return true;
            }
            if (slot.PeerId != sender) { slot.InputSeq = 0; slot.CommandSeq = 0; slot.HasPending = false; slot.LastInputAt = -1; }
            slot.PeerId = sender;
            slot.SilentAway = false;
            slot.Name = name;
            slot.Look = look;
            SlotsVersion++;
            if (StoryAway(slot.PlayerId)) Story!.Return(slot.PlayerId);
            PublishStoryEvents();
            SendStoryStart(sender);
            Note("reconnect", $"{name} back as {slot.PlayerId} (story)");
            return true;
        }
    }
}
