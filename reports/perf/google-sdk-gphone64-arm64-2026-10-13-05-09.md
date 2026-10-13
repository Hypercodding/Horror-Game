> **Invalid as a measurement.** The host Mac was busy with Blender renders/bakes, .NET tests and Cycles during this emulator run; slow windows match that work. Kept for the allocation result only (0 B/frame for 20 min). Re-run with an idle host.

# Performance — Google sdk_gphone64_arm64 (2026-10-13T05-09-18Z)

Android OS 16 / API-36 (BE2A.250530.026.F3/13894323) · Apple M1 · Vulkan · Unity 6000.3.26f1 · release build · scene `TouchCorridor` · target 30 fps · raw data `reports/perf/raw/2026-10-13T05-09-18Z_TouchCorridor.json`

| Check | Result |
|---|---|
| Session length | 20.0 min |
| **Minutes 10-15: p95 within 35.0 ms** | **FAIL** (worst p95 333.3 ms) |
| Median fps | 25.7 |
| Worst p95 frame time (whole run) | 766.7 ms |
| GC allocation per frame, steady state (after 30 s) | max 0 B, average 0 B (GC.GetTotalMemory delta (approximate)) |
| Peak used memory | 71 MB |
| Draw calls / triangles (max) | 25 / 1159 |
| Thermal | worst status none, max headroom 0.90 |
| Battery used | 0 % |
| Governor actions | 8 |

![google-sdk-gphone64-arm64-2026-10-13-05-09-frametime.png](google-sdk-gphone64-arm64-2026-10-13-05-09-frametime.png)
![google-sdk-gphone64-arm64-2026-10-13-05-09-thermal.png](google-sdk-gphone64-arm64-2026-10-13-05-09-thermal.png)
![google-sdk-gphone64-arm64-2026-10-13-05-09-alloc.png](google-sdk-gphone64-arm64-2026-10-13-05-09-alloc.png)

## Governor actions

| Time | Action |
|---|---|
| 0.0 min | started on Low, scale 0.50, 30 fps |
| 0.6 min | down: RenderScale1 (p95 400.0 ms > budget 33.3 ms) -> level 1, scale 0.45 |
| 0.8 min | down: RenderScale2 (p95 66.7 ms > budget 33.3 ms) -> level 2, scale 0.40 |
| 1.1 min | down: RenderScale3 (p95 66.7 ms > budget 33.3 ms) -> level 3, scale 0.40 |
| 4.2 min | down: FogCards (p95 100.0 ms > budget 33.3 ms) -> level 4, scale 0.40 |
| 4.4 min | down: ParticleCap (p95 166.7 ms > budget 33.3 ms) -> level 5, scale 0.40 |
| 5.1 min | down: ShadowResolution (p95 100.0 ms > budget 33.3 ms) -> level 6, scale 0.40 |
| 5.4 min | down: TeammateShadows (p95 66.7 ms > budget 33.3 ms) -> level 7, scale 0.40 |

## Events

- 0 s: start launch argument -perf
- 0 s: scene DarkCorridor
- 0 s: resume 
- 1204 s: pause 
