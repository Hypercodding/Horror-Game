#nullable enable
using System;
using HollowLaws.Sim.Core;

namespace HollowLaws.Net
{
    /// <summary>
    /// Client-side prediction of the local Warden: the phone moves its own character at once and remembers where it was
    /// at each input. When the master acknowledges input <c>seq</c> with an authoritative position that differs (speed
    /// clamp, a stagger, hiding, being downed, waking at the entry), the difference becomes a correction the presentation
    /// applies, and the remembered later positions are shifted by it so it is applied once. Never predicts the entity.
    /// </summary>
    public sealed class Reconciler
    {
        public const int Size = 64;
        /// <summary>Errors below this are left alone: the phone's own movement wins (digests carry centimetres).</summary>
        public float Threshold = 0.5f;
        /// <summary>
        /// An error must persist over this many acknowledgements (~150 ms) before it is corrected: a lagging or
        /// out-of-order digest never yanks the player; the master refusing a move (a stagger, hiding, a wake-up) does.
        /// </summary>
        public int Persist = 3;
        private int _streak;
        private Vec2 _lastError;

        private readonly uint[] _seq = new uint[Size];
        private readonly Vec2[] _pos = new Vec2[Size];
        private Vec2 _pending;
        private bool _hasPending;
        public int Corrections { get; private set; }

        public void Record(uint seq, Vec2 pos)
        {
            _seq[seq % Size] = seq;
            _pos[seq % Size] = pos;
        }

        /// <summary>The master applied input <paramref name="ackSeq"/> and put us at <paramref name="authoritative"/>.</summary>
        public void Acknowledge(uint ackSeq, Vec2 authoritative, uint latestSeq)
        {
            if (ackSeq == 0 || _seq[ackSeq % Size] != ackSeq) return;
            var predicted = _pos[ackSeq % Size];
            float dx = authoritative.X - predicted.X, dy = authoritative.Y - predicted.Y;
            bool floor = authoritative.Floor != predicted.Floor;
            if (!floor && dx * dx + dy * dy < Threshold * Threshold) { _streak = 0; return; }
            // the same error again (within 0.5 m)? only then is it the master's decision rather than noise
            bool same = _streak > 0 && Math.Abs(dx - _lastError.X) < 0.5f && Math.Abs(dy - _lastError.Y) < 0.5f && authoritative.Floor == _lastError.Floor;
            _streak = same ? _streak + 1 : 1;
            _lastError = new Vec2(dx, dy, authoritative.Floor);
            if (_streak < Persist) return;
            _streak = 0;
            var delta = new Vec2(dx, dy, authoritative.Floor);
            _pending = _hasPending ? new Vec2(_pending.X + dx, _pending.Y + dy, authoritative.Floor) : delta;
            _hasPending = true;
            Corrections++;
            // inputs after the acknowledged one were built on the wrong base: shift them so this error is applied once
            for (uint s = ackSeq; s <= latestSeq && latestSeq - s < Size; s++)
                if (_seq[s % Size] == s) _pos[s % Size] = new Vec2(_pos[s % Size].X + dx, _pos[s % Size].Y + dy, authoritative.Floor);
        }

        /// <summary>A correction to move the local character by (X, Y; Floor = the authoritative floor), once.</summary>
        public bool Take(out Vec2 delta)
        {
            delta = _pending;
            if (!_hasPending) return false;
            _hasPending = false;
            return true;
        }

        public void Clear()
        {
            Array.Clear(_seq, 0, Size);
            _hasPending = false;
            _streak = 0;
        }
    }

    /// <summary>
    /// Snapshot interpolation for things this phone does not own (the entity, other Wardens): poses by tick, sampled a
    /// little in the past (<see cref="DelayTicks"/>, ~100 ms) so there is always a pose on each side.
    /// </summary>
    public sealed class PoseBuffer
    {
        public const int Size = 32;
        public float DelayTicks = 2f;
        private readonly int[] _tick = new int[Size];
        private readonly Vec2[] _pos = new Vec2[Size];
        private readonly float[] _facing = new float[Size];
        private int _count, _head;
        private double _renderTick = -1;

        public int LatestTick => _count == 0 ? -1 : _tick[(_head + Size - 1) % Size];

        public void Add(int tick, Vec2 pos, float facing)
        {
            if (_count > 0 && tick <= LatestTick) return;
            _tick[_head] = tick; _pos[_head] = pos; _facing[_head] = facing;
            _head = (_head + 1) % Size;
            if (_count < Size) _count++;
        }

        /// <summary>Advance the render clock by real seconds (once per frame).</summary>
        public void Advance(float dtSeconds)
        {
            if (_count == 0) return;
            double latest = LatestTick, target = latest - DelayTicks;
            _renderTick = _renderTick < 0 ? target : _renderTick + dtSeconds * SimTime.TicksPerSecond;
            // stay near the target delay: drift back gently, snap if far off (a hitch or a new master)
            if (Math.Abs(_renderTick - target) > 6) _renderTick = target;
            else _renderTick += (target - _renderTick) * 0.1;
            if (_renderTick > latest) _renderTick = latest;
        }

        /// <summary>The pose at the render clock. False until a pose exists.</summary>
        public bool Sample(out Vec2 pos, out float facing)
        {
            pos = default; facing = 0f;
            if (_count == 0 || _renderTick < 0) return false;
            for (int k = _count - 1; k >= 0; k--)
            {
                int i = (_head + Size - _count + k) % Size;
                if (_tick[i] > _renderTick) continue;
                int j = (i + 1) % Size;
                if (k == _count - 1 || _pos[i].Floor != _pos[j].Floor) { pos = _pos[i]; facing = _facing[i]; return true; }
                float t = (float)((_renderTick - _tick[i]) / Math.Max(1, _tick[j] - _tick[i]));
                pos = new Vec2(_pos[i].X + (_pos[j].X - _pos[i].X) * t, _pos[i].Y + (_pos[j].Y - _pos[i].Y) * t, _pos[i].Floor);
                float d = (float)Math.IEEERemainder(_facing[j] - _facing[i], 2 * Math.PI);
                facing = _facing[i] + d * t;
                return true;
            }
            int oldest = (_head + Size - _count) % Size;
            pos = _pos[oldest]; facing = _facing[oldest];
            return true;
        }

        public void Clear() { _count = 0; _head = 0; _renderTick = -1; }
    }
}
