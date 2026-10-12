# 27 — Day-by-Day Plan (Weeks 1–12)

**Covers:** Phases 1–4: setup, game data, rules engine, Unity + phone, performance, multiplayer, art pipeline, first monster, look test.
**Assumes:** the recommended options in `24_DECISIONS_PENDING.md`. Day 1 confirms them.
**How to use:** start each day with a fresh Claude Code session in the repo. Paste that day's prompt. Check the acceptance criteria before moving on. If a day fails, repeat it; don't skip ahead.

**Owner tags:**
- **Claude:** Claude does the work and you review it.
- **You:** human-only work, such as accounts, purchases, playtests and art judgment.
- **You + Claude:** both.

**Prefix for every prompt:**
> Read CLAUDE.md first. Work only inside this repo. Run the tests you add. At the end, list what you changed, how to verify it, and anything you could NOT do.

## Week 1 — Phase 1 · Setup
*Decisions made, repo and tools ready, Claude connected to Unity and Blender.*

### Day 1 · Lock decisions and create the repo  
**Owner:** You + Claude · **Time:** 3h  
**Goal:** Answer the open decisions and give Claude a clean project to work in.

**Your part:**
- Fill in every 'MY DECISION' line in research/24_DECISIONS_PENDING.md (or reply 'approve all recommendations').

**Prompt for Claude:**
```text
Set up the Hollow Laws repo in this folder. Create folders: data/, schemas/, sim/, unity/, blender/scripts/, tools/, provenance/, ci/, docs/. Initialise git, add a .gitignore for Unity, Blender, .NET and macOS, and a .gitattributes that puts .blend .fbx .png .psd .wav .tga .exr .unitypackage in Git LFS. Write CLAUDE.md (under 200 lines) covering: engine Unity 6.3 LTS + URP; netcode Photon Fusion 2.1 Shared; rules live in data/ (YAML) and sim/ (pure C#, no Unity types); never hand-edit .unity/.prefab/.asset YAML; per-tier performance budgets from research/07_MOBILE_PERFORMANCE.md; asset rules from research/22_IP_AND_LICENSING.md. Commit as 'chore: project skeleton'.
```

**Acceptance criteria:**
- [ ] git status is clean after the commit
- [ ] Git LFS tracks the listed binary types (git lfs track shows them)
- [ ] CLAUDE.md exists, is under 200 lines and names the engine, netcode, folders and forbidden actions

### Day 2 · Claude Code guardrails  
**Owner:** Claude · **Time:** 2h  
**Goal:** Hooks and helper agents so mistakes are blocked automatically.

**Prompt for Claude:**
```text
Configure Claude Code for this project in .claude/: (1) a PreToolUse hook that blocks Edit/Write on *.unity, *.prefab, *.asset, *.meta files and blocks 'git push --force'; (2) a PostToolUse hook that runs 'tools/validate' when files in data/ change (create a placeholder tools/validate that exits 0 for now); (3) subagents in .claude/agents/: netcode-reviewer, perf-analyst, asset-validator, law-balancer, each with a short role description and a tool allowlist. Document all of it in docs/claude-setup.md. Then prove the hook works by attempting to edit a dummy test.unity file and showing it is blocked.
```

**Acceptance criteria:**
- [ ] Editing a .unity file is blocked by the hook (shown in output)
- [ ] Force-push is blocked
- [ ] 4 subagent files exist in .claude/agents/
- [ ] docs/claude-setup.md explains each hook and agent

### Day 3 · Accounts, phones, domains  
**Owner:** You · **Time:** 2h + delivery  
**Goal:** The human-only admin that everything later depends on.

**Your part:**
- Enroll in the Apple Developer Program ($99/yr) and create a Google Play Console account ($25).
- Buy a Galaxy A16 5G and an iPhone SE 3 or iPhone 11 (used is fine).
- Register hollowlaws.com / .game and the social handles you want.

**Prompt for Claude:**
```text
Create docs/admin.md: a checklist table of accounts (Apple Developer, Google Play Console, GitHub, Photon, Unity, Firebase, domain registrar), with columns status, owner email placeholder, renewal date, cost, notes. Add a 'secrets' section explaining that no keys go in git and listing which values will live in GitHub Actions secrets later. Do not invent account details; leave placeholders for me to fill.
```

**Acceptance criteria:**
- [ ] docs/admin.md exists with every account listed
- [ ] No secrets or real emails committed
- [ ] Phones ordered and accounts submitted (your part)

### Day 4 · Install and check the toolchain  
**Owner:** You + Claude · **Time:** 3h  
**Goal:** Every tool installed at the right version, verified by a script.

**Your part:**
- Install Unity Hub, Unity 6.3 LTS with Android (SDK/NDK/OpenJDK) and iOS modules, Xcode, Blender 5.2 LTS, .NET 8 SDK, Python 3.11+, git-lfs.

**Prompt for Claude:**
```text
Write scripts/doctor.sh that checks and prints versions of: Unity 6.3 editor path (find it under /Applications/Unity/Hub/Editor), Android SDK + adb, Xcode + xcodebuild, Blender 5.2 (blender --version), dotnet 8, python3, git-lfs, node (for MCP servers). Each check prints OK or a clear fix. Exit non-zero if anything is missing. Run it and report the result.
```

**Acceptance criteria:**
- [ ] scripts/doctor.sh runs and every line says OK
- [ ] Unity version is 6000.3.x
- [ ] Blender reports 5.2

### Day 5 · Connect Claude to Unity and Blender  
**Owner:** You + Claude · **Time:** 3h  
**Goal:** Claude can see and change the Unity editor and Blender scene.

**Your part:**
- Approve the Unity MCP client connection when Unity asks (Edit > Project Settings > AI > Unity MCP).

**Prompt for Claude:**
```text
Help me connect two MCP servers to Claude Code and document the steps in docs/mcp-setup.md: (1) Unity's official MCP from the com.unity.ai.assistant package, with CoplayDev unity-mcp as the documented fallback; (2) Blender via 'claude mcp add blender uvx mcp-for-blender' with BLENDER_MCP_SAFE_MODE=1 and DISABLE_TELEMETRY=true. Create a throwaway Unity 6.3 project in /tmp to test. Prove each connection: list the objects in the Unity test scene, and in Blender report scene info and render a viewport screenshot of the default cube. Note any step that failed and why.
```

