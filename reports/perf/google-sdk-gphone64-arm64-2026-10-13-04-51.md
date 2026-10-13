# Performance — Google sdk_gphone64_arm64 (2026-10-13T04-51-14Z)

Android OS 16 / API-36 (BE2A.250530.026.F3/13894323) · Apple M1 · Vulkan · Unity 6000.3.26f1 · release build · scene `TouchCorridor` · target 30 fps · raw data `reports/perf/raw/2026-10-13T04-51-14Z_TouchCorridor.json`

| Check | Result |
|---|---|
| Session length | 3.0 min |
| **Minutes 10-15: p95 within 35.0 ms** | **n/a** |
| Median fps | 30.0 |
| Worst p95 frame time (whole run) | 66.7 ms |
| GC allocation per frame, steady state (after 30 s) | max 44.0 KB, average 71 B (GC.GetTotalMemory delta (approximate)) |
| Peak used memory | 71 MB |
| Draw calls / triangles (max) | 26 / 1351 |
| Thermal | worst status none, max headroom 0.90 |
| Battery used | 0 % |
| Governor actions | 8 |

![google-sdk-gphone64-arm64-2026-10-13-04-51-frametime.png](google-sdk-gphone64-arm64-2026-10-13-04-51-frametime.png)
![google-sdk-gphone64-arm64-2026-10-13-04-51-thermal.png](google-sdk-gphone64-arm64-2026-10-13-04-51-thermal.png)
![google-sdk-gphone64-arm64-2026-10-13-04-51-alloc.png](google-sdk-gphone64-arm64-2026-10-13-04-51-alloc.png)

## Governor actions

| Time | Action |
|---|---|
| 0.0 min | started on Low, scale 0.50, 30 fps |
| 0.1 min | down: RenderScale1 (thermal headroom 0.90) -> level 1, scale 0.45 |
| 0.3 min | down: RenderScale2 (thermal headroom 0.90) -> level 2, scale 0.40 |
| 0.6 min | down: RenderScale3 (thermal headroom 0.90) -> level 3, scale 0.40 |
| 0.8 min | down: FogCards (thermal headroom 0.90) -> level 4, scale 0.40 |
| 1.1 min | down: ParticleCap (thermal headroom 0.90) -> level 5, scale 0.40 |
| 1.3 min | down: ShadowResolution (thermal headroom 0.90) -> level 6, scale 0.40 |
| 1.6 min | down: TeammateShadows (thermal headroom 0.90) -> level 7, scale 0.40 |

## Events

- 0 s: start launch argument -perf
- 0 s: scene DarkCorridor
- 182 s: pause 
