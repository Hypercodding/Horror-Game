using HollowLaws.Game.Presentation;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// Your own arms and the torch in your fist (owner QA 2026-10-14: "you have no body"). The arms ride the camera and
    /// play idle / walk / run / crouch from how you actually move; your torch light comes out of the torch's lens but
    /// keeps pointing where you look. Facing a wall up close, the arms drop out of the way (as in real shooters), so they
    /// never poke through it. Hidden while you hide, are taken or lie down (the camera is somewhere else then).
    /// </summary>
    public sealed class FirstPersonArms : MonoBehaviour
    {
        public Camera playerCamera;
        public WardenController warden;
        public CharacterController body;
        public GameObject armsPrefab;
        public GameObject torchPrefab;
        public Light torchLight;

        private Transform _arms, _socket, _lens;
        private Light _spill;
        private readonly System.Collections.Generic.List<Material> _lowFill = new System.Collections.Generic.List<Material>();
        private float _lowGlow = -1f;
        private const float LowFillGlow = 0.06f;
        private Animator _anim;
        private Vector3 _lightLocalPos;
        private float _lower, _speed, _away, _stowed;
        private bool _armsShown = true;
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int CrouchId = Animator.StringToHash("Crouch");

        private void Start()
        {
            if (playerCamera == null || armsPrefab == null) { enabled = false; return; }
            _arms = Instantiate(armsPrefab, playerCamera.transform, false).transform;
            _arms.name = "FirstPersonArms";
            _arms.localPosition = Vector3.zero;
            _arms.localRotation = Quaternion.identity;
            foreach (var r in _arms.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;      // your own arms never cast into your view
                r.receiveShadows = false;
                foreach (var m in r.materials) PrepareLowFill(m);                    // the arms' own copies (not the torch's)
            }
            _anim = _arms.GetComponentInChildren<Animator>();
            foreach (var t in _arms.GetComponentsInChildren<Transform>(true)) if (t.name == "torch_socket.R") _socket = t;
            if (_socket != null && torchPrefab != null)
            {
                var torch = Instantiate(torchPrefab, _socket, false).transform;
                torch.localPosition = new Vector3(0f, -0.034f, 0f);                      // grip axis (model origin is its bottom)
                torch.localRotation = Quaternion.identity;
                foreach (var c in torch.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (var r in torch.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _lens = new GameObject("Lens").transform;
                _lens.SetParent(torch, false);
                _lens.localPosition = new Vector3(0f, 0.034f, 0.13f);
                _spill = MakeSpill(playerCamera.transform, torchLight);
            }
            if (torchLight != null) _lightLocalPos = torchLight.transform.localPosition;
        }

        /// <summary>On Low there is no hand fill light (its light budget is the torch and the failing lamps), and the
        /// hands went to grey shapes (owner's A05s plays on Low). Instead the arms glow faintly in their own colours while
        /// the torch is on: the skin texture as a dim emission, no light, no extra cost.</summary>
        private void PrepareLowFill(Material m)
        {
            if (m == null || !m.HasProperty("_BaseMap") || !m.HasProperty("_EmissionColor")) return;
            m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
            m.SetColor("_EmissionColor", Color.black);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            _lowFill.Add(m);
        }

        private void SetLowFill(float glow)
        {
            if (Mathf.Approximately(glow, _lowGlow)) return;
            _lowGlow = glow;
            var c = new Color(glow, glow * 0.97f, glow * 0.92f);                         // the torch's warm white
            foreach (var m in _lowFill) m.SetColor("_EmissionColor", c);
        }

        /// <summary>
        /// The light your torch throws back onto your own hands: spill round the bezel and the glow off whatever the
        /// beam lands on. A soft, short-range point light just above and ahead of the hands (no shadows, 0.9 m), so
        /// it lights them, and what they are about to touch, never the room. Without it your hands are black shapes
        /// against the beam. Follows the main torch on and off.
        /// </summary>
        public static Light MakeSpill(Transform camera, Light main)
        {
            var l = new GameObject("HandFill").AddComponent<Light>();
            l.transform.SetParent(camera, false);
            l.transform.localPosition = new Vector3(0f, 0.12f, 0.30f);
            l.type = LightType.Point;
            l.range = 0.9f;
            l.intensity = 0.035f;
            l.color = main != null ? Color.Lerp(main.color, new Color(0.85f, 0.88f, 0.95f), 0.4f) : new Color(1f, 0.92f, 0.82f);
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        private void LateUpdate()
        {
            if (_arms == null) return;
            bool active = warden == null || warden.enabled;                             // off while hiding or taken
            if (_arms.gameObject.activeSelf != active) _arms.gameObject.SetActive(active);
            if (!active) return;

            var v = body != null ? body.velocity : Vector3.zero;
            _speed = Mathf.Lerp(_speed, new Vector2(v.x, v.z).magnitude, Time.deltaTime * 8f);
            if (_anim != null)
            {
                _anim.SetFloat(SpeedId, _speed, 0.1f, Time.deltaTime);
                _anim.SetBool(CrouchId, warden != null && warden.IsCrouching);
            }
            // a wall right in front: lower the arms instead of pushing them through it
            var cam = playerCamera.transform;
            bool close = Physics.Raycast(cam.position, cam.forward, 0.55f, ~0, QueryTriggerInteraction.Ignore);
            _lower = Mathf.MoveTowards(_lower, close ? 1f : 0f, Time.deltaTime * 4f);
            // straight down only: pitching the rig round the eye (and pulling it back) swung the cuffs, which sit beside
            // and behind the eye, up into the lens and blacked out the screen next to walls (QA 2026-10-14)
            // a clue, the case board or the briefing in front of you: the hands go down out of the way (0.25 s, eased)
            // and come back when it is put away
            bool overlay = HollowLaws.Game.Case.ClueInspect.Open || HollowLaws.Game.Case.CaseBoard.Open
                           || HollowLaws.Game.Case.CaseBriefing.Open || HudPanels.AnyOpen
                           || HollowLaws.Game.Story.StoryHud.CardUp;                      // a dialogue card (QA L1)
            _away = Mathf.MoveTowards(_away, overlay ? 1f : 0f, Time.deltaTime / 0.25f);
            float away = _away * _away * (3f - 2f * _away);
            // the hands come up only with the torch on (owner play test 2026-10-17); switching it on raises them in 0.3 s
            bool lit = torchLight == null || (torchLight.enabled && torchLight.intensity > 0.01f);
            _stowed = Mathf.MoveTowards(_stowed, lit ? 0f : 1f, Time.deltaTime / 0.3f);
            float stowed = _stowed * _stowed * (3f - 2f * _stowed);
            _arms.localPosition = new Vector3(0f, -0.4f * Mathf.Max(Mathf.Max(_lower, away), stowed * 1.5f), 0f);
            _arms.localRotation = Quaternion.identity;
            bool show = _stowed < 0.999f;
            if (show != _armsShown) { _armsShown = show; _arms.gameObject.SetActive(show); }

            // not on Low: its light budget (research/07) is the torch and the failing lamps; the hands are a touch darker there
            if (_spill != null && torchLight != null) _spill.enabled = torchLight.enabled && torchLight.intensity > 0.01f && QualitySettings.GetQualityLevel() > 0;
            bool torchOn = torchLight != null && torchLight.enabled && torchLight.intensity > 0.01f;
            SetLowFill(torchOn && QualitySettings.GetQualityLevel() == 0 ? LowFillGlow : 0f);
            if (torchLight != null && _lens != null)
            {
                // the beam leaves the lens but goes where you look (a real torch follows the eyes, not the wrist)
                torchLight.transform.position = Vector3.Lerp(_lens.position, cam.TransformPoint(_lightLocalPos), _lower);
                torchLight.transform.rotation = cam.rotation;
            }
        }
    }
}
