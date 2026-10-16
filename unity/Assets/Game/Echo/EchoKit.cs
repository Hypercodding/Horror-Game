using UnityEngine;

namespace HollowLaws.Game.Echo
{
    /// <summary>
    /// Small runtime-built greybox pieces for the Echo's presentation (no prefabs, no scene edits: CLAUDE.md rule 1). On a
    /// phone the URP Lit shader lives in the map's bundle, where Shader.Find cannot see it: the shader is taken from a
    /// material already in the loaded scene, Shader.Find is only the fallback (as the story stand-ins do).
    /// </summary>
    public static class EchoKit
    {
        private const string Lit = "Universal Render Pipeline/Lit";
        private static Shader _shader;
        private static Font _font;

        public static Shader Shader
        {
            get
            {
                if (_shader != null) return _shader;
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    var m = r.sharedMaterial;
                    if (m != null && m.shader != null && m.shader.name == Lit) { _shader = m.shader; return _shader; }
                }
                _shader = Shader.Find(Lit);
                if (_shader == null) _shader = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (_shader == null) _shader = Shader.Find("Standard");
                return _shader;
            }
        }

        public static Font Font => _font != null ? _font : _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Material Mat(Color c, float emission = 0f, float smoothness = 0.2f, float metallic = 0f)
        {
            var sh = Shader;
            var m = sh != null ? new Material(sh) : new Material(Shader.Find("Hidden/InternalErrorShader"));
            m.SetColor("_BaseColor", c);
            m.color = c;
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            return m;
        }

        /// <summary>A primitive with no collider (the sim decides who is where; nothing here blocks the Warden).</summary>
        public static Transform Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        public static TextMesh Tag(Transform parent, string text, float height)
        {
            var t = new GameObject("Tag");
            t.transform.SetParent(parent, false);
            t.transform.localPosition = new Vector3(0, height, 0);
            var tm = t.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = 0.05f;
            tm.fontSize = 48;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 0.92f, 0.78f, 0.9f);
            tm.font = Font;
            t.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            return tm;
        }

        /// <summary>Which wall of a room's rectangle a point lies on: the direction into the room.</summary>
        public static Vector3 Inward(float px, float py, float x, float y, float w, float d)
        {
            float l = Mathf.Abs(px - x), rt = Mathf.Abs(px - (x + w)), b = Mathf.Abs(py - y), t = Mathf.Abs(py - (y + d));
            float m = Mathf.Min(Mathf.Min(l, rt), Mathf.Min(b, t));
            return m == l ? Vector3.right : m == rt ? Vector3.left : m == b ? Vector3.forward : Vector3.back;
        }
    }
}
