# 07 — Mobile Performance Strategy

**Stage:** 7 · **Date:** 2026-10-06 · **Gate:** 🟡 (budgets are starting hypotheses; they must be re-baselined after the first device capture)
**Full evidence:** `raw/stage6_7_hardware_performance.md` (Part B). The brief also asked for `MOBILE_PERFORMANCE_STRATEGY.md`; this file is that document.

## 1. Principles (each rests on cited facts)
1. **Budget for the phone once it is hot, not when it is cool.** Unity recommends leaving about **35% of each frame idle** on mobile (FACT). That leaves about 21.7 ms of work per frame at 30 fps and 10.8 ms at 60 fps.
2. **Memory bandwidth is the main currency on mobile.** Every full-screen pass reads and writes the whole frame. On tile-based mobile GPUs, **4× MSAA resolved on-chip costs about 3% bandwidth, while a separate resolve pass cost about 20% of the power budget** in Arm's sample (FACT, Khronos Vulkan Samples on Mali).
3. **Use forward rendering (Forward+ on mid/high), not deferred**, with baked lighting and probes.
4. **Fear comes from information limits, not expensive effects** (horror pillar P6). Grain and vignette are nearly free and hide upscaling and banding.

## 2. Per-tier budgets (STARTING HYPOTHESES, INFERENCE)

| Budget | LOW | MID | HIGH |
|---|---|---|---|
| Frame rate | 30 locked | 30 (60 optional) | 60 (90/120 optional) |
| Internal render scale | ~0.5 | ~0.67 | 0.8–1.0 |
| Draw calls (after batching) | ≤150 | ≤250 | ≤400 |
| Visible triangles (incl. shadows) | ≤150k | ≤300k | ≤500k |
| Realtime lights / lights casting shadows | 1–3 / **0** | ≤5 / **1** | ≤6 / **2–3** |
| MSAA | off | 2–4× on-tile | 4× on-tile |
| Post-processing | one merged pass: tonemap + LUT + vignette + grain | + low-res bloom, chromatic aberration | + bloom, optional upscaler |
| Fog | fog computed in shaders + ≤3 fog cards | + flashlight cone meshes, ≤6 cards | + optional low-res volumetric fog |
| Average overdraw | ≤2.0× | ≤2.5× | ≤3.0× |
| Texture memory | ≤250 MB | ≤450 MB | ≤700 MB |
| Total app memory | ≤1.2 GB | ≤1.8 GB | ≤2.5 GB |
| Player character / monster (LOD0 triangles) | 8–12k / 12–15k | 15–20k / 20–30k | 25–35k / 40–50k |
| Bones per character | ≤50 | ≤75 | ≤100 |
| Monster AI cost on the server/host | ≤1 ms | ≤1 ms | ≤1 ms |
| Network + voice per client | ≤ ~120 kb/s down | same | same |
| Load time to match | ≤20 s | ≤15 s | ≤10 s |
| Garbage-collected allocations per frame | **0** | **0** | **0** |

## 3. Optimise from day one (expensive to retrofit later)
1. A **tier system**: auto-detect on first launch (a short benchmark plus a device list), with a user override.
2. The **rendering setup**: forward/Forward+, MSAA resolved on-chip, a single merged post pass, no unnecessary depth or colour copies.
3. A **whitelist of 6–10 master shaders**, variant stripping, and a build check in CI that catches shader-variant growth.
4. The **fog stack**:
   - fog computed in every opaque shader
   - flashlight cone meshes
   - authored light-shaft cards
   - fog cards capped by screen coverage
   - an overdraw debug view
5. **Baked lighting and probes**, plus a validation script that counts realtime and shadow-casting lights in each scene.
6. A **zero-allocation gameplay loop** with object pools and an automated allocation test.
7. **Telemetry and benchmark scenes** from the first prototype.
8. **Decide which device runs the monster AI.** With a dedicated server, the server runs it. With Photon Shared Mode (the recommended stack in `12_MULTIPLAYER_ARCHITECTURE.md`), one player's phone runs it. In that case **the AI must fit in ≤1 ms on a LOW-tier phone**, and the game should pick the strongest phone as master. Test this in the networking spike.
9. **Texture import presets** (ASTC per asset class) and **asset delivery layout**: a small base install, with maps delivered as add-on packs.

