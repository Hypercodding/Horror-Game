using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// How a teammate's body moves (presentation only: the sim decides where they go; this decides how a person gets
    /// there). Owner 2026-10-16: "the team mate movement is very odd, they don't move like humans".
    ///
    ///  * Path: the sim's positions (20 Hz, interpolated) are recorded as a trail; the body follows the trail a little
    ///    behind (AI ~0.4 s, a remote player ~0.2 s), steering at a point ahead on it (corners are rounded, never
    ///    zig-zagged) and always walking where it faces: the feet carry it forward, nothing glides sideways.
    ///  * Speed: human acceleration and braking (no instant starts and stops); an arrival is braked to a halt on the
    ///    spot the sim stopped at; a walking stop plays the captured stop (WalkStop) and the body travels exactly as its
    ///    feet do.
    ///  * Gait: the Move blend tree holds the captured careful walk, walk, jog and run at the speeds they were measured at
    ///    on this body (WardenGait); the tree is fed the real ground speed, and below / above the slowest / fastest clip
    ///    the clip is played slower / faster, so the feet never slide.
    ///  * Turning: a large turn from standing plays a captured turn on the spot (70 or 180 degrees, the body following
    ///    the clip's own rotation and steps), then walks off; while walking they turn at a human rate and lean in.
    ///  * Doorways (AI): they slow and look into a room before they go in; standing, they look about, at you now and
    ///    then, idle in their own way (three captured idles, changing every few seconds, each Warden on their own clock).
    ///  * Head and trunk turn toward what they look at (saccade-like timing: a quick head turn, the trunk following);
    ///    a remote player's head shows where they actually look.
    ///  * Feet on steps (Mid/High): each foot is put on the floor under it with a two-bone leg IK, the pelvis lowered
    ///    for the lower foot. Low: no IK, head and neck only.
    /// Zero managed allocations per frame (fixed ring buffer, cached hashes, no LINQ).
    /// </summary>
    public sealed class TeammateLocomotion
    {
        private enum S { Idle, Move, Stop, Turn }

        // ---------------------------------------------------------------- animator
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int PlayRateId = Animator.StringToHash("PlayRate");
        private static readonly int IdleH = Animator.StringToHash("Idle");
        private static readonly int Idle2H = Animator.StringToHash("Idle2");
        private static readonly int LookH = Animator.StringToHash("LookAround");
        private static readonly int MoveH = Animator.StringToHash("Move");
        private static readonly int CrouchIdleH = Animator.StringToHash("CrouchIdle");
        private static readonly int CrouchMoveH = Animator.StringToHash("CrouchMove");
        private static readonly int StopH = Animator.StringToHash("WalkStop");
        private static readonly int TurnLH = Animator.StringToHash("TurnL");
        private static readonly int TurnRH = Animator.StringToHash("TurnR");
        private static readonly int Turn180LH = Animator.StringToHash("Turn180L");
        private static readonly int Turn180RH = Animator.StringToHash("Turn180R");

        private readonly Animator _anim;
        private readonly WardenGait _gait;
        private readonly bool _human;
        private readonly float _scale;
        private readonly bool _hasStates;
        private int _animState = -1;

        // ---------------------------------------------------------------- personal style (seeded per Warden)
        private uint _rng;
        private readonly float _lagT, _accel, _turnTime, _paceWobble, _lean0, _gazeRate;

        // ---------------------------------------------------------------- the trail
        private const int N = 64;
        private readonly Vector3[] _pts = new Vector3[N];
        private readonly int[] _rooms = new int[N];
        private int _first, _count, _seg;
        private bool _started;

        // ---------------------------------------------------------------- body state
        public Vector3 Pos;
        public float Yaw;
        public float Speed;
        private S _s = S.Idle;
        private float _still;
        private float _yawVel, _simV, _lean, _t, _stateT, _rate = 1f, _distScale = 1f, _turnScale = 1f, _wobbleT;
        private Vector3 _startPos, _prevTarget, _prevPos;
        private float _startYaw;
        private WardenGait.OneShot _shot;
        private int _shotState;
        private float _idleFor, _idleSwitch, _facingOff, _pauseLeft, _pauseCooldown;
        private int _pausedForRoom = -1;
        private bool _crouch, _sprint;

        // gaze
        private float _gazeYaw, _gazePitch, _gazeYawV, _gazePitchV, _gazeT, _wantYaw, _wantPitch;
        private Vector3 _peekAt;
        private bool _peek;

        // bones
        private readonly Transform _hips, _spine, _chest, _neck, _head;
        private readonly Transform[] _thigh = new Transform[2], _shin = new Transform[2], _foot = new Transform[2];
        private float _pelvisDrop;
        private readonly float[] _footOff = new float[2];

        /// <summary>Sideways glide (m) and distance walked (m) since start, for the slide metric (TeammateView.SlideRatio).</summary>
        public float SlideAcc, MoveAcc;

        public bool Crouching => _crouch;

        /// <summary>A story person in conversation (PersonView): stand facing where facingYaw says and look there, as a
        /// person does, instead of an AI teammate's looking about.</summary>
        public bool Attend;

        /// <summary>A held standing clip instead of the idle variety (PersonView: Talk, Sit); 0 = none. A state hash.</summary>
        public int IdleOverride;

        /// <summary>For capture tools and logs (allocates).</summary>
        public string Describe() => $"{_s} v {Speed:0.00} simV {_simV:0.00} trail {_count} anim {_animState} gaze {_gazeYaw:0}/{_gazePitch:0}";

        public TeammateLocomotion(Transform visual, Animator anim, WardenGait gait, bool human, float scale, int seed)
        {
            _anim = anim;
            _gait = gait;
            _human = human;
            _scale = Mathf.Max(0.5f, scale);
            _rng = (uint)(seed * 2654435761u) | 1u;
            _lagT = human ? 0.2f : 0.36f + 0.1f * R();
            _accel = 1.25f + 0.35f * R();
            _turnTime = 0.17f + 0.08f * R();
            _paceWobble = 0.03f + 0.03f * R();
            _lean0 = -1.5f + 3f * R();
            _gazeRate = 0.8f + 0.5f * R();
            _idleSwitch = 5f + 6f * R();
            _wobbleT = 10f * R();
            _hasStates = anim != null && anim.runtimeAnimatorController != null && anim.HasState(0, MoveH) && gait != null;
            _hips = Find(visual, "hips"); _spine = Find(visual, "spine"); _chest = Find(visual, "chest");
            _neck = Find(visual, "neck"); _head = Find(visual, "head");
            for (int k = 0; k < 2; k++)
            {
                string s = k == 0 ? ".L" : ".R";
                _thigh[k] = Find(visual, "thigh" + s); _shin[k] = Find(visual, "shin" + s); _foot[k] = Find(visual, "foot" + s);
            }
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>0..1 from the Warden's own presentation generator (never the sim's).</summary>
        private float R()
        {
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / 16777216f;
        }

        // ---------------------------------------------------------------- the trail
        private Vector3 P(int k) => _pts[(_first + k) % N];
        private int RoomOfPt(int k) => _rooms[(_first + k) % N];

        private void Push(Vector3 p, int room)
        {
            if (_count == N) { _first = (_first + 1) % N; _count--; _seg = Mathf.Max(0, _seg - 1); }
            int i = (_first + _count) % N;
            _pts[i] = p; _rooms[i] = room;
            _count++;
        }

        private void Reset(Vector3 at, float yaw, int room)
        {
            _first = 0; _count = 0; _seg = 0;
            Push(at, room);
            Pos = _prevPos = at; Yaw = yaw; Speed = 0f; _yawVel = 0f;
            _prevTarget = at;
            _s = S.Idle;
            _animState = -1;
        }

        /// <summary>Snap to where they are (a fall, a get-up, a floor change the trail cannot show).</summary>
        public void Teleport(Vector3 at, float yaw, int room) => Reset(at, yaw, room);

        // ---------------------------------------------------------------- per frame
        /// <param name="target">Where the sim has them now (interpolated), in Unity space.</param>
        /// <param name="facingYaw">Their facing (a remote player: where they look).</param>
        /// <param name="room">The sim room index at target (-1 unknown).</param>
        /// <param name="lookAt">A point worth a glance (the local player), or null.</param>
        public void Step(Vector3 target, float facingYaw, int room, bool crouch, bool sprint, Vector3? lookAt, float dt)
        {
            if (dt <= 0f) return;
            if (!_started) { _started = true; Reset(target, facingYaw, room); }
            _crouch = crouch; _sprint = sprint;
            var flat = new Vector3(target.x - Pos.x, 0f, target.z - Pos.z);
            if (flat.sqrMagnitude > 36f || Mathf.Abs(target.y - Pos.y) > 2.5f) { Reset(target, facingYaw, room); return; }

            // sim speed (smoothed): are they going somewhere?
            float inst = new Vector2(target.x - _prevTarget.x, target.z - _prevTarget.z).magnitude / dt;
            _prevTarget = target;
            _simV = Mathf.Lerp(_simV, Mathf.Min(inst, 6f), 1f - Mathf.Exp(-dt / 0.22f));
            _still = inst < 0.05f ? _still + dt : 0f;                      // the sim has them standing (not just slowing)

            var last = P(_count - 1);
            if (new Vector2(target.x - last.x, target.z - last.z).sqrMagnitude > 0.0144f || Mathf.Abs(target.y - last.y) > 0.25f) Push(target, room);

            // where the body is on the trail, how much is left, and a point ahead to steer for
            Vector3 onTrail = Pos;
            float remaining;
            int segBest = _seg;
            if (_count >= 2)
            {
                float bestD = float.MaxValue, bestU = 0f;
                int end = Mathf.Min(_count - 2, _seg + 8);
                for (int k = _seg; k <= end; k++)
                {
                    Vector3 a = P(k), b = P(k + 1);
                    var ab = new Vector2(b.x - a.x, b.z - a.z);
                    float len2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
                    float u = Mathf.Clamp01(((Pos.x - a.x) * ab.x + (Pos.z - a.z) * ab.y) / len2);
                    var q = Vector3.LerpUnclamped(a, b, u);
                    float d = (q.x - Pos.x) * (q.x - Pos.x) + (q.z - Pos.z) * (q.z - Pos.z);
                    if (d < bestD - 1e-5f || (d <= bestD + 1e-5f && k > segBest)) { bestD = d; segBest = k; bestU = u; onTrail = q; }
                }
                _seg = segBest;
                remaining = Flat(onTrail, P(_seg + 1));
                for (int k = _seg + 1; k < _count - 1; k++) remaining += Flat(P(k), P(k + 1));
            }
            else remaining = 0f;
            remaining += Flat(P(_count - 1), target);
            float look = 0.55f + 0.3f * Speed;
            var ahead = Ahead(onTrail, look, target);
            var toAhead = new Vector3(ahead.x - Pos.x, 0f, ahead.z - Pos.z);
            float wantYaw = toAhead.sqrMagnitude > 0.0025f ? Mathf.Atan2(toAhead.x, toAhead.z) * Mathf.Rad2Deg : Yaw;
            bool going = _simV > 0.15f || remaining > 0.4f;

            _stateT += dt;
            switch (_s)
            {
                case S.Idle:
                    Speed = 0f;
                    if (going)
                    {
                        float err = Mathf.DeltaAngle(Yaw, wantYaw);
                        if (Mathf.Abs(err) > 60f && !_crouch && remaining > 0.25f && StartTurn(err)) break;
                        _s = S.Move; _stateT = 0f;
                        break;
                    }
                    if (_human || Attend)
                    {
                        // a person standing and looking about turns their feet when the look goes far round
                        float off = Mathf.DeltaAngle(Yaw, facingYaw);
                        _facingOff = Mathf.Abs(off) > 75f ? _facingOff + dt : 0f;
                        if (_facingOff > 0.3f && !_crouch && StartTurn(off)) { _facingOff = 0f; break; }
                        if (_crouch && Mathf.Abs(off) > 45f) Yaw = Mathf.MoveTowardsAngle(Yaw, facingYaw, 90f * dt);
                    }
                    break;
                case S.Move:
                    {
                        // a sharp about-turn from a slow walk: they stop and turn on the spot, they do not moonwalk round
                        float errM = Mathf.DeltaAngle(Yaw, wantYaw);
                        if (Mathf.Abs(errM) > 95f && Speed < 0.6f && !_crouch && remaining > 0.4f && StartTurn(errM)) break;
                    }
                    Move(remaining, wantYaw, dt);
                    if (!going && Speed < 0.1f) { _s = S.Idle; _stateT = 0f; Speed = 0f; }
                    break;
                case S.Stop:
                case S.Turn:
                    PlayShot(dt);
                    if (_s == S.Stop && _simV > 0.35f && remaining > 0.8f) { _s = S.Move; _stateT = 0f; }   // off again
                    else if (_t >= _shot.seconds - 0.18f)
                    {
                        _s = going ? S.Move : S.Idle; _stateT = 0f;
                        if (_s == S.Idle) Speed = 0f;
                    }
                    break;
            }

            // height: the trail's (stairs, steps), smoothed a little
            float wantY = _count >= 2 ? onTrail.y : target.y;
            if (_s == S.Idle && remaining < 0.3f) wantY = target.y;
            Pos.y = Mathf.Lerp(Pos.y, wantY, 1f - Mathf.Exp(-dt / 0.07f));

            // safety: never far off the trail (a door shut in their face, a shove): eased back toward it
            float off2 = (onTrail.x - Pos.x) * (onTrail.x - Pos.x) + (onTrail.z - Pos.z) * (onTrail.z - Pos.z);
            if (off2 > 0.36f) { var pull = Vector3.MoveTowards(new Vector3(Pos.x, 0f, Pos.z), new Vector3(onTrail.x, 0f, onTrail.z), 1.2f * dt); Pos.x = pull.x; Pos.z = pull.z; }

            // the slide metric: sideways travel against the facing, while walking
            var dp = new Vector3(Pos.x - _prevPos.x, 0f, Pos.z - _prevPos.z);
            if ((_s == S.Move || _s == S.Stop) && dp.magnitude > 0.25f * dt)
            {
                float yr = Yaw * Mathf.Deg2Rad;
                SlideAcc += Mathf.Abs(dp.x * Mathf.Cos(yr) - dp.z * Mathf.Sin(yr));
                MoveAcc += dp.magnitude;
            }
            _prevPos = Pos;

            Gaze(remaining, ahead, target, facingYaw, lookAt, room, dt);
            Animate(dt);
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(b.x - a.x, b.z - a.z).magnitude;

        /// <summary>The point `dist` metres ahead of `from` along the trail (then the sim's latest position).</summary>
        private Vector3 Ahead(Vector3 from, float dist, Vector3 target)
        {
            var cur = from;
            for (int k = _seg + 1; k < _count; k++)
            {
                var nxt = P(k);
                float d = Flat(cur, nxt);
                if (d >= dist) return Vector3.Lerp(cur, nxt, dist / Mathf.Max(d, 1e-5f));
                dist -= d; cur = nxt;
            }
            float dt = Flat(cur, target);
            return dt > 1e-4f ? Vector3.Lerp(cur, target, Mathf.Min(1f, dist / dt)) : target;
        }

        // ---------------------------------------------------------------- walking
        private void Move(float remaining, float wantYaw, float dt)
        {
            float simV = _simV;
            float vDes;
            bool stopped = _still > 0.08f;
            if (!stopped && simV > 0.12f)
            {
                // keep a natural distance behind the sim: close up when behind, ease off when too close
                float lag = simV * _lagT + 0.1f;
                vDes = simV + (remaining - lag) * 1.1f;
                // catching up stays within their gait (a walker walks a little briskly, never breaks into a jog)
                vDes = Mathf.Clamp(vDes, 0f, simV * (_sprint ? 1.12f : 1.22f) + 0.08f);
                // a person's pace is never metronomic: a slow few-percent drift
                _wobbleT += dt * 0.35f;
                vDes *= 1f + _paceWobble * (Mathf.PerlinNoise(_wobbleT, 0.37f) * 2f - 1f);
            }
            else vDes = Mathf.Sqrt(2f * 2.2f * Mathf.Max(0f, remaining - 0.05f)) * 0.95f;   // arriving: brake onto the spot

            // a doorway into another room (AI, walking): slow, look in, go on
            if (_pauseLeft > 0f) { _pauseLeft -= dt; vDes = Mathf.Min(vDes, 0.3f); }

            // turn toward the way on, at a person's rate; a big turn slows them first
            float err = Mathf.DeltaAngle(Yaw, wantYaw);
            float maxRate = (_sprint ? 330f : 230f) + 40f * Speed;
            Yaw = Mathf.SmoothDampAngle(Yaw, wantYaw, ref _yawVel, _turnTime, maxRate, dt);
            float align = Mathf.Clamp01((Mathf.Cos(err * Mathf.Deg2Rad) - 0.25f) / 0.75f);
            vDes *= align;

            float up = _sprint ? _accel + 1.8f : _accel;
            Speed = vDes > Speed ? Mathf.MoveTowards(Speed, vDes, up * dt) : Mathf.MoveTowards(Speed, vDes, 2.8f * dt);

            // a walking stop: the captured stop carries them onto the spot (the feet plant, the weight settles)
            if (stopped && !_crouch && _gait != null && _gait.walkStop.profile.Length > 1 && Speed > 0.45f && Speed < 1.9f)
            {
                float d = _gait.walkStop.End.y * _scale;
                float want = d * Mathf.Clamp(Speed / 0.95f, 0.75f, 1.25f);
                if (remaining <= want && remaining > 0.3f && Mathf.Abs(err) < 25f)
                {
                    StartShot(_gait.walkStop, StopH, S.Stop, remaining / Mathf.Max(0.05f, d), 1f);
                    return;
                }
            }
            float yr = Yaw * Mathf.Deg2Rad;
            Pos.x += Mathf.Sin(yr) * Speed * dt;
            Pos.z += Mathf.Cos(yr) * Speed * dt;
            // lean into the turn (the trunk only; Late applies it)
            float leanWant = Mathf.Clamp(-_yawVel * Speed * 0.012f, -7f, 7f);
            _lean = Mathf.Lerp(_lean, leanWant, 1f - Mathf.Exp(-dt / 0.2f));
        }

        private bool StartTurn(float err)
        {
            if (_gait == null) return false;
            float a = Mathf.Abs(err);
            WardenGait.OneShot shot;
            int h;
            if (a >= 135f) { shot = err > 0 ? _gait.turn180Right : _gait.turn180Left; h = err > 0 ? Turn180RH : Turn180LH; }
            else { shot = err > 0 ? _gait.turnRight : _gait.turnLeft; h = err > 0 ? TurnRH : TurnLH; }
            if (shot == null || shot.profile.Length < 2 || Mathf.Abs(shot.End.z) < 10f) return false;
            float ts = Mathf.Clamp(err / shot.End.z, 0.6f, 1.45f);                 // the clip's turn, stretched to the need
            StartShot(shot, h, S.Turn, 1f, ts, _human ? 1.35f : 1f);
            return true;
        }

        private void StartShot(WardenGait.OneShot shot, int state, S s, float distScale, float turnScale, float rate = 1f)
        {
            _shot = shot; _shotState = state; _s = s; _stateT = 0f; _t = 0f;
            _startPos = Pos; _startYaw = Yaw;
            _distScale = Mathf.Clamp(distScale, 0.4f, 1.6f) * _scale;
            _turnScale = turnScale;
            _rate = rate;
            _lean = 0f;
            Crossfade(state, s == S.Stop ? 0.22f : 0.25f, true);
        }

        private void PlayShot(float dt)
        {
            float t0 = _t;
            _t += dt * _rate;
            var p = _shot.At(_t);
            var p0 = _shot.At(t0);
            float yr = _startYaw * Mathf.Deg2Rad;
            var right = new Vector3(Mathf.Cos(yr), 0f, -Mathf.Sin(yr));
            var fwd = new Vector3(Mathf.Sin(yr), 0f, Mathf.Cos(yr));
            var at = _startPos + (right * p.x + fwd * p.y) * _distScale;
            Pos.x = at.x; Pos.z = at.z;
            Yaw = _startYaw + p.z * _turnScale;
            Speed = new Vector2(p.x - p0.x, p.y - p0.y).magnitude * _distScale / Mathf.Max(dt, 1e-4f);
        }

        // ---------------------------------------------------------------- where they look
        private void Gaze(float remaining, Vector3 ahead, Vector3 target, float facingYaw, Vector3? lookAt, int room, float dt)
        {
            _gazeT -= dt * _gazeRate;
            if (_human || Attend)
            {
                // a person's head shows where they look (their facing), within what a neck allows
                _wantYaw = Mathf.Clamp(Mathf.DeltaAngle(Yaw, facingYaw), -80f, 80f);
                _wantPitch = 0f;
            }
            else
            {
                // AI: into a room before going in; else ahead with glances when walking; about, and at you, when standing
                int nextRoom = -1;
                float toDoor = 0f;
                Vector3 doorAt = Pos;
                int cur = _count > 0 ? RoomOfPt(Mathf.Min(_seg, _count - 1)) : -1;
                if (_s == S.Move && !_sprint && !_crouch && cur >= 0)
                {
                    float acc = 0f;
                    var prev = Pos;
                    for (int k = _seg + 1; k < _count && acc < 2.2f; k++)
                    {
                        var q = P(k);
                        acc += Flat(prev, q);
                        if (RoomOfPt(k) >= 0 && RoomOfPt(k) != cur) { nextRoom = RoomOfPt(k); toDoor = acc; doorAt = q; break; }
                        prev = q;
                    }
                }
                _pauseCooldown -= dt;
                if (nextRoom >= 0 && nextRoom != _pausedForRoom && toDoor < 1.0f && _pauseCooldown <= 0f && R() < 0.75f * Mathf.Min(1f, dt * 60f))
                {
                    _pausedForRoom = nextRoom;
                    _pauseLeft = 0.35f + 0.5f * R();
                    _pauseCooldown = 4f;
                    var into = new Vector3(doorAt.x - Pos.x, 0f, doorAt.z - Pos.z).normalized;
                    _peekAt = doorAt + into * 2.5f + Quaternion.Euler(0f, (R() - 0.5f) * 70f, 0f) * into * 1.5f;
                    _peek = true;
                    _gazeT = 1.1f;
                }
                if (nextRoom < 0 && _pauseLeft <= 0f) _pausedForRoom = -1;
                if (_peek && _gazeT > 0f)
                {
                    var d = _peekAt - Pos;
                    _wantYaw = Mathf.Clamp(Mathf.DeltaAngle(Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), -75f, 75f);
                    _wantPitch = -3f;
                }
                else if (_gazeT <= 0f)
                {
                    _peek = false;
                    if (_s == S.Move || _s == S.Stop)
                    {
                        // mostly the way ahead, now and then a glance to a side or down at the floor
                        float r = R();
                        if (r < 0.6f) { _wantYaw = (R() - 0.5f) * 14f; _wantPitch = 4f + 6f * R(); _gazeT = 1.2f + 1.8f * R(); }
                        else if (r < 0.9f) { _wantYaw = (R() < 0.5f ? -1f : 1f) * (25f + 30f * R()); _wantPitch = (R() - 0.5f) * 10f; _gazeT = 0.5f + 0.7f * R(); }
                        else { _wantYaw = (R() - 0.5f) * 20f; _wantPitch = 18f + 8f * R(); _gazeT = 0.5f + 0.4f * R(); }
                    }
                    else
                    {
                        float r = R();
                        if (lookAt.HasValue && r < 0.35f)
                        {
                            var d = lookAt.Value - Pos;
                            float yaw = Mathf.DeltaAngle(Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                            if (Mathf.Abs(yaw) < 100f && d.sqrMagnitude < 64f)
                            {
                                _wantYaw = Mathf.Clamp(yaw, -75f, 75f);
                                _wantPitch = -Mathf.Atan2(d.y - 0.4f, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                                _gazeT = 1.0f + 1.5f * R();
                                goto picked;
                            }
                        }
                        _wantYaw = (R() - 0.5f) * 120f;
                        _wantPitch = (R() - 0.3f) * 18f;
                        _gazeT = 1.2f + 2.6f * R();
                    picked:;
                    }
                }
            }
            // the head gets there fast (a saccade-led turn), then rests
            _gazeYaw = Mathf.SmoothDamp(_gazeYaw, _wantYaw, ref _gazeYawV, 0.16f, 600f, dt);
            _gazePitch = Mathf.SmoothDamp(_gazePitch, Mathf.Clamp(_wantPitch, -25f, 30f), ref _gazePitchV, 0.2f, 300f, dt);
        }

        // ---------------------------------------------------------------- the animator
        private void Crossfade(int state, float fade, bool restart = false)
        {
            if (!_hasStates) return;
            if (state == _animState && !restart) return;
            _anim.CrossFadeInFixedTime(state, fade, 0, 0f);
            _animState = state;
        }

        private void Animate(float dt)
        {
            if (!_hasStates) return;
            switch (_s)
            {
                case S.Idle:
                    if (_crouch) { Crossfade(CrouchIdleH, 0.3f); break; }
                    if (IdleOverride != 0) { Crossfade(IdleOverride, 0.45f); break; }
                    _idleFor += dt;
                    if (_animState != IdleH && _animState != Idle2H && _animState != LookH) { _idleFor = 0f; Crossfade(PickIdle(), 0.32f); }
                    else if (_idleFor > _idleSwitch) { _idleFor = 0f; _idleSwitch = 5f + 7f * R(); Crossfade(PickIdle(), 0.6f); }
                    break;
                case S.Move:
                    {
                        bool c = _crouch;
                        Crossfade(c ? CrouchMoveH : MoveH, _animState == StopH || _animState == TurnLH || _animState == TurnRH ? 0.3f : 0.25f);
                        var speeds = c ? _gait.crouchSpeeds : _gait.moveSpeeds;
                        var th = c ? _gait.crouchThresholds : _gait.moveThresholds;
                        float v = Speed / _scale;
                        float param, rate;
                        int n = speeds.Length;
                        if (v <= speeds[0]) { param = th[0]; rate = Mathf.Max(0.3f, v / speeds[0]); }
                        else if (v >= speeds[n - 1]) { param = th[n - 1]; rate = Mathf.Min(1.6f, v / speeds[n - 1]); }
                        else
                        {
                            int k = 0;
                            while (k < n - 2 && v > speeds[k + 1]) k++;
                            float u = (v - speeds[k]) / Mathf.Max(1e-4f, speeds[k + 1] - speeds[k]);
                            param = Mathf.Lerp(th[k], th[k + 1], u);
                            rate = 1f;
                        }
                        _anim.SetFloat(SpeedId, param);
                        _anim.SetFloat(PlayRateId, rate);
                    }
                    break;
                case S.Stop:
                case S.Turn:
                    _anim.SetFloat(PlayRateId, _rate);
                    break;
            }
        }

        private int PickIdle()
        {
            float r = R();
            return _human ? (r < 0.65f ? IdleH : Idle2H) : (r < 0.45f ? IdleH : r < 0.75f ? Idle2H : LookH);
        }

        /// <summary>The state machine lost the animator (downed, reviving): pick up from scratch afterwards.</summary>
        public void Interrupted(Vector3 at, float yaw)
        {
            _animState = -1;
            _s = S.Idle;
            Speed = 0f;
            Pos = _prevPos = at;
            Yaw = yaw;
            _first = 0; _count = 0; _seg = 0;
            Push(at, -1);
        }

        // ---------------------------------------------------------------- after the animator: head, lean, feet
        /// <summary>Additive pose on top of the clip (call in LateUpdate after the body is placed). tier: 0 Low .. 3.</summary>
        public void Late(int tier, Transform body)
        {
            if (_head == null) return;
            float lookW = _animState == LookH ? 0.35f : 1f;              // that clip already looks about
            float yaw = _gazeYaw * lookW, pitch = _gazePitch * lookW;
            var up = body.up;
            var right = body.right;
            var fwd = body.forward;
            if (tier >= 1 && _spine != null && _chest != null)
            {
                Rot(_spine, up, right, yaw * 0.1f, pitch * 0.05f + _lean0 * 0.5f);
                Rot(_chest, up, right, yaw * 0.22f, pitch * 0.12f + _lean0 * 0.5f);
                if (Mathf.Abs(_lean) > 0.05f) _spine.rotation = Quaternion.AngleAxis(_lean, fwd) * _spine.rotation;
                if (_neck != null) Rot(_neck, up, right, yaw * 0.28f, pitch * 0.33f);
                Rot(_head, up, right, yaw * 0.4f, pitch * 0.5f);
                if (tier >= 1) Feet(body);
            }
            else
            {
                if (_neck != null) Rot(_neck, up, right, yaw * 0.4f, pitch * 0.4f);
                Rot(_head, up, right, yaw * 0.6f, pitch * 0.6f);
            }
        }

        private static void Rot(Transform b, Vector3 up, Vector3 right, float yaw, float pitch)
        {
            b.rotation = Quaternion.AngleAxis(yaw, up) * Quaternion.AngleAxis(pitch, right) * b.rotation;
        }

        /// <summary>Each foot onto the floor under it (steps, slopes): the pelvis drops for the lower foot, the higher one
        /// bends its knee (two-bone IK, the knee kept in its plane). Flat floor: nothing to do.</summary>
        private void Feet(Transform body)
        {
            if (_hips == null || _foot[0] == null || _foot[1] == null) return;
            float baseY = body.position.y;
            float lo = 0f, hi = 0f;
            for (int k = 0; k < 2; k++)
            {
                var f = _foot[k].position;
                float off = 0f;
                if (Physics.Raycast(new Vector3(f.x, baseY + 0.55f, f.z), Vector3.down, out var hit, 1.1f, ~0, QueryTriggerInteraction.Ignore)
                    && !(hit.collider is CharacterController))
                    off = Mathf.Clamp(hit.point.y - baseY, -0.35f, 0.4f);
                _footOff[k] = Mathf.Lerp(_footOff[k], off, 0.5f);
                lo = Mathf.Min(lo, _footOff[k]); hi = Mathf.Max(hi, _footOff[k]);
            }
            if (hi - lo < 0.015f && Mathf.Abs(lo) < 0.015f && Mathf.Abs(_pelvisDrop) < 0.005f) return;   // level floor
            _pelvisDrop = Mathf.Lerp(_pelvisDrop, lo, 0.4f);
            _hips.position += Vector3.up * _pelvisDrop;
            for (int k = 0; k < 2; k++)
            {
                float lift = _footOff[k] - _pelvisDrop;
                if (Mathf.Abs(lift) < 0.005f || _thigh[k] == null || _shin[k] == null) continue;
                // ankle target: where the clip puts it, raised by the step under it (a planted foot stands on the tread)
                TwoBone(_thigh[k], _shin[k], _foot[k], _foot[k].position + Vector3.up * lift);
            }
        }

        private static void TwoBone(Transform a, Transform b, Transform c, Vector3 target)
        {
            Vector3 pa = a.position, pb = b.position, pc = c.position;
            var footRot = c.rotation;
            float l1 = (pb - pa).magnitude, l2 = (pc - pb).magnitude;
            var at = target - pa;
            float d = Mathf.Clamp(at.magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            // the knee bends in its current plane
            var n = Vector3.Cross(pb - pa, pc - pa);
            if (n.sqrMagnitude < 1e-8f) return;
            n.Normalize();
            float cosA = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            float ang = Mathf.Acos(cosA) * Mathf.Rad2Deg;
            var dir = at.normalized;
            var k1 = pa + Quaternion.AngleAxis(ang, n) * dir * l1;
            var k2 = pa + Quaternion.AngleAxis(-ang, n) * dir * l1;
            var knee = (k1 - pb).sqrMagnitude < (k2 - pb).sqrMagnitude ? k1 : k2;
            a.rotation = Quaternion.FromToRotation(pb - pa, knee - pa) * a.rotation;
            pb = b.position; pc = c.position;
            b.rotation = Quaternion.FromToRotation(pc - pb, pa + dir * d - pb) * b.rotation;
            c.rotation = footRot;                                        // the foot keeps its own angle
        }
    }
}