**Acceptance criteria:**
- [ ] Claude lists objects in a Unity scene through MCP
- [ ] Claude reads Blender scene info and returns a viewport image
- [ ] docs/mcp-setup.md has exact, repeatable steps including safe mode

## Week 2 — Phase 2 · Game data
*The Laws, monster and map defined as validated text data.*

### Day 6 · Schemas for game data  
**Owner:** Claude · **Time:** 3h  
**Goal:** Machine-checkable rules for every data file.

**Prompt for Claude:**
```text
Write JSON Schemas in schemas/ for: law, body, clue, puzzle_template, map_meta, director_config. Base the fields on research/11_MONSTER_SYSTEM.md section 5 and research/13_GAMEPLAY_ARCHITECTURE.md (Law hooks: perception, movement_gate, nav_filter, targeting, ability, director; plus clues, counterplay, binding_components, map_requires, conflicts, fairness, tests). Add one valid and one invalid example per schema in schemas/examples/.
```

**Acceptance criteria:**
- [ ] 6 schemas exist
- [ ] Each valid example passes and each invalid example fails a jsonschema check
- [ ] Field names match the research docs

### Day 7 · The validate command  
**Owner:** Claude · **Time:** 3h  
**Goal:** One command that tells you (and Claude) if any data is broken.

**Prompt for Claude:**
```text
Build tools/validate (Python, jsonschema + PyYAML, pinned in tools/requirements.txt). It loads every YAML file under data/, picks the schema from the file's folder, and prints errors as 'file:line: message'. Also check cross-references (a Law's binding_components must exist in data/items/, conflicts must name real Laws). Exit 1 on any error. Add pytest tests in tools/tests/. Replace the placeholder hook from Day 2 with this real command.
```

**Acceptance criteria:**
- [ ] tools/validate exits 0 on valid data and 1 on broken data
- [ ] Cross-reference errors are caught (tested)
- [ ] pytest passes
- [ ] The data/ hook now runs the real validator

### Day 8 · Write the first 12 Laws  
**Owner:** Claude · **Time:** 4h  
**Goal:** The core content of the game, as data.

**Prompt for Claude:**
```text
Create 12 Law files in data/laws/ following the schema. Include: unobserved_motion, cannot_cross_running_water, hunts_last_speaker_of_name, blind_to_candlelight, drawn_to_loudest, cannot_cross_salt, rearranges_unobserved_beds, bolder_in_darkness, flees_bell, mimics_last_voice (synthetic lines only; note legal limits from research/22), hides_among_ordinary, counts_before_striking. Each needs a tell, a cost, a counter, at least 2 clues, binding components, map requirements and 2 test scenarios. Never use SCP names or wording. Add any items they reference in data/items/. Run tools/validate.
```

**Acceptance criteria:**
- [ ] 12 Law files validate
- [ ] Every Law has a tell, counter, 2+ clues and 2 test scenarios
- [ ] No SCP/Weeping Angel names or wording
- [ ] Items referenced exist in data/items/

### Day 9 · The Matron and the Sanatorium slice  
**Owner:** Claude · **Time:** 3h  
**Goal:** First monster body and first map described as data.

**Prompt for Claude:**
```text
Create data/bodies/matron.yaml (speeds, senses, attacks with windups >= 0.6s, tells, animation list) and data/maps/saltmarsh_slice.yaml for the reduced Sanatorium in research/20_VERTICAL_SLICE.md: hub + Patient Ward + Hydrotherapy Annexe, 10-12 rooms, 2 floors, with rooms, connections, flow distances, hide spots (8-10 m apart), lair candidates (2), clue/component/law-feature sockets (water valves, candle sconces, salt sockets, mirrors), backstage links and the escape route. Validate.
```

**Acceptance criteria:**
- [ ] Both files validate
- [ ] Every Law's map_requires is met by the slice map (validator check)
- [ ] Hide spots respect the spacing rule

### Day 10 · Combo validator  
**Owner:** Claude · **Time:** 3h  
**Goal:** Unfair Law combinations caught automatically.

**Prompt for Claude:**
```text
Build tools/combos: enumerate every 3-Law set from data/laws (220 for 12 Laws) for the Matron on saltmarsh_slice and apply the static rules from research/11_MONSTER_SYSTEM.md section 5: at least 2 independent counterplay channels, at least 1 audio and 1 visual chase tell, no two silent modifiers on the same sense, map requirements met, binding components reachable, declared conflicts excluded, hidden Law must not cancel a visible Law's counter without a late tell. Output reports/combos.csv (set, pass/fail, reasons) and a summary. Add tests.
```

**Acceptance criteria:**
- [ ] reports/combos.csv lists all 220 sets with reasons
- [ ] At least one deliberately bad test combo fails
- [ ] Summary shows pass rate; tests pass

## Week 3 — Phase 2 · Rules engine
*A pure C# simulation of the monster, Laws and director, fully tested without Unity.*

### Day 11 · Simulation skeleton  
**Owner:** Claude · **Time:** 4h  
**Goal:** A deterministic rules engine Claude can test in seconds.

**Prompt for Claude:**
```text
Create sim/ as a .NET solution: HollowLaws.Sim (netstandard2.1, so Unity can use it) and HollowLaws.Sim.Tests (xUnit, net8). Implement: fixed 20 Hz tick, seeded RNG per subsystem, Command{tick,player,type,payload} in and typed domain events out, a match state, and a YAML loader for data/. Add a grid-based fake map from saltmarsh_slice.yaml for tests. Write a determinism test: same seed + same commands = identical event log.
```

**Acceptance criteria:**
- [ ] dotnet test passes
- [ ] Determinism test passes
- [ ] No UnityEngine references anywhere in sim/

### Day 12 · Perception  
**Owner:** Claude · **Time:** 4h  
**Goal:** The monster sees and hears honestly.

**Prompt for Claude:**
```text
Implement perception in sim/ per research/11_MONSTER_SYSTEM.md section 3: three sight cones (close 360deg ~2m, focused +/-20deg, peripheral +/-60deg) with accumulated suspicion scaled by distance, light level, movement and posture; no rear vision beyond close range; noise events with loudness minus distance and an occlusion penalty (path vs straight-line distance, plus closed doors); per-target memory with last-known position and confidence that decays and can be wrong. Unit-test each rule.
```

