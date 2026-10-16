using System.Collections.Generic;
using UnityEngine;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// The desk's 1960s rotary phone (research/31 §8; built by Editor/Story/OfficeStoryProps, greybox until P6): when a
    /// story call waits it rings in double bursts and the handset rattles in its cradle. The ring is synthesised here
    /// (two mixed tones, the classic cadence), so no recording ships. Presentation only: OfficeStory decides when.
    /// </summary>
    public sealed class DeskPhone : MonoBehaviour
    {
        public Transform handset;
        public AudioSource source;

        public bool Ringing { get; private set; }
        private Vector3 _rest;
        private float _since;
        private static AudioClip _ring;

        private void Awake()
        {
            if (handset != null) _rest = handset.localPosition;
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.spatialBlend = 0.6f;
                source.playOnAwake = false;
                source.loop = true;
                source.volume = 0.55f;
            }
        }

        public void Ring(bool on)
        {
            if (Ringing == on) return;
            Ringing = on;
            _since = 0f;
            if (on) { source.clip = RingClip(); source.loop = true; source.Play(); }
            else
            {
                source.Stop();
                if (handset != null) handset.localPosition = _rest;
            }
        }

        private void Update()
        {
            if (!Ringing || handset == null) return;
            _since += Time.unscaledDeltaTime;
            // in a burst (0.4 s on, 0.2 off, 0.4 on, 2 s off) the handset buzzes a few millimetres in the cradle
            float t = _since % 3f;
            bool burst = t < 0.4f || (t > 0.6f && t < 1.0f);
            handset.localPosition = _rest + (burst ? new Vector3(Mathf.Sin(_since * 160f) * 0.0015f, Mathf.Abs(Mathf.Sin(_since * 90f)) * 0.002f, 0f) : Vector3.zero);
        }

        /// <summary>A three-second loop: 400 + 450 Hz in two 0.4 s bursts, the rest silence.</summary>
        private static AudioClip RingClip()
        {
            if (_ring != null) return _ring;
            const int rate = 22050;
            int n = rate * 3;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                bool on = t < 0.4f || (t > 0.6f && t < 1.0f);
                if (!on) continue;
                float env = Mathf.Min(1f, Mathf.Min(t % 0.6f, 0.4f - (t % 0.6f)) * 60f);
                float bell = Mathf.Sin(2f * Mathf.PI * 400f * t) + Mathf.Sin(2f * Mathf.PI * 450f * t);
                float clatter = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 20f * t)) * 0.25f;                  // the hammer between the gongs
                data[i] = (bell * 0.35f + clatter * 0.08f) * Mathf.Clamp01(env);
            }
            _ring = AudioClip.Create("ring_synth", n, 1, rate, false);
            _ring.SetData(data, 0);
            return _ring;
        }
    }

    /// <summary>The evening paper on the desk: its headline (per outcome, from the case text) printed on the page.</summary>
    public sealed class DeskNewspaper : MonoBehaviour
    {
        public TextMesh headline;
        public TextMesh masthead;

        public string Shown => headline != null ? headline.text : "";

        public void Show(string text)
        {
            if (headline == null) return;
            headline.text = Wrap(text ?? "", 18);
        }

        /// <summary>Breaks a headline into lines of about <paramref name="width"/> letters (a TextMesh does not wrap).</summary>
        public static string Wrap(string s, int width)
        {
            var words = s.Split(' ');
            var sb = new System.Text.StringBuilder();
            int line = 0;
            foreach (var w in words)
            {
                if (line > 0 && line + 1 + w.Length > width) { sb.Append('\n'); line = 0; }
                else if (line > 0) { sb.Append(' '); line++; }
                sb.Append(w);
                line += w.Length;
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// The case board as the evidence board (research/31 §2): after Tomorrow, a card per clue read is pinned on the cork
    /// (greybox cards with the clue's words until P6's photographs). Placed on the Board hotspot's cork at runtime.
    /// </summary>
    public sealed class BoardEvidence : MonoBehaviour
    {
        private readonly List<GameObject> _cards = new List<GameObject>();
        private Material _card, _key;

        public int Pinned => _cards.Count;

        public void Pin(IList<(string text, bool key)> clues)
        {
            foreach (var c in _cards) Destroy(c);
            _cards.Clear();
            if (_card == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                _card = new Material(sh); _card.SetColor("_BaseColor", new Color(0.86f, 0.82f, 0.7f));
                _key = new Material(sh); _key.SetColor("_BaseColor", new Color(0.92f, 0.78f, 0.55f));
            }
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            const int cols = 4;
            for (int i = 0; i < clues.Count && i < 12; i++)
            {
                int cx = i % cols, cy = i / cols;
                var card = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(card.GetComponent<Collider>());
                card.name = "Evidence" + i;
                card.transform.SetParent(transform, false);
                card.transform.localPosition = new Vector3(-0.55f + cx * 0.37f, 0.83f - cy * 0.3f, -0.03f);
                card.transform.localRotation = Quaternion.Euler(0f, 0f, (i * 37 % 9) - 4f);   // a quad shows its face to -Z: the room
                card.transform.localScale = new Vector3(0.3f, 0.24f, 1f);
                card.GetComponent<MeshRenderer>().sharedMaterial = clues[i].key ? _key : _card;
                var t = new GameObject("Text");
                t.transform.SetParent(card.transform, false);
                t.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                t.transform.localRotation = Quaternion.identity;
                t.transform.localScale = new Vector3(1f / 0.3f, 1f / 0.24f, 1f) * 0.01f;
                var tm = t.AddComponent<TextMesh>();
                tm.font = font;
                tm.text = DeskNewspaper.Wrap(clues[i].text, 26);
                tm.fontSize = 24;
                tm.characterSize = 0.55f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.12f, 0.1f, 0.08f);
                t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                _cards.Add(card);
            }
        }
    }
}
