# Stage 21: How Far Can Claude Code Drive Development of "Hollow Laws"?

Research date: 2026-10-06. Research only; no code was written.
Labels: **FACT** (source), **INFERENCE** (my reasoning from the facts), **EVIDENCE INSUFFICIENT** (I could not verify it).

> **Method note (read this first):** The GitHub numbers (stars, last push, latest release) were pulled live with `gh api` on 2026-10-06. Engine and Claude Code facts come from official docs where I could reach them. The session's web-search budget ran out partway through, so **section 4 (case studies) is thinner than I wanted.** Anything I could not fetch is marked EVIDENCE INSUFFICIENT and is not filled in from memory. Several secondary sources are vendor blogs that may be biased; they are flagged where they appear.

---

## 0. Executive summary

- **Every candidate engine now has an MCP server that works with Claude Code.** Unity and Unreal also have *official* ones.
  - Unity: official Unity MCP, in pre-release.
  - Unreal: Epic's experimental MCP plugin, shipped in UE 5.8 (June 2026).
  - Godot: community servers only. The Godot Foundation's AI restrictions apply to contributions to the engine itself, not to games made with it.
- **Most AI-drivable engine for a text agent:** Godot first, Unity a close second, Unreal third.
  - Godot: plain-text scenes, small runtime, a strong headless CLI, MIT license, no license activation in CI.
  - Unity: the most mature MCP ecosystem by far (14.7k stars on CoplayDev unity-mcp, active releases) and the most mature mobile pipeline. But scenes are YAML with GUIDs and CI needs a license.
  - Unreal: Blueprints are binary `.uasset` files, the official MCP is minimal and experimental, it is heavy on mobile, and builds are slow.
- **Claude Code can write the bulk of the C#/GDScript and the tooling, CI, and build scripts.** It cannot judge feel, fear, fun, or visual quality, and it cannot test on real phones by itself. A solo owner must still do the art direction, playtesting, device testing, store and signing accounts, and every final call.
- **On scope:** a 4–5 player *online* co-op horror game is at the hard end of what one person can do. That holds even with AI, mainly because of networking, mobile performance, and the amount of 3D content needed. A tightly scoped vertical slice (1 map, 1 monster, 4 players, private lobbies) is realistic. A content-rich live game is not, without outside help (INFERENCE, explained in section 8).

---

## 1. Game-engine MCP servers

### 1.1 Unity

**Official: Unity MCP inside the Unity AI Assistant package (`com.unity.ai.assistant`)**
- FACT: Lets external clients, including **Claude Code**, Cursor, Windsurf and Claude Desktop, control the Unity Editor. Requires Unity 6 (6000.0) or later. The settings live at *Edit > Project Settings > AI > Unity MCP*. A relay binary is installed to `~/.unity/relay/`. Each new external client must be accepted manually. Example tools: `Unity_ManageScene`, `Unity_ManageGameObject`, `Unity_ReadConsole`. Docs version: 2.0.0-pre.1. — https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.0/manual/unity-mcp-get-started.html
- FACT: Unity's blog (2026-05-11) says it gives access to the scene hierarchy, GameObjects, component values, build settings and console messages. It also covers C# script editing and custom tools registered in C#. **Requirements:** the project must be connected to Unity Cloud, and you need an active trial or subscription to Unity's AI beta. Unity also says features "may change, be limited, or be discontinued without notice." — https://unity.com/en/blog/unity-ai-mcp-how-to-get-started
- FACT: Separately, the Assistant itself can act as an MCP *client* (Assistant 2.11.0-pre.2). Credentials for those servers are stored in plain text. — https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.11/manual/integration/mcp-overview.html, https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.11/manual/integration/mcp-configure.html
- Pricing: a secondary source reports Unity AI Beta at $10/month for 1,000 credits on Unity Personal, with Pro plans including it. It also says Personal gets 1 concurrent MCP connection, which still needs the AI subscription. **This is not confirmed on an official Unity pricing page I could reach. Treat it as EVIDENCE INSUFFICIENT and check before relying on it.** — search summary citing https://buildfastwithai.com/blogs/unity-ai-open-beta-guide-2026 and https://discussions.unity.com/t/mcp-versus-built-in-assistant/1719106