**Acceptance criteria:**
- [ ] Tests cover each cone, light scaling, rear blind spot, occlusion and memory decay
- [ ] A thrown-bottle test makes the monster believe a false position
- [ ] dotnet test passes

### Day 13 · Monster brain  
**Owner:** Claude · **Time:** 4h  
**Goal:** The 13 states with readable reasons.

**Prompt for Claude:**
```text
Implement the entity brain as a stack-based state machine (Left 4 Dead style: ChangeTo, SuspendFor, Done with reason strings) with states Dormant, Patrol, Investigate, Sense, Stalk, Ambush, Chase, Attack, Search (shrinking radius), LoseTarget, Reposition, Retreat, Recover. Target choice uses the utility score in research/11 section 4 including the fairness rules (no camping downed players, 20-30s protection after revive, no double-chasing). Log every transition with its reason to a JSONL debug log.
```

**Acceptance criteria:**
- [ ] Every state reachable in tests
- [ ] Fairness rules each have a test
- [ ] Transition log contains a reason for every change

### Day 14 · Law hooks  
**Owner:** Claude · **Time:** 4h  
**Goal:** Laws plug into the engine as data plus small modules.

**Prompt for Claude:**
```text
Implement the six Law hook points (perception, movement_gate, nav_filter, targeting, ability, director) and wire 4 Laws end to end: unobserved_motion, cannot_cross_running_water, hunts_last_speaker_of_name, blind_to_candlelight. Each Law's 'tests' scenarios from its YAML become xUnit tests automatically (a test generator that reads data/laws).
```

**Acceptance criteria:**
- [ ] 4 Laws behave as their YAML describes
- [ ] Scenario tests are generated from YAML, not hand-copied
- [ ] dotnet test passes

### Day 15 · Director  
**Owner:** Claude · **Time:** 4h  
**Goal:** Pacing that rises and falls like the tension curve.

**Prompt for Claude:**
```text
Implement the director per research/11 section 6: per-player intensity (team value = max), menace gauge that sends the monster to Retreat at the cap, pacing states Build Up / Sustain Peak (3-5s) / Peak Fade / Relax (30-45s), an event deck with no immediate repeats, behaviour unlocks based on escapes (never deaths), and the scripted finale that switches adaptive pacing off. It may only output hints, budgets, unlocks, backstage and events, never move the monster directly. Test the 15-minute timeline.
```

**Acceptance criteria:**
- [ ] A simulated match shows 2-4 peaks before the finale
- [ ] Unlocks trigger on repeated escapes, never on deaths (tested)
- [ ] Director never sets monster position (enforced by test)

## Week 4 — Phase 2 · Balance + tabletop
*All Laws working, bots stress-testing combos, and a real paper playtest with people.*

### Day 16 · Remaining 8 Laws  
**Owner:** Claude · **Time:** 4h  
**Goal:** All 12 Laws live in the engine.

**Prompt for Claude:**
```text
Implement the remaining 8 Laws in sim/ using the hook system. mimics_last_voice must only reference synthetic voice line IDs, never player audio. Make every generated scenario test pass. Update docs/laws.md with a generated table (name, hooks used, counterplay, binding components) built from data/laws.
```

**Acceptance criteria:**
- [ ] All 12 Laws pass their scenario tests
- [ ] docs/laws.md is generated from data, not hand-written
- [ ] No Law stores or replays player audio

### Day 17 · Headless match runner and bots  
**Owner:** Claude · **Time:** 4h  
**Goal:** Whole matches simulated in seconds.

**Prompt for Claude:**
```text
Build tools/run_match (a dotnet console app) : run_match --seed 42 --laws a,b,c --bots 4 --speed 20x --log out.jsonl. Bots follow the Left 4 Dead split (Main for decisions, Legs for staying near the team), investigate rooms, collect clues, use counters once a Law is 'known', revive teammates and attempt the binding. Output a match summary (bound/wiped/time, downs, escapes, peaks).
```

**Acceptance criteria:**
- [ ] A 15-minute match runs in under 60 seconds
- [ ] Summary and JSONL log produced
- [ ] Same seed gives the same result

### Day 18 · Balance sweep  
**Owner:** Claude · **Time:** 3h  
**Goal:** Find unfair combos with numbers, not guesses.

**Prompt for Claude:**
```text
Run run_match for every combo that passed tools/combos, 20 seeds each, 4 bots. Produce reports/balance.csv (combo, win rate, mean time, wipe rate, mean downs) and reports/balance.md flagging outliers (win rate < 25% or > 90%). Suggest data-only tuning changes for the worst 5 and apply them on a branch; re-run to show the effect.
```

**Acceptance criteria:**
- [ ] reports/balance.csv covers every passing combo
- [ ] Outliers listed with suggested fixes
- [ ] Re-run shows the tuning moved outliers toward the target band

### Day 19 · Tabletop kit  
**Owner:** Claude · **Time:** 3h  
**Goal:** Test whether deduction is fun before writing any game code.

**Prompt for Claude:**
```text
Generate a printable tabletop kit in docs/tabletop/ as HTML pages I can print: 12 Law cards (name, tell, counter), clue cards for each Law, a simplified paper map of saltmarsh_slice with rooms and sockets, a 'monster player' rulebook (how to move, when to reveal tells, how the director's calm/peak works with a 3-minute sand timer) and a player notebook sheet (Law ledger grid). Add a feedback form with the slice questions F1-F5 from research/20_VERTICAL_SLICE.md.
```

**Acceptance criteria:**
- [ ] All cards and sheets print on A4/Letter
- [ ] Rules fit on 2 pages
- [ ] Feedback form matches the slice questions

### Day 20 · Tabletop playtest and Phase 2 gate  
**Owner:** You · **Time:** 3h  
**Goal:** Real people tell us if working out Laws is fun.

**Your part:**
- Run 3+ tabletop rounds with 3-4 friends (one plays the monster). Fill in the feedback forms and type the results into docs/tabletop/results.md.

**Prompt for Claude:**
```text
Read docs/tabletop/results.md. Summarise: how long deduction took, which Laws were too easy/hard/confusing, fun and replay scores. Propose data changes (Law wording, clue strength, 2 vs 3 Laws per match) and apply the agreed ones. Write reports/phase2_gate.md with a go/no-go recommendation against the targets (2 Laws in about 5 minutes; most players want another round).
```

