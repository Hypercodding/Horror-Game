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
    /// <summary>A non-master phone: inputs and commands up; keyframes, digests and events down; prediction; stall watch.</summary>
    public sealed partial class NetMatchDriver
    {
        private readonly Reconciler _reconciler = new Reconciler();
        private readonly PoseBuffer _entityPoses = new PoseBuffer();
        private readonly PoseBuffer[] _playerPoses = { new PoseBuffer(), new PoseBuffer(), new PoseBuffer(), new PoseBuffer(), new PoseBuffer(), new PoseBuffer() };
        private readonly List<(uint seq, MatchCommand cmd)> _pendingCommands = new List<(uint, MatchCommand)>();
        private readonly PlayerInput[] _sent = new PlayerInput[3];
        private readonly uint[] _sentSeq = new uint[3];
        private uint _inputSeq;
        private uint _commandSeq;
        private float _inputAccumulator;
        private double _lastDigestAt = -1;
        private int _lastEventTick = -1;
        private int _eventEpoch;

        // the newest keyframe and digest, kept to take over as master
        private byte[] _keyframe = new byte[8192];
        private int _keyframeLen;
        private int _keyframeTick = -1;
        private byte[] _digest = new byte[1024];
        private int _digestLen, _digestBody;
        private int _digestTick = -1;
        private int _digestEpoch;
        private uint _digestCommandAck;
        private double _lastResend;

        private void OnStart(int sender, StateReader r)
        {
            int epoch = r.Int();
            if (!FromAuthority(sender, epoch)) return;
            var options = MatchSnapshot.ReadOptions(r);
            NetCodec.ReadSlots(r, Slots);
            SlotsVersion++;
            Story = null;
            Mode = default;
            Match = new Match(Content, options);
            LocalPlayerId = MySeat();
            Phase = NetPhase.Playing;
            Acting = false;
            ResetClientState();
            MatchStarted?.Invoke();
        }

        private string? MySeat()
        {
            foreach (var s in Slots) if (s.SeatKey == _myKey) return s.PlayerId;
            return null;
        }

        private void ResetClientState()
        {
            _lastDigestAt = _now;
            _lastEventTick = -1;
            _keyframeLen = 0;
            _keyframeTick = -1;
            _digestLen = 0;
            _digestTick = -1;
            _digestEpoch = 0;
            _reconciler.Clear();
            _entityPoses.Clear();
            foreach (var b in _playerPoses) b.Clear();
        }

        private void OnKeyframe(int sender, ArraySegment<byte> data)
        {
            int epoch = _r.Int();
            if (!FromAuthority(sender, epoch) || Acting) return;
            if (NetCodec.ReadSlots(_r, Slots)) SlotsVersion++;
            // what the master's snapshot holds of my actions is safe now
            foreach (var s in Slots)
                if (s.SeatKey == _myKey)
                    for (int i = _pendingCommands.Count - 1; i >= 0; i--)
                        if (_pendingCommands[i].seq <= s.CommandSeq) _pendingCommands.RemoveAt(i);
            int at = _r.Position, len = data.Offset + data.Count - at;
            if (_keyframe.Length < len) _keyframe = new byte[len * 2];
            Buffer.BlockCopy(data.Array!, at, _keyframe, 0, len);
            _keyframeLen = len;
            LastKeyframeBytes = data.Count;
            bool wasPlaying = Phase == NetPhase.Playing && Match != null;
            if (Match == null)
            {
                Match = MatchSnapshot.Create(Content, _keyframe, 0, len, _r);
            }
            else
            {
                _r.Begin(_keyframe, 0, len);
                MatchSnapshot.Restore(Match, _r);
            }
            _keyframeTick = Match.Tick;
            LocalPlayerId = MySeat();
            if (!wasPlaying) { Phase = NetPhase.Playing; _lastDigestAt = _now; MatchStarted?.Invoke(); }
            // a digest newer than this keyframe already arrived (reliable and unreliable can cross): put it back on top
            if (_digestLen > 0 && _digestTick > _keyframeTick)
            {
                _r.Begin(_digest, _digestBody, _digestLen - _digestBody);
                TickDigest.Apply(Match, _r);
            }
        }

        private void OnDigest(int sender, ArraySegment<byte> data)
        {
            int epoch = _r.Int();
            if (Acting) { FromAuthority(sender, epoch); return; }
            if (!FromAuthority(sender, epoch) || Match == null) return;
            int nAcks = _r.Count(Match.MaxPlayers * 2);
            int localIndex = -1;
            uint inputAck = 0, commandAck = 0;
            for (int i = 0; i < nAcks; i++)
            {
                uint ia = (uint)_r.VarU(), ca = (uint)_r.VarU();
                if (i < Match.Players.Count && Match.Players[i].Id == LocalPlayerId) { localIndex = i; inputAck = ia; commandAck = ca; }
            }
            int body = _r.Position;
            int tick = TickDigest.PeekTick(_r);
            if (epoch == _digestEpoch && tick <= _digestTick) return;                      // late or duplicate
            if (epoch > _digestEpoch && _digestEpoch > 0)
            {
                LastRecoverySeconds = _now - _lastDigestAt;
                Migrations++;
                Note("master_recovered", $"epoch {epoch} from peer {sender}: {LastRecoverySeconds:0.00} s without a master");
                MasterMigrated?.Invoke(-1, sender);
            }
            // keep a copy to take over from
            if (_digest.Length < data.Count) _digest = new byte[data.Count * 2];
            Buffer.BlockCopy(data.Array!, data.Offset, _digest, 0, data.Count);
            _digestLen = data.Count;
            _digestBody = body - data.Offset;
            _digestTick = tick;
            _digestEpoch = epoch;
            _lastDigestAt = _now;
            LastDigestBytes = data.Count;

            _r.Begin(_digest, _digestBody, _digestLen - _digestBody);
            TickDigest.Apply(Match, _r);
            _entityPoses.Add(Match.Tick, Match.Entity.Pos, Match.Entity.Facing);
            for (int i = 0; i < Match.Players.Count && i < _playerPoses.Length; i++)
                _playerPoses[i].Add(Match.Tick, Match.Players[i].Pos, Match.Players[i].Facing);

            if (localIndex >= 0)
            {
                var me = Match.Players[localIndex];
                if (!me.Away && !_backgrounded) _reconciler.Acknowledge(inputAck, me.Pos, _inputSeq);
                // a digest acknowledgement stops the resending, but the command is kept until a keyframe holds it: a new
                // master restores from its keyframe and might not have it otherwise
                if (commandAck > _digestCommandAck) _digestCommandAck = commandAck;
                // the master thinks we are away but we are here (we stalled as master, or a blip): ask for the seat back
                if (me.Away && !_backgrounded && _now - _lastHelloAt > 1.0) SendHello();
            }
        }

        private void OnEvents(int sender, StateReader r)
        {
            int epoch = r.Int();
            if (Acting || !FromAuthority(sender, epoch) || Match == null) return;
            int tick = r.Int();
            // a new master's events are new even for a tick number the old one used (its timeline replaced the old one's);
            // within one master, each tick's batch is shown once
            if (epoch > _eventEpoch) { _eventEpoch = epoch; _lastEventTick = -1; }
            if (tick <= _lastEventTick) return;
            _lastEventTick = tick;
            for (int n = r.Count(4096); n > 0; n--)
                Match.Events.Add(new SimEvent { Tick = tick, Kind = r.StrNotNull(), Actor = r.Str(), Detail = r.Str() });
        }

        private void ClientUpdate(float dt)
        {
            // inputs at the sim rate, each packet carrying the last three (one lost packet loses nothing)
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
                _localInput.SaidName = false;
                _reconciler.Record(seq, _sent[0].Pos);
                _w.Reset();
                _w.Byte((byte)NetMsg.Input);
                int k = seq >= 3 ? 3 : (int)seq;
                _w.VarU((ulong)k);
                for (int i = 0; i < k; i++) NetCodec.Input(_w, _sentSeq[i], _sent[i], VoiceLevels.Quantise(_sent[i].VoiceLevel));
                Send(NetTarget.Master, NetChannel.Unreliable);
            }

            // the master went quiet: the next in line asks the cloud to make it master (Fusion 2.1 reassign request)
            double silent = _now - _lastDigestAt;
            // a handover the cloud started gets a few seconds; if that phone never takes over (no keyframe), ask anyway
            bool handoverUnderWay = Session.MasterPeerId != _author && Session.MasterPeerId >= 0 && _now - _masterChangedAt < Settings.StallSeconds + 1.0;
            // The cloud decides: Fusion 2.1 grants the request only once the master has been idle 2 s, so a phone whose own
            // link dropped (a tunnel) cannot steal it from a healthy master. Ask so the request lands as the threshold
            // passes (minus half a round trip), then every 0.25 s while it is still silent: recovery ~ threshold + RTT.
            double oneWay = Session.RttMs > 0 ? Session.RttMs / 2000.0 : 0.05;
            if (_keyframeLen > 0 && !handoverUnderWay && silent > Settings.StallSeconds - oneWay && _now - _lastTakeoverAsk >= 0.25)
            {
                int rank = 0;
                foreach (var p in Session.Peers)
                    if (p.Id != _author && p.Id != Session.MasterPeerId && p.Id < Session.LocalPeerId) rank++;
                if (silent > Settings.StallSeconds - oneWay + rank * 0.1)
                {
                    if (_now - _lastTakeoverAsk > 1.0) Note("master_stall", $"no digest for {silent:0.0} s; asking to take over (rank {rank})");
                    _lastTakeoverAsk = _now;
                    Session.RequestMasterTakeover();
                }
            }

            // reliable is reliable only to a master that stays: resend what is still unacknowledged (the master dedupes)
            if (_pendingCommands.Count > 0 && _now - _lastResend > 1.0) { _lastResend = _now; ResendCommands(all: false); }
        }

        private double _lastTakeoverAsk = -10;

        private void SendCommandMsg(uint seq, in MatchCommand c)
        {
            _w.Reset();
            _w.Byte((byte)NetMsg.Command);
            NetCodec.Command(_w, seq, c);
            Send(NetTarget.Master, NetChannel.Reliable);
        }

        /// <summary>A new master may never have received what we sent the old one: send what is unacknowledged again.</summary>
        private void ResendCommands(bool all)
        {
            foreach (var (seq, c) in _pendingCommands)
                if (all || seq > _digestCommandAck) SendCommandMsg(seq, c);
        }
    }
}
