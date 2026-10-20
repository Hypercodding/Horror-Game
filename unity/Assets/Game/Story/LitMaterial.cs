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

        // Each Addressables scene bundle carries its own copy of URP Lit: a material made from a copy whose bundle has since
        // unloaded renders magenta (owner QA 2026-10-20: pink props in Today). Forget the copy whenever a scene unloads,
        // so new materials take the one in the scenes that are loaded now.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= Forget;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += Forget;
        }

        private static void Forget(UnityEngine.SceneManagement.Scene s) => _shader = null;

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

        private static Material _plain, _emissive;

        public static Material Make(Color c, float emission = 0f, float smoothness = 0.2f)
        {
            // the player's own URP Lit (Resources/RuntimeLit, never unloads); the scenes' copy only as a fallback
            if (_plain == null) _plain = Resources.Load<Material>("RuntimeLit/M_RuntimeLit");
            if (_emissive == null) _emissive = Resources.Load<Material>("RuntimeLit/M_RuntimeLitEmissive");
            var source = emission > 0f ? (_emissive != null ? _emissive : _plain) : _plain;
            Material m;
            if (source != null) m = new Material(source);
            else { var sh = Shader; m = sh != null ? new Material(sh) : new Material(Shader.Find("Hidden/InternalErrorShader")); }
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