**Acceptance criteria:**
- [ ] reports/phase2_gate.md compares results to targets
- [ ] Agreed Law changes applied and validated
- [ ] You decide: go to Phase 3, or iterate

## Week 5 — Phase 3 · Unity + phone
*Unity project building to phones from one command, with a playable first-person greybox.*

### Day 21 · Unity project  
**Owner:** Claude · **Time:** 3h  
**Goal:** A correctly configured mobile Unity project.

**Prompt for Claude:**
```text
Create the Unity 6.3 project in unity/ from the command line. Configure via an editor script (not hand-edited YAML): URP with Forward+, three URP assets and quality levels Low/Mid/High per research/07_MOBILE_PERFORMANCE.md (render scale 0.5/0.67/0.85, MSAA off/2x/4x, shadow settings), Android (IL2CPP, ARM64 only, Vulkan then GLES3 fallback, minSdk 30, target API 36), iOS (Metal, IL2CPP), Force Text serialization, Optimized Frame Pacing on. Commit.
```

**Acceptance criteria:**
- [ ] Project opens in Unity 6.3 without errors
- [ ] Settings were applied by an editor script that is committed
- [ ] Three quality levels exist with the stated values

### Day 22 · One-command phone builds  
**Owner:** Claude · **Time:** 4h  
**Goal:** Claude can build, install and read logs without you clicking anything.

**Prompt for Claude:**
```text
Write unity/Assets/Editor/BuildScript.cs and scripts/build_android.sh / scripts/build_ios.sh that build headless (-batchmode -executeMethod), install the APK with adb, launch it and stream filtered logcat to logs/. iOS exports an Xcode project and builds with xcodebuild for a connected device (I will handle signing in Xcode once). Measure and record build time and APK size in reports/builds.md.
```

**Acceptance criteria:**
- [ ] scripts/build_android.sh installs and launches on the Galaxy A16
- [ ] iOS build installs after one-time signing setup
- [ ] Build size and time recorded

### Day 23 · Bring the rules engine into Unity  
**Owner:** Claude · **Time:** 3h  
**Goal:** Unity uses the same tested simulation.

**Prompt for Claude:**
```text
Build HollowLaws.Sim as a netstandard2.1 DLL and copy it into unity/Assets/Plugins/ with a script (scripts/sync_sim.sh). Create a thin adapter layer in unity/Assets/Game/ that feeds Unity time and input commands into the sim and reads events back. Add EditMode and PlayMode tests run from the command line (-runTests) and a script scripts/test_unity.sh.
```

**Acceptance criteria:**
- [ ] Unity compiles with the sim DLL
- [ ] scripts/test_unity.sh runs EditMode + PlayMode tests headless and reports results
- [ ] Adapter contains no game rules (rules stay in sim/)

### Day 24 · First-person controller and touch controls  
**Owner:** You + Claude · **Time:** 4h  
**Goal:** Moving around feels good on a phone.

**Your part:**
- Play it on both phones for 15 minutes and write feedback in docs/feel-notes.md.

**Prompt for Claude:**
```text
Implement a first-person controller with walk/crouch/sprint (noise and visibility multipliers from data/controller.yaml), touch joystick with adjustable size, dead zone and sprint threshold, swipe look with separate sensitivity, a large context interact button, optional gyro look, and a settings screen (sensitivity, joystick size, FOV, brightness calibration, haptics on/off). Controller support via the Input System. Build to phone.
```

**Acceptance criteria:**
- [ ] Runs on both phones with no input lag you can notice
- [ ] All settings save and load
- [ ] Controller works with a Bluetooth gamepad

### Day 25 · Dark corridor benchmark scene  
**Owner:** Claude · **Time:** 4h  
**Goal:** The worst-case scene to prove phones can cope.

**Prompt for Claude:**
```text
Using editor scripts/MCP (not hand-edited scene YAML), build Benchmarks/DarkCorridor: a greybox corridor and 3 rooms, baked lighting with low ambient, light probes, 5 spot-light flashlights (shadow budget per tier: Low 0, Mid 1, High 2-3), shader-based height fog, additive cone meshes for beams, 3-6 fog cards, a capsule 'monster' walking a path and casting a shadow from the player's light on Mid/High, plus a camera flythrough on a spline. Write the fog and beam shaders in HLSL.
```

**Acceptance criteria:**
- [ ] Scene builds via script and runs on both phones
- [ ] Per-tier shadow and fog budgets match research/07
- [ ] Monster shadow visible on Mid and High

## Week 6 — Phase 3 · Performance
*Proof the game holds 30 fps on cheap phones after 15 minutes.*

### Day 26 · Performance capture harness  
**Owner:** Claude · **Time:** 4h  
**Goal:** Numbers from the phone, not guesses.

**Prompt for Claude:**
```text
Add an in-game performance recorder: frame time p50/p95/p99 per 5-second window, % frames over budget, draw calls, triangles, managed allocations per frame, peak memory, Android thermal headroom (every 10s) / iOS thermalState, battery %, render scale. Write JSON to the device and pull it with scripts/pull_perf.sh. Generate reports/perf/<device>-<date>.md with charts (PNG via matplotlib).
```

**Acceptance criteria:**
- [ ] One run produces a JSON file and a readable report with charts
- [ ] Allocation counter shows 0 bytes/frame in steady state (or names the culprit)

### Day 27 · Quality governor  
**Owner:** Claude · **Time:** 3h  
**Goal:** The game lowers quality before it stutters.

**Prompt for Claude:**
```text
Implement the quality governor from research/07 section 7: inputs are p95 frame time over 5s, thermal headroom/state and low-power mode; actions in order are render scale, fog cards, particle cap, shadow resolution, shadowed light count, then one frame-rate step. Never below 30 fps; never touch the monster silhouette or the player's flashlight. Log every action. Add a debug overlay toggle.
```

**Acceptance criteria:**
- [ ] Forcing a heavy load makes the governor step down in the stated order
- [ ] Governor actions appear in the perf JSON
- [ ] Overlay shows current tier, fps and actions

