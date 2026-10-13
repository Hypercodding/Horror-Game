# Performance — Google sdk_gphone64_arm64 (2026-10-13T05-52-22Z)

Android OS 16 / API-36 (BE2A.250530.026.F3/13894323) · Apple M1 · Vulkan · Unity 6000.3.26f1 · release build · scene `Boot` · target 30 fps · raw data `reports/perf/raw/2026-10-13T05-52-22Z_Boot.json`

| Check | Result |
|---|---|
| Session length | 20.0 min |
| **Minutes 10-15: p95 within 35.0 ms** | **FAIL** (worst p95 13716.7 ms) |
| Median fps | 23.0 |
| Worst p95 frame time (whole run) | 13716.7 ms |
| GC allocation per frame, steady state (after 30 s) | max 0 B, average 0 B (GC.GetTotalMemory delta (approximate)) |
| Peak used memory | 90 MB |
| Draw calls / triangles (max) | 44 / 2218 |
| Thermal | worst status none, max headroom 0.90 |
| Battery used | 0 % |
| Governor actions | 8 |

![google-sdk-gphone64-arm64-2026-10-13-05-52-frametime.png](google-sdk-gphone64-arm64-2026-10-13-05-52-frametime.png)
![google-sdk-gphone64-arm64-2026-10-13-05-52-thermal.png](google-sdk-gphone64-arm64-2026-10-13-05-52-thermal.png)
![google-sdk-gphone64-arm64-2026-10-13-05-52-alloc.png](google-sdk-gphone64-arm64-2026-10-13-05-52-alloc.png)

## Governor actions

| Time | Action |
|---|---|
| 0.0 min | started on Low, scale 0.50, 30 fps |
| 0.1 min | down: RenderScale1 (p95 100.0 ms > budget 33.3 ms) -> level 1, scale 0.45 |
| 0.3 min | down: RenderScale2 (p95 66.7 ms > budget 33.3 ms) -> level 2, scale 0.40 |
| 0.6 min | down: RenderScale3 (p95 100.0 ms > budget 33.3 ms) -> level 3, scale 0.40 |
| 0.8 min | down: FogCards (p95 100.0 ms > budget 33.3 ms) -> level 4, scale 0.40 |
| 1.1 min | down: ParticleCap (p95 66.7 ms > budget 33.3 ms) -> level 5, scale 0.40 |
| 1.3 min | down: ShadowResolution (p95 66.7 ms > budget 33.3 ms) -> level 6, scale 0.40 |
| 1.6 min | down: TeammateShadows (p95 66.7 ms > budget 33.3 ms) -> level 7, scale 0.40 |

## Events

- 0 s: start launch argument -perf
- 0 s: resume 
- 1 s: scene DarkCorridor
- 1202 s: pause 
