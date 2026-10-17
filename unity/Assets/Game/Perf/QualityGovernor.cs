using HollowLaws.Game.Presentation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowLaws.Game.Perf
{
    /// <summary>
    /// Applies GovernorLogic decisions every 5 s window from the PerfRecorder (research/27 Day 27). Works on a runtime copy
    /// of the tier's URP asset, so the project's settings files are never changed. Every action is logged to the perf
    /// JSON ("governor" events) and to the console, and shown on the overlay.
    /// </summary>
    public sealed class QualityGovernor : MonoBehaviour
    {
        public static QualityGovernor Instance { get; private set; }
        public GovernorLogic Logic { get; } = new GovernorLogic();
        public string LastAction { get; private set; } = "none";
        public static float ParticleCap { get; private set; } = 1f; // read by particle systems when they exist

        private UniversalRenderPipelineAsset _asset;
        private float _baseScale;
        private int _baseShadowRes;
        private int _baseFps;

        public static QualityGovernor Start()
        {
            if (Instance != null) return Instance;
            var recorder = PerfRecorder.Instance != null ? PerfRecorder.Instance : PerfRecorder.Start("governor", writeFiles: false);
            var g = recorder.gameObject.AddComponent<QualityGovernor>();
            return g;
        }

        private int _tier = -1;
        private RenderPipelineAsset[] _originals;

        private void Awake()
        {
            Instance = this;
            // QualitySettings.renderPipeline IS the tier's slot in the quality settings: remember every tier's own asset,
            // govern copies of them, and put the originals back when we stop (in the editor these slots can persist)
            _originals = new RenderPipelineAsset[QualitySettings.names.Length];
            for (int i = 0; i < _originals.Length; i++) _originals[i] = QualitySettings.GetRenderPipelineAssetAt(i);
            _baseFps = Application.targetFrameRate > 0 ? Application.targetFrameRate : 30;
            Logic.FrameRateStepAllowed = _baseFps > 30;
            Bind();
            PerfRecorder.Instance.WindowCompleted += OnWindow;
            PerfRecorder.Instance.AddEvent("governor", $"started on {QualitySettings.names[_tier]}, scale {_baseScale:0.00}, {_baseFps} fps");
        }

        private void Update()
        {
            // the tier can change (settings, tests): always govern a runtime copy of the active tier, never the project asset
            if (QualitySettings.GetQualityLevel() != _tier) { Bind(); ApplyLevel(); }
        }

        private void Bind()
        {
            RestoreSlot();
            _tier = QualitySettings.GetQualityLevel();
            var tierAsset = _originals[_tier] as UniversalRenderPipelineAsset;
            if (tierAsset == null) { _asset = null; return; }
            _asset = Instantiate(tierAsset);
            _asset.name = tierAsset.name + " (governed)";
            QualitySettings.renderPipeline = _asset;
            _baseScale = tierAsset.renderScale;
            _baseShadowRes = tierAsset.additionalLightsShadowmapResolution;
        }

        private void RestoreSlot()
        {
            if (_tier >= 0 && _tier < _originals.Length && QualitySettings.GetQualityLevel() == _tier)
                QualitySettings.renderPipeline = _originals[_tier];
            else if (_tier >= 0)
                for (int i = 0; i < _originals.Length; i++)
                    if (QualitySettings.GetRenderPipelineAssetAt(i) == _asset)
                    {
                        int keep = QualitySettings.GetQualityLevel();
                        QualitySettings.SetQualityLevel(i, false);
                        QualitySettings.renderPipeline = _originals[i];
                        QualitySettings.SetQualityLevel(keep, false);
                    }
            if (_asset != null) Destroy(_asset);
            _asset = null;
        }

        private void OnDestroy()
        {
            RestoreSlot();
            Application.targetFrameRate = _baseFps;
            TierLightBudget.GovernorFogCardFraction = 1f;
            TierLightBudget.GovernorTeammateShadows = true;
            if (PerfRecorder.Instance != null) PerfRecorder.Instance.WindowCompleted -= OnWindow;
            if (Instance == this) Instance = null;
        }

        private void OnWindow(PerfWindow w)
        {
            var decision = Logic.Decide(new GovernorLogic.Window
            {
                P95Ms = w.frameP95Ms,
                BudgetMs = 1000f / (Application.targetFrameRate > 0 ? Application.targetFrameRate : 30),
                ThermalHeadroom = w.thermalHeadroom,
                ThermalStatus = w.thermalStatus,
                PowerSave = w.powerSave,
            });
            if (decision == null) return;
            var (rung, down, reason) = decision.Value;
            ApplyLevel();
            LastAction = $"{(down ? "down" : "up")}: {rung} ({reason})";
            PerfRecorder.Instance.AddEvent("governor", LastAction + $" -> level {Logic.Level}, scale {(_asset != null ? _asset.renderScale : 1f):0.00}");
            Debug.Log("[Governor] " + LastAction);
        }

        /// <summary>An Android emulator (the owner's review device) is never a performance test: its software-ish GPU runs at
        /// 12-30 fps on any tier, and dropping the resolution made the picture soft and grainy (owner QA 2026-10-17). There
        /// the governor still steps every other knob but keeps the tier's full render scale. -keepres forces the same.</summary>
        public static bool KeepResolution =>
            SystemInfo.deviceModel.Contains("sdk_gphone") || SystemInfo.deviceModel.Contains("Emulator") ||
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-keepres") >= 0;

        /// <summary>Set every knob from the current ladder level (idempotent, so stepping up just re-applies).</summary>
        public void ApplyLevel()
        {
            int level = Logic.Level;
            if (_asset != null)
            {
                int scaleSteps = KeepResolution ? 0 : Mathf.Min(level, 3);
                _asset.renderScale = Mathf.Max(0.4f, _baseScale * (1f - 0.1f * scaleSteps));
                _asset.additionalLightsShadowmapResolution = level > 5 ? Mathf.Max(256, _baseShadowRes / 2) : _baseShadowRes;
            }
            TierLightBudget.GovernorFogCardFraction = level > 3 ? 0.5f : 1f;
            ParticleCap = level > 4 ? 0.5f : 1f;
            TierLightBudget.GovernorTeammateShadows = level <= 6;
            Application.targetFrameRate = level > 7 ? 30 : _baseFps;
            TierLightBudget.ReapplyAll();
        }

        /// <summary>Test and debug hook: force a level directly.</summary>
        public void ForceLevel(int level)
        {
            Logic.Force(level);
            ApplyLevel();
        }
    }

    /// <summary>Two-line debug overlay: tier, fps, scale, governor level and last action. Updates twice a second.</summary>
    public sealed class PerfOverlay : MonoBehaviour
    {
        private Text _text;
        private float _next;

        public static void Show()
        {
            if (FindAnyObjectByType<PerfOverlay>() != null) return;
            var go = new GameObject("PerfOverlay", typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1f;
            var t = new GameObject("Text", typeof(RectTransform), typeof(Text));
            t.transform.SetParent(go.transform, false);
            var rt = (RectTransform)t.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0); rt.pivot = new Vector2(0, 0);
            rt.anchoredPosition = new Vector2(24, 20); rt.sizeDelta = new Vector2(1400, 70);
            var text = t.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 22; text.color = new Color(1, 1, 1, 0.6f); text.raycastTarget = false;
            go.AddComponent<PerfOverlay>()._text = text;
        }

        private void Update()
        {
            if (Time.unscaledTime < _next) return; // debug overlay: a string twice a second is acceptable
            _next = Time.unscaledTime + 0.5f;
            var r = PerfRecorder.Instance != null ? PerfRecorder.Instance.Last : null;
            var g = QualityGovernor.Instance;
            float scale = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u ? u.renderScale : 1f;
            _text.text = $"{QualitySettings.names[QualitySettings.GetQualityLevel()]}  scale {scale:0.00}  " +
                         (r != null ? $"p95 {r.frameP95Ms:0.0} ms  {r.fps:0} fps  gpu {r.gpuMs:0.0} ms  heat {r.thermalHeadroom:0.00}" : "measuring...") +
                         $"\ngovernor level {(g != null ? g.Logic.Level : 0)}  last: {(g != null ? g.LastAction : "off")}";
        }
    }
}
