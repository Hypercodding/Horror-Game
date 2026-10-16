using System;
using HollowLaws.Sim.Core;

namespace HollowLaws.Sim.World
{
    public enum LiftPhase { AtStop, Closing, Moving, Opening, Stuck }

    /// <summary>
    /// A lift car (Harrow Court's cage lift): deterministic, whole millimetres and whole ticks (20 Hz). It answers calls
    /// from the landings and from inside, nearest call first in the direction it is going; it stands at a stop with the
    /// gate open for a while, shuts the gate, travels, opens it. It can be stuck between two stops (state.tomorrow),
    /// and then it neither moves nor opens. Riders are moved with it by whoever presents it.
    /// </summary>
    public sealed class LiftCar
    {
        public MapLink Link { get; }
        /// <summary>Height of each stop above the building's base, in mm (floor * storey).</summary>
        private readonly int[] _stopMm;
        private readonly bool[] _called;
        private readonly int _speedMmPerTick, _gateTicks, _dwellTicks;
        private int _timer, _dir;

        public LiftPhase Phase { get; private set; }
        /// <summary>Car floor height above the building's base, in mm.</summary>
        public int HeightMm { get; private set; }
        /// <summary>The stop the car is at, or last left.</summary>
        public int StopIndex { get; private set; }
        /// <summary>The stop it is going to, or -1.</summary>
        public int Target { get; private set; } = -1;
        public int StopCount => _stopMm.Length;
        public bool Stuck => Phase == LiftPhase.Stuck;
        /// <summary>Is the car standing at this stop with its gate open (riders can get in or out)?</summary>
        public bool OpenAt(int stop) => Phase == LiftPhase.AtStop && StopIndex == stop;
        /// <summary>0 shut .. 1 open: the gate's state for presentation.</summary>
        public float GateOpen01 => Phase == LiftPhase.AtStop ? 1f
            : Phase == LiftPhase.Closing ? (float)_timer / Math.Max(1, _gateTicks)
            : Phase == LiftPhase.Opening ? 1f - (float)_timer / Math.Max(1, _gateTicks) : 0f;
        public float HeightM => HeightMm / 1000f;
        public bool Called(int stop) => _called[stop];

        public LiftCar(MapLink link, float storeyM)
        {
            Link = link;
            if (link.Stops.Count == 0) throw new ArgumentException(link.Id + " has no stops");
            var car = link.Def.Car ?? new Data.LiftCarDef();
            int storeyMm = (int)Math.Round(storeyM * 1000f);
            _stopMm = new int[link.Stops.Count];
            for (int i = 0; i < _stopMm.Length; i++) _stopMm[i] = link.Stops[i].Room.Floor * storeyMm;
            _called = new bool[_stopMm.Length];
            _speedMmPerTick = Math.Max(1, (int)Math.Round(car.SpeedMps * 1000f / SimTime.TicksPerSecond));
            _gateTicks = SimTime.Seconds(car.GateS);
            _dwellTicks = SimTime.Seconds(car.DwellS);
            int start = link.Stops.FindIndex(s => s.Id == car.Start);
            StopIndex = start < 0 ? 0 : start;
            HeightMm = _stopMm[StopIndex];
            Phase = LiftPhase.AtStop;
            _timer = _dwellTicks;
        }

        /// <summary>Someone pressed the button for a stop (on its landing, or inside the car). Ignored while stuck.</summary>
        public void Call(int stop)
        {
            if (Phase == LiftPhase.Stuck || stop < 0 || stop >= _called.Length) return;
            if (Phase == LiftPhase.AtStop && StopIndex == stop) { _timer = _dwellTicks; return; }   // holds the gate open
            _called[stop] = true;
        }

        /// <summary>Jams the car between two adjacent stops (halfway), gate shut, calls forgotten.</summary>
        public void JamBetween(int lowerStop)
        {
            if (lowerStop < 0 || lowerStop + 1 >= _stopMm.Length) throw new ArgumentOutOfRangeException(nameof(lowerStop));
            Array.Clear(_called, 0, _called.Length);
            StopIndex = lowerStop;
            Target = -1;
            HeightMm = (_stopMm[lowerStop] + _stopMm[lowerStop + 1]) / 2;
            Phase = LiftPhase.Stuck;
        }

        public void Tick()
        {
            switch (Phase)
            {
                case LiftPhase.Stuck:
                    return;
                case LiftPhase.AtStop:
                    _called[StopIndex] = false;
                    if (_timer > 0) _timer--;
                    if (_timer == 0 && NextTarget() >= 0) { Phase = LiftPhase.Closing; _timer = _gateTicks; }
                    return;
                case LiftPhase.Closing:
                    if (--_timer > 0) return;
                    Target = NextTarget();
                    if (Target < 0) { Phase = LiftPhase.Opening; _timer = _gateTicks; return; }
                    _dir = Math.Sign(_stopMm[Target] - HeightMm);
                    Phase = LiftPhase.Moving;
                    return;
                case LiftPhase.Moving:
                    int goal = _stopMm[Target];
                    int step = Math.Min(_speedMmPerTick, Math.Abs(goal - HeightMm));
                    HeightMm += Math.Sign(goal - HeightMm) * step;
                    if (HeightMm != goal) return;
                    StopIndex = Target;
                    Target = -1;
                    _called[StopIndex] = false;
                    Phase = LiftPhase.Opening;
                    _timer = _gateTicks;
                    return;
                case LiftPhase.Opening:
                    if (--_timer > 0) return;
                    Phase = LiftPhase.AtStop;
                    _timer = _dwellTicks;
                    return;
            }
        }

        /// <summary>The nearest called stop, preferring the way the car last went (fewest reversals); -1 if none.</summary>
        private int NextTarget()
        {
            int best = -1, bestD = int.MaxValue;
            for (int pass = 0; pass < 2 && best < 0; pass++)
                for (int i = 0; i < _called.Length; i++)
                {
                    if (!_called[i] || i == StopIndex) continue;
                    int dir = Math.Sign(_stopMm[i] - HeightMm);
                    if (pass == 0 && _dir != 0 && dir != _dir) continue;
                    int d = Math.Abs(_stopMm[i] - HeightMm);
                    if (d < bestD) { bestD = d; best = i; }
                }
            return best;
        }
    }
}
