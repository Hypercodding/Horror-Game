using System.Collections.Generic;
using HollowLaws.Game.Presentation;
using HollowLaws.Net;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// The staff locker room next to the office (built by OfficeBuilder): the real Warden bodies on a turntable under a
    /// failing fluorescent tube, lit like the game. The Warden Room screen looks at it with the office camera; the lobby
    /// asks it for small portraits, rendered once each by its own camera into a small RenderTexture (one camera frame per
    /// portrait, then the camera is off again: nothing per frame on a budget phone). Presentation only.
    /// </summary>
    public sealed class WardenStage : MonoBehaviour
    {
        [Tooltip("Warden bodies in WardenLooks order (Warden, WardenF, WardenB prefabs).")]
        public GameObject[] models = new GameObject[0];
        [Tooltip("Where the Warden stands; its Y rotation is the turntable.")]
        public Transform turntable;
        [Tooltip("The office camera's pose for the Warden Room screen.")]
        public Transform view;
        [Tooltip("Vertical field of view for the Warden Room (the office uses its own).")]
        public float fieldOfView = 40f;
        [Tooltip("Off; renders one frame per portrait request into a small texture.")]
        public Camera portraitCamera;
        [Tooltip("The tube over the turntable (dark for an empty seat's silhouette).")]
        public Light key;
        [Tooltip("The corridor's rim light on the Warden (realtime). Both are off until the room is looked at.")]
        public Light rim;
        public FlickerLight flicker;
        public AudioSource lockerSound;
        public AudioClip lockerOpen, tubeBuzz;
        [Tooltip("Soft dark disc under the feet (the only shadow on Low).")]
        public Renderer contactShadow;

        public const int PortraitWidth = 256, PortraitHeight = 320;

        private readonly GameObject[] _bodies = new GameObject[WardenLooks.Characters];
        private int _shown = -1, _tint = -1;
        private float _yaw, _yawTarget, _yawVel;

        /// <summary>The Warden Room is looking at the stage (portrait jobs wait). Its realtime lights burn only then
        /// (and for a portrait's frame): the office's light budget is never paid for a room nobody sees.</summary>
        public bool InUse
        {
            get => _inUse;
            set { _inUse = value; SetLit(value); }
        }

        private bool _inUse;

        private void SetLit(bool on)
        {
            if (key != null)
            {
                key.enabled = on;
                // Low: no shadow from the tube (the soft disc under the feet grounds the Warden)
                key.shadows = on && TierBudget.ShadowedLights(TierBudget.CurrentTier) > 0 ? LightShadows.Soft : LightShadows.None;
            }
            if (rim != null) rim.enabled = on;
            if (flicker != null) flicker.enabled = on;
        }
        public int Shown => _shown;

        public static WardenStage Find() => FindAnyObjectByType<WardenStage>();

        private void Awake()
        {
            if (portraitCamera != null) portraitCamera.enabled = false;
            if (key != null) _keyBase = key.intensity;
            SetLit(false);
            if (contactShadow != null)
            {
                var mpb = new MaterialPropertyBlock();                     // never write into the material asset
                mpb.SetTexture("_BaseMap", BlobTexture());
                contactShadow.SetPropertyBlock(mpb);
            }
        }

        // ---------------------------------------------------------------- the turntable

        public GameObject Body(int character)
        {
            character = WardenLooks.ClampCharacter(character);
            if (_bodies[character] != null) return _bodies[character];
            if (models == null || character >= models.Length || models[character] == null || turntable == null) return null;
            var go = Instantiate(models[character], turntable, false);
            go.name = "Warden_" + WardenLooks.Ids[character];
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var anim = go.GetComponentInChildren<Animator>();
            if (anim != null) anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;    // a still frame is never wanted here
            go.SetActive(false);
            _bodies[character] = go;
            return go;
        }

        /// <summary>Put this Warden on the turntable in this uniform (the others step off).</summary>
        public void Show(int character, int tint)
        {
            character = WardenLooks.ClampCharacter(character);
            for (int i = 0; i < _bodies.Length; i++) if (i != character && _bodies[i] != null) _bodies[i].SetActive(false);
            var body = Body(character);
            if (body == null) return;
            if (!body.activeSelf) body.SetActive(true);
            if (_shown != character || _tint != tint) TeammateView.TintUniform(body, Player.PlayerProfile.TintColor(tint));
            _shown = character;
            _tint = tint;
        }

        public void HideAll()
        {
            foreach (var b in _bodies) if (b != null) b.SetActive(false);
            _shown = -1;
        }

        /// <summary>Turn the Warden by a drag (degrees); it eases to it.</summary>
        public void Spin(float degrees) => _yawTarget += degrees;

        /// <summary>Back to the slight three-quarter pose the room opens with.</summary>
        public void ResetSpin(float yaw = 18f) { _yawTarget = yaw; }

        /// <summary>The tube stutters and the locker bangs: the next Warden steps into the light.</summary>
        public void Swap()
        {
            if (lockerSound != null && lockerOpen != null) lockerSound.PlayOneShot(lockerOpen, 0.55f);
            if (flicker != null) flicker.Stutter(0.35f);
        }

        private void Update()
        {
            if (turntable == null) return;
            _yaw = Mathf.SmoothDampAngle(_yaw, _yawTarget, ref _yawVel, 0.18f, Mathf.Infinity, Time.unscaledDeltaTime);
            turntable.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            RunPortraitJob();
        }

        /// <summary>The Warden Room's camera pose for this screen shape: the Warden a third of the way in from the left,
        /// whatever the phone's aspect, so the right side is free for the panel.</summary>
        public Quaternion ViewRotation(float aspect, float atX = 0.34f)
        {
            if (view == null || turntable == null) return Quaternion.identity;
            var target = turntable.position + Vector3.up * 0.95f;
            var look = Quaternion.LookRotation(target - view.position);
            float tanH = aspect * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            float yaw = Mathf.Atan((0.5f - atX) * 2f * tanH) * Mathf.Rad2Deg;
            return Quaternion.Euler(0f, yaw, 0f) * look;
        }

        // ---------------------------------------------------------------- portraits

        private sealed class Portrait
        {
            public RenderTexture Rt;
            public int Key;
            public bool Ready;
            public float UsedAt;
        }

        private readonly List<Portrait> _portraits = new List<Portrait>();
        private Portrait _job;
        private int _jobFrame = -1;
        private int _restoreShown = -1, _restoreTint;
        private bool _keyOff;
        private float _keyBase = 1f;
        private const int MaxPortraits = 8;

        private static int KeyOf(int character, int tint, bool silhouette) => (silhouette ? 1000 : 0) + WardenLooks.ClampCharacter(character) * 16 + WardenLooks.ClampTint(tint);

        /// <summary>
        /// A head-and-shoulders portrait of this Warden (a silhouette in the rim light for an empty seat), 256 x 320.
        /// Rendered the first time it is asked for (one camera frame, a frame or two later: check <paramref name="ready"/>),
        /// then reused. Null when the stage has no camera or bodies (tests without the office scene).
        /// </summary>
        public RenderTexture PortraitOf(int character, int tint, bool silhouette, out bool ready)
        {
            ready = false;
            if (portraitCamera == null || models == null || models.Length == 0) return null;
            int key = KeyOf(character, tint, silhouette);
            Portrait p = null;
            foreach (var x in _portraits) if (x.Key == key) p = x;
            if (p == null)
            {
                if (_portraits.Count >= MaxPortraits) Evict();
                var rt = new RenderTexture(PortraitWidth, PortraitHeight, 16, RenderTextureFormat.ARGB32) { name = "Portrait_" + key, antiAliasing = 1 };
                rt.Create();
                p = new Portrait { Rt = rt, Key = key };
                _portraits.Add(p);
            }
            p.UsedAt = Time.unscaledTime;
            if (p.Ready && !p.Rt.IsCreated()) p.Ready = false;          // the GPU lost it (the app went to the background)
            ready = p.Ready;
            return p.Rt;
        }

        /// <summary>Free every portrait (the lobby closed).</summary>
        public void ReleasePortraits()
        {
            if (_job != null) FinishJob();
            foreach (var p in _portraits) if (p.Rt != null) { p.Rt.Release(); Destroy(p.Rt); }
            _portraits.Clear();
        }

        private void Evict()
        {
            Portrait oldest = null;
            foreach (var p in _portraits) if (p != _job && (oldest == null || p.UsedAt < oldest.UsedAt)) oldest = p;
            if (oldest == null) return;
            oldest.Rt.Release();
            Destroy(oldest.Rt);
            _portraits.Remove(oldest);
        }

        /// <summary>One portrait at a time: pose it this frame (the camera renders it in this frame's loop, after the
        /// skinning update), put everything back the next.</summary>
        private void RunPortraitJob()
        {
            if (_job != null)
            {
                if (Time.frameCount > _jobFrame) FinishJob();
                return;
            }
            if (InUse || portraitCamera == null) return;
            Portrait next = null;
            foreach (var p in _portraits) if (!p.Ready || !p.Rt.IsCreated()) { next = p; break; }
            if (next == null) return;
            if (!next.Rt.IsCreated()) next.Rt.Create();
            bool silhouette = next.Key >= 1000;
            int k = next.Key % 1000;
            _restoreShown = _shown; _restoreTint = _tint;
            Show(k / 16, k % 16);
            var body = Body(k / 16);
            if (body == null) { next.Ready = true; return; }
            turntable.localRotation = Quaternion.Euler(0f, 24f, 0f);       // a three-quarter look, like a staff photo
            var anim = body.GetComponentInChildren<Animator>();
            if (anim != null) { anim.Update(0f); anim.Update(0.4f); }
            SetLit(true);
            // a steady tube for the picture (the flicker rests); an empty seat gets almost only the corridor's rim: a shape in the dark
            if (flicker != null) flicker.enabled = false;
            _keyOff = key != null;
            if (_keyOff) key.intensity = _keyBase * (silhouette ? 0.12f : 1f);
            portraitCamera.targetTexture = next.Rt;
            portraitCamera.enabled = true;
            _job = next;
            _jobFrame = Time.frameCount;
        }

        private void FinishJob()
        {
            portraitCamera.enabled = false;
            portraitCamera.targetTexture = null;
            if (_keyOff) key.intensity = _keyBase;
            _keyOff = false;
            SetLit(_inUse);
            if (_restoreShown >= 0) Show(_restoreShown, _restoreTint); else HideAll();
            turntable.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            _job.Ready = true;
            _job = null;
        }

        private void OnDestroy()
        {
            foreach (var p in _portraits) if (p.Rt != null) { p.Rt.Release(); Destroy(p.Rt); }
            _portraits.Clear();
        }

        // ---------------------------------------------------------------- the blob shadow

        private static Texture2D _blob;

        private static Texture2D BlobTexture()
        {
            if (_blob != null) return _blob;
            const int n = 64;
            _blob = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ContactShadow" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * n + x] = new Color32(0, 0, 0, (byte)(255 * a * a * 0.85f));
                }
            _blob.SetPixels32(px);
            _blob.Apply(false, true);
            return _blob;
        }

        /// <summary>The portrait camera's settings (tests and the builder).</summary>
        public static void SetUpPortraitCamera(Camera cam)
        {
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = 24f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 12f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.renderShadows = true;
        }
    }
}