## 4. What can wait until after the vertical slice
- LOD/HLOD fine-tuning and animation LOD thresholds.
- Per-device overrides.
- 90/120 Hz mode, temporal upscalers, and volumetric fog for high-end phones.
- Mesh compression, vertex-format squeezing, and audio memory tuning.
- Tuning the dynamic-quality governor's thresholds.

## 5. NEVER allow these to become expensive (hard CI gates)

| Risk | Gate |
|---|---|
| Overdraw from fog, particles and transparent VFX | Average ≤2–3× by tier; no pixel with more than 6 transparent layers |
| Realtime lights that cast shadows | 0 / 1 / 3 by tier |
| Shader variants | No growth above 10% per change without sign-off |
| Memory allocated every frame during gameplay | 0 bytes |
| Peak memory | Under the per-tier cap |
| Separate MSAA resolves or extra full-screen passes | 0 resolves; full-screen passes capped per tier |
| Synchronous loads or shader compiles during a match | 0 hitches over 50 ms. **A hitch when the monster appears ruins the scare.** |
| Unbounded spawns (VFX, decals, audio voices) | Hard caps plus pools |

## 6. Horror-specific performance rules
- **Spend the shadow budget on the monster first.** On mid tier and up, the monster always casts a shadow from your own flashlight; it is the most valuable horror readability feature.
- **Supernatural light flicker** animates the intensity of baked or mixed lights and emissive materials. It never adds new realtime lights.
- **Apparition dissolves** use dithered or alpha-tested effects, never large transparent sheets.
- **Teammates' flashlights** beyond about 10 m become cone meshes plus decals, not real lights.
- **The fog distance doubles as the far clipping plane** (about 30–40 m on LOW).
- **Level design that breaks sight lines with corners and doors** is good for horror pacing and good for occlusion culling. One design choice serves both.

## 7. Dynamic quality governor (INFERENCE, engine-agnostic)
- **Inputs:**
  - 95th-percentile frame time over 5 s
  - whether the CPU or GPU is the bottleneck
  - Android thermal headroom, polled at most every 10 s (FACT: Android's thresholds are >0.85 prepare, >0.95 reduce, >1.0 reduce immediately)
  - iOS `thermalState`
  - battery level and low-power mode
- **Actions, least visible first:**
  1. Lower render scale.
  2. Reduce fog cards.
  3. Lower the particle cap.
  4. Lower shadow resolution.
  5. Reduce the number of shadowed lights.
  6. Drop one frame-rate step.
- **Never drop below 30 fps.** Never touch the monster's silhouette or the player's flashlight.
- In Unity, the Adaptive Performance package provides most of these controls (FACT).

## 8. Automated testing (something Claude can set up)
- **Benchmark scenes:**
  - a worst-case camera flythrough
  - a **15-minute bot match on a fixed random seed**
  - a VFX stress scene
  - a cold-start load test
- **Metrics per run, written to JSON:**
  - frame time (median, 95th and 99th percentile)
  - draw calls and triangles
  - peak memory and per-frame allocations
  - thermal timeline and governor actions
  - battery drain and load times
- **Cadence:**
  - **Every pull request:** static checks (shader variants, texture compliance, light counts, overdraw heatmap, allocation test).
  - **Nightly:** Firebase Test Lab Game Loop tests on Android devices across tiers (FACT: up to 1,024 scenarios; the game writes its own metrics), plus 2–3 iPhones on AWS Device Farm.
  - **Weekly:** a 15-minute soak test on owned phones.
- **Regression gates:** 95th-percentile frame time up more than 5%, peak memory up more than 3%, or any tier missing its target in minutes 10–15.