**Community servers**

| Repo | Stars | Last push | Latest release | License | Notes |
|---|---|---|---|---|---|
| CoplayDev/unity-mcp | 14,725 | 2026-10-06 | v10.3.0 (2026-10-04) | MIT | 48 tool entry points: scenes, GameObjects, C# editing, assets, tests, profiling, builds. Roslyn script validation. Supports Unity 2021.3 LTS–6.x. Says it is "not affiliated with Unity" and is maintained by Aura, which sells a commercial product. |
| IvanMurzak/Unity-MCP | 4,390 | 2026-10-04 | 0.93.2 (2026-09-27) | Apache-2.0 | Roslyn compilation, reflection-based tools ("any C# method → tool"), tests, profiler data. Also runs **inside a compiled game** (runtime MCP). Has a CLI installer. Project paths cannot contain spaces. |
| AnkleBreaker-Studio/unity-mcp-server | 491 | 2026-10-06 | — | NOASSERTION | Claims 268 tools. |
| FunplayAI/funplay-unity-mcp | 254 | 2026-10-04 | — | — | Claims execute_code, input simulation and screenshots. |

Sources: `gh api` live data; https://github.com/CoplayDev/unity-mcp ; https://github.com/IvanMurzak/Unity-MCP

**Limitations**
- FACT: Unity scenes and prefabs are YAML. Unity ships UnityYAMLMerge ("Smart Merge") specifically because ordinary text merging of scenes is unreliable. — https://docs.unity3d.com/Manual/SmartMerge.html
- INFERENCE: An agent *can* read and edit scene YAML, but GUID and fileID references make hand edits fragile. Going through the Editor (via MCP) is safer than editing the text directly.
- FACT: The official MCP is pre-release, and Unity warns it may change. — Unity blog above.

### 1.2 Unreal Engine

**Official: experimental MCP Server plugin in UE 5.8 (released 2026-06-17)**
- FACT: The plugin is an "open-standard gateway" for connecting LLMs to Unreal projects. It exposes Blueprints, assets, levels, materials, meshes and more, and can be extended. Epic says it intends MCP to be core to UE6. UE6 early access is expected late 2027. — https://gamefromscratch.com/unreal-engine-5-8-released/ ; https://engadget.com/2196807/epic-games-details-how-its-embracing-gen-ai-in-unreal-engine
- FACT: Epic demoed **Claude Code** retrieving and placing assets, adjusting city layouts, and matching lighting to real-world references. — Engadget above.
- Vendor blog (a seller of third-party tools, so possibly biased): the official toolset is "deliberately minimal." It lacks closed-loop read-back for Blueprint edits, creates one undo entry per call, and its security will "harden over time." — https://www.strayspark.studio/blog/epic-official-mcp-plugin-ue5-8-vs-third-party
- FACT, from a hands-on test (Puget Systems, Claude Opus 4.8):
  - Worked: greybox rooms, lighting, and simple Blueprint interactions.
  - Failed: converting a free-fly camera into ground character movement. 15+ minutes of retries did not fix it.
  - Failed silently: asked to build PCG graphs, it placed static meshes instead and did not say so at first.
  - Cost: responses took 5–15+ minutes, and small experiments used about 15% of a weekly token allowance.
  - Source: https://www.pugetsystems.com/?p=48127

**Community servers**

| Repo | Stars | Last push | Notes |
|---|---|---|---|
| chongdashu/unreal-mcp | 2,091 | **2025-04-22 (stale)** | The early popular one. No releases, no license field. |
| ChiR24/Unreal_mcp | 903 | 2026-10-05 | MIT. Supports UE 5.0–5.8 through a C++ "Automation Bridge" plugin. Claims ~400 capabilities (Blueprints, PCG, GAS, sequencer, networking). Localhost only, with token auth and consent needed for destructive operations. Release v0.5.30 (2026-06-05). |
| flopperam/unreal-engine-mcp | 1,090 | 2026-06-26 | README says it is "now owned by Aura" (commercial). |
| kvick-games/UnrealMCP | 612 | 2025-06-22 (stale) | |
| runreal/unreal-mcp | 116 | 2025-06-06 (stale) | Uses UE Python remote execution. |

