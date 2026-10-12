# 23 — Project Risk Register

**Date:** 2026-10-06 · **Gate:** 🟢 (living document; review at every phase exit)
Probability and impact (H/M/L) are **INFERENCE** grounded in the evidence cited in docs 01–22.

| # | Category | Risk | P | I | Early warning | Mitigation | Fallback |
|---|---|---|---|---|---|---|---|
| 1 | Scope | One person can't produce launch-scale content (maps, Laws, art, live ops) | **H** | **H** | Phase 3–4 throughput below plan | The vertical slice is the near-term goal; a content model where Laws are mostly data; buy generic props | Hire freelancers, or pitch the slice to a publisher |
| 2 | Production | The owner's available hours (15–25+/week needed) aren't sustained | H | H | Review backlog grows; device testing skipped | A weekly cadence; small tasks with acceptance criteria | Pause between phases without losing work |
| 3 | Design | Fear collapses into comedy with 4 players on voice | M | **H** | Vertical slice F1 median < 5 | Separation objectives, the monster punishing noise, radio jamming, rising pressure toward the finale | Reposition as horror-comedy (🔴) |
| 4 | Design | Deducing Laws feels like homework on a phone | M | H | Paper test F4 < 50%; complaints about the notebook UI | Tactile ledger UI; behavioural tells; a tutorial case | Fewer Laws per match (2) or hint systems |
| 5 | Design | Some Law combinations are unfair or unwinnable | M | M | Outlier wipe rates in simulations | Combo validator + bot simulations in CI; conflict lists | Ban the combination via remote config |
| 6 | Design | Monster feels like it cheats | M | H | F7 > 15% | Honest perception, telegraphs ≥ 0.6 s, debug logs | Retune senses; widen telegraphs |
| 7 | Technical | Low-tier phones can't hold 30 fps at minute 15 | M | H | Benchmark scene fails in Phase 3 | Tier system, fog stack, shadow caps, quality governor | Raise the minimum spec (D-09 option C) |
| 8 | Technical | Monster AI on the master client's phone (Shared Mode) costs too much CPU on weak phones | M | M | AI > 1 ms on LOW | 10 Hz AI, time-slicing, choose the strongest phone as master | Move to dedicated server (Alt B) |
| 9 | Technical | Claude produces fragile or wrong code in core systems (controller, netcode) | M | H | Regressions; silently substituted approaches | Tests, hooks, owner review, "report what you couldn't do" rule | Narrower tasks; human review of netcode |
| 10 | Technical | Engine or MCP tooling changes (beta tools; Unity's Netcode 3.0 churn) | M | M | Breaking updates | Pin versions; command-line backbone; MCP as a convenience only | Fall back to the community MCP / editor scripts |
| 11 | Multiplayer | Join failures (the competitor's #1 complaint) | M | **H** | T4 < 98% | Region-coded room codes, version gating, explicit error messages, deep links | Relay fallback; support tooling |
| 12 | Multiplayer | Phone calls or backgrounding break matches | H | M | T6 failures | AI takeover, 120 s slot hold, full rejoin | Longer hold; solo continuation |
| 13 | Multiplayer | Vendor discontinues a service (precedents: Multiplay, Hathora, Rivet) | M | H | Deprecation notices | Netcode behind an interface; portable backend (Nakama option) | Migrate to an alternative stack |
| 14 | Multiplayer | Voice costs grow at scale | M | M | Cost per daily player rising | 16 kHz / lower bitrate; Vivox switch | Renegotiate; pings-first public lobbies |
| 15 | Multiplayer | Griefing or cheating in public lobbies | M | M | Reports | Master validation, backend reward caps, vote-kick | Dedicated servers for public play |
| 16 | Performance | Thermal throttling degrades long sessions | H | M | Minute-10–15 fps drop | Budget at 65% of peak; governor | Lower defaults per device |
| 17 | Performance | Hitches when the monster appears (shader or load stalls) ruin scares | M | H | Hitch telemetry | Pre-warm PSOs and assets on the loading screen; CI gate | Simplify reveal effects |
| 18 | Mobile fragmentation | Driver bugs on specific GPUs (Mali/Adreno/Xclipse) | M | M | Crash clusters by GPU | Device-farm nightly runs; deny-lists | Fallback renderer |
| 19 | Mobile fragmentation | Install size hurts conversion in emerging markets | M | M | Store funnel drop | Small base install + asset packs | Low-res texture pack |
| 20 | Art | AI assets look inconsistent or "AI-made" | **H** | H | Look-test reviews | Art bible, golden assets, master shaders, colour grade, human finishing | Painterly option B; buy style-matched packs |
| 21 | Art | Throughput for monster rig and animation is too slow | M | H | Phase 4 hours per asset | Shared skeleton; Cascadeur / self-mocap | Freelance creature animator |
| 22 | AI | AI-tool price or terms change (Tripo tripled its top tier in Aug 2026) | M | M | Billing notices | Avoid lock-in; provenance logs; trial before committing | Switch tools; more manual modelling |
| 23 | AI / Reputation | Player backlash over AI use (Identity V boycott) | H | H | Community sentiment | Human-finished hero assets; honest disclosure; no AI key art | Replace contested assets |
| 24 | Licensing | Free-tier or restricted-licence output ships (Meshy free, Hunyuan3D) | M | H | Provenance-log gaps | Paid plans only; Hunyuan3D banned; audits | Replace assets before launch |
| 25 | Licensing | GPL/LGPL contamination via packages | M | H | Scanner alerts | Licence scanner in CI | Replace the dependency |
| 26 | Licensing | Trademark conflict over "Hollow Laws" / "Warden" | L–M | H | EU/UK search results | Clearance search before marketing | Rename (cheap before launch) |
| 27 | Legal | COPPA / GDPR-K / Online Safety Act non-compliance with voice chat | M | H | Store review or regulator notice | Age gate, under-13 restrictions, mute/block/report, no voice storage, risk assessment | Disable voice for affected regions |
| 28 | Story | Resemblance to Control, SCP, Alan Wake, Mandela Catalogue | M | M | Reviewer comparisons | Mitigation table (`14_STORY_DIRECTION.md` §7); legal review | Rewrite the affected elements |
| 29 | Story | Narrative is too thin to drive retention, or VO quality is poor | M | M | Comprehension tests | Text-first delivery; lo-fi tapes hide budget | Hire a writer or actors for key lines |
| 30 | Monetization | Licence conversion below 1.5% | M | H | Soft-launch data | Free host-unlocks-for-party loop; pricing tests | Menu-only rewarded ads for free tier |
| 31 | Monetization | Server and voice costs from free players exceed revenue | M | M | Cost per daily player vs revenue | Offline solo; free players join licence hosts | Limit free public matchmaking |
| 32 | Monetization | Age rating forced higher by design choices (PEGI 2026) | L | M | Rating questionnaire | No randomness, no expiring offers, chat safety tools | Adjust features before submission |
| 33 | QA | Update regressions (as with Phasmophobia May 2026, PUBG Mobile 4.6) | M | H | Crash and review spikes after a patch | Beta branch, golden replays, device-farm gates, staged rollout | Fast rollback |
| 34 | QA | Too few real multiplayer playtests | H | H | Playtest log gaps | Fortnightly group sessions; Discord testers | External playtest service |
| 35 | Market | A well-funded competitor ships first (The Ghost improves; PUBG Mobile horror modes) | M | M | Store and news monitoring | Differentiate on Laws, the finale and reliability | Accelerate the unique features |
| 36 | Market | Mobile co-op horror revenue proves low outside China and Japan | M | H | Soft-launch revenue | Low cost base; PC port option later | Steam release (where the genre is proven) |

**Top 5 to watch:** #1 scope, #3 fear-to-comedy, #20/#23 AI art perception, #11 join reliability, #7 low-tier performance.
