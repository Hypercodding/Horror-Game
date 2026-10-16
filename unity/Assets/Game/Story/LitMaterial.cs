using UnityEngine;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// Runtime materials for greybox stand-ins and cards. On a phone the URP Lit shader lives in the map's bundle, where
    /// Shader.Find cannot see it (the first device run threw "Value cannot be null. Parameter name: shader"), so the
    /// shader is taken from a material already in the loaded scene, and Shader.Find is only the fallback.
    /// </summary>
    public static class LitMaterial
    {
        private const string Lit = "Universal Render Pipeline/Lit";
        private static Shader _shader;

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

        public static Material Make(Color c, float emission = 0f, float smoothness = 0.2f)
        {
            var sh = Shader;
            var m = sh != null ? new Material(sh) : new Material(Shader.Find("Hidden/InternalErrorShader"));
            m.SetColor("_BaseColor", c);
            m.color = c;
            m.SetFloat("_Smoothness", smoothness);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            return m;
        }
    }
}
