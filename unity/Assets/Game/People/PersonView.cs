using HollowLaws.Game.Presentation;
using UnityEngine;

namespace HollowLaws.Game.People
{
    /// <summary>The faces a person can make in dialogue (blend shapes Worried / Afraid; Neutral is the rest face).</summary>
    public enum PersonFace { Neutral, Worried, Afraid }

    /// <summary>
    /// One story person of Tomorrow's Files, presented (blender/scripts/people -> PeopleSetup prefab). Presentation only:
    /// the sim's person agent says where they are and which way they face; this makes a person of it.
    ///
    ///  * Walking, turning, stopping, idling: TeammateLocomotion (the Wardens' controller) on the person's own captured
    ///    clips (WardenGait holds their measured speeds), so the feet never slide and no two people move alike.
    ///  * Dialogue focus (<see cref="Focus"/>): they stop looking about, turn to face the player (a captured turn on
    ///    the spot when it is far round), look them in the eye, and hold a talking idle while they speak.
    ///  * The face: blinks at human intervals (now and then a double blink), and eases between Neutral, Worried and
    ///    Afraid (blend shapes on the body LODs and on the brow/lash cards). While they speak (<see cref="SetTalking"/>)
    ///    the mouth moves in syllables on the Talk shape: opens and closes 3-6 times a second, with short pauses
    ///    between phrases, never quite shut mid-phrase (a deterministic per-person rhythm, not lip sync).
    /// Zero managed allocations per frame (cached renderers and shape indices, no LINQ, no boxing).
    /// </summary>
    public sealed class PersonView : MonoBehaviour
    {
        [Tooltip("The story person this body presents (data/people look.person).")]
        public string personId = "";
        [Tooltip("The body under the root (the FBX instance): the animator and the bones.")]
        public Transform visual;

        private static readonly int TalkH = Animator.StringToHash("Talk");
        private static readonly int SitH = Animator.StringToHash("Sit");

        private Animator _anim;
        private TeammateLocomotion _loco;
        private SkinnedMeshRenderer[] _skins;
        private int[] _blink, _worried, _afraid, _talk;
        private bool _bound, _focused, _talking, _sitting;
        private Vector3 _focusAt;
        private PersonFace _face;
        private float _worriedW, _afraidW, _blinkT = -1f, _nextBlink = 2f, _blinkW;
        private float _talkW, _sylT, _sylLen = 0.2f, _sylPeak = 70f, _phraseLeft = 2f, _pause;
        private bool _double;
        private uint _rng = 0x9E3779B9u;

        public TeammateLocomotion Loco => _loco;
        public PersonFace Face => _face;
        public bool Focused => _focused;
        /// <summary>Their mouth is moving (a line being said: SetTalking).</summary>
        public bool Talking => _talking;
        /// <summary>Current blend-shape weights (0..100), for tests and captures.</summary>
        public float BlinkWeight => _blinkW;
        public float WorriedWeight => _worriedW;
        public float AfraidWeight => _afraidW;
        public float TalkWeight => _talkW;
        public bool HasFace => _skins != null && _skins.Length > 0;

        /// <summary>Make the body ready (once). seed: a per-person number so nobody blinks or idles in step.</summary>
        public void Bind(int seed)
        {
            if (_bound) return;
            _bound = true;
            if (visual == null) visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
            _anim = visual.GetComponentInChildren<Animator>();
            var gait = visual.GetComponentInChildren<WardenGait>();
            if (gait == null) gait = GetComponent<WardenGait>();
            if (_anim != null && gait != null)
            {
                _anim.applyRootMotion = false;
                _loco = new TeammateLocomotion(visual, _anim, gait, false, visual.localScale.x, seed);
            }
            _rng = (uint)(seed * 2654435761u) | 1u;
            _nextBlink = 1f + 3f * R();
            // the renderers that carry the face's shapes (body LOD0/1, brow and lash cards)
            var all = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            int n = 0;
            foreach (var s in all) if (s.sharedMesh != null && s.sharedMesh.GetBlendShapeIndex("Blink") >= 0) n++;
            _skins = new SkinnedMeshRenderer[n];
            _blink = new int[n]; _worried = new int[n]; _afraid = new int[n]; _talk = new int[n];
            n = 0;
            foreach (var s in all)
            {
                if (s.sharedMesh == null) continue;
                int b = s.sharedMesh.GetBlendShapeIndex("Blink");
                if (b < 0) continue;
                _skins[n] = s;
                _blink[n] = b;
                _worried[n] = s.sharedMesh.GetBlendShapeIndex("Worried");
                _afraid[n] = s.sharedMesh.GetBlendShapeIndex("Afraid");
                _talk[n] = s.sharedMesh.GetBlendShapeIndex("Talk");
                n++;
            }
        }

        private float R()
        {
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / 16777216f;
        }

