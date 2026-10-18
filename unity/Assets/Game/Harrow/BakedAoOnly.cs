using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HollowLaws.Game.Harrow
{
    /// <summary>
    /// Harrow Court's lightmaps already carry baked ambient occlusion, so screen-space AO on top doubled every corner into
    /// a thick black halo and crawled over the floors as the camera moved (emulator QA 2026-10-18: "glitches on the floor
    /// when I walk", rooms brown and dirty). SSAO stays on for the other maps (Saltmarsh has no bake); while a Harrow
    /// runtime is loaded it is switched off on the current pipeline's renderers, and switched back on when it goes.
    /// </summary>
    public static class BakedAoOnly
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            SceneManager.sceneUnloaded -= OnUnloaded;
            SceneManager.sceneUnloaded += OnUnloaded;
            QualitySettings.activeQualityLevelChanged -= OnQuality;   // another tier has its own renderer (and SSAO)
            QualitySettings.activeQualityLevelChanged += OnQuality;
            Apply();
        }

        private static void OnLoaded(Scene s, LoadSceneMode m) => Apply();
        private static void OnUnloaded(Scene s) => Apply();
        private static void OnQuality(int from, int to) => Apply();

        /// <summary>SSAO on unless Harrow is up. Called on scene changes only, never per frame.</summary>
        public static void Apply()
        {
            bool harrow = HarrowRuntime.Instance != null;
            if (!(QualitySettings.renderPipeline is UniversalRenderPipelineAsset asset))
                asset = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null) return;
            foreach (var data in asset.rendererDataList)
            {
                if (data == null) continue;
                foreach (var f in data.rendererFeatures)
                    if (f is ScreenSpaceAmbientOcclusion && f.isActive == harrow) f.SetActive(!harrow);
            }
        }
    }
}
