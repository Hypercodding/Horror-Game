using HollowLaws.Game.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// What the FRIENDS screens sit on: the office behind them, blurred and darkened, under a bulb that stutters now and
    /// then. Once the camera has settled, one frame of the office is rendered at a quarter size and blurred by halving and
    /// doubling (a handful of tiny blits, once); then the office camera stops drawing the room (nothing culled, no post)
    /// while the screens are up, so a budget phone spends almost nothing on the background. Presentation only.
    /// </summary>
    public sealed class LobbyBackdrop : MonoBehaviour
    {
        /// <summary>The office comes through cold and dark: the screens are the warm thing.</summary>
        private static readonly Color Cool = new Color(0.55f, 0.6f, 0.66f);
        private const float BaseDim = 0.7f;
        private RawImage _blurred;
        private Image _dim, _flash;
        private Camera _cam;
        private RenderTexture _rt;
        private float _captureAt = -1f, _fadeIn;
        private int _savedMask;
        private bool _savedPost, _frozen;
        private AudioSource _buzz;
        private AudioClip _buzzClip;
        private float _nextFlicker, _flickerUntil, _flickerLevel;

        /// <summary>The blurred office is up (tests).</summary>
        public bool Frozen => _frozen;

        public static LobbyBackdrop Build(RectTransform parent, AudioSource buzz, AudioClip buzzClip)
        {
            var root = new GameObject("Backdrop", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.SetAsFirstSibling();
            Ui.Stretch(root);
            var b = root.gameObject.AddComponent<LobbyBackdrop>();
            b._blurred = new GameObject("Office", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            b._blurred.transform.SetParent(root, false);
            Ui.Stretch((RectTransform)b._blurred.transform);
            b._blurred.raycastTarget = false;
            b._blurred.color = new Color(Cool.r, Cool.g, Cool.b, 0f);
            // dark enough to read anything over it; heavier at the edges and the bottom where the buttons are
            b._dim = Ui.Img("Dim", root, null, new Color(0.01f, 0.012f, 0.015f, BaseDim), stretch: true).GetComponent<Image>();
            Ui.Img("Vignette", root, HudSprites.Vignette(128, 0.25f), new Color(0f, 0f, 0f, 0.85f), stretch: true);
            var low = Ui.Img("Low", root, HudSprites.Ramp(128, false, 1.6f), new Color(0f, 0f, 0f, 0.7f));
            low.anchorMin = Vector2.zero; low.anchorMax = new Vector2(1f, 0.35f);
            low.offsetMin = low.offsetMax = Vector2.zero;
            // the bulb: a warm wash that stutters
            b._flash = Ui.Img("Bulb", root, HudSprites.Vignette(64, 0f, invert: true), new Color(1f, 0.72f, 0.4f, 0f), stretch: true).GetComponent<Image>();
            b._buzz = buzz;
            b._buzzClip = buzzClip;
            return b;
        }

        /// <summary>The screens open: blur the office once the camera has settled on its view.</summary>
        public void Open(Camera cam)
        {
            _cam = cam;
            _captureAt = Time.unscaledTime + 1.1f;
            _fadeIn = 0f;
            _nextFlicker = Time.unscaledTime + Random.Range(4f, 9f);
        }

        /// <summary>The screens close: the office draws itself again.</summary>
        public void Close()
        {
            _captureAt = -1f;
            Thaw();
            _blurred.color = new Color(Cool.r, Cool.g, Cool.b, 0f);
            if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
            _blurred.texture = null;
        }

        private void OnDisable() => Thaw();

        private void Thaw()
        {
            if (!_frozen || _cam == null) return;
            _cam.cullingMask = _savedMask;
            _cam.GetUniversalAdditionalCameraData().renderPostProcessing = _savedPost;
            _frozen = false;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (_captureAt > 0f && now >= _captureAt && _cam != null)
            {
                _captureAt = -1f;
                Capture();
            }
            if (_frozen && _fadeIn < 1f)
            {
                _fadeIn = Mathf.MoveTowards(_fadeIn, 1f, Time.unscaledDeltaTime * 2.5f);
                _blurred.color = new Color(Cool.r, Cool.g, Cool.b, _fadeIn);
            }
            Flicker(now);
        }

        /// <summary>Now and then the bulb above the table stutters, with its buzz.</summary>
        private void Flicker(float now)
        {
            float target = 0.035f;
            if (now >= _nextFlicker && _flickerUntil < now)
            {
                _flickerUntil = now + Random.Range(0.35f, 0.9f);
                _nextFlicker = _flickerUntil + Random.Range(9f, 22f);
                if (_buzz != null && _buzzClip != null) _buzz.PlayOneShot(_buzzClip, 0.25f);
            }
            if (now < _flickerUntil) target = Random.value < 0.4f ? 0f : 0.08f;
            _flickerLevel = Mathf.Lerp(_flickerLevel, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 30f));
            var c = _flash.color;
            if (Mathf.Abs(c.a - _flickerLevel) > 0.002f) { c.a = _flickerLevel; _flash.color = c; }
            float dim = now < _flickerUntil ? BaseDim + (0.08f - _flickerLevel) * 1.5f : BaseDim;
            var d = _dim.color;
            if (Mathf.Abs(d.a - dim) > 0.002f) { d.a = dim; _dim.color = d; }
        }

        private void Capture()
        {
            int w = Mathf.Max(64, _cam.pixelWidth / 4), h = Mathf.Max(36, _cam.pixelHeight / 4);
            var src = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            Render(_cam, src);
            // halve twice and double back: a soft blur for the price of four tiny copies
            var a = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.ARGB32);
            var b = RenderTexture.GetTemporary(w / 4, h / 4, 0, RenderTextureFormat.ARGB32);
            var c = RenderTexture.GetTemporary(w / 8, h / 8, 0, RenderTextureFormat.ARGB32);
            foreach (var t in new[] { src, a, b, c }) t.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, a);
            Graphics.Blit(a, b);
            Graphics.Blit(b, c);
            Graphics.Blit(c, b);
            if (_rt == null) _rt = new RenderTexture(w / 2, h / 2, 0, RenderTextureFormat.ARGB32) { name = "LobbyBackdrop", filterMode = FilterMode.Bilinear };
            Graphics.Blit(b, _rt);
            RenderTexture.ReleaseTemporary(src);
            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
            RenderTexture.ReleaseTemporary(c);
            _blurred.texture = _rt;
            // the office stops drawing itself behind the screens
            _savedMask = _cam.cullingMask;
            var data = _cam.GetUniversalAdditionalCameraData();
            _savedPost = data.renderPostProcessing;
            _cam.cullingMask = 1 << 5;                         // the UI layer only (a camera-space canvas still draws)
            data.renderPostProcessing = false;
            _frozen = true;
        }

        /// <summary>Render one frame of a camera into a texture (URP render request; Camera.Render as the fallback).</summary>
        public static void Render(Camera cam, RenderTexture into)
        {
            var req = new RenderPipeline.StandardRequest { destination = into };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) { RenderPipeline.SubmitRenderRequest(cam, req); return; }
            var old = cam.targetTexture;
            cam.targetTexture = into;
            cam.Render();
            cam.targetTexture = old;
        }
    }
}
