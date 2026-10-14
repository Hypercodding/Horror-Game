using HollowLaws.Game.Player;
using HollowLaws.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// A clue as the thing itself (owner: "the clue should be the exact object in 3D, in front of me, turnable, a real
    /// written note"). Reading brings it up in your hands, lit by your torch: a handwritten note on aged paper, a typed
    /// ward record, an old photograph with writing on the back (turn it over), a cassette player whose words play as
    /// subtitles, an evidence tag for something left behind. Drag to turn it; PUT AWAY files it to the case board.
    /// The world keeps running while you read: she can still come.
    /// The object sits in its own little studio far below the map (layer 30, its own camera; it lights itself) and is drawn into
    /// the HUD, so the dark of a room, the HUD or the torch can never hide or wash out the writing.
    /// </summary>
    public sealed class ClueInspect : MonoBehaviour
    {
        public WardenHud hud;
        public Camera playerCamera;
        public Font handwriting, typed;
        public Material paper, paperBack, manila;
        public Material[] photos = new Material[0];
        public GameObject cassette;
        public AudioSource source;
        public AudioClip pickUp, tapeHiss;

        public static bool Open { get; private set; }

        private const int Layer = 30;
        private const float Fov = 30f;
        private static readonly Vector3 StudioPos = new Vector3(0f, -500f, 0f);
        private GameObject _root, _ui;
        private Transform _item;
        private Camera _cam;
        private RenderTexture _rt;
        private float _flip = -1f;
        private Quaternion _flipFrom, _flipTo;
        private Text _subtitle;
        private float _subtitleT;
        private string _subtitleText = "";

        private void OnEnable() => Font.textureRebuilt += OnFontRebuilt;

        private void OnDisable()
        {
            Font.textureRebuilt -= OnFontRebuilt;
            Close();
        }

        /// <summary>A dynamic font's atlas grows while the writing is laid out (best fit tries many sizes); text already
        /// built keeps stale glyph positions and draws as black bars unless it is rebuilt (seen on device).</summary>
        private void OnFontRebuilt(Font f)
        {
            if (_root == null) return;
            foreach (var t in _root.GetComponentsInChildren<Text>(true)) if (t.font == f) t.SetAllDirty();
        }

        public void Show(PlacedClue c, string where, string testHint = null)
        {
            Close();
            Open = true;
            if (source != null && pickUp != null) source.PlayOneShot(pickUp, 1f);
            _root = new GameObject("Inspect");
            _root.transform.position = StudioPos;
            _item = new GameObject("Item").transform;
            _item.SetParent(_root.transform, false);
            string type = c.Clue.Type;
            if (type == "photo") Photo(c);
            else if (type == "recording" || type == "radio") Tape(c);
            else if (type == "physical") Sheet(manila, null, "EVIDENCE  ·  " + where.ToUpperInvariant(), c.Clue.Text, 0.15f, 0.2f, false);
            else Sheet(paper, paperBack, "SALTMARSH SANATORIUM  ·  WARD RECORD", c.Clue.Text, 0.21f, 0.297f, true);
            foreach (var r in _root.GetComponentsInChildren<Renderer>(true)) SelfLit(r);
            Studio(type == "recording" || type == "radio" ? 0.3f : type == "photo" ? 0.21f : type == "physical" ? 0.22f : 0.31f);
            foreach (var t in _root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            BuildUi(Heading(type) + "  ·  found in the " + where, type == "photo" ? "Drag to turn it.  Something is written on the back." : "Drag to turn it", testHint);
        }

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap"), BaseColorId = Shader.PropertyToID("_BaseColor"),
            EmissionMapId = Shader.PropertyToID("_EmissionMap"), EmissionColorId = Shader.PropertyToID("_EmissionColor");

        /// <summary>
        /// The held object lights itself (its own colour as emission): far below the map, the scene's lights and the
        /// renderer's light binning left the top half of a note black on device.
        /// </summary>
        private static void SelfLit(Renderer r)
        {
            var mats = r.materials;                                  // instances: the shared assets stay untouched
            foreach (var m in mats)
            {
                if (!m.HasProperty(EmissionColorId)) continue;
                if (m.HasProperty(BaseMapId)) m.SetTexture(EmissionMapId, m.GetTexture(BaseMapId));
                var tint = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
                m.SetColor(EmissionColorId, tint * 0.8f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            r.materials = mats;
        }

        /// <summary>A camera framing an object <paramref name="size"/> metres tall.</summary>
        private void Studio(float size)
        {
            float dist = size / 0.78f / (2f * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad));
            int w = Mathf.Max(64, Screen.width), h = Mathf.Max(64, Screen.height);
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "ClueInspect" };
            _cam = new GameObject("InspectCamera").AddComponent<Camera>();
            _cam.transform.SetParent(_root.transform, false);
            _cam.transform.localPosition = new Vector3(0f, 0f, -dist);
            _cam.fieldOfView = Fov;
            _cam.nearClipPlane = 0.02f; _cam.farClipPlane = dist + 1f;
            _cam.cullingMask = 1 << Layer;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.targetTexture = _rt;
            // no lamp: a point light this far from the map was binned in screen tiles on device (blocky, half-lit
            // paper); the object lights itself (SelfLit)
            if (playerCamera != null) playerCamera.cullingMask &= ~(1 << Layer);
        }

        private static string Heading(string type) => type switch
        {
            "document" => "A NOTE", "photo" => "A PHOTOGRAPH", "physical" => "SOMETHING LEFT BEHIND",
            "recording" => "A TAPE", "radio" => "THE RADIO", _ => "EVIDENCE",
        };

        // ---------------------------------------------------------------- the objects

        private GameObject Quad(Material m, float w, float h, bool back)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(_item, false);
            q.transform.localScale = new Vector3(w, h, 1f);
            if (back) q.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return q;
        }

        /// <summary>Writing on a surface: a small world-space canvas laid on it (front faces the camera).</summary>
        private Text Write(string text, Font font, int size, Color ink, float w, float h, Vector2 offset, TextAnchor align, bool onBack = false)
        {
            var go = new GameObject("Writing", typeof(Canvas));
            go.transform.SetParent(_item, false);
            go.transform.localPosition = new Vector3(offset.x, offset.y, onBack ? 0.0008f : -0.0008f);
            if (onBack) go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            const float k = 0.00025f;                                        // 1 canvas unit = 0.25 mm
            go.transform.localScale = Vector3.one * k;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(w / k, h / k);
            var t = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(go.transform, false);
            var tr = (RectTransform)t.transform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            font.RequestCharactersInTexture(text, size, FontStyle.Normal);
            font.RequestCharactersInTexture(text, size / 2, FontStyle.Normal);
            t.font = font; t.fontSize = size; t.color = ink; t.alignment = align; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            t.resizeTextForBestFit = true; t.resizeTextMaxSize = size; t.resizeTextMinSize = size / 2;
            if (align == TextAnchor.UpperLeft || align == TextAnchor.MiddleCenter) t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        private static readonly Color Ink = new Color(0.08f, 0.1f, 0.22f), Pencil = new Color(0.22f, 0.21f, 0.2f), Typewriter = new Color(0.12f, 0.1f, 0.09f);

        private void Sheet(Material front, Material back, string header, string body, float w, float h, bool ruled)
        {
            Quad(front, w, h, false);
            if (back != null) Quad(back, w, h, true); else Quad(front, w, h, true);
            Write(header, typed, 34, Typewriter, w * 0.82f, h * 0.08f, new Vector2(0f, h * 0.42f), TextAnchor.MiddleLeft);
            Write(body, handwriting, ruled ? 74 : 64, Ink, w * 0.8f, h * 0.8f, new Vector2(0.006f, -h * 0.06f), TextAnchor.UpperLeft);
            _item.localRotation = Quaternion.Euler(4f, -6f, 3f);
        }

        private void Photo(PlacedClue c)
        {
            int i = c.Clue.Id == "clue.extra_figure_photo" ? 0 : c.Clue.Id == "clue.bed_photos" ? 1 : 2;
            float w = 0.16f, h = 0.195f;
            Quad(photos.Length > i ? photos[i] : paper, w, h, false);
            Quad(paperBack, w, h, true);
            Write(c.Clue.Text, handwriting, 70, Pencil, w * 0.84f, h * 0.84f, Vector2.zero, TextAnchor.MiddleCenter, onBack: true);
            _item.localRotation = Quaternion.Euler(3f, 8f, -4f);
        }

        private void Tape(PlacedClue c)
        {
            if (cassette != null)
            {
                var g = Instantiate(cassette, _item);
                foreach (var col in g.GetComponentsInChildren<Collider>()) Destroy(col);
                g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                // fit it to the frame: 0.24 m across its widest side, centred on the turn point
                var rs = g.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    float k = 0.24f / Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
                    var pivot = g.transform.position;
                    g.transform.localScale *= k;
                    g.transform.position = StudioPos - (b.center - pivot) * k;
                }
                _item.localRotation = Quaternion.Euler(14f, -24f, 0f);
            }
            _subtitleText = c.Clue.Text;
            _subtitleT = 0f;
            if (source != null && tapeHiss != null) source.PlayOneShot(tapeHiss, 0.5f);
        }

        // ---------------------------------------------------------------- the screen around it

        private void BuildUi(string title, string hint, string testHint)
        {
            _ui = new GameObject("InspectUI", typeof(RectTransform));
            _ui.transform.SetParent(hud.Canvas, false);
            var root = (RectTransform)_ui.transform;
            Ui.Stretch(root);
            // the whole screen turns the object; nothing behind it moves or looks
            var pad = Ui.Img("Turn", root, null, new Color(0, 0, 0, 0.72f), stretch: true);
            pad.GetComponent<Image>().raycastTarget = true;
            pad.gameObject.AddComponent<Turner>().target = () => _flip < 0f ? _item : null;
            var pic = new GameObject("Object", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            pic.transform.SetParent(root, false);
            Ui.Stretch((RectTransform)pic.transform);
            pic.texture = _rt;
            pic.raycastTarget = false;
            var head = Ui.Label("Title", root, hud.font, title, 30, TextAnchor.MiddleCenter, WardenHud.Amber);
            Ui.Anchor((RectTransform)head.transform, new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(1400, 44));
            var tip = Ui.Label("Hint", root, hud.font, hint, 24, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.55f));
            Ui.Anchor((RectTransform)tip.transform, new Vector2(0.5f, 1f), new Vector2(0, -102), new Vector2(1000, 34));
            var done = Ui.Img("PutAway", root, hud.RoundedSprite, WardenHud.Amber, sliced: true);
            Ui.Anchor(done, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(380, 92));
            var dl = Ui.Label("Label", done, hud.font, "PUT AWAY", 36, TextAnchor.MiddleCenter, new Color(0.08f, 0.06f, 0.03f));
            Ui.Stretch((RectTransform)dl.transform);
            Ui.AddButton(done, Close);
            var turn = Ui.Img("TurnOver", root, hud.RoundedSprite, WardenHud.Glass, sliced: true);
            Ui.Anchor(turn, new Vector2(0.5f, 0f), new Vector2(-420, 90), new Vector2(300, 92));
            var tl = Ui.Label("Label", turn, hud.font, "TURN OVER", 30, TextAnchor.MiddleCenter, WardenHud.Line);
            Ui.Stretch((RectTransform)tl.transform);
            Ui.AddButton(turn, TurnOver);
            _subtitle = Ui.Label("Subtitle", root, typed, "", 32, TextAnchor.MiddleCenter, new Color(0.95f, 0.93f, 0.85f));
            Ui.Anchor((RectTransform)_subtitle.transform, new Vector2(0.5f, 0f), new Vector2(0, 230), new Vector2(1500, 140));
            _subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (!string.IsNullOrEmpty(testHint))
            {
                // what this clue means you can do (owner: "salt on a door, but what do I do with it?")
                var card = Ui.Img("TestIt", root, hud.RoundedSprite, new Color(0.05f, 0.05f, 0.05f, 0.8f), sliced: true);
                Ui.Anchor(card, new Vector2(1f, 0.5f), new Vector2(-290, -40), new Vector2(500, 200));
                var head2 = Ui.Label("Head", card, hud.font, "IF THIS IS TRUE, TEST IT", 24, TextAnchor.UpperLeft, WardenHud.Amber);
                Ui.Anchor((RectTransform)head2.transform, new Vector2(0, 1), new Vector2(250, -34), new Vector2(440, 34));
                var body = Ui.Label("Body", card, hud.font, testHint, 25, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.9f));
                Ui.Anchor((RectTransform)body.transform, new Vector2(0, 1), new Vector2(250, -120), new Vector2(440, 130));
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        public void TurnOver()
        {
            if (_item == null || _flip >= 0f) return;
            _flipFrom = _item.localRotation;
            _flipTo = Quaternion.AngleAxis(180f, Vector3.up) * _flipFrom;
            _flip = 0f;
        }

        private void Update()
        {
            if (_flip >= 0f && _item != null)
            {
                _flip = Mathf.Min(1f, _flip + Time.unscaledDeltaTime * 2.5f);
                _item.localRotation = Quaternion.Slerp(_flipFrom, _flipTo, Mathf.SmoothStep(0f, 1f, _flip));
                if (_flip >= 1f) _flip = -1f;
            }
            if (_subtitle == null || _subtitleText.Length == 0) return;
            _subtitleT += Time.deltaTime;
            int n = Mathf.Min(_subtitleText.Length, (int)(_subtitleT * 28f));     // the tape plays: words appear as spoken
            _subtitle.text = "▶  " + _subtitleText.Substring(0, n);
        }

        public void Close()
        {
            if (_root != null)
            {
                foreach (var r in _root.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.materials) Destroy(m);
                Destroy(_root);
            }
            if (_ui != null) Destroy(_ui);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            _root = _ui = null; _rt = null; _cam = null; _flip = -1f;
            _subtitleText = "";
            Open = false;
        }

        /// <summary>Turns the object with a finger: drag left/right spins it, up/down tips it.</summary>
        private sealed class Turner : MonoBehaviour, IDragHandler
        {
            public System.Func<Transform> target;

            public void OnDrag(PointerEventData e)
            {
                var t = target?.Invoke();
                if (t == null) return;
                float k = 0.35f;
                t.Rotate(Vector3.up, -e.delta.x * k, Space.Self);
                t.Rotate(Vector3.right, e.delta.y * k, Space.World);
            }
        }
    }
}