### Day 28 · 15-minute soak test  
**Owner:** You · **Time:** 1h + Claude  
**Goal:** The real test: does the cheap phone survive a full match?

**Your part:**
- Run the benchmark flythrough looping for 20 minutes on the Galaxy A16 and the iPhone, phone unplugged, room temperature. Then run scripts/pull_perf.sh.

**Prompt for Claude:**
```text
Analyse the soak results in reports/perf/. Did each phone hold 30 fps at p95 in minutes 10-15? Show the thermal timeline and governor actions. If it failed, name the top 3 GPU/CPU costs (use Unity Profiler data or Android GPU Inspector captures if I provide them) and propose fixes ranked by impact.
```

**Acceptance criteria:**
- [ ] Report states pass/fail per phone for minutes 10-15
- [ ] Top 3 costs identified if failed
- [ ] Fix list ranked by expected gain

### Day 29 · Optimisation pass  
**Owner:** Claude · **Time:** 4h  
**Goal:** Fix whatever the soak test found.

**Prompt for Claude:**
```text
Apply the top fixes from the soak report (for example fewer fog cards, cheaper beam shader, shader variant stripping, ASTC settings, lower shadow resolution on Mid). Add CI-ready checks: a script that counts realtime and shadowed lights per scene and fails over budget, and a shader variant count report. Ask me to re-run the soak on both phones and compare.
```

**Acceptance criteria:**
- [ ] Light-count and shader-variant checks exist and pass
- [ ] Re-run soak improves p95 frame time (before/after table)

### Day 30 · Install size and asset delivery  
**Owner:** Claude · **Time:** 3h  
**Goal:** A small download.

**Prompt for Claude:**
```text
Set up Addressables so each map is its own bundle. Configure texture import presets per asset class (ASTC block sizes from research/07 section B5) applied by an AssetPostprocessor. Measure base APK/IPA size and the map bundle size; document Play Asset Delivery and iOS Background Assets as the later delivery plan in docs/delivery.md.
```

**Acceptance criteria:**
- [ ] Base install size recorded in reports/builds.md
- [ ] Import presets apply automatically to new textures
- [ ] Map content loads from a bundle

## Week 7 — Phase 3 · Multiplayer
*Friends can join by code, rooms survive the host leaving, and voice works.*

### Day 31 · Photon rooms and codes  
**Owner:** You + Claude · **Time:** 4h  
**Goal:** Create and join rooms reliably.

**Your part:**
- Create a Photon account and a Fusion app; put the App ID in a local, git-ignored config file.

**Prompt for Claude:**
```text
Import Photon Fusion 2.1 and set up Shared Mode. Implement create room (hidden, invite-only) and join by code where the code includes the region, e.g. EU-K7Q9F, so joiners always connect to that region; quick play that fills from the best region and creates a room with AI slots after ~5s. Show a clear reason for every failed join (full, closed, wrong version, wrong region, not found) with a one-tap 'create instead'. Put the build version in the room properties so mismatched builds never meet.
```

**Acceptance criteria:**
- [ ] Two phones join by code on different networks
- [ ] Each failure reason can be triggered and shows the right message
- [ ] Different build versions cannot see each other's rooms

### Day 32 · Networked players and monster  
**Owner:** Claude · **Time:** 4h  
**Goal:** Everyone sees the same match.

**Prompt for Claude:**
```text
Network player avatars (each player owns and predicts their own movement; others interpolate). The master client owns the monster and runs the sim's monster brain at 10 Hz; clients interpolate it ~100 ms behind and never predict it. Send view yaw/pitch as input (needed by observation Laws). Doors are master-owned state machines (no physics sync). Inventory and objectives are master-validated via RPC.
```

**Acceptance criteria:**
- [ ] 4 phones see consistent monster position and door states
- [ ] Monster AI costs <= 1 ms/frame on the Galaxy A16 when it is master (profiler capture)
- [ ] No physics objects synced

### Day 33 · Host leaving and phone calls  
**Owner:** Claude · **Time:** 4h  
**Goal:** Fix the competitor's #1 complaint.

**Prompt for Claude:**
```text
Handle master changes: when the master leaves, the new master takes over the monster, objectives and inventory with no visible reset; when the master stops responding for 2s, other clients send the Fusion 2.1 master reassign request. When any app goes to the background, an AI takes over that player's character and the slot is held 120s; on return, always tear down and rejoin with the stored region, room and player token, restoring inventory from master-owned state keyed by account id.
```

**Acceptance criteria:**
- [ ] Killing the master app mid-chase: room survives, recovery < 3s
- [ ] Backgrounding a phone for 60s: player rejoins in < 10s with inventory intact
- [ ] Behaviour covered by a written manual test script in docs/net-tests.md

### Day 34 · Invite links and versioning  
**Owner:** Claude · **Time:** 3h  
**Goal:** One tap from a friend's message into their room.

**Prompt for Claude:**
```text
Implement invite links (https://hollowlaws.game/j/EU-K7Q9F) handled by iOS Universal Links and Android App Links, falling back to a code prompt. Provide the apple-app-site-association and assetlinks.json files and setup notes in docs/deeplinks.md (I will host them). Add a share button using the native share sheet.
```

**Acceptance criteria:**
- [ ] Tapping a link on a phone with the game installed opens the right room
- [ ] Hosting files and steps documented
- [ ] Share sheet opens with the link

### Day 35 · Proximity voice  
**Owner:** Claude · **Time:** 4h  
**Goal:** Voices in the dark, and the monster can hear.

**Prompt for Claude:**
```text
Add Photon Voice 2 with each speaker on their character (positional), wall occlusion via 1-3 raycasts at 5-10 Hz driving a low-pass filter, a push-to-talk radio channel with band-pass and static that rises near the monster, per-player mute, push-to-talk/open-mic toggle and a visible 'you are loud' meter. The master measures received voice loudness and turns it into noise events for the sim (only loudness, never audio). If voice fails to connect, the game continues without it. Voice is off with strangers by default.
```

**Acceptance criteria:**
- [ ] Voice muffles through walls on real phones
- [ ] Shouting near the monster triggers an Investigate (seen in the sim log)
- [ ] Voice failure does not break the match

## Week 8 — Phase 3 · Network test + gate
*Proof on real networks, crash reporting and CI, then confirm engine and networking.*