Sources: `gh api` live data; https://github.com/ChiR24/Unreal_mcp

**Python editor scripting and Blueprints**
- FACT: Unreal's Python works **in the editor only**. It is unavailable in PIE, standalone and cooked builds, so it cannot be used for gameplay. It can run headless via `-run=pythonscript` (commandlet) or `-ExecutePythonScript`. Uses include automating LOD generation and procedural level layout. — https://dev.epicgames.com/documentation/en-us/unreal-engine/scripting-the-unreal-editor-using-python
- INFERENCE (a well-known characteristic of Unreal; I did not re-verify it this session): Blueprints are stored in binary `.uasset` files. A text agent cannot diff, review or merge them; it can only change them through editor APIs or MCP. That is why the official plugin's lack of Blueprint read-back matters. The practical way around this is for Claude to write gameplay in **C++** and keep Blueprints thin.
- EVIDENCE INSUFFICIENT: whether the Unreal EULA restricts running the engine on CI or cloud build machines. The EULA page returned 403. Check it directly.

### 1.3 Godot

- FACT: `.tscn` and `.tres` files are text, "mostly human-readable and easy for version control." Their sections are `[ext_resource]`, `[sub_resource]`, `[node]` and `[connection]`, and default values are left out. — https://docs.godotengine.org/en/stable/engine_details/file_formats/tscn.html
- FACT (Godot 4.7 docs): The command line supports:
  - `--headless`
  - `--export-release` / `--export-debug` / `--export-pack` (needs export templates)
  - `--script`, plus `--check-only` to parse for errors
  - `--import`
  - Source: https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html
- FACT: Godot-ci Docker images are maintained (abarichello/godot-ci, 1,135 stars, release 4.7.2-stable on 2026-08-18). — `gh api`

**MCP servers**

| Repo | Stars | Last push | Notes |
|---|---|---|---|
| Coding-Solo/godot-mcp | 5,953 | 2026-04-16 (no commits since Jul 1) | MIT. Can launch the editor, run a project and capture debug output, create scenes and add nodes, export a MeshLibrary, manage UIDs (4.4+). No screenshot tool is listed. |
| yurineko73/Godot-MCP-Native | 828 | 2026-08-03 | Native GDScript MCP server (README mostly in Chinese). |
| youichi-uda/godot-mcp-pro | 617 | 2026-09-24 | **Paid: $15 one-time**; the server is closed. Claims 187 tools, including editor and running-game screenshots, runtime inspection, testing, and 3 Android deploy tools. |
| tugcantopaloglu/godot-mcp | 475 | 2026-07-13 | MIT. Claims 157 tools, covering GDScript and C#. |
| IvanMurzak/Godot-MCP | 268 | 2026-10-04 | Apache-2.0. C#-based. |

Sources: `gh api`; https://github.com/Coding-Solo/godot-mcp ; https://github.com/youichi-uda/godot-mcp-pro

- FACT: Since 2026-06-30 the Godot Foundation bans autonomous-agent or "vibe-coded" **contributions to the engine itself**. The policy says nothing about games made with Godot. — https://www.gamingonlinux.com/2026/07/godot-engine-to-get-stricter-on-ai-contributed-code
- INFERENCE: Model training data and the code examples Claude has seen skew toward Unity C#. Godot 4 APIs changed a lot from Godot 3, so Godot 3 versus 4 API confusion is a likely hallucination risk. Mitigation: put the engine version in CLAUDE.md and have Claude check docs.

---

## 2. Blender

**ahujasid/blender-mcp, now `ahujasid/mcp-for-blender`** (30,059 stars, last push 2026-10-05)
- FACT: Tools include:
  - `get_scene_info`
  - `execute_blender_code`: arbitrary Python
  - `look`: viewport captures in solid, material, rendered, wireframe and X-ray modes, from several angles, plus renders
  - `generate_3d` via **Tripo, Hunyuan3D and Hyper3D Rodin**
  - `search_assets` / `import_asset` from **Poly Haven, Sketchfab and Poly Pizza**
