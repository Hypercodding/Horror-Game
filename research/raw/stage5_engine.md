# Stage 5: Engine Selection for "Hollow Laws" (Unity vs Unreal vs Godot)

**Date:** 2026-10-06 · **Author role:** Mobile game technical director (research only, nothing built)
**Decision served:** D-05 Engine (RED gate) in `24_DECISIONS_PENDING.md`

**Evidence labels**
- **FACT**: verified on a fetched page during this session. The source URL is given.
- **FACT (secondary)**: taken from a third-party or aggregator page, not the vendor. Treat it with some caution.
- **INFERENCE**: my reasoning or practitioner knowledge. It was not verified against a 2025–2026 source in this session.
- **Evidence insufficient**: I could not verify it. Do not rely on it until it is measured or checked.

**Method limits (read first)**
- The web-search budget for this session ran out partway through. After that, all verification was done by fetching official pages directly.
- Several vendor pages blocked automated fetching: unrealengine.com/license and EULA (HTTP 403), the Photon docs (cookie wall), and several EOS and Vivox docs pages (404 after site moves).
- Where that happened I used secondary sources or marked the claim INFERENCE.
- One fetch of the Unreal "Mobile Rendering Features Reference" page returned a feature list. When I re-queried it for verbatim text, the page was empty. **I discarded that list.** Claims about Unreal mobile features below use only the UE 5.8 release notes, or are marked INFERENCE.
- Empty-build install sizes could not be verified with 2026 numbers. They are marked as such, and measuring them is the first task of the validation spike (§10).

---

## 0. Executive summary

**Recommendation: Unity 6.3 LTS + URP (Forward+ path, baked lighting + Adaptive Probe Volumes, tiered quality assets). Networking: Photon Fusion 2 + Photon Voice for the first prototype, or NGO 3.x + UGS Lobby/Relay + Vivox. Move to headless dedicated servers on Edgegap when "server-authoritative" becomes a hard requirement.**

**Weighted score (out of 10): Unity 7.91 · Godot 6.62 · Unreal 6.50.** Confidence: **medium-high (~75%)**.

Why Unity wins for this team:
1. **An AI agent can drive it well, and this is now vendor-supported.** Unity ships three free tools:
   - a Unity CLI with a built-in MCP mode,
   - an official MCP server,
   - an official agent plugin that explicitly supports Claude Code.

   There is also a very active community MCP (14.7k stars, v10.0.0 on 2026-06-30). Scenes and prefabs are stored as text YAML by default. Test Framework and builds both run from the command line.
2. **Proven for mobile 3D multiplayer at every scale**: Call of Duty: Mobile, Genshin Impact, Among Us.
3. **The deepest multiplayer and voice ecosystem** for a 4–5 player room game: Fusion, NGO, FishNet, Mirror, UGS Lobby/Relay/Distributed Authority, and Vivox (free up to 5,000 PCU).

Godot is the most AI-friendly engine by file format: everything is text and the scripting language is simple. But it loses on three things that matter here:
- **Mobile 3D atmosphere**: the Mobile renderer has no volumetric fog, SSAO or SSR, and allows 8 omni/spot lights per mesh.
- **Mobile maturity**: crash rates in the two reference titles only fell from about 4% to under 1% in 2026.
- **Voice and networking**: thin ecosystems.

Unreal has the best raw visuals and AI perception built in. It is the worst fit for one person plus an AI agent:
- Assets are binary.
- Much of the logic lives in Blueprints.
- Its MCP plugin is experimental (UE 5.8), and hands-on reports describe 5–15+ minute agent turns.
- C++ iteration is heavy.
- UE6 (Verse-centric) is slated for early access in late 2027, in the middle of this project's lifetime.

---

## 1. Current versions (verified October 2026)

| Engine | Current state | Label / Source |
|---|---|---|
| **Unity** | **6.3 LTS** is supported until **December 2027**. 6.0 LTS support ends **October 2026**. | FACT: https://unity.com/releases/unity-6/support |
| Unity | 6.5 was available as a Supported (non-LTS) release around July 2026. 6.6 came out on 2026-08-31 (non-LTS). | FACT (secondary): https://endoflife.ai/unity/6000.6 , https://unity.com/releases/unity-6-releases |
| **Unreal** | **UE 5.8** was released around **2026-06-21**. | FACT (secondary): https://www.invenglobal.com/articles/23006/unreal-engine-58-released-enhanced-large-scale-open-world-and-ai-workflows ; release notes: https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-5-8-release-notes |
| Unreal | **UE6** is targeting "Early Access release by late 2027, with the full version planned for release 12 to 18 months later". Verse is positioned as the core language. | FACT (secondary): https://www.invenglobal.com/articles/22900/unreal-engine-6-to-feature-fundamental-overhaul-targeting-early-access-release-by-late-2027 |
| **Godot** | **4.7** stable (around 2026-06-24). 4.6 shipped on 2026-01-26. 4.5.2 shipped on 2026-03-19 with mobile rendering fixes. | FACT: https://godotengine.org/releases/4.7/ ; FACT (secondary) for dates: https://linuxiac.com/godot-4-6-open-source-game-engine-released-with-workflow-improvements/ , https://godotengine.org/article/godot-mobile-update-apr-2026/ |