### Day 36 · Five-phone test plan  
**Owner:** Claude · **Time:** 3h  
**Goal:** A repeatable script for the real-world test.

**Prompt for Claude:**
```text
Write docs/net-tests.md as a step-by-step test script for 5 phones and 3-5 people: 20 code joins across Wi-Fi and LTE, kill the master mid-chase 5 times, background a phone 60s 5 times, switch Wi-Fi to LTE mid-match 5 times, a region-mismatch join, a version-mismatch join. Add in-game telemetry events for join success/failure reason, master changes and reconnect time, written to the perf JSON.
```

**Acceptance criteria:**
- [ ] Test script fits on 2 pages with a results table
- [ ] Telemetry events appear in a test run

### Day 37 · Run the network test  
**Owner:** You · **Time:** 2h  
**Goal:** Real people, real networks.

**Your part:**
- Gather friends with phones (or borrow devices) and follow docs/net-tests.md. Pull the logs with scripts/pull_perf.sh from each phone.

**Prompt for Claude:**
```text
Analyse the network test logs. Report join success rate, master-change recovery times, reconnect times and any state lost, against the targets: 20/20 joins, 0 room deaths, recovery < 3s. List every failure with its cause and a fix.
```

**Acceptance criteria:**
- [ ] Results table against targets
- [ ] Every failure has a cause and fix

### Day 38 · Crash reporting and accounts  
**Owner:** Claude · **Time:** 3h  
**Goal:** Know when the game crashes; never lose progress.

**Prompt for Claude:**
```text
Add Firebase Crashlytics (Android and iOS) and Unity Gaming Services anonymous sign-in with Cloud Save for a minimal profile (warden rank, settings). Rewards are granted only through a UGS Cloud Code function, never by a client. Document setup in docs/backend.md. Keep keys out of git.
```

**Acceptance criteria:**
- [ ] A forced test crash appears in the Crashlytics console
- [ ] Profile survives reinstall after sign-in link
- [ ] No keys committed

### Day 39 · CI pipeline  
**Owner:** Claude · **Time:** 4h  
**Goal:** Every change is built and tested automatically.

**Prompt for Claude:**
```text
Create GitHub Actions in ci/ (and .github/workflows/): on every PR run tools/validate, tools/combos, dotnet test, Unity EditMode tests via game-ci, the light-count and shader-variant checks, and a licence scanner that blocks GPL/AGPL dependencies. Nightly: an Android build. Document the needed secrets (Unity licence, etc.) in docs/ci.md.
```

**Acceptance criteria:**
- [ ] A PR shows all checks running
- [ ] A deliberately broken Law file fails CI
- [ ] A GPL test dependency is blocked

### Day 40 · Phase 3 report and decision  
**Owner:** You + Claude · **Time:** 2h  
**Goal:** Confirm the engine and networking with evidence.

**Your part:**
- Read the report and make the call on D-05 (engine) and D-06 (networking).

**Prompt for Claude:**
```text
Write reports/phase3_gate.md: results versus the exit criteria (30 fps p95 in minutes 10-15 on low tier, agent loop end to end, 20/20 joins, recovery < 3s, install size), what surprised us, open risks, and a recommendation to confirm or change Unity and Photon. Include the measured hours per task to re-plan later phases.
```

**Acceptance criteria:**
- [ ] Every exit criterion marked pass/fail with evidence links
- [ ] Clear recommendation
- [ ] Your decision recorded in research/24_DECISIONS_PENDING.md

## Week 9 — Phase 4 · Art pipeline
*Art rules written, Blender automation built, golden assets made by hand.*

### Day 41 · Art bible draft  
**Owner:** You + Claude · **Time:** 3h  
**Goal:** The rules every asset must follow.

**Your part:**
- Collect 20-30 reference photos you took or CC0 images (coastal buildings, sanatoriums, rust, fog). No screenshots of other games.

**Prompt for Claude:**
```text
Draft docs/art-bible.md from research/16_ART_DIRECTION.md: palette (amber safety, sea-glass cyan wrongness, coastal neutrals), roughness ranges, texel density per asset class, triangle and texture budgets per tier from research/10_CHARACTER_PIPELINE.md, silhouette rules (readable as black shape at 5% screen height), the film-grade look (LUT, grain, vignette), and banned things (gore focus, SCP looks, artist names in prompts). Make an HTML mood board page from my references in docs/moodboard/.
```

**Acceptance criteria:**
- [ ] Art bible covers palette, budgets, texel density and silhouette rules
- [ ] Mood board uses only your own or CC0 images

### Day 42 · Blender validator  
**Owner:** Claude · **Time:** 4h  
**Goal:** Every model checked automatically.

**Prompt for Claude:**
```text
Write blender/scripts/validate_asset.py for headless Blender 5.2 (blender -b file.blend -P validate_asset.py -- --class prop): checks triangle count per LOD against budgets, UV map present and no overlaps, texel density within range, no n-gons in deforming meshes, applied scale and sensible pivot, naming convention, material count, bone count and max 4 influences per vertex, and a provenance tag custom property. Output JSON and a short text report. Test on 3 sample meshes (one good, two broken).
```

**Acceptance criteria:**
- [ ] Good sample passes, broken samples fail with clear reasons
- [ ] Runs headless in under 30 seconds per file
- [ ] Budgets read from one shared config file

### Day 43 · LODs, baking and export  
**Owner:** Claude · **Time:** 4h  
**Goal:** From clean model to Unity in one command.

**Prompt for Claude:**
```text
Write blender/scripts: make_lods.py (LOD1/LOD2 at about 50% triangles each, preserving UV seams), bake.py (normal + AO from a high-poly or AI-source mesh onto the low-poly), export_unity.py (FBX with correct axes and scale, LOD group naming Unity recognises). Add scripts/asset_pipeline.sh that runs validate, LODs, bake, export, then copies into unity/Assets/Art/ and triggers import presets. Add a contact-sheet render (front, side, 3/4, wireframe, 120px silhouette) for review.
```

**Acceptance criteria:**
- [ ] One command turns a .blend into an imported Unity asset with LODs
- [ ] Contact sheet PNG generated per asset
- [ ] Unity shows the LOD group correctly

### Day 44 · Golden assets: wall kit and door  
**Owner:** You · **Time:** 6h  
**Goal:** Hand-made reference pieces that set the quality bar.