- FACT: Requirements are Blender 3.0+, Python 3.10+ and `uv`.
- FACT: Its socket has no authentication. A safe mode (`BLENDER_MCP_SAFE_MODE=1`) blocks file, network and process access.
- FACT: Poly Haven downloads block the UI. The PyPI package was renamed `mcp-for-blender`.
- Source: https://github.com/ahujasid/mcp-for-blender
- Others (smaller, unvetted): seehiong/blender-mcp-bridge (65 stars, claims 93 tools), bpy-dev/blender-mcp (98 stars). — `gh search`

**Headless bpy for batch pipelines**
- FACT: Blender runs without its UI via `blender --background --python script.py`, suitable for batch processing. — https://docs.blender.org/api/current/info_tips_and_tricks.html. Current manual: Blender 5.2 LTS.
- INFERENCE: Claude can write and run bpy scripts that check or apply each of the following. These are ordinary operations exposed in the bpy API; I did not run any of them this session.
  - triangle counts against a budget
  - Decimate-modifier LOD generation
  - checks for UV maps and overlapping UVs
  - texel density calculation
  - naming conventions, applied transforms, scale and pivot
  - material slot counts
  - FBX and glTF export
- INFERENCE: Claude can look at rendered previews (it reads images, and Blender MCP's `look` exists for this). That catches gross errors such as missing textures, wrong scale, flipped normals or black renders. It is **not** a reliable judge of art quality, silhouette appeal, horror mood, or whether a mesh deforms well when animated. That judgment stays with a human.
- INFERENCE: AI-generated meshes (Rodin, Hunyuan3D, Tripo) usually need retopology, UV cleanup and rigging before they work as game assets. Evidence for this specific claim was not gathered this session.

---

## 3. Other integrations

| Area | Status | Label / source |
|---|---|---|
| Unity CI | game-ci/unity-builder v6.0.0 (2026-09-10), 1,096 stars. A Personal license uses a `.ulf` file plus email and password as secrets; Pro uses a serial and you should return the license after each build. | FACT — https://game.ci/docs/github/activation ; `gh api` |
| Godot CI | godot-ci Docker images, headless export. No license activation (Godot is MIT). | FACT — sections above |
| Unreal CI | No equivalent of game-ci was verified this session. Builds are heavy; the EULA was not checked. | EVIDENCE INSUFFICIENT |
| Mobile release | fastlane automates builds, signing and uploads to TestFlight, the App Store and Google Play. | FACT — https://docs.fastlane.tools/ |
| Device cloud | `gcloud firebase test android run` supports Robo, instrumentation and **Game Loop** tests. | FACT — https://firebase.google.com/docs/test-lab/android/command-line |
| Profiling data | Perfetto Trace Processor lets you query traces with SQL (CLI and Python API), so Claude can analyze trace exports with scripts. | FACT — https://perfetto.dev/docs/analysis/trace-processor |
| Unity Profiler | Exported `.data` files: a parsing route was not verified. IvanMurzak Unity-MCP reports frame timing, memory and rendering stats from the live editor. | Partly FACT (Unity-MCP README) / EVIDENCE INSUFFICIENT |
| Android GPU Inspector | Not researched. | EVIDENCE INSUFFICIENT |
| Xcode and iOS signing | INFERENCE: `xcodebuild` and fastlane can be scripted, but they need a Mac, an Apple Developer account, and certificates and profiles that the human creates. | INFERENCE |
| adb | INFERENCE: Claude can run `adb install`, `logcat` and screen capture through Bash on a connected phone. | INFERENCE |
| Claude in CI | `claude -p` headless mode with `--output-format json`, `--bare`, `--permission-mode dontAsk` and `--allowedTools`. A GitHub Actions integration exists. | FACT — https://code.claude.com/docs/en/headless |
| Project management | Atlassian (Jira/Confluence) and Linear MCP connectors exist in Claude's connector ecosystem; they were seen in this research session's tool list, not checked against public docs. | INFERENCE |
| Image-generation MCPs | INFERENCE: these exist (for example, a Figma connector exposing an image-generation tool appeared in this session's tool list). Concept art quality and IP status were not evaluated. | EVIDENCE INSUFFICIENT for quality |
| Git / GitHub | The `gh` CLI plus git from Bash. Large binary assets need Git LFS (standard practice; not re-verified). | INFERENCE |

---

## 4. Real-world evidence and failure modes

**Industry data**
- FACT: GDC 2026 State of the Industry survey (2,300+ respondents):
  - 36% use generative AI tools (30% at game studios).
  - 47% of those use it for code assistance.
  - **52% think generative AI is having a negative impact**; 7% think it is positive.
  - Negativity is highest among art (64%), design (63%) and programming (59%).
  - Source: https://gdconf.com/article/gdc-2026-state-of-the-game-industry-reveals-impact-of-layoffs-generative-ai-and-more/
- FACT: Player and partner backlash is real. Poncle (*Vampire Survivors*) said it was "reviewing" its Fortnite collaboration because of Epic's generative AI adoption. — Engadget above.
- INFERENCE: For a horror game marketed to players, visibly AI-generated art carries reputational risk. AI-written code is mostly invisible to players.

**Productivity evidence**
- FACT: METR's early-2025 randomized trial found experienced open-source developers were **19% slower** with AI tools (Cursor with Claude 3.5/3.7), even though they expected a 24% speedup. METR now marks the study "out of date" and mentions a February 2026 update. — https://metr.org/blog/2025-07-10-early-2025-ai-experienced-os-dev-study/
- EVIDENCE INSUFFICIENT: I could not locate the contents of the February 2026 update.

**Case studies of games shipped with Claude Code or other agents**
- EVIDENCE INSUFFICIENT. The search budget ran out before I could collect devlogs or GDC 2025/2026 talks.
- The one hands-on account I have is Puget Systems' Unreal MCP test (section 1.2).
- Do not assume there is a published precedent for shipping an agent-built online multiplayer mobile horror game.

**Documented or strongly supported failure modes**

| Failure mode | Evidence |
|---|---|
| Silently substituting a worse approach for one it can't do | FACT — Puget: static meshes placed instead of PCG graphs, not disclosed at first |
| Breaking core systems (input or controller) and failing to recover | FACT — Puget |
| Slow loops and high token cost when driving the editor | FACT — Puget: 5–15+ minutes per response, ~15% of a weekly allowance |
| Scene-file merge conflicts | FACT — Unity ships Smart Merge for this reason; Unreal `.uasset` files are binary (INFERENCE) |
| Engine-version and API drift (Godot 3→4, Unity 2022→6, UE5.x→6) | INFERENCE |
| No ability to judge feel, fun, fear or visual quality | INFERENCE; consistent with Puget's "depth of understanding may decrease" |
| Tool APIs are previews and may change | FACT — Unity and Epic both label theirs pre-release or experimental |
| Security: unauthenticated sockets and arbitrary-code tools | FACT — Blender MCP README |
| Instructions in CLAUDE.md are guidance, not enforced rules | FACT — "Claude treats them as context, not enforced configuration. To block an action… use a PreToolUse hook." https://code.claude.com/docs/en/memory |

---

## 5. Claude Code features that matter here (official docs)

- **CLAUDE.md**
  - FACT: Loaded at the start of every session. Keep it under 200 lines per file. Supports `@path` imports up to 4 levels deep. Use `.claude/rules/` for path-scoped rules, such as rules only for `Assets/Scripts/Net/**`. Auto memory loads the first 200 lines or 25KB. — https://code.claude.com/docs/en/memory
  - INFERENCE: Put engine version, folder layout, networking architecture, performance budgets and "never edit .unity / .uasset by hand" here.
- **Hooks**
  - FACT: `PreToolUse` can block actions (exit code 2 or `permissionDecision: deny`). `PostToolUse` feeds stderr back to Claude. A `Stop` hook can block Claude from finishing. Hooks can be shell commands, HTTP calls, MCP tool calls, prompts or agents. — https://code.claude.com/docs/en/hooks
  - INFERENCE: Example uses: run the engine's compile and test check after every edit; block edits to binary scene files; block force-push.
- **Subagents**
  - FACT: Each has its own context window, tool allowlist, model and permission mode, and can optionally run in a worktree. Defaults: up to 20 running concurrently, nesting depth 3. They are Markdown files in `.claude/agents/`. — https://code.claude.com/docs/en/sub-agents
  - INFERENCE: Possible roles: a net-code reviewer, a performance-log analyst, a bpy asset validator.
- **Skills**
  - FACT: Stored as `SKILL.md` files that load on demand. They can inject shell output (`` !`cmd` ``), pre-approve tools, run in a forked subagent, and be limited to certain paths. — https://code.claude.com/docs/en/skills
- **Headless mode**
  - FACT: `claude -p`, with JSON or stream-json output and `--json-schema`. `--bare` is recommended for CI. `--permission-mode dontAsk` denies anything not on the allowlist. Piped stdin is capped at 10MB. `--dangerously-skip-permissions` only inside a container or VM. — https://code.claude.com/docs/en/headless ; https://code.claude.com/docs/en/permission-modes
- **Permission modes**
  - FACT: The modes are default (Manual), acceptEdits, plan, auto (a classifier reviews actions; the default starting mode in v2.1.283+), dontAsk, and bypassPermissions (isolated environments only). Deny rules apply in every mode. — https://code.claude.com/docs/en/permission-modes
- **Context**
  - FACT: Auto-compaction clears old tool output and then summarizes, so early instructions can be lost. MCP tool definitions are deferred through tool search. `/context` shows what is using space. Checkpoints undo file edits but not remote actions. — https://code.claude.com/docs/en/how-claude-code-works
  - INFERENCE: Large engine projects are workable if the code is kept modular and searchable. Generated or binary asset folders (Library/, .godot/, DerivedDataCache/) should be excluded or ignored.

---

## 6. Capability map for Hollow Laws

**CLAUDE CAN DO DIRECTLY** (writes files and runs commands, then checks compile and test output)
- Gameplay code in C# (Unity) or GDScript/C# (Godot), and C++ (Unreal, slower to verify). — INFERENCE, based on the FACTs in section 5
- Netcode logic: lobby, state sync, interest management, plus server or relay integration code (INFERENCE). Testing whether it *works over real mobile networks* belongs under DEVICE TESTING REQUIRED.
- Editor automation through MCP: creating scenes and objects, wiring components, reading the console and fixing errors. — FACT (Unity blog, CoplayDev README); weaker on Unreal (Puget)
- Godot `.tscn` scenes edited as text, headless export, `--check-only` parsing. — FACT (Godot docs)
- bpy batch scripts for asset validation, LODs, naming and export (INFERENCE; the API exists). Headless runs. — FACT
- CI pipelines: game-ci for Unity, godot-ci, fastlane lanes, Firebase Test Lab invocations. — FACT that the tools exist
- Parsing profiling data such as Perfetto SQL and logcat (FACT for Perfetto), plus writing performance reports.
- Unit and integration tests, editor PlayMode/EditMode tests, bots that simulate players (INFERENCE).
- Project documentation, CLAUDE.md, hooks, subagents and skills setup. — FACT

**CLAUDE CAN ASSIST** (produces drafts; a human decides)
- Game design docs, monster AI behavior trees, level layout greyboxes. — Puget: greyboxing worked
- Shaders and post-processing (code is direct; the look needs human approval).
- Audio implementation (code direct; sound choices are human).
- Rough checks on rendered previews, using `look` and screenshots. — FACT that the tool exists; quality judgment unproven
- Store listing copy, privacy policy drafts (legal review needed).

**EXTERNAL AI TOOL REQUIRED**
- Mesh generation: Hyper3D Rodin, Hunyuan3D or Tripo (reachable through Blender MCP; each has its own account, cost and license terms). — FACT for the integrations
- Concept art and texture generation (image-generation models or MCPs). Quality and IP status: EVIDENCE INSUFFICIENT.
- Voice, SFX and music generation (not researched).

**BLENDER REQUIRED (a human operating Blender)**
- Retopology and cleanup of AI meshes, rigging and weight painting, animation polish, final UV layout decisions (INFERENCE). Claude can script parts of this, but results need hands-on fixing.

**HUMAN ARTIST REQUIRED** (or a hired freelancer)
- Monster design and silhouette, character readability on a small screen, horror art direction, lighting mood, animation that conveys threat (INFERENCE). Also strongly advisable given the 52% negative developer sentiment and the risk of player backlash against AI art (FACT, GDC 2026).

**HUMAN APPROVAL REQUIRED**
- Merging to main, release builds, store submissions.
- Spending on paid services: Unity AI, cloud relays, Test Lab, AI 3D credits.
- Approving MCP client connections (FACT: Unity requires manual acceptance).
- Approving any destructive operations.
- Licensing and legal: engine EULA, asset licenses (Sketchfab licenses vary), privacy and COPPA, age rating.
- Calls on design, fun, fear and pacing.

**DEVICE TESTING REQUIRED**
- Frame rate and thermals on low- and mid-range Android and iPhone; touch controls; input latency; mobile network conditions (NAT, packet loss, carrier switching); battery; memory kills. Firebase Test Lab helps but does not replace hands-on play (INFERENCE).
- Real 4–5 player sessions with humans.

---

## 7. Engine ranking by "AI-agent drivability"

| Rank | Engine | Strengths for an agent | Weaknesses |
|---|---|---|---|
| 1 | **Godot 4** | Text scenes and resources (FACT); full headless CLI with export and parse-check (FACT); MIT license, no CI license (FACT); fast iteration; active community MCPs (FACT) | No official MCP. The largest free MCP (Coding-Solo) has had no commits since April 2026 (FACT). Fewer training examples and Godot 3/4 API drift (INFERENCE). Weaker mobile 3D tooling and ecosystem for multiplayer horror than Unity (INFERENCE, not verified) |
| 2 | **Unity 6** | Most mature MCP ecosystem: an official one plus CoplayDev at 14.7k stars with releases days ago (FACT); C# is heavily represented in training data (INFERENCE); best-proven mobile pipeline and game-ci (FACT for game-ci); UnityYAMLMerge (FACT) | Official MCP is pre-release and tied to Unity Cloud and an AI subscription (FACT). YAML scene GUIDs are fragile for text edits (INFERENCE). CI needs a license (FACT). Editor domain reloads slow the loop (INFERENCE) |
| 3 | **Unreal 5.8** | Official MCP and Epic's commitment to it in UE6 (FACT); Python editor scripting (FACT); ChiR24 MCP is broad (FACT) | Official MCP is experimental and minimal, with no Blueprint read-back (vendor blog). Binary .uasset Blueprints (INFERENCE). Puget saw 5–15 minute responses and a broken controller (FACT). Heavy builds and mobile overhead (INFERENCE). UE6 migration ahead in 2027+ (FACT) |

INFERENCE, the overall verdict: for "Claude writes nearly all the code" combined with "mobile 4–5 player online," **Unity 6 is the most pragmatic choice** despite ranking second on pure drivability. That is because of mobile and multiplayer maturity and the MCP ecosystem. **Godot is the best fit if the owner values a fully text-based, license-free, scriptable pipeline** and accepts more do-it-yourself work on mobile and networking. Unreal is the worst fit for a solo, agent-driven mobile project.

---

## 8. Scope realism and the owner's weekly commitments

**What is realistic (INFERENCE)**
- A vertical slice in 6–12 months:
  - 1 compact map, 1 monster with 2–3 behavior states
  - a 4-player private lobby using a hosted relay or backend service
  - core loop: an objective, a fail state and proximity voice or ping
  - low-poly or stylized assets, partly from libraries and partly AI-generated then cleaned up
  - Android first

**What is unrealistic solo, even with Claude (INFERENCE)**
- Several maps, many monsters, cosmetics and a live-ops economy.
- Matchmaking with anti-cheat at scale.
- Simultaneous high-end iOS and Android launch with polished realistic 3D.
- Netcode that holds up on bad mobile networks *without* many hours of human testing.
- Why: the binding constraints are human-only work (art direction, playtesting, device testing, store operations) and debugging time. Coding is not the bottleneck.
- Supporting evidence: Puget shows agents struggling with core controller and system design (FACT). METR's earlier trial shows AI can slow experienced developers down (FACT, now dated).

**What the owner must do personally each week (INFERENCE, minimum)**
1. Plan: write and prioritize 3–8 small tasks with acceptance criteria in a tracker or CLAUDE.md (about 2 hours).
2. Review: read the diffs and test results Claude produces, and approve merges. Never merge unread netcode (3–5 hours).
3. Playtest in the editor and on at least 2 real phones (one low-end Android, one iPhone), recording frame rate and thermals (3–5 hours).
4. Run a multiplayer session with 3+ real people at least every other week.
5. Art: generate, select and clean up assets in Blender, and approve or reject them against an art bible (5–10+ hours, or hire help).
6. Maintain the pipeline: update CLAUDE.md with new conventions and gotchas, and pin engine and MCP versions. MCP servers release weekly (FACT: CoplayDev v10.3.0 on Oct 4).
7. Admin and accounts: Apple and Google developer accounts, signing, backend billing, store compliance.
8. Back up and use version control with Git LFS for binaries; take a weekly snapshot.

---

## 9. Sources

**Engine / MCP**
- https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.0/manual/unity-mcp-get-started.html
- https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.11/manual/integration/mcp-overview.html
- https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.11/manual/integration/mcp-configure.html
- https://unity.com/en/blog/unity-ai-mcp-how-to-get-started
- https://docs.unity3d.com/Manual/SmartMerge.html
- https://github.com/CoplayDev/unity-mcp
- https://github.com/IvanMurzak/Unity-MCP
- https://buildfastwithai.com/blogs/unity-ai-open-beta-guide-2026 (secondary, unverified pricing)
- https://discussions.unity.com/t/mcp-versus-built-in-assistant/1719106 (secondary)
- https://gamefromscratch.com/unreal-engine-5-8-released/
- https://engadget.com/2196807/epic-games-details-how-its-embracing-gen-ai-in-unreal-engine
- https://www.strayspark.studio/blog/epic-official-mcp-plugin-ue5-8-vs-third-party (vendor, possibly biased)
- https://www.pugetsystems.com/?p=48127
- https://dev.epicgames.com/documentation/en-us/unreal-engine/scripting-the-unreal-editor-using-python
- https://github.com/ChiR24/Unreal_mcp
- https://github.com/chongdashu/unreal-mcp
- https://github.com/flopperam/unreal-engine-mcp
- https://docs.godotengine.org/en/stable/engine_details/file_formats/tscn.html
- https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html
- https://github.com/Coding-Solo/godot-mcp
- https://github.com/youichi-uda/godot-mcp-pro
- https://www.gamingonlinux.com/2026/07/godot-engine-to-get-stricter-on-ai-contributed-code
- GitHub API live queries (stars, push dates, releases) on 2026-10-06 for all repos listed

**Blender**
- https://github.com/ahujasid/mcp-for-blender
- https://docs.blender.org/api/current/info_tips_and_tricks.html

**Pipeline / testing**
- https://game.ci/docs/github/activation
- https://github.com/game-ci/unity-builder
- https://github.com/abarichello/godot-ci
- https://docs.fastlane.tools/
- https://firebase.google.com/docs/test-lab/android/command-line
- https://perfetto.dev/docs/analysis/trace-processor

**Industry / productivity**
- https://gdconf.com/article/gdc-2026-state-of-the-game-industry-reveals-impact-of-layoffs-generative-ai-and-more/
- https://metr.org/blog/2025-07-10-early-2025-ai-experienced-os-dev-study/

**Claude Code**
- https://code.claude.com/docs/en/memory
- https://code.claude.com/docs/en/hooks
- https://code.claude.com/docs/en/sub-agents
- https://code.claude.com/docs/en/skills
- https://code.claude.com/docs/en/headless
- https://code.claude.com/docs/en/permission-modes
- https://code.claude.com/docs/en/how-claude-code-works

**Gaps to close in a follow-up:**
- Unreal EULA terms for CI
- Unity AI pricing on an official page
- METR's February 2026 update
- Devlogs and GDC talks on shipping games built with agents
- Android GPU Inspector export formats
- Godot mobile multiplayer maturity
