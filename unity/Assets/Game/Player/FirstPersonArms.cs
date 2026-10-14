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
        private Animator _anim;
        private Vector3 _lightLocalPos;
        private float _lower, _speed;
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
            }
            if (torchLight != null) _lightLocalPos = torchLight.transform.localPosition;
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
            _arms.localPosition = new Vector3(0f, -0.4f * _lower, 0f);
            _arms.localRotation = Quaternion.identity;

            if (torchLight != null && _lens != null)
            {
                // the beam leaves the lens but goes where you look (a real torch follows the eyes, not the wrist)
                torchLight.transform.position = Vector3.Lerp(_lens.position, cam.TransformPoint(_lightLocalPos), _lower);
                torchLight.transform.rotation = cam.rotation;
            }
        }
    }
}
