# 26 — Technical Plan & Tool Stack

**Date:** 2026-10-07 · **Status:** PLAN ONLY.

This plan assumes the recommended options in `24_DECISIONS_PENDING.md`: Unity 6.3, Photon Fusion Shared, art option C, and the route-based pipeline. **Nothing starts until you approve D-20 (start Phases 1–3).** Prices were checked in October 2026; re-check them before paying.

---

## 1. Tool stack

### Core (needed from week 1)
| Area | Tool | Cost | Why |
|---|---|---|---|
| Computer | Mac (Apple Silicon, 16 GB+ RAM) | owned? | Required for iOS builds. Runs Unity, Blender and Claude Code |
| AI coding | Claude Code | your plan | Writes code, tests, build scripts and Blender scripts |
| Engine | Unity 6.3 LTS (Personal) | free under $200k | Supported until Dec 2027 |
| Engine ↔ Claude | Unity official MCP + CoplayDev `unity-mcp` (fallback) | free | Lets Claude create scenes, read the console and run tests |
| Version control | Git + GitHub + Git LFS | free–$5/mo | Large binaries go in LFS |
| 3D | Blender 5.2 LTS | free | Supported until Jul 2028 |
| Blender ↔ Claude | `mcp-for-blender` (safe mode on, telemetry off) + headless `blender -b -P` scripts | free | Interactive work through MCP; batch checks through scripts |
| Test phones | Galaxy A16 5G + an iPhone SE 3 or 11 (low tier) | ~$300–350 used | The phones the game must run on |

### Added in Phase 3 (technical test build)
| Area | Tool | Cost |
|---|---|---|
| Netcode | Photon Fusion 2.1 (Shared Mode) | free for development (20 CCU) |
| Voice | Photon Voice 2 | free for development |
| Backend | Unity Gaming Services (Auth, Cloud Save, Remote Config) | free tier |
| Crashes | Firebase Crashlytics | free |
| Profiling | Unity Profiler, Android GPU Inspector, Xcode Instruments, Perfetto | free |
| Builds | game-ci (GitHub Actions) + fastlane | free |
| Device farm | Firebase Test Lab (Android), AWS Device Farm (iOS) | pay as you go, small |
| Developer accounts | Apple Developer ($99/yr), Google Play ($25 once) | $124 |

### Added in Phase 4 (art prototype)
| Area | Tool | Cost | Use |
|---|---|---|---|
| AI 3D | **Meshy Pro** (1 month) **vs Tripo Pro** (1 month) bake-off | ~$20/mo each | Props and monster sculpt bases |
| Rigging | Auto-Rig Pro | $50 once | Every final rig; Unity export |
| Retopology | Quad Remesher | trial, then buy | Clean geometry from AI meshes |
| Animation | Rokoko Vision Basic or Cascadeur Indie | $10–27/mo | Self-recorded monster motion |
| Humanoid clips | Mixamo / AccuRIG | free (verify Mixamo terms) | Placeholder walk and run cycles |
| Materials | Poly Haven (CC0) | free | Tiling stone, rust and plaster |
| Concept art | Adobe Firefly or a paid image model | ~$10–20/mo | Mood boards and silhouettes only |
| Asset packs | 1–2 mobile-optimised horror prop packs (Unity Asset Store) | $20–80 | Generic furniture and medical props |

### Later (vertical slice onward)
- Audio: Steam Audio (free). FMOD only if adaptive music needs it (free under $200k revenue).
- Sounds: Sonniss GDC bundles and CC0 sounds.
- Analytics: UGS Analytics.
- Trademark search (lawyer) and domain registration.

**Estimated spend:**
- Months 1–2: about $300–500, mostly phones and accounts.
- Months 3–6: about $60–120/month in tools.
- Excludes a Mac, freelancers and paid ads.

---

## 2. Should you use Meshy? Yes, for some assets, and only on a paid plan
**Use Meshy for** (strongest raw detail, per practitioner consensus):
- organic and sculpted props: effigies, barnacled anchors, rotting objects, bone and coral growths
- drafts of hero props: tape recorder, lantern, ferry bell
- **monster sculpt bases** that you then sculpt over and rebuild

