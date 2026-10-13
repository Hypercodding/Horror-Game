using System;
using System.Collections.Generic;

namespace HollowLaws.Game.Perf
{
    /// <summary>One performance session, written as JSON to the device (research/27 Day 26).</summary>
    [Serializable]
    public sealed class PerfSession
    {
        public string device;
        public string os;
        public string gpu;
        public string graphicsApi;
        public string unity;
        public string scene;
        public string buildType;
        public string startedUtc;
        public int targetFps;
        public string allocationSource;
        public List<PerfWindow> windows = new List<PerfWindow>();
        public List<PerfEvent> events = new List<PerfEvent>();
    }

    /// <summary>Aggregates for one 5-second window.</summary>
    [Serializable]
    public sealed class PerfWindow
    {
        public float t;                 // seconds since the session started (window end)
        public int frames;
        public float fps;
        public float frameP50Ms, frameP95Ms, frameP99Ms;
        public float overBudgetPct;     // frames slower than 1000 / targetFps
        public float cpuMs = -1, gpuMs = -1;  // FrameTimingManager medians, -1 when the device does not report them
        public long drawCalls = -1, triangles = -1;
        public long gcAllocBytesPerFrameMax = -1;
        public float gcAllocBytesPerFrameAvg = -1;
        public long usedMemoryMb = -1;
        public float thermalHeadroom = -1;    // Android getThermalHeadroom(10): 1.0 = throttling starts
        public int thermalStatus = -1;        // Android PowerManager THERMAL_STATUS_*
        public float battery = -1;
        public bool powerSave;
        public float renderScale;
        public int qualityLevel;
    }

    /// <summary>Something that happened (governor action, scene change, note).</summary>
    [Serializable]
    public sealed class PerfEvent
    {
        public float t;
        public string kind;
        public string detail;
    }
}