**Your part:**
- Model the sanatorium wall module (2m and 4m), a corner, and a door with frame in Blender, on a grid, using trim-sheet UVs.

**Prompt for Claude:**
```text
Help me with the golden wall kit: write a Blender helper (via MCP or script) that sets the grid to 0.25m snapping and metric units, creates a trim-sheet UV template, and checks module dimensions are exact multiples of 0.5m. After I finish, run asset_pipeline.sh on each piece and review the contact sheets against the art bible; list issues.
```

**Acceptance criteria:**
- [ ] Wall pieces snap together with no gaps in Unity
- [ ] All pieces pass the validator
- [ ] Contact sheets reviewed and issues listed

### Day 45 · Golden assets: bed and lantern + provenance  
**Owner:** You + Claude · **Time:** 6h  
**Goal:** Two more references, and the licence log in place.

**Your part:**
- Model a hospital bed and a hand lantern by hand.

**Prompt for Claude:**
```text
Build tools/provenance: a CLI that appends a line to provenance/assets.jsonl (asset id, tool and version, plan tier, date, prompt or input image, input licence, output hash, link to saved terms PDF, human edits with hours, final hash) and a check that every asset in unity/Assets/Art has a provenance entry. Add it to CI. Then run the pipeline on the bed and lantern and record their provenance (tool: hand-modelled).
```

**Acceptance criteria:**
- [ ] Every art asset has a provenance line
- [ ] CI fails if an asset has none
- [ ] Bed and lantern pass validation and import

## Week 10 — Phase 4 · Meshy vs Tripo
*Data-driven choice of AI 3D tool, and the first monster silhouettes.*

### Day 46 · Meshy test (5 props)  
**Owner:** You + Claude · **Time:** 4h  
**Goal:** Measure Meshy on real assets.

**Your part:**
- Buy one month of Meshy Pro. Save a PDF of its terms page into provenance/terms/.
- Generate the 5 props in Meshy using Claude's prompts and your own reference images.

**Prompt for Claude:**
```text
Write Meshy prompts for 5 props in our art style (barnacled anchor, ritual effigy, tape recorder, ferry bell, rotted chair) using only my reference images, no artist or franchise names. After I download the results to blender/incoming/meshy/, import each, run validate_asset.py on the raw mesh and report triangle count, UV state and problems. Start a timing sheet in reports/bakeoff.csv.
```

**Acceptance criteria:**
- [ ] 5 prompts written and logged in provenance
- [ ] Raw validation report per asset
- [ ] Timing sheet started

### Day 47 · Tripo test (5 props + 3 monster bases)  
**Owner:** You + Claude · **Time:** 4h  
**Goal:** Same test on Tripo, plus monsters.

**Your part:**
- Buy one month of Tripo Pro. Save its terms as a PDF into provenance/terms/.

**Prompt for Claude:**
```text
Generate the same 5 props through Tripo (its Blender add-on or the Tripo option in Blender MCP), using the same prompts and references. Also generate 3 monster bases for the Matron from my silhouette sketches, and try Tripo's auto-rig on one. Import, validate raw, and add rows to reports/bakeoff.csv.
```

**Acceptance criteria:**
- [ ] Same 5 props from Tripo, validated
- [ ] 3 monster bases imported; one auto-rig attempted and reported
- [ ] Provenance logged for each

### Day 48 · Cleanup race  
**Owner:** You · **Time:** 6h  
**Goal:** The real cost: hours to make each AI model game-ready.

**Your part:**
- Clean up each AI model until it passes the validator: Quad Remesher or manual retopology, UVs, bake from the AI mesh. Log your minutes per asset in reports/bakeoff.csv.

**Prompt for Claude:**
```text
While I clean up, help with each asset: run bake.py from the AI high-poly onto my low-poly, run the validator after each pass, and generate contact sheets. Keep reports/bakeoff.csv updated with validator passes and render links.
```

**Acceptance criteria:**
- [ ] Every asset either passes the validator or is marked abandoned with a reason
- [ ] Minutes logged per asset

### Day 49 · Bake-off decision  
**Owner:** You + Claude · **Time:** 2h  
**Goal:** Pick the tool(s) with evidence.

**Your part:**
- Decide which subscription to keep.

**Prompt for Claude:**
```text
Analyse reports/bakeoff.csv: average cleanup minutes per tool and asset type, validator pass rates, visual match to the golden assets (side-by-side contact sheet), and licence notes. Write reports/bakeoff.md with a recommendation (Meshy, Tripo, or both for different asset types) and the expected monthly cost.
```

**Acceptance criteria:**
- [ ] Recommendation backed by measured minutes
- [ ] Side-by-side comparison image included
- [ ] Decision recorded

### Day 50 · Matron silhouettes  
**Owner:** You + Claude · **Time:** 4h  
**Goal:** The monster's shape, approved before 3D work.

**Your part:**
- Sketch or generate 10-15 silhouette ideas (concept tool with clear commercial terms) and pick your top 3.

**Prompt for Claude:**
```text
Build a silhouette test tool: given images or a .blend, render each as a solid black shape on grey at 120px tall and at 5% of a phone screen, arranged on one comparison sheet. Run it on my candidates and the 3 Tripo bases. Score each against the art bible rules (one wrong proportion, readable at distance, not cartoonish, not SCP-like) and write notes.
```

**Acceptance criteria:**
- [ ] Comparison sheet generated
- [ ] Top 3 scored with notes
- [ ] You choose one silhouette

## Week 11 — Phase 4 · The Matron
*The first monster built, rigged, animated and running in the benchmark scene.*

### Day 51 · Matron base sculpt  
**Owner:** You · **Time:** 6h  
**Goal:** The chosen shape becomes a detailed sculpt.

**Your part:**
- Start from the AI base or block out by hand; sculpt the Matron in Blender (covered face, wrong proportions, workwear cloth).

**Prompt for Claude:**
```text
Support the sculpt: set up the Blender file with reference image planes from my chosen silhouette, a turntable camera, and the single-flashlight-in-fog review lighting from the art bible. Render a turntable preview whenever I ask and compare it to the silhouette.
```

**Acceptance criteria:**
- [ ] Sculpt matches the approved silhouette at 120px
- [ ] Review renders use the in-game lighting setup

