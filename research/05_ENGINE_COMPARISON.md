# 05 — Engine Comparison (Unity vs Unreal vs Godot)

**Stage:** 5 · **Date:** 2026-10-06 · **Gate:** 🔴 **RED: the engine requires explicit owner approval (D-05)**
**Full evidence:** `raw/stage5_engine.md` (engine research) and `raw/stage21_claude_workflow.md` (agent tooling). Labels: FACT / INFERENCE / Evidence insufficient.

---

## 1. Context that drives this decision
- **Team (FACT, owner answer D-04):** one person. Claude Code writes almost all of the code; models come from Blender plus AI tools.
- So **how well an AI coding agent can drive the engine** is the single most important criterion. Every workflow that only works by clicking in the editor, or that stores data in binary files, ends up on the owner's to-do list.
- What the game needs:
  - Android and iOS
  - 4–5 player online rooms, with the server in charge of the game state
  - proximity voice
  - darkness, flashlight cones and fog
  - an AI monster that obeys rules
  - 15-minute matches

## 2. Current state (verified October 2026)

| | Unity | Unreal | Godot |
|---|---|---|---|
| Current version | **6.3 LTS**, supported to Dec 2027 (FACT). 6.0 LTS support ends Oct 2026 | **5.8**, Jun 2026 (FACT). **UE6 early access late 2027**, built around the Verse language (FACT, secondary) | **4.7**, Jun 2026 (FACT) |
| Official MCP (lets Claude operate the editor) | Yes, **pre-release**. Unity's AI page says the CLI, MCP and agent plugin are free and name **Claude Code**. A May 2026 blog said an AI-beta subscription was needed (**the two sources conflict**) | Yes, **experimental** (UE 5.8). A hands-on test with Claude found 5–15+ minute turns, a broken character controller, and a silent swap of approach when it couldn't build what was asked (FACT, Puget) | None. Community servers only. The largest free one has had no commits since Apr 2026 |
| Leading community MCP | CoplayDev unity-mcp: **14.7k★**, v10.3.0 released 2026-10-04, 48 tools, MIT (FACT) | ChiR24 Unreal_mcp: 903★, active (FACT) | Coding-Solo godot-mcp: ~6k★, inactive (FACT) |
| Scene / asset files | YAML text, but it references objects by GUID, so editing it by hand is fragile | **Binary** `.uasset`; Blueprints can't be read or diffed as text | **Plain text** `.tscn`/`.tres`; the most agent-friendly format |
| Scripting | C#, with the largest body of LLM training data | C++ (slow to iterate) plus Blueprints (visual) | GDScript/C#. Risk that Claude mixes up Godot 3 and Godot 4 APIs |
| Command-line tests and builds | Yes. Build servers need a Unity licence activated (game-ci handles this) | Heavy. Whether the licence restricts build servers was not checked (page returned 403) | Yes, and no licence is needed |
| Mobile atmosphere | Forward+ rendering, Adaptive Probe Volumes, standard post-processing. **No built-in volumetric fog** (INFERENCE) | Highest quality ceiling, highest cost. Deferred rendering is the default on mobile in 5.8 | Mobile renderer **lacks volumetric fog, SSAO and SSR**, and allows 8 lights per mesh (FACT) |
| Proven mobile multiplayer | CoD Mobile, Genshin, **Among Us (started with 3 people)** | PUBG Mobile, DBD Mobile (teams of hundreds) | No 3D online mobile hit found. Crash rates in its showcase mobile titles fell from about 4% to under 1% only in 2026 |
| Networking and voice | Photon Fusion 2, Unity's Netcode (NGO 3.1), FishNet, Unity Lobby and Relay, **Vivox (free to 5,000 concurrent users)** | Built-in replication (Iris is production-ready in 5.8), Epic Online Services (free) | Built-in multiplayer plus netfox. **No mature mobile voice SDK**, so native plugins would be needed |
| Licence | Free below $200k revenue and funding. Pro $2,310/seat/yr. **Runtime fee cancelled** (FACT) | 5% royalty above $1M | MIT, free |

