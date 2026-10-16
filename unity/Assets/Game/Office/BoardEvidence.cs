using System.Collections.Generic;
using UnityEngine;

namespace HollowLaws.Game.Office
{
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
