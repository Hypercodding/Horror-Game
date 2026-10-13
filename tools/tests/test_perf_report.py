from tools.hl.perf_report import render, summarise


def session(p95_late: float) -> dict:
    windows = []
    for i in range(1, 200):  # 5 s windows up to ~16.6 min
        t = i * 5.0
        windows.append({
            "t": t, "frames": 150, "fps": 30.0, "frameP50Ms": 33.3, "frameP95Ms": p95_late if t >= 600 else 34.0,
            "frameP99Ms": 36.0, "overBudgetPct": 1.0, "cpuMs": 12.0, "gpuMs": 20.0, "drawCalls": 120, "triangles": 90000,
            "gcAllocBytesPerFrameMax": 512 if t < 30 else 0, "gcAllocBytesPerFrameAvg": 10.0 if t < 30 else 0.0,
            "usedMemoryMb": 210, "thermalHeadroom": min(1.2, t / 900), "thermalStatus": 1, "battery": 1 - t / 9000,
            "powerSave": False, "renderScale": 0.5, "qualityLevel": 0,
        })
    return {"device": "Test Phone A16", "os": "Android 15", "gpu": "Mali", "graphicsApi": "Vulkan", "unity": "6000.3",
            "scene": "DarkCorridor", "buildType": "release", "startedUtc": "2026-10-13T10-00-00Z", "targetFps": 30,
            "allocationSource": "profiler", "windows": windows,
            "events": [{"t": 650.0, "kind": "governor", "detail": "down: RenderScale1 (p95 40.0 ms > budget 33.3 ms)"}]}


def test_minutes_10_to_15_pass_and_fail():
    assert summarise(session(34.5))["soak_pass"] is True    # within 33.3 ms + 5 %
    assert summarise(session(40.0))["soak_pass"] is False


def test_steady_state_ignores_the_first_30_seconds():
    assert summarise(session(34.0))["gc_max_steady"] == 0


def test_report_and_charts_are_written(tmp_path):
    md = render(session(40.0), tmp_path / "raw.json", tmp_path)
    text = md.read_text()
    assert "**FAIL**" in text and "RenderScale1" in text
    assert len(list(tmp_path.glob("*.png"))) == 3