### Day 52 · Retopology and UVs  
**Owner:** You · **Time:** 6h  
**Goal:** A clean, budget-sized mesh that can animate.

**Your part:**
- Retopologise to the Mid budget (20-30k triangles) with clean loops at joints; UV unwrap.

**Prompt for Claude:**
```text
Run validate_asset.py --class monster after each pass and report problems. Generate LODs, bake normals and AO from the sculpt, and produce the contact sheet. Check texel density against the art bible.
```

**Acceptance criteria:**
- [ ] Mesh passes validator for class monster
- [ ] LOD0 within budget; LOD1/2 generated
- [ ] Bakes clean with no obvious seams

### Day 53 · Rig  
**Owner:** You · **Time:** 4h  
**Goal:** The Matron can move.

**Your part:**
- Buy Auto-Rig Pro ($50). Rig the Matron (custom where needed) and weight paint.

**Prompt for Claude:**
```text
After I rig, write a script that poses the rig through a range-of-motion test (arms, neck turn beyond human range, lunge pose) and renders a contact sheet so we can spot bad weights. Export with Auto-Rig Pro's Unity preset via a script, check bone count (<= 75 Mid) and max 4 influences.
```

**Acceptance criteria:**
- [ ] Range-of-motion sheet shows no broken deformation
- [ ] Bone and influence limits pass
- [ ] Imports into Unity as a Generic rig

### Day 54 · Animation  
**Owner:** You · **Time:** 6h  
**Goal:** Movement is where the horror lives.

**Your part:**
- Record yourself with Rokoko Vision (or pose in Cascadeur): idle-still, slow walk, sudden lunge, search, stagger/recover, head turn. Clean up in Blender.

**Prompt for Claude:**
```text
Write a retarget script for the Rokoko/Cascadeur clips onto the Matron rig, trim and loop them, and export each as a Unity clip with root motion where needed. In Unity, build the Animator via an editor script mapping the sim's states (Patrol, Investigate, Chase, Attack, Recover...) to clips, with the attack windup >= 0.6s.
```

**Acceptance criteria:**
- [ ] All 6 clips play on the Matron in Unity
- [ ] Animator built by script, mapped to sim states
- [ ] Attack windup measured >= 0.6s

### Day 55 · Matron in the benchmark  
**Owner:** Claude · **Time:** 3h  
**Goal:** Check the real monster costs what we budgeted.

**Prompt for Claude:**
```text
Replace the capsule in Benchmarks/DarkCorridor with the Matron (LOD group, master monster shader, rim light for readability, shadow from the player's flashlight on Mid/High), driven by the sim brain. Build to both phones, ask me to run a 15-minute soak, and compare against the capsule run in a before/after table.
```

**Acceptance criteria:**
- [ ] Matron runs in the benchmark on both phones
- [ ] Soak still holds 30 fps p95 in minutes 10-15 on low tier (or fixes listed)
- [ ] Silhouette readable in a bright room (you confirm)

## Week 12 — Phase 4 · Look test + gate
*Pick the art direction on a real cheap phone in a bright room.*

### Day 56 · Look test room A  
**Owner:** Claude · **Time:** 4h  
**Goal:** Option A: Grounded Coastal Gothic.

**Prompt for Claude:**
```text
Build LookTest/RoomA from the golden assets and Matron: believable PBR materials, heavy height fog, grey-blue palette with amber safe light, LUT per the art bible option A. Same camera path and lighting rig for all three rooms so they compare fairly. Capture screenshots on the Galaxy A16 at fixed points.
```

**Acceptance criteria:**
- [ ] Room A builds to phone
- [ ] Screenshots captured at the 5 fixed camera points

### Day 57 · Look test room B  
**Owner:** Claude · **Time:** 4h  
**Goal:** Option B: Painterly Dread.

**Prompt for Claude:**
```text
Build LookTest/RoomB: same layout, painterly material treatment (simplified textures, stronger value contrast, limited palette), silhouette-first lighting. Capture the same 5 screenshots on the Galaxy A16.
```

**Acceptance criteria:**
- [ ] Room B builds to phone
- [ ] Same 5 screenshots captured

### Day 58 · Look test room C  
**Owner:** Claude · **Time:** 4h  
**Goal:** Option C: Analog Film Realism (the recommendation).

**Prompt for Claude:**
```text
Build LookTest/RoomC: option A assets seen through a single merged post pass written in HLSL: film LUT (faded blacks, warm highlights, cyan shadows), procedural grain, vignette; halation-style bloom on High only; accessibility toggles for grain and chromatic effects. Measure the post pass cost on the A16. Capture the same 5 screenshots.
```

**Acceptance criteria:**
- [ ] Single merged post pass, cost measured on the A16
- [ ] Grain and effects can be turned off in settings
- [ ] Same 5 screenshots captured

### Day 59 · Bright-room test  
**Owner:** You · **Time:** 2h  
**Goal:** Judge the looks the way real players will see them.

**Your part:**
- Play each room on the Galaxy A16 in a bright room and in the dark. Ask 3+ people which is scariest and which they would download. Note answers in docs/looktest-results.md.

**Prompt for Claude:**
```text
Combine the screenshots into one side-by-side comparison page (docs/looktest/index.html) with each room's frame cost, memory and the people's votes from docs/looktest-results.md. Add a recommendation, honestly noting where the votes disagree with the research.
```

**Acceptance criteria:**
- [ ] Comparison page with screenshots, costs and votes
- [ ] Recommendation written

### Day 60 · Phase 4 report and decision  
**Owner:** You + Claude · **Time:** 2h  
**Goal:** Lock the art direction and the pipeline.

**Your part:**
- Decide D-12 (art direction) and D-11 (pipeline and tool subscriptions).

**Prompt for Claude:**
```text
Write reports/phase4_gate.md: the chosen look, measured minutes per asset for each pipeline route, the bake-off result, Matron cost on phones, open art risks, and a re-estimated plan for Phase 5 (multiplayer prototype) and Phase 6 (vertical slice) using the real velocity measured in Phases 2-4. Update research/19_PRODUCTION_ROADMAP.md with the new estimates.
```

**Acceptance criteria:**
- [ ] Report uses measured numbers
- [ ] Roadmap updated
- [ ] Decisions recorded in research/24_DECISIONS_PENDING.md