**Hosting changes in 2026 (FACT):**
- Unity's game-server hosting (Multiplay) stopped new allocations on 2026-04-01.
- Hathora closed game-server hosting on 2026-05-05.

→ **Keep hosting portable.** Edgegap charges $0.00115 per vCPU-minute.

## 3. Weighted decision matrix

The weights favour a solo developer working with an AI agent.

| Criterion (weight) | Unity | Unreal | Godot |
|---|---|---|---|
| How well an AI agent can drive it (22) | 8 | 4 | **9** |
| Mobile performance and scalability (14) | **8** | 6 | 5 |
| Atmospheric rendering on mobile (12) | 7 | **8** | 5 |
| Networking ecosystem (12) | **9** | 7 | 5 |
| Proximity voice (5) | **9** | 7 | 4 |
| Asset pipeline and asset store (8) | 8 | 8 | 7 |
| Animation, AI navigation, physics (6) | 7 | **9** | 6 |
| Build and on-device profiling (7) | **8** | 6 | 7 |
| Licensing and cost (5) | 7 | 8 | **10** |
| Community and LLM familiarity (5) | **9** | 7 | 7 |
| Long-term vendor risk (4) | 6 | 7 | 7 |
| **Weighted total (/10)** | **7.91** | 6.50 | 6.62 |

**Sensitivity:**
- Godot only overtakes Unity if agent drivability carries about **66%** of the total weight.
- Unreal only wins if visual fidelity dominates and agent drivability is weighted very low. That doesn't fit this team.

**The scores are reasoned judgement, not measurement.**

## 4. Recommendation (🔴 your decision)

**Unity 6.3 LTS with URP.** Confidence: medium-high (about 75%).

**Why:**
1. **Agent drivability is close to Godot's, and the tooling is backed by Unity itself:** an official CLI, MCP and Claude Code plugin, plus a large and active community MCP as a fallback. Tests and builds can run headless from the command line.
2. **Best record of small teams shipping 3D online mobile games.**
3. **Multiplayer and voice can be bought rather than built.** For one person, this is the biggest saving in scope.
4. **The atmosphere is achievable on phones** with baked lighting, probes, Forward+ flashlights and faked fog.

**Alternatives:**
- **Godot**, if you value a fully open, all-text workflow above mobile polish. You would accept no volumetric fog on mobile and writing native voice plugins, and you would be among the first to ship this kind of game on Godot.
- **Unreal**, only if a team with C++ and Blueprint skills joins and high-end visuals become the main selling point.

**Risks with Unity and how to handle them:**

| Risk | Mitigation |
|---|---|
| Unity changes pricing or services again (as with Multiplay) | Keep networking, hosting and backend portable |
| The AI tools are beta | Make command-line build and test scripts the backbone; MCP is a convenience, not a dependency |
| Claude editing YAML scenes by hand is fragile | Change scenes only through editor scripts or MCP; block hand-edits to `.unity` files with a hook |
| No built-in volumetric fog | Budget a 1–2 week atmosphere spike; true volumetrics on high-end phones only |

## 5. Validation spike: about 2 weeks before the engine is locked (needs approval to start)

**This is the first piece of work that would create files in an engine. It counts as a RESEARCH PROTOTYPE, not production.**

1. Measure the install size (APK/IPA) of an empty build and of a first scene.
2. Build a dark corridor with 5 flashlights, fog and a placeholder monster. Profile it on a low-end Android phone, a mid-range phone and an iPhone.
3. Build two prototype stacks for 5 clients with invite codes and a revive flow: Photon Fusion 2, and Unity's Netcode with Relay.
4. Compare Vivox and Photon Voice positional voice on mobile data.
5. Prove the full agent loop: Claude creates a scene through MCP, writes C#, runs tests from the command line, builds the APK headless and reads the device logs.

**Exit criteria:** low-tier Android holds 30 fps through minute 15, the agent loop works end to end, and 5 clients can join via a code with no failures in 20 attempts.