**INFERENCE:** For a project starting in Q4 2026 with an 18–30 month horizon, **Unity 6.3 LTS** is the safe baseline. Start on 6.3 LTS and evaluate the next LTS (expected around late 2026 or 2027 under Unity's yearly LTS cadence) at the vertical-slice milestone. Do **not** start on 6.0 LTS, whose support ends this month.

---

## 2. Top-weighted criterion: how well an AI coding agent (Claude Code) can drive each engine

### 2.1 Unity

| Aspect | Finding | Label / Source |
|---|---|---|
| Official MCP | Unity MCP ships in the `com.unity.ai.assistant` package and needs Unity 6 (6000.0)+. It "connects… agents, such as Claude Code and Cursor, to the Unity Editor". Tools cover scenes, assets, scripts and the console, e.g. `Unity_ReadConsole`. Custom tools can be registered in C#. Package version 2.0.0-pre.1 is pre-release. | FACT: https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.0/manual/unity-mcp-overview.html , https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.0/manual/unity-mcp-get-started.html |
| Official CLI + plugin | Unity's AI page says: "Drive Unity from your terminal. Install the Editor, create and open projects, and use built-in MCP Mode". It also says: "CLI, MCP server and Unity's official plugin are all free to use with no concurrency limits." The official plugin gives agents "Unity's engineering skills, and the Unity CLI for live Editor control". It covers URP, Shader Graph, Vivox, AI Navigation and physics, and supports **Claude Code**, Codex and Grok. | FACT: https://unity.com/products/ai |
| Cost caveat | A May 11, 2026 blog post said MCP required "an active trial or subscription to Unity's AI tools beta". The current product page says CLI/MCP/plugin are free, and the in-editor assistant costs $10/month on Personal (included in Pro). **The sources conflict. The newer product page is more likely current.** All of this is still **beta**. | FACT: https://unity.com/blog/unity-ai-mcp-how-to-get-started ; https://unity.com/products/ai |
| Community MCP | CoplayDev "MCP for Unity" has 14.7k stars, v10.0.0 (2026-06-30), MIT licence, and "48 focused MCP tool entrypoints": scenes, scripts, assets, tests, profiling, builds, play mode, console. It supports Unity 2021.3 through 6.x. | FACT: https://github.com/CoplayDev/unity-mcp |
| Text formats | Asset Serialization **Force Text** is the default, so scenes, prefabs and materials are YAML and diffable. | FACT: https://docs.unity3d.com/6000.3/Documentation/Manual/class-EditorManager.html |
| Practical text caveat | Unity YAML is verbose and references objects by GUID/fileID. Hand-editing prefabs or scenes as text is fragile, so an agent should change scenes **through editor scripts or MCP calls** and keep raw YAML edits small. | INFERENCE |
| Scripting | C#. LLMs have large amounts of Unity C# training data. | INFERENCE |
| CLI tests | Unity Test Framework: `-runTests -batchmode -projectPath … -testResults … -testPlatform EditMode/PlayMode/<BuildTarget>`. It can run on a built player for a device target. | FACT: https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html |
| Headless builds | `-batchmode -executeMethod BuildScript.Build` for Android/iOS (iOS exports an Xcode project). | INFERENCE (long-standing, well-known Unity CLI behaviour; not re-fetched) |
| Editor-only work | Shader Graph and VFX Graph are visual. Hand-written HLSL URP shaders are an all-text alternative. Lightmap/APV baking and Animator controllers are possible through script APIs. | INFERENCE |

### 2.2 Unreal Engine

| Aspect | Finding | Label / Source |
|---|---|---|
| Official MCP | UE 5.8 includes an "MCP (Model Context Protocol) plugin for the Unreal Editor", marked **experimental**. | FACT: https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-5-8-release-notes |
| Hands-on test | In Puget Systems' test (2026-07-09), Claude built Blueprint logic end to end, but "did not have the ability to construct PCG graphs from scratch". Responses took **5–15+ minutes**, which breaks iterative workflows. | FACT: https://www.pugetsystems.com/blog/2026/07/09/unreal-engine-mcp-hands-on-testing-ai-inside-the-editor/ |
| Community MCP | chongdashu/unreal-mcp has 2.1k stars, is marked "EXPERIMENTAL… breaking changes may occur", and needs UE 5.5+. Tools cover actors and Blueprint node graphs. | FACT: https://github.com/chongdashu/unreal-mcp |
| Python | Python editor scripting can run headless via a commandlet (`-run=pythonscript`). It is "only available in the Unreal Editor, not when your Project is running". | FACT: https://dev.epicgames.com/documentation/en-us/unreal-engine/scripting-the-unreal-editor-using-python |
| Asset format | `.uasset`/`.umap` are binary, and Blueprints live inside them. Diffs and merges need the editor. One File Per Actor reduces level contention but does not make assets text. | INFERENCE (well-established). OFPA doc: https://dev.epicgames.com/documentation/en-us/unreal-engine/one-file-per-actor-in-unreal-engine |
| Iteration cost | C++ compile/link plus editor reload, long shader compiles, and Android/iOS cook and package times are the slowest of the three engines. A dedicated server target needs a source-built engine. | INFERENCE |
| Future churn | UE6 moves to Verse, and Actors/Blueprints will "gradually shift to the new framework". | FACT (secondary): Inven link above |

### 2.3 Godot

| Aspect | Finding | Label / Source |
|---|---|---|
| Official MCP | None found. | Evidence insufficient (no official server found in searches) |
| Community MCP | Coding-Solo/godot-mcp has about 6k stars, MIT licence, and 13+ tools: launch editor, run project, capture debug output, create scenes and nodes, UID management (4.4+). The install line is `claude mcp add godot -- npx @coding-solo/godot-mcp`. | FACT: https://github.com/Coding-Solo/godot-mcp ; FACT (secondary): https://dev.co/ai/mcp/godot-mcp |
| Text formats | `.tscn` and `.tres` are human-readable text. Short, line-oriented files are the most agent-friendly format of the three engines. | INFERENCE (well-established Godot design) |
| CLI | `godot --headless --export-release "Preset" out` and `-s script.gd` (SceneTree/MainLoop). `--headless` "is **required** on platforms that do not have GPU access (such as continuous integration)". | FACT: https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html |
| Tests | Engine `--test` exists only in builds compiled with `tests=yes`. Game tests use community frameworks (GUT, gdUnit4). | FACT for `--test`: same link; gdUnit4/GUT maturity: Evidence insufficient (not verified this session) |
| Scripting | GDScript plus C# (.NET). INFERENCE: LLMs sometimes mix Godot 3 and Godot 4 APIs. This is manageable with docs in context. C# on mobile export has historically lagged GDScript (not re-verified). |
| Mobile tooling | 4.5–4.6 added native Android debug symbols, Firebase Test Lab instrumented tests, Perfetto/Instruments tracing, and editor device mirroring. | FACT: https://godotengine.org/article/godot-mobile-update-apr-2026/ |

### 2.4 Verdict on AI drivability
- **Godot 9/10**: best formats and simplest loop. The only gap is that there is no vendor MCP.
- **Unity 8/10**: first-party MCP, CLI and Claude Code plugin (beta, but vendor-backed), the largest training corpus, and CLI tests and builds. YAML is noisy, but scene work can go through tools.
- **Unreal 4/10**: binary assets, Blueprint-centric logic, and an experimental MCP with very long agent turns. Python is editor-only.

---

## 3. Mobile platform support, build pipeline, profiling, install size

| Topic | Unity | Unreal | Godot |
|---|---|---|---|
| Android/iOS export | Mature (IL2CPP, Gradle, Xcode project). INFERENCE | Mature but heavy (SDK/NDK via Turnkey; UE 5.8 added "simpler automated setup… using Turnkey"). FACT: UE 5.8 notes | Works. 4.7 added a "Stable Android Build Environment (GABE)". FACT: https://godotengine.org/releases/4.7/ . iOS export settings were tightened in 4.5–4.6. FACT: mobile update link |
| Device stability | Many shipped titles (§9). INFERENCE: low risk | Many shipped titles. Big teams do heavy optimisation (PUBG Mobile supports 22,000+ device models; see `raw/stage1_mobile.md`) | Kamaeru and Rift Riff crash rates went "from ~4% to less than 1%" after the 2026 fixes. FACT: https://godotengine.org/article/godot-mobile-update-apr-2026/ . INFERENCE: still the youngest mobile 3D stack |
| On-device profiling | Unity Profiler (device connect), Memory Profiler, Frame Debugger; works with AGI and Xcode Instruments. INFERENCE | Unreal Insights, ProfileGPU, AGI/Instruments. INFERENCE | Built-in profiler. Perfetto (Android) and Instruments (Apple) tracing added in 4.5–4.6. FACT: mobile update link |
| Empty mobile build size | **Evidence insufficient** (no 2026 measurement found). INFERENCE: tens of MB for URP IL2CPP ARM64 | **Evidence insufficient.** INFERENCE: largest of the three (often around 100 MB+ before content) | **Evidence insufficient.** Docs only give relative savings (e.g. stripping cuts binaries "by a factor between 5× and 10×"). FACT: https://docs.godotengine.org/en/stable/engine_details/development/compiling/optimizing_for_size.html |

**INFERENCE:** Install size matters a lot in emerging markets where horror co-op titles are popular. For reference, Horrorfield's iOS build is 431 MB (FACT, `raw/stage1_mobile.md`). Measure all three empty builds on day 1 of the spike.

---

## 4. Mobile rendering for this art direction

The look needs: darkness, a flashlight cone per player, fog, a few dynamic shadowed lights, baked ambience, grain, vignette and colour grading.

### 4.1 Unity URP
- Rendering paths (FACT: https://docs.unity3d.com/6000.3/Documentation/Manual/urp/rendering-paths-comparison.html):
  - Forward: 9 realtime lights per object.
  - Forward+: no per-object light limit, up to 256 per camera, MSAA supported, "Low performance impact".
  - Deferred: "High performance impact" on mobile because of the G-buffer passes, and no MSAA.
- **Adaptive Probe Volumes** are available in URP, with streaming and runtime sky occlusion. The docs list **no mobile-specific limits**. FACT: https://docs.unity3d.com/6000.3/Documentation/Manual/urp/probevolumes-concept.html . INFERENCE: profile APV memory and sample cost on low-tier devices, or fall back to classic Light Probes there.
- Volumetric fog: **Evidence insufficient** that URP 6.3 has a built-in volumetric fog. INFERENCE: it does not. Use the built-in distance fog, plus fake volumetric cone meshes and particles, or a custom or Asset Store volumetric pass on the high tier only.
- Post-processing through the URP Volume system (bloom, tonemapping, LUT grading, vignette, film grain, chromatic aberration). INFERENCE.
- Shader authoring: HLSL text (agent-friendly) or Shader Graph (visual). INFERENCE.
- **Score: 7/10.** Good mobile quality per millisecond. Atmospheric fog takes custom work.

### 4.2 Unreal mobile renderer
- In UE 5.8, "Multi-pass deferred rendering [is] the default path across mobile platforms (with forward rendering still available as an opt-in)". 5.8 also added FP16 shader usage and **contact shadows on mobile**. Lumen Lite ("twice as fast as Lumen high quality") is a new GI tier. INFERENCE: it is aimed at Switch 2 and console-class hardware, not phones. FACT: UE 5.8 release notes.
- Mobile support for volumetric fog, movable point-light shadows, and the exact light count limits: **Evidence insufficient** (the reference page failed to load verifiably). INFERENCE: Unreal can hit the best visual ceiling on high-end phones with GPU Lightmass baked lighting, but it costs the most per frame. Low-end Android needs device-profile work on the scale big teams do.
- **Score: 8/10** for quality ceiling, with a higher performance-engineering burden.

### 4.3 Godot Mobile / Compatibility
- The Mobile renderer **lacks** VoxelGI, SDFGI, SSIL, **Volumetric Fog**, SSR and **SSAO**. It allows omni/spot lights "8 per mesh, 256 per view". Compatibility (GLES3) covers "older mobile devices". FACT: https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html (4.7 docs).
- 4.6 improved debanding and HDR precision on mobile and fixed Mali/Adreno Vulkan crashes. FACT (secondary): https://www.oflight.co.jp/en/columns/godot-4-5-and-4-6-feature-update-2026 ; https://phoronix.com/news/Godot-4.6-Released
- 4.7 adds AreaLight3D and HDR output. INFERENCE: area lights are a Forward+ desktop feature, not a mobile one.
- INFERENCE: LightmapGI baking plus distance and height fog plus fake cones can still look good. But Godot's two signature "horror" tools, volumetric fog and FogVolumes, are unavailable on the Mobile renderer.
- **Score: 5/10.**

---

## 5. Animation, AI/navigation, physics

| | Unity | Unreal | Godot |
|---|---|---|---|
| Skeletal / retargeting / IK | Mecanim Humanoid retargeting, Animation Rigging (IK). INFERENCE | Control Rig, IK Retargeter, full-body IK, motion matching. INFERENCE. Strongest | AnimationTree, SkeletonProfile retargeting, SkeletonModifier IK. INFERENCE |
| Navigation | AI Navigation package (NavMesh). The official agent plugin lists "AI Navigation" as a covered skill. FACT: https://unity.com/products/ai | Recast NavMesh, Behavior Trees, StateTree, EQS, and **AIPerception (sight and hearing senses)**, which is a direct fit for the "Laws" monster. INFERENCE | NavigationServer3D, NavigationAgent3D. INFERENCE |
| Perception (sight cones / hearing) | Hand-rolled (raycasts plus a noise-event bus). That is roughly 1–2 days of agent work. INFERENCE | Built-in. INFERENCE | Hand-rolled. INFERENCE |
| Physics | PhysX built in. **Havok for Unity entitlement removed from 6.3 LTS.** Irrelevant here. | Chaos. INFERENCE | Jolt integration in recent 4.x. **Evidence insufficient** on the current default status |

FACT (Havok): https://unity.com/products/pricing-updates

**INFERENCE:** The monster AI is rule-driven, uses simple senses and runs on the server. Unreal's built-in perception advantage is real but small for an agent writing code. Text C# or GDScript state machines and BT code are easier for Claude than Blueprint BTs.

---

## 6. Networking and multiplayer ecosystem

### 6.1 Landscape facts (2026)
- **Unity Multiplay Game Server Hosting is deprecated.** "As of April 1st, 2026… Customers can no longer scale new game servers or make new allocations." The software was licensed to **Rocket Science Group**. Matchmaker, Relay, Lobby and Distributed Authority are unaffected. FACT: https://status.unity.com/info_notices/362941 ; FACT (secondary): https://accelbyte.io/blog/unity-multiplay-is-transitioning-practical-paths-forward-for-multiplayer-studios-using-or-evaluating-multiplay . Rocket Science pricing is not published. FACT (secondary, commercial source): https://crux.supercraft.host/blog/unity-multiplay-shutdown-where-studios-actually-went-2026/
- **Hathora closed game server hosting on 2026-05-05** and pointed users to GameFabric (Nitrado). FACT (secondary, written by competitor Gameye): https://gameye.com/blog/game-server-shake-up-2026
  - INFERENCE: avoid single-vendor lock-in for hosting. Prefer container-based hosts and a netcode layer that can move between them.
- **Edgegap**: Edge Cloud costs "$0.00115/vCPU/minute", with nothing charged while idle. The free trial (no card) allows up to 1.5 vCPU / 3 GB. Matchmaking runs from about $22 to $395 per month. Relays have a free tier of 50 CCU. FACT: https://edgegap.com/pricing
  - INFERENCE: a 15-minute match on 0.5 vCPU costs about $0.009 in compute before egress.
- **Unity Gaming Services** (FACT: https://unity.com/products/gaming-services/pricing):

  | Service | Free tier | Paid |
  |---|---|---|
  | Relay | first 50 average monthly CCU | $0.16 per extra CCU |
  | Lobby | 10 GiB per month per region group | per GiB after that |
  | Distributed Authority | 6,000 connectivity hours per month | $0.001 per hour after that |
  | Vivox | **up to 5,000 PCU** | the page's paid-tier figure was garbled in extraction; verify it |

- **Netcode for GameObjects 3.1.0** needs Unity 6.0+ and supports iOS and Android. Supported topologies: client-server (dedicated or listen server) and **Distributed Authority**. Distributed Authority "relies on the assumption that each game instance can be trusted", and client-server is recommended where "a centralized, trusted server" or client-side prediction is needed. FACT: https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.1/manual/index.html , https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.1/manual/terms-concepts/network-topologies.html
- **Photon Fusion** pricing (FACT: https://www.photonengine.com/fusion/pricing):

  | Plan | Price | Notes |
  |---|---|---|
  | Development | free | 20 CCU, development only |
  | Launch tier | free | 100 CCU, one app |
  | 100 CCU | $95 | 12 months |
  | 500 CCU | $125/mo | |
  | 1,000 CCU | $250/mo | |
  | Premium | $0.50 per CCU | $1,000/mo minimum |

- **Photon Voice** pricing (FACT: https://www.photonengine.com/voice/pricing): 20 CCU free (development), $95 for 100 CCU for 12 months, $95/mo for 500 CCU, $185/mo for 1,000 CCU.
- **FishNet**: 2.1k stars, active, Asset Store plus UPM. FACT: https://github.com/FirstGearGames/FishNet . Feature claims (prediction, lag compensation): INFERENCE from its docs reputation, not re-verified.
- **Unreal**: built-in replication. "Iris is now production-ready for licensees in UE 5.8". FACT: UE 5.8 notes. EOS (lobbies, sessions, P2P, voice) is free. INFERENCE: I could not fetch the EOS docs pages (404s); the EOS voice details are **Evidence insufficient** this session.
- **Godot**: high-level multiplayer over ENet, WebRTC or WebSocket, server authority by default, dedicated server export possible. Prediction and lag compensation are left to the developer. FACT: https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html . **netfox** (1.1k stars, MIT) adds client prediction, server reconciliation, interpolation, rollback and noray connectivity. FACT: https://github.com/foxssake/netfox
- **Nakama**: open-source server. Heroic Cloud pricing is per CPU and quote-based. Support packages start at $2,000/mo. FACT: https://heroiclabs.com/pricing/ . INFERENCE: self-hosting Nakama OSS is viable for lobbies, invites, friends and storage on any engine.

### 6.2 Networking stack shortlist per engine

The game needs 4–5 players, ~15-minute rooms, server-authoritative play, invite links and AI companions.

**Unity (recommended engine)**
1. **Photon Fusion 2 (Host mode first, Server mode later) + Photon Voice 2.** This is the fastest route to a polished 5-player room: managed rooms and matchmaking, room codes for invite links, and built-in tick and prediction (INFERENCE).
   - Cost: free at 100 CCU, then $125/mo for 500 CCU.
   - Risk: Host mode is host-authoritative, not truly server-authoritative. Fusion Server mode on headless builds hosted on Edgegap closes that gap (INFERENCE: Fusion supports dedicated servers; verify the current Fusion 2 docs).
2. **NGO 3.x (client-server) + UGS Lobby + Relay + Vivox (positional channels).** First-party, with the deepest Unity and AI-plugin integration (Vivox is in the official plugin's skill list).
   - Start with a listen server over Relay.
   - Later ship a headless dedicated server on Edgegap or Rocket Science, with UGS Matchmaker, which now supports third-party hosts (FACT, secondary: Unity status/AccelByte links above).
3. **FishNet + Edgegap + Vivox or Photon Voice.** Free and open-source netcode with no CCU fee. More DIY.
- Do **not** pick Distributed Authority for a monster-AI horror game: a trusted server should own the "Laws" AI, the perception checks and the revive state.

**Unreal (if chosen)**
1. Native replication (listen server first) + EOS Sessions/Lobbies + EOS Voice. Dedicated server (source-built engine) on Edgegap later.
2. Native replication + Nakama (lobbies, invites) + Vivox or Agora voice.

**Godot (if chosen)**
1. High-level multiplayer + netfox + Nakama (lobbies, matchmaking, invite links) + headless dedicated server on Edgegap.
2. Voice: **Evidence insufficient** for a mature, maintained Godot mobile voice SDK. Expect to write native Android/iOS plugins around Vivox, Agora or Tencent GME. That is high effort and high risk for a solo developer.

---

## 7. Voice chat (proximity)

| | Unity | Unreal | Godot |
|---|---|---|---|
| First-party/turnkey | **Vivox**: free up to 5,000 PCU (FACT, UGS pricing). It has positional 3D channels (INFERENCE: the docs URLs 404'd this session; the feature is long-standing). Covered by Unity's official agent plugin (FACT). | **EOS Voice**: free (INFERENCE; docs unreachable). Vivox has historically had an Unreal SDK (INFERENCE). | None (Evidence insufficient) |
| Alternatives | Photon Voice 2 (priced above), Agora, Tencent GME | Agora, GME, Photon Voice | Community addons; native plugin work |
| Score | 9 | 7 | 4 |

Prior research shows R.E.P.O. ships Photon PUN + Photon Voice, with voice tied to character animation (FACT, `raw/stage1_coop_pc.md`, Photon case study).

---

## 8. Asset pipeline and Blender

- **Godot**: glTF 2.0 is "(recommended)". `.blend` files import directly (needs Blender 3.0+). FBX goes through ufbx (the default since 4.3). FACT: https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/importing_3d_scenes/available_formats.html . This is the best Blender round-trip of the three.
- **Unity**: native FBX import (INFERENCE). glTF via **glTFast** (editor import and runtime, Draco/KTX/meshopt) on URP, HDRP and Built-in "on all platforms". FACT: https://docs.unity3d.com/Packages/com.unity.cloud.gltfast@6.0/manual/index.html . The Asset Store is the largest source of horror props, shaders and volumetrics (INFERENCE).
- **Unreal**: FBX and Interchange glTF, plus Fab marketplace content (INFERENCE). Much of the high-end content (Nanite, MetaHuman) is unsuitable for low-end mobile (INFERENCE).
- **AI 3D tools** (e.g. Meshy, Tripo, Rodin): INFERENCE. All of them export glTF/FBX, so the engine is not the bottleneck. The real cost is retopology and LOD work in Blender.

Scores: Unity 8, Unreal 8, Godot 7. Godot loses a point to Unity for its much smaller asset store, despite having the best Blender integration.

---

## 9. Real shipped mobile multiplayer 3D games per engine

| Engine | Titles | Label / Source |
|---|---|---|
| Unity | **Call of Duty: Mobile** | FACT: https://en.wikipedia.org/wiki/Call_of_Duty:_Mobile |
| | **Genshin Impact** (Android/iOS) | FACT: https://en.wikipedia.org/wiki/Genshin_Impact |
| | **Among Us** (mobile-first, cross-play) | FACT: https://en.wikipedia.org/wiki/Among_Us |
| | PC co-op horror: Phasmophobia (moving to Unity 6 in October 2026), Lethal Company (NGO), R.E.P.O. (Photon) | FACT: `raw/stage1_coop_pc.md` |
| Unreal | **PUBG Mobile** (UE4) | FACT: https://en.wikipedia.org/wiki/PUBG_Mobile |
| | **Dead by Daylight Mobile** (UE4). Shut down 2025-03-20 after 25M downloads. | FACT: https://en.wikipedia.org/wiki/Dead_by_Daylight |
| Godot | Kamaeru: A Frog Refuge; Rift Riff (mobile launches December 2025). Neither is a 3D online co-op shooter or horror game. | FACT: https://godotengine.org/article/godot-mobile-update-apr-2026/ |
| | Large-scale 3D mobile multiplayer Godot hits | **Evidence insufficient** (none found) |

**INFERENCE:** Unreal's mobile hits come from teams of hundreds (Tencent, NetEase). Unity has both mega-teams and very small teams (Among Us started with 3 people) shipping mobile multiplayer.

---

## 10. Licensing and cost (2026)

- **Unity** (FACT: https://unity.com/products/pricing-updates):
  - Personal is free for "up to $200,000 in revenue and funding", and the splash screen is optional in Unity 6.
  - Pro costs **$2,310/yr per seat** ($210/mo), after a 5% increase on 2026-01-12.
  - The **Runtime Fee is cancelled** and "will not apply to any games made with Unity 6 or any other version".
  - DevOps free tier grows to 25 GB.
  - Optional AI assistant: $10/mo on Personal; CLI and MCP free. FACT: https://unity.com/products/ai
- **Unreal**: 5% royalty on gross revenue above **$1M lifetime per title**. FACT (2020 announcement): https://mcvuk.com/?p=209516 . 3.5% if the game launches on the Epic Games Store at the same time, effective 2025-01-01. INFERENCE: on mobile this mainly matters for Android via the EGS mobile store. FACT (secondary): https://wnhub.io/ru/news/engines/item-45651 . I could not fetch the current EULA (403); INFERENCE: the terms are unchanged.
- **Godot**: MIT licence, free, no royalty. INFERENCE (well-established).
- Shared costs on every engine: Apple and Google store fees, and backend/hosting. A solo developer earning under $200k/year pays **$0 in engine fees on all three**.

Scores: Unity 7 (seat fee above $200k, plus a history of pricing volatility), Unreal 8, Godot 10.

---

## 11. Community, documentation, long-term risk

- **Unity**:
  - Largest mobile developer community and the largest LLM training corpus (INFERENCE).
  - Corporate risk is real. Examples: the 2023 runtime-fee episode, later cancelled; Multiplay deprecated in 2026; Havok entitlement removed. LTS cadence is predictable (FACT, support page).
  - **Score 9 (community), 6 (risk).**
- **Unreal**:
  - Excellent docs and source access (INFERENCE).
  - Risk: the **UE6 / Verse transition** (early access late 2027, full release 12–18 months later) lands mid-project. Mobile is a secondary focus for Epic, outside Fortnite (INFERENCE).
  - **Score 7 / 7.**
- **Godot**:
  - Fast-growing: 700+ new Godot games on Steam in 2026, and 300+ contributors to 4.7 (FACT: https://godotengine.org/releases/4.7/). The Foundation is actively funding mobile work (FACT: mobile update).
  - MIT removes vendor risk. Mobile 3D and online play is still the least proven area (INFERENCE).
  - **Score 7 / 7.**

---

## 12. Weighted decision matrix

### 12.1 Weights and why (solo owner + Claude Code)

| # | Criterion | Weight | Justification |
|---|---|---|---|
| 1 | **AI-agent drivability** (text formats, scripting, CLI build and test, MCP maturity, how much editor clicking is needed) | **22** | Claude Code writes almost all the code. Every editor-only or binary workflow becomes a bottleneck on the owner's own time. |
| 2 | Mobile performance and scalability (low/mid/high, thermal, install size, stability) | **14** | "Smooth across low/mid/high phones" is a core requirement. A crash rate above 1% kills retention. |
| 3 | Mobile atmospheric rendering (fog, flashlight shadows, baked GI/probes, post) | **12** | Horror lives on lighting. |
| 4 | Networking ecosystem (server-authoritative rooms, lobby, invites, hosting) | **12** | Online co-op is the product. A solo developer cannot build a netcode stack from scratch. |
| 5 | Proximity voice | **5** | It is a signature feature (see Stage 1), but it is a single integration. |
| 6 | Asset pipeline, Blender/AI 3D, asset store | **8** | One person makes all the art. Bought assets fill gaps. |
| 7 | Animation, navigation, physics | **6** | Needed, but all three engines are adequate. |
| 8 | Android/iOS build pipeline and on-device profiling | **7** | Fast device iteration matters a lot when working solo. |
| 9 | Licensing and cost | **5** | All three are $0 below $200k, so this criterion differentiates little. |
| 10 | Community, docs, LLM familiarity | **5** | Helps both the owner and the agent. |
| 11 | Long-term vendor and platform risk | **4** | The project horizon is about 2–3 years. |
| | **Total** | **100** | |

### 12.2 Scores (1–10) and weighted totals

| # | Criterion (weight) | Unity | Unreal | Godot |
|---|---|---|---|---|
| 1 | AI drivability (22) | 8 | 4 | 9 |
| 2 | Mobile perf/scalability (14) | 8 | 6 | 5 |
| 3 | Atmospheric rendering (12) | 7 | 8 | 5 |
| 4 | Networking ecosystem (12) | 9 | 7 | 5 |
| 5 | Voice (5) | 9 | 7 | 4 |
| 6 | Asset pipeline (8) | 8 | 8 | 7 |
| 7 | Anim/AI/physics (6) | 7 | 9 | 6 |
| 8 | Build + profiling (7) | 8 | 6 | 7 |
| 9 | Licensing/cost (5) | 7 | 8 | 10 |
| 10 | Community/LLM familiarity (5) | 9 | 7 | 7 |
| 11 | Long-term risk (4) | 6 | 7 | 7 |
| | **Weighted total (/10)** | **7.91** | **6.50** | **6.62** |

Arithmetic:
- Unity: 176+112+84+108+45+64+42+56+35+45+24 = 791.
- Unreal: 88+84+96+84+35+64+54+42+40+35+28 = 650.
- Godot: 198+70+60+60+20+56+36+49+50+35+28 = 662.

Scores are INFERENCE-based judgements built on the facts above.

### 12.3 Sensitivity
- **Godot vs Unity**: Godot leads by 1 point on criterion 1. Unity leads on the other criteria by about 1.94 points per weight unit on average. If weight is taken proportionally from the other criteria, **Godot only overtakes Unity when AI drivability carries about 66% of the total weight**. The result is robust.
- **Unreal vs Unity**: Unreal only wins if rendering (3) and animation/AI (7) are weighted heavily **and** AI drivability is weighted very low. That combination does not fit this team.
- **Godot vs Unreal** is close (6.62 vs 6.50). Godot wins as soon as AI drivability counts more than about 20%.

---

## 13. Recommended configuration

### 13.1 Unity mobile rendering pipeline (primary recommendation)

All INFERENCE unless cited. Validate everything in the spike.

- **Version**: Unity 6.3 LTS (FACT: supported to December 2027). URP. IL2CPP ARM64 only. Graphics APIs:
  - Android: Vulkan first, OpenGL ES 3.x fallback.
  - iOS: Metal.
- **Rendering path**: **Forward+** on mid and high tiers, so several flashlights don't hit the 9-lights-per-object limit and MSAA keeps working. Plain Forward is an option on the low tier. **Avoid Deferred** ("High performance impact" on mobile; FACT, URP comparison).
- **Three quality tiers** (Low/Mid/High URP Assets plus Quality levels), auto-detected by GPU family and RAM at first launch and adjusted by thermal state. This copies the PUBG Mobile approach (FACT, `raw/stage1_mobile.md`).
- **Lighting**:
  - Static environment is fully baked (lightmaps, GPU progressive lightmapper) with very low ambient.
  - **Adaptive Probe Volumes** light dynamic characters and the monster (FACT: available in URP). Fall back to Light Probe Groups on Low if APV costs too much.
  - Main directional light: off indoors. Outdoors, dim moonlight with 1 cascade on Low, 2 on High.
- **Flashlights**: realtime spot lights.
  - Shadow budget per tier: Low = only the local player's flashlight casts shadows (512 map). Mid = 2 shadowed spots (1024). High = 4 (1024–2048), soft shadows on High only.
  - Remote players' flashlights get unshadowed spots plus cookies.
  - Light cookies give the cone texture.
- **Fog/atmosphere**:
  - Built-in exponential fog on all tiers.
  - Fake volumetric beams: additive cone meshes with depth fade, soft particles and dust motes.
  - A true raymarched volumetric pass (custom Renderer Feature or Asset Store) on **High only**, at half or quarter resolution.
- **Post (URP Volume)**: tonemapping (Neutral or ACES), LUT colour grading, vignette, film grain and low-cost bloom on all tiers. SSAO only on High; bake AO into lightmaps for the rest. No SSR. Avoid depth of field except in cinematics.
- **Resolution**: Render Scale about 0.7 (Low), 0.85 (Mid), 1.0 (High), with a UI overlay at native resolution. Target 30 fps Low, 30/60 Mid, 60 High. Frame pacing on.
- **Content**:
  - ASTC textures.
  - LODs on everything plus occlusion culling (indoor maps suit baked occlusion).
  - SRP Batcher-friendly materials.
  - Shader variant stripping.
  - Addressables for maps to keep the initial install small.
- **Shaders**: hand-written URP HLSL wherever possible, because it is text and the agent can author it. Use Shader Graph only for artist-tuned surfaces.

### 13.2 Unreal (if chosen)
- UE 5.8, Mobile renderer.
- Turn on the forward-shading opt-in on Low/Mid for MSAA and cost. Deferred is now the default (FACT, 5.8 notes).
- Static lighting via GPU Lightmass.
- Movable spot flashlights with per-device-profile shadow limits. Contact shadows (new in 5.8) on High.
- Device Profiles per tier. No Lumen or Nanite on phones (INFERENCE).

### 13.3 Godot (if chosen)
- Godot 4.7, **Mobile renderer**, with a **Compatibility** renderer fallback for older GLES3 devices.
- LightmapGI bakes plus ReflectionProbes.
- Distance and height fog in the Environment. Volumetric fog and FogVolumes are unavailable on Mobile (FACT).
- At most 8 omni/spot lights per mesh (FACT). Shadowed spot lights per tier as in Unity.
- Fake cones and particles for atmosphere.

---

## 14. Recommendation

**Choose Unity 6.3 LTS + URP.** Confidence: **medium-high (about 75%)**.

Reasoning:
1. **For this team, AI drivability is a near-tie between Unity and Godot, and Unity's tooling is vendor-backed.**
   - Unity now has an official CLI and MCP mode plus an agent plugin that names Claude Code and covers URP, Vivox, navigation and physics.
   - The community MCP has 48 tools and 14.7k stars.
   - Both run alongside text YAML assets, CLI tests and batch builds.
   - Godot's cleaner text formats do not make up for Unity's lead on the other ten criteria.
2. **Mobile proof and scalability.** Unity has the best record of small teams shipping 3D online games across low-end and high-end phones.
3. **Multiplayer and voice are mostly bought, not built.** Fusion or NGO, UGS Lobby and Relay, Vivox and Photon Voice, plus portable hosting on Edgegap. This keeps a solo developer's netcode scope small.
4. **Atmosphere is reachable.** Baked lighting, APV, Forward+ flashlights and stylised fog all fit the mobile budget. Volumetrics can be gated to the High tier.

**Alternatives considered**
- **Godot 4.7**: choose it only if the owner strongly values open-source and pure-text workflows over mobile 3D polish, and accepts:
  - writing voice as native plugins,
  - an atmosphere with no volumetric fog on mobile,
  - being among the first Godot 3D online mobile horror games.

  Re-evaluate around Godot 5.x / late 2027 as the mobile work matures.
- **Unreal 5.8**: choose it only if a hired team with Blueprint and C++ skills joins and visual fidelity on high-end phones becomes the main selling point. UE6 timing adds migration risk.
- Not considered in depth: custom engines, Cocos and Defold (2D-leaning), O3DE (immature on mobile).

**Key risks for Unity, and mitigations**

| Risk | Mitigation |
|---|---|
| Unity changes pricing or services again (e.g. Multiplay) | Keep netcode, hosting and backend portable (Fusion or NGO + Edgegap + Nakama-compatible design). Avoid deep coupling to beta UGS products. |
| AI tools are **beta** and the cost statements conflict | Keep CoplayDev MCP for Unity as a fallback MCP. Make CLI batchmode build and test scripts the backbone, independent of any MCP. |
| YAML scene and prefab edits by the agent are fragile | Edit through editor scripts and MCP. Generate prefabs from code where possible. Add a CI step that opens scenes in batchmode and validates references. |
| URP lacks built-in volumetric fog | Budget 1–2 weeks for an atmospheric rendering spike. Decide on the High-tier volumetric pass early. |
| Host-authoritative cheating if Fusion Host or an NGO listen server is used | Keep authoritative logic server-side in code from day one so it can move to a headless dedicated server. |

**Validation spike** (about 2 weeks, before locking D-05):
1. Measure empty and first-scene APK/IPA size.
2. Build the dark-corridor test scene with 5 flashlights, fog and the monster on a low-tier Android device (Mali-G52/G57 class, 3–4 GB RAM), a mid-tier device and an iPhone. Profile with the Unity Profiler, AGI and Instruments.
3. Build a 5-client Fusion 2 prototype versus an NGO + Relay prototype, with invite codes and a revive flow.
4. Test Vivox positional voice against Photon Voice on mobile data.
5. Run the agent loop end to end: Claude Code creates a scene through MCP, writes C#, runs EditMode/PlayMode tests from the CLI, builds the APK headless and reads device logs.

---

## 15. Source list

**Unity**
- Pricing and runtime fee cancellation: https://unity.com/products/pricing-updates (also https://unity.com/runtime-fee)
- 2026 price change coverage: https://80.lv/articles/unity-announces-its-upcoming-2026-price-changes ; https://www.cgchannel.com/?p=171673
- Unity 6 support/LTS: https://unity.com/releases/unity-6/support ; https://unity.com/releases/unity-6-releases ; https://endoflife.ai/unity/6000.6
- AI tools / CLI / MCP / plugin: https://unity.com/products/ai
- MCP blog (2026-05-11): https://unity.com/blog/unity-ai-mcp-how-to-get-started
- MCP docs: https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.0/manual/unity-mcp-overview.html ; https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.0/manual/unity-mcp-get-started.html
- Community MCP for Unity: https://github.com/CoplayDev/unity-mcp
- Asset serialization: https://docs.unity3d.com/6000.3/Documentation/Manual/class-EditorManager.html
- Test Framework CLI: https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html
- URP rendering paths: https://docs.unity3d.com/6000.3/Documentation/Manual/urp/rendering-paths-comparison.html
- APV: https://docs.unity3d.com/6000.3/Documentation/Manual/urp/probevolumes-concept.html
- glTFast: https://docs.unity3d.com/Packages/com.unity.cloud.gltfast@6.0/manual/index.html
- NGO 3.1: https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.1/manual/index.html ; topologies: https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.1/manual/terms-concepts/network-topologies.html
- UGS pricing: https://unity.com/products/gaming-services/pricing
- Multiplay deprecation: https://status.unity.com/info_notices/362941 ; https://discussions.unity.com/t/end-of-services/1698428 ; https://accelbyte.io/blog/unity-multiplay-is-transitioning-practical-paths-forward-for-multiplayer-studios-using-or-evaluating-multiplay ; https://crux.supercraft.host/blog/unity-multiplay-shutdown-where-studios-actually-went-2026/ ; https://gameye.com/blog/unity-multiplay-shutdown-migration-options/

**Unreal**
- UE 5.8 release notes: https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-5-8-release-notes
- UE 5.8 release coverage: https://www.invenglobal.com/articles/23006/unreal-engine-58-released-enhanced-large-scale-open-world-and-ai-workflows
- UE6 timeline: https://www.invenglobal.com/articles/22900/unreal-engine-6-to-feature-fundamental-overhaul-targeting-early-access-release-by-late-2027
- MCP hands-on: https://www.pugetsystems.com/blog/2026/07/09/unreal-engine-mcp-hands-on-testing-ai-inside-the-editor/
- MCP takeaways (State of Unreal 2026): https://knowledge.edge-online.com/p/ai-goes-native-in-unreal-engine-the-five-main-takeaways-from-state-of-unreal-2026
- Community unreal-mcp: https://github.com/chongdashu/unreal-mcp
- Python scripting: https://dev.epicgames.com/documentation/en-us/unreal-engine/scripting-the-unreal-editor-using-python
- One File Per Actor: https://dev.epicgames.com/documentation/en-us/unreal-engine/one-file-per-actor-in-unreal-engine
- Mobile rendering overview: https://dev.epicgames.com/documentation/en-us/unreal-engine/mobile-rendering-features-in-unreal-engine
- Royalty $1M waiver (2020): https://mcvuk.com/?p=209516
- 3.5% Launch Release (2024-10-01): https://wnhub.io/ru/news/engines/item-45651
- License page (blocked, 403): https://www.unrealengine.com/en-US/license

**Godot**
- 4.7 release: https://godotengine.org/releases/4.7/
- Mobile update April 2026: https://godotengine.org/article/godot-mobile-update-apr-2026/
- 4.6 release coverage: https://linuxiac.com/godot-4-6-open-source-game-engine-released-with-workflow-improvements/ ; https://phoronix.com/news/Godot-4.6-Released ; https://www.oflight.co.jp/en/columns/godot-4-5-and-4-6-feature-update-2026
- Renderers: https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html
- Command line: https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html
- Size optimisation: https://docs.godotengine.org/en/stable/engine_details/development/compiling/optimizing_for_size.html
- 3D formats: https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/importing_3d_scenes/available_formats.html
- High-level multiplayer: https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html
- netfox: https://github.com/foxssake/netfox
- godot-mcp: https://github.com/Coding-Solo/godot-mcp ; https://dev.co/ai/mcp/godot-mcp

**Cross-engine services**
- Photon Fusion pricing: https://www.photonengine.com/fusion/pricing
- Photon Voice pricing: https://www.photonengine.com/voice/pricing
- FishNet: https://github.com/FirstGearGames/FishNet
- Edgegap pricing: https://edgegap.com/pricing
- Heroic Labs / Nakama pricing: https://heroiclabs.com/pricing/
- Hosting shake-up 2026 (Gameye, commercial source): https://gameye.com/blog/game-server-shake-up-2026

**Shipped games**
- https://en.wikipedia.org/wiki/PUBG_Mobile
- https://en.wikipedia.org/wiki/Call_of_Duty:_Mobile
- https://en.wikipedia.org/wiki/Genshin_Impact
- https://en.wikipedia.org/wiki/Dead_by_Daylight
- https://en.wikipedia.org/wiki/Among_Us
- Prior project research: `raw/stage1_mobile.md`, `raw/stage1_coop_pc.md`

**Unverifiable this session (follow up manually)**
- EOS Voice docs (404s)
- Vivox positional channel docs (404s)
- Photon docs (cookie wall)
- Unreal licence/EULA (403)
- Unreal mobile feature reference (empty render)
- Empty-build sizes for all three engines
- Godot Jolt default status
- gdUnit4/GUT current maturity
- Fusion 2 dedicated-server mode details