**Don't use Meshy for:**
- player characters (its auto-rig is humanoid-only and the geometry isn't built to animate cleanly)
- modular building kits (it can't snap to a grid or hold exact sizes)
- final game meshes without cleanup (output is dense "triangle soup")

**Licence facts (FACT, Meshy terms updated 2026-09-19):**
- Free tier: **Meshy owns the output** (CC BY). Never ship it.
- Paid tier: **you own the output.**
- Meshy **trains on your uploads and outputs** unless you're on Enterprise, so don't upload secret key art.
- **No indemnity:** you carry the infringement risk, and you indemnify Meshy.

**Meshy vs Tripo**
| | Meshy 7.1 | Tripo 3.1 / P2 |
|---|---|---|
| Detail | Best | Strong |
| Rigging | Humanoid only | **Bipeds, quadrupeds and other bodies** (better for monsters) |
| Low-poly output | Smart Topology (100–15k polygons) | Smart low-poly (1k–20k); P2 claims quads |
| Blender | Export only | **Official add-on + MCP** (Claude can call it) |
| Trains on paid users' data | **Yes** | **No** |
| Price | ~$20/mo Pro | ~$19.90/mo Pro (top tier tripled in Aug 2026) |

**Verdict:** run a **10-asset bake-off** in Phase 4:
- 5 props
- 3 monster bases
- 2 hard-surface items

Pay for one month of each. Measure the hours of cleanup each tool's output needs to pass the validator, then keep the winner. Likely result (INFERENCE): **Meshy for props, Tripo for monsters.** Keeping both would cost about $40/month.

---

## 3. Week-by-week plan (first ~14 weeks)

### Phase 1: Concept lock (week 1)
- [ ] Answer the open decisions in `24_DECISIONS_PENDING.md`.
- [ ] Register domains and social handles (hollowlaws.com / .game).
- [ ] Buy the 2 low-tier test phones. Create Apple and Google developer accounts.
- [ ] Set up the GitHub repo, Git LFS, `CLAUDE.md` (engine version, folder rules, budgets, forbidden actions) and hooks (block hand-edits to scene files).

### Phase 2: Paper design (weeks 2–4)
- [ ] Claude drafts **12 Laws as YAML** plus a JSON Schema and a `validate` command.
- [ ] Claude writes the **combo validator** (static rules) and a text-only headless match simulator in pure C#.
- [ ] **Tabletop test:** print the Law cards; one person plays the monster by the rules; 3–4 friends deduce. Target: 2 Laws found in about 5 minutes, and people want to replay.
- [ ] Write a one-page controls and onboarding flow.

### Phase 3: Technical test build (weeks 4–8) — RESEARCH PROTOTYPE code
- [ ] Install Unity 6.3, URP (Forward+) and 3 quality tiers. Connect the Unity MCP to Claude Code.
- [ ] **Agent loop proof:** Claude builds a scene through MCP, writes C#, runs EditMode tests from the command line, builds an APK headless, installs it with `adb` and reads `logcat`.
- [ ] **Dark corridor benchmark:** 5 flashlights, fog cards, a placeholder monster, a 15-minute soak test on the A16 and iPhone. Pass: **30 fps p95 in minutes 10–15.**
- [ ] **Networking spike:** 5 phones on Fusion Shared — kill the host, background a phone for 60 s, switch Wi-Fi to LTE, 20 code joins. Pass: **0 room deaths, under 3 s recovery, 20/20 joins.** Optionally repeat with Unity Distributed Authority.
- [ ] Photon Voice positional test with occlusion.
- [ ] Measure the empty build and first-scene install size.
- [ ] **Gate:** confirm the engine and networking (D-05/D-06).

### Phase 4: Art prototype (weeks 6–12, overlapping Phase 3)
- [ ] Write the art bible: palette, roughness ranges, texel density, silhouette rules, the film colour grade.
- [ ] **Make 3–5 golden assets by hand** (a sanatorium wall section, a bed, a lantern, a door).
- [ ] Claude writes `validate_asset.py` for headless Blender: triangle count per LOD, UVs, texel density, n-gons, scale and pivot, naming, bones, provenance tag. Plus `make_lods.py`, `bake.py` and `export_unity.py`.
- [ ] **Meshy vs Tripo bake-off** on 10 assets. Log the cleanup hours.
- [ ] Block out The Matron: silhouette thumbnails, then AI base, then sculpt, then retopology, then Auto-Rig Pro, then 5 test animations.
- [ ] **One-room look test** in art options A, B and C, on the A16 in a bright room. **Gate:** choose the art direction (D-12).

### Phase 5 onward
Multiplayer prototype, then the vertical slice (see `19_PRODUCTION_ROADMAP.md` and `20_VERTICAL_SLICE.md`).

---

## 4. Repository layout (proposed)
```
hollow-laws/
  CLAUDE.md                 # rules for Claude (<200 lines)
  .claude/                  # hooks, subagents (netcode-reviewer, perf-analyst, asset-validator)
  data/                     # SOURCE OF TRUTH (text): laws/ bodies/ maps/ items/ puzzles/ director/
  schemas/                  # JSON Schemas for everything in data/
  sim/                      # pure C# rules engine (no Unity types) + tests
  unity/                    # Unity project; Assets/Game/... adapters, scenes, prefabs
  blender/                  # .blend sources (LFS) + scripts/ (validate, lods, bake, export)
  tools/                    # validate CLI, combo validator, headless match runner
  provenance/assets.jsonl   # one line per shipped asset: tool, plan, date, prompt, licence, edits
  ci/                       # game-ci workflows, perf gates, licence scanner
```

## 5. Daily working loop
1. You write 3–8 small tasks with acceptance criteria.
2. Claude implements them, runs tests and opens a PR.
3. You review, play on a phone and merge.
4. **Weekly:** a device performance run. **Every two weeks:** a group playtest.