        /// <summary>Snap to where the sim has them (a scene load, a floor change).</summary>
        public void Place(Vector3 at, float yaw)
        {
            if (!_bound) Bind(personId.GetHashCode());
            _loco?.Teleport(at, yaw, -1);
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>Per frame, from the sim's person agent (interpolated position, facing yaw in degrees, room index).</summary>
        public void Drive(Vector3 target, float facingYaw, int room, Vector3? player, float dt)
        {
            if (!_bound) Bind(personId.GetHashCode());
            if (_loco == null)
            {
                transform.SetPositionAndRotation(target, Quaternion.Euler(0f, facingYaw, 0f));
                return;
            }
            float facing = facingYaw;
            if (_focused)
            {
                var d = _focusAt - transform.position;
                if (d.x * d.x + d.z * d.z > 1e-4f) facing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            }
            _loco.Attend = _focused;
            _loco.IdleOverride = _sitting ? SitH : (_focused && _talking ? TalkH : 0);
            _loco.Step(target, facing, room, false, false, _focused ? _focusAt : player, dt);
            transform.SetPositionAndRotation(_loco.Pos, Quaternion.Euler(0f, _loco.Yaw, 0f));
        }

        /// <summary>Dialogue: face and look at `at` (the player's eyes) with this face.</summary>
        public void Focus(Vector3 at, PersonFace face)
        {
            _focused = true;
            _focusAt = at;
            _face = face;
        }

        public void Unfocus()
        {
            _focused = false;
            _talking = false;
            _face = PersonFace.Neutral;
        }

        public void SetFace(PersonFace face) => _face = face;

        /// <summary>The Talk weight this frame: syllables (an open-close of 0.17-0.3 s each, peak 45-90) in phrases of
        /// 1-3 s with 0.25-0.6 s pauses while talking; eases shut when not.</summary>
        private float Mouth(float dt)
        {
            float target = 0f;
            if (_talking)
            {
                if (_pause > 0f) _pause -= dt;
                else
                {
                    _sylT += dt;
                    _phraseLeft -= dt;
                    if (_sylT >= _sylLen)
                    {
                        _sylT = 0f;
                        _sylLen = 0.17f + 0.13f * R();
                        _sylPeak = 45f + 45f * R();
                        if (_phraseLeft <= 0f) { _pause = 0.25f + 0.35f * R(); _phraseLeft = 1f + 2f * R(); }
                    }
                    float u = _sylT / _sylLen;
                    target = 12f + (_sylPeak - 12f) * Mathf.Sin(u * Mathf.PI);
                }
            }
            _talkW = Mathf.Lerp(_talkW, target, 1f - Mathf.Exp(-dt / 0.045f));
            return _talkW;
        }

        /// <summary>While their line is said: the conversation idle (hand gestures, when focused on you) instead of standing
        /// still, and the mouth moving (Talk). A recorded line: VoicePlayer sets it for the clip's length.</summary>
        public void SetTalking(bool talking) => _talking = talking;

        /// <summary>Seated (a chair or the kitchen table must be where the sim has them).</summary>
        public void SetSitting(bool sitting) => _sitting = sitting;

        private void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>After the animator: gaze and feet on the pose, then the face (blink, expression). LateUpdate calls it;
        /// tests and captures call it with their own step.</summary>
        public void Tick(float dt)
        {
            if (!_bound) return;
            if (_loco != null) _loco.Late(TierBudget.CurrentTier, transform);
            if (_skins == null || _skins.Length == 0) return;
            // blink: closing 70 ms, opening 110 ms, every 2-6 s (more often when afraid), now and then twice
            if (_blinkT < 0f)
            {
                _nextBlink -= dt * (_face == PersonFace.Afraid ? 1.8f : 1f);
                if (_nextBlink <= 0f) { _blinkT = 0f; _double = R() < 0.15f; }
                _blinkW = 0f;
            }
            else
            {
                _blinkT += dt;
                const float close = 0.07f, open = 0.11f;
                _blinkW = _blinkT < close ? _blinkT / close * 100f : Mathf.Max(0f, 1f - (_blinkT - close) / open) * 100f;
                if (_blinkT >= close + open)
                {
                    if (_double) { _double = false; _blinkT = 0f; }
                    else { _blinkT = -1f; _nextBlink = 2f + 4f * R(); }
                }
            }
            float mouth = Mouth(dt);
            float k = 1f - Mathf.Exp(-dt / 0.18f);
            _worriedW = Mathf.Lerp(_worriedW, _face == PersonFace.Worried ? 100f : 0f, k);
            _afraidW = Mathf.Lerp(_afraidW, _face == PersonFace.Afraid ? 100f : 0f, k);
            // afraid: the lids are held wide, a blink only half closes them back to it
            float blink = _blinkW * (1f - 0.25f * _afraidW / 100f);
            for (int i = 0; i < _skins.Length; i++)
            {
                var s = _skins[i];
                if (!s.isVisible) continue;
                s.SetBlendShapeWeight(_blink[i], blink);
                if (_worried[i] >= 0) s.SetBlendShapeWeight(_worried[i], _worriedW);
                if (_afraid[i] >= 0) s.SetBlendShapeWeight(_afraid[i], _afraidW);
                if (_talk[i] >= 0) s.SetBlendShapeWeight(_talk[i], mouth);
            }
        }
    }
}
