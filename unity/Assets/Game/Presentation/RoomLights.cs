using System.Collections;
using System.Collections.Generic;
using HollowLaws.Game.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// A room's lamps, following the sim: when the room is in World.LightsOff (a lights-fail card, a burst bulb, a blown
    /// fuse), its bulbs die and the room goes dark. The lamps are baked, so the dark is a local volume that drops the
    /// exposure while you stand inside; realtime (failing) lamps switch off for real. Presentation only.
    /// </summary>
    public sealed class RoomLights : MonoBehaviour
    {
        public SimRunner runner;
        public string roomId = "";
        public List<Renderer> bulbs = new List<Renderer>();
        public List<Light> lamps = new List<Light>();
        [Tooltip("The glow cards round the bulbs: they die with the bulbs.")]
        public List<Renderer> halos = new List<Renderer>();
        public Volume darkness;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private readonly List<Color> _glow = new List<Color>();
        private readonly List<float> _intensity = new List<float>();
        private readonly List<Color> _haloColor = new List<Color>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _mpb;
        private bool _off, _bursting;

        public static readonly List<RoomLights> All = new List<RoomLights>();

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Start()
        {
            _mpb = new MaterialPropertyBlock();
            foreach (var b in bulbs) _glow.Add(b != null ? b.sharedMaterial.GetColor(EmissionId) : Color.black);
            foreach (var l in lamps) _intensity.Add(l != null ? l.intensity : 0f);
            foreach (var h in halos) _haloColor.Add(h != null ? h.sharedMaterial.GetColor(BaseColorId) : Color.black);
            if (darkness != null) darkness.weight = 0f;
        }

        public static RoomLights For(string roomId) => All.Find(r => r.roomId == roomId);

        public Vector3 BulbPosition => bulbs.Count > 0 && bulbs[0] != null ? bulbs[0].transform.position : transform.position;

        private void Update()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null || _bursting) return;
            bool off = m.World.LightsOff.Contains(roomId);
            if (off != _off) { _off = off; Set(off ? 0f : 1f); }
            if (darkness != null) darkness.weight = Mathf.MoveTowards(darkness.weight, _off ? 1f : 0f, Time.deltaTime * (_off ? 3f : 0.6f));
            // you are in a room whose lights died: the dark closes in (a screen overlay: certain on every phone; the
            // baked light cannot be switched off, and post exposure alone proved unreliable)
            var cam = Camera.main;
            if (cam != null && _off && Inside(cam.transform.position)) _wantDark = Time.frameCount;
        }

        [Tooltip("The room's bounds in world space (set by the builder).")]
        public Bounds bounds;

        private bool Inside(Vector3 p) => bounds.size != Vector3.zero && bounds.Contains(p);

        private static int _wantDark = -10;
        private static Image _overlay;
        private static float _dark;

        /// <summary>One overlay for all rooms: rises while you stand in a dark room, falls when you leave.</summary>
        private void LateUpdate()
        {
            if (All.Count == 0 || All[0] != this) return;            // the first room drives it
            if (_overlay == null) BuildOverlay();
            bool want = Time.frameCount - _wantDark <= 1;
            _dark = Mathf.MoveTowards(_dark, want ? 1f : 0f, Time.deltaTime * (want ? 1.5f : 0.7f));
            _overlay.color = new Color(0f, 0f, 0f, _dark * 0.78f);
            _overlay.enabled = _dark > 0.001f;
        }

        private static void BuildOverlay()
        {
            var go = new GameObject("DarkRoom", typeof(Canvas));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 5;                                      // under the HUD (10): controls stay readable
            var img = new GameObject("Dark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(go.transform, false);
            var r = (RectTransform)img.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            // thinner in the middle (where your torch points), solid at the edges
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.Alpha8, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x - N / 2f) / (N / 2f), dy = (y - N / 2f) / (N / 2f);
                    float a = Mathf.Clamp01(0.55f + 0.45f * Mathf.SmoothStep(0.15f, 1.0f, Mathf.Sqrt(dx * dx + dy * dy)));
                    px[y * N + x] = new Color32(0, 0, 0, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            img.sprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
            _overlay = img;
        }

        private void Set(float k)
        {
            for (int i = 0; i < bulbs.Count; i++)
            {
                if (bulbs[i] == null) continue;
                _mpb.SetColor(EmissionId, _glow[i] * k);
                bulbs[i].SetPropertyBlock(_mpb);
            }
            for (int i = 0; i < halos.Count; i++)
            {
                if (halos[i] == null) continue;
                _mpb.Clear();
                _mpb.SetColor(BaseColorId, _haloColor[i] * Mathf.Min(k, 1.6f));
                halos[i].SetPropertyBlock(_mpb);
            }
            for (int i = 0; i < lamps.Count; i++)
                if (lamps[i] != null)
                {
                    var flicker = lamps[i].GetComponent<FlickerLight>();
                    if (flicker != null) flicker.enabled = k > 0f;
                    lamps[i].intensity = _intensity[i] * k;
                }
        }

        /// <summary>The bulb flares white, then dies (the sim has already put the room in LightsOff).</summary>
        public IEnumerator Burst()
        {
            _bursting = true;
            Set(3f);
            yield return new WaitForSeconds(0.06f);
            Set(0.2f);
            yield return new WaitForSeconds(0.05f);
            Set(2f);
            yield return new WaitForSeconds(0.04f);
            Set(0f);
            _off = true;
            _bursting = false;
        }
    }
}
