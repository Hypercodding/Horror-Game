# Phase 3 gate: engine and networking

**Date:** 2026-10-13 · **Branch:** `phase3/delivery-ci-art` · **Decisions at stake:** D-05 (engine), D-06 (networking)

**Verdict: partial.** Unity passes everything that can be tested without your phones and accounts. Networking (D-06) has **not been tested at all**, because it needs your Photon account. **Neither decision can be confirmed yet**; see the recommendation at the end.

## Exit criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | 30 fps p95 in minutes 10–15 on a **Low-tier phone** | **NOT RUN on a phone** (no device). Emulator rehearsal: see the soak section below | `reports/perf/` |
| 2 | Agent loop end to end: Claude edits, builds, installs, plays and measures with no human step | **PASS** | Builds: `reports/builds.md` (10 builds). Self-test with real touch input: `reports/selftest/report.md`. Perf sessions: `reports/perf/`. Unity tests from the CLI: `reports/unity_tests_*.xml` (36/36) |
| 3 | 20/20 joins by room code | **BLOCKED** (Photon app ID needed, Days 31–37) | — |
| 4 | Recovery after the host leaves < 3 s | **BLOCKED** (same) | — |
| 5 | Install size | **PASS** against the ≤60 MB soft budget: APK 43.0 MB = base 36.7 MB + map bundles 6.3 MB | `reports/builds.md`, `docs/delivery.md` |

## Other evidence from Phase 3

- **Rendering budgets** hold in CI for every scene at every tier: `reports/light_budget.md`.
  - The check found 5 realtime lights on Low, where the budget is 3. Fixed: Low now lights your flashlight plus the 2 nearest teammates' flashlights.
- **Shader variants:** 666 after stripping, now the baseline. Growth over 10 % fails the nightly build (`reports/shader_variants.md`).
- **Zero allocations per frame** in steady state across a full 20-minute run.
- **Quality governor** steps down in the researched order under artificial load and never goes below 30 fps (Days 26–27).
- **Determinism:** the rules engine gives identical events on .NET and inside Unity (IL2CPP/Mono). Floats differ by less than 1 mm, which is why lockstep netcode is ruled out (CLAUDE.md rule 3).
- **Cold launch** to the first frame: 2.1 s on the emulator. Memory: 211 MB, against a 1.2 GB budget on Low.

## Emulator soak (rehearsal, not the gate)

| Run | Result |
|---|---|
| 1 (2026-10-13 10:09) | **Invalid.** The Mac was busy with Blender and .NET work during the run (26 fps median, spikes to 766 ms). Kept only for allocations: 0 B/frame over 20 min |
| 2 (2026-10-13 10:53, idle Mac) | **FAIL, and not trustworthy either.** 23 fps median, one 13.7 s frame. The run should have ended at 11:13 but reported at 11:49, which points at macOS sleeping or throttling the background emulator. Allocations again 0 B/frame for 20 min. `reports/perf/google-sdk-gphone64-arm64-2026-10-13-05-52.md` |

**Conclusion:** the emulator holds 30 fps for 3-minute runs but cannot hold a 20-minute soak on this Mac, so emulator soaks are not usable evidence. An emulator also says nothing about how a real phone heats up. Only criterion 1 on a real Low-tier phone counts.

## What surprised us

1. **The emulator's Vulkan driver crashes on development builds.** Self-tests therefore run on release builds with a `-selftest` flag.
2. **The emulator reports thermal headroom 0.90 forever.** The governor now needs a real throttling status before it acts on headroom.
3. **Disk space was the biggest real blocker.** It ran out twice: Unity, the Android SDK and the build cache together use about 40 GB.
4. **Planned hours vs actual:**
   - Days 21–30, 39 and 41–43 were planned at about **50 hours**. They took about **5 hours of Claude time** over two sessions.
   - Most of the real clock time was waiting: Unity Android builds (5–10 min each), downloads, the 20-minute soaks, and your installs.
   - **Re-planning:** code tasks run about 10× faster than planned. Anything that needs your devices, accounts or art judgement does not get faster.

| Plan days | Planned | Measured (git timestamps) | Mostly spent on |
|---|---|---|---|
| 21–25 (Unity project, sim in Unity, benchmark scene) | 18 h | ~1.5 h | Unity settings, the shadow-acne fix |
| 22 (Android build) | 4 h | ~1 h + SDK download troubles | Emulator image install by hand |
| 24 (touch controls) + self-test | 6 h | ~1 h | Stick origin bug found by the self-test |
| 26–27 (perf recorder, governor) | 8 h | ~1 h | Emulator thermal quirk |
| 29–30, 39, 41–43 | 22 h | ~1.5 h + build/soak waits | Addressables wiring, the light-budget fix |

## Open risks

| Risk | Severity | Next step |
|---|---|---|
| Photon Fusion Shared Mode not yet proven: joins, host migration, voice | **High** (D-06 rests on research alone) | Create a Photon account and send the Fusion and Voice app IDs |
| No real-phone performance data; budgets are still research hypotheses | **High** | Run on 2 phones (one Low tier, e.g. Mali-G57/Adreno 6xx with 4 GB): `scripts/pull_perf.sh --run 20` |
| game-ci may lack a Docker image for Unity 6000.3.26f1 | Medium | Use a GitHub repository and the Unity licence secret; fall back to a self-hosted Mac runner (`docs/ci.md`) |
| Blender scripts tested on 4.2 LTS, target is 5.2 LTS | Low–Medium | Install Blender 5.2 and re-run `pytest tools/tests/test_blender_pipeline.py` |
| iOS untested (no Xcode/App Store install) | Medium | Fix the Xcode install (likely disk space), then do an iOS build |

## Recommendation

- **D-05 Unity 6.3 LTS + URP: keep it, and confirm after one real Low-phone soak.**
  - Every engine-side question tested so far came out positive:
    - headless builds and tests
    - allocation-free frames
    - tier switching
    - Addressables
    - CLI-driven art import with LOD Groups
  - Nothing found argues for switching engines. Switching now would cost the whole Phase 3 work.
- **D-06 Photon Fusion 2.1 Shared: no evidence yet, so keep it provisional.**
  - It is still the research's best option.
  - Criteria 3 and 4 decide it, and Claude can run both within a day of getting the app IDs.
  - If they fail, the fallback is Netcode for GameObjects with Unity Relay + Lobby (research/12).

**Your decision** (recorded in `research/24_DECISIONS_PENDING.md`): ______
