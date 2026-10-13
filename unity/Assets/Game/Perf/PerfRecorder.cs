using System;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HollowLaws.Game.Perf
{
    /// <summary>
    /// In-game performance recorder (research/27 Day 26). Per 5 s window: frame time p50/p95/p99, % over budget, CPU/GPU
    /// time, draw calls, triangles, GC bytes per frame, memory, thermal headroom/status, battery, power-save, render scale.
    /// Writes Application.persistentDataPath/perf/&lt;session&gt;.json (pulled by scripts/pull_perf.sh).
    /// The per-frame path allocates nothing: fixed buffers, no strings.
    /// </summary>
    public sealed class PerfRecorder : MonoBehaviour
    {
        public const float WindowS = 5f;
        public const float SensorEveryS = 10f;
        private const int MaxFrames = 1024; // 5 s at up to ~200 fps

        public static PerfRecorder Instance { get; private set; }
        public PerfSession Session { get; private set; }
        public string FilePath { get; private set; }
        /// <summary>Latest completed window (for the overlay and the quality governor).</summary>
        public PerfWindow Last { get; private set; }
        public event Action<PerfWindow> WindowCompleted;

        private readonly float[] _frameMs = new float[MaxFrames];
        private readonly float[] _cpuMs = new float[MaxFrames];
        private readonly float[] _gpuMs = new float[MaxFrames];
        private readonly float[] _sort = new float[MaxFrames];
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private int _frames, _timed;
        private long _gcMax, _gcSum;
        private int _gcSamples;
        private bool _skipAllocSample;
        private int _skipFrames;
        private long _lastTotalMemory;
        private float _windowStart, _nextSensor, _t0;
        private float _headroom = -1f, _battery = -1f;
        private int _thermal = -1;
        private bool _powerSave;

        private ProfilerRecorder _drawCalls, _triangles, _gcAlloc, _usedMemory;

        /// <summary>Write the session JSON to the device (on for -perf runs; off when only the governor needs the numbers).</summary>
        public bool WriteFiles { get; set; } = true;

        public static PerfRecorder Start(string reason, bool writeFiles = true)
        {
            if (Instance != null) { Instance.WriteFiles |= writeFiles; return Instance; }
            var go = new GameObject("PerfRecorder");
            DontDestroyOnLoad(go);
            var r = go.AddComponent<PerfRecorder>();
            r.WriteFiles = writeFiles;
            r.AddEvent("start", reason);
            return r;
        }

        private void Awake()
        {
            Instance = this;
            _t0 = Time.realtimeSinceStartup;
            _drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            _gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _usedMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            Session = new PerfSession
            {
                device = SystemInfo.deviceModel,
                os = SystemInfo.operatingSystem,
                gpu = SystemInfo.graphicsDeviceName,
                graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                unity = Application.unityVersion,
                scene = SceneManager.GetActiveScene().name,
                buildType = Debug.isDebugBuild ? "development" : "release",
                startedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH-mm-ssZ"),
                targetFps = TargetFps(),
                allocationSource = _gcAlloc.Valid ? "profiler: GC Allocated In Frame" : "GC.GetTotalMemory delta (approximate)",
            };
            var dir = Path.Combine(Application.persistentDataPath, "perf");
            FilePath = Path.Combine(dir, $"{Session.startedUtc}_{Session.scene}.json");
            try { Directory.CreateDirectory(dir); } catch (IOException) { /* reported on first write */ }
            _windowStart = Now;
            _lastTotalMemory = GC.GetTotalMemory(false);
            SceneManager.activeSceneChanged += (a, b) => AddEvent("scene", b.name);
        }

        private float Now => Time.realtimeSinceStartup - _t0;

        private static int TargetFps() => Application.targetFrameRate > 0 ? Application.targetFrameRate : 30;

        public void AddEvent(string kind, string detail)
        {
            Session?.events.Add(new PerfEvent { t = Session == null ? 0f : Now, kind = kind, detail = detail });
        }

        private void Update()
        {
            if (_skipFrames > 0) { _skipFrames--; return; }
            if (_frames < MaxFrames)
            {
                _frameMs[_frames] = Time.unscaledDeltaTime * 1000f;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, _timing) > 0 && _timing[0].cpuFrameTime > 0)
                {
                    _cpuMs[_timed] = (float)_timing[0].cpuFrameTime;
                    _gpuMs[_timed] = (float)_timing[0].gpuFrameTime;
                    _timed++;
                }
                _frames++;
            }

            long alloc;
            if (_gcAlloc.Valid) alloc = _gcAlloc.LastValue;
            else
            {
                long total = GC.GetTotalMemory(false);
                alloc = Math.Max(0, total - _lastTotalMemory);
                _lastTotalMemory = total;
            }
            if (_skipAllocSample) _skipAllocSample = false; // the frame after we wrote JSON carries our own allocation
            else
            {
                _gcMax = Math.Max(_gcMax, alloc);
                _gcSum += alloc;
                _gcSamples++;
            }

            float now = Now;
            if (now >= _nextSensor)
            {
                _nextSensor = now + SensorEveryS;
                _headroom = DeviceSensors.ThermalHeadroom();
                _thermal = DeviceSensors.ThermalStatus();
                _powerSave = DeviceSensors.PowerSave();
                _battery = SystemInfo.batteryLevel;
            }
            if (now - _windowStart >= WindowS) CloseWindow(now);
        }

        private void CloseWindow(float now)
        {
            var w = new PerfWindow
            {
                t = now,
                frames = _frames,
                fps = _frames / Mathf.Max(0.001f, now - _windowStart),
                frameP50Ms = Percentile(_frameMs, _frames, 0.50f),
                frameP95Ms = Percentile(_frameMs, _frames, 0.95f),
                frameP99Ms = Percentile(_frameMs, _frames, 0.99f),
                overBudgetPct = OverBudget(1000f / TargetFps()),
                cpuMs = _timed > 0 ? Percentile(_cpuMs, _timed, 0.5f) : -1f,
                gpuMs = _timed > 0 ? Percentile(_gpuMs, _timed, 0.5f) : -1f,
                drawCalls = _drawCalls.Valid ? _drawCalls.LastValue : -1,
                triangles = _triangles.Valid ? _triangles.LastValue : -1,
                gcAllocBytesPerFrameMax = _gcMax,
                gcAllocBytesPerFrameAvg = _gcSamples > 0 ? _gcSum / (float)_gcSamples : 0f,
                usedMemoryMb = _usedMemory.Valid ? _usedMemory.LastValue / (1024 * 1024) : -1,
                thermalHeadroom = _headroom,
                thermalStatus = _thermal,
                battery = _battery,
                powerSave = _powerSave,
                renderScale = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u ? u.renderScale : 1f,
                qualityLevel = QualitySettings.GetQualityLevel(),
            };
            Session.windows.Add(w);
            Last = w;
            _frames = _timed = 0;
            _gcMax = _gcSum = 0;
            _gcSamples = 0;
            _windowStart = now;
            WindowCompleted?.Invoke(w);
            Flush();
        }

        private float OverBudget(float budgetMs)
        {
            if (_frames == 0) return 0f;
            int over = 0;
            for (int i = 0; i < _frames; i++) if (_frameMs[i] > budgetMs * 1.05f) over++;
            return 100f * over / _frames;
        }

        private float Percentile(float[] src, int n, float p)
        {
            if (n == 0) return 0f;
            Array.Copy(src, _sort, n);
            Array.Sort(_sort, 0, n);
            return _sort[Mathf.Clamp(Mathf.CeilToInt(p * n) - 1, 0, n - 1)];
        }

        public void Flush()
        {
            if (Session == null || !WriteFiles) return;
            File.WriteAllText(FilePath, JsonUtility.ToJson(Session, true));
            _skipAllocSample = true;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) { AddEvent("pause", ""); Flush(); return; }
            // resumed: the paused time would count as one giant frame, so drop the interrupted window and start afresh
            AddEvent("resume", "");
            _frames = _timed = 0;
            _gcMax = _gcSum = 0;
            _gcSamples = 0;
            _skipFrames = 2;
            _windowStart = Now;
        }

        private void OnApplicationQuit() => Flush();

        private void OnDestroy()
        {
            _drawCalls.Dispose(); _triangles.Dispose(); _gcAlloc.Dispose(); _usedMemory.Dispose();
            if (Instance == this) Instance = null;
        }
    }
}
