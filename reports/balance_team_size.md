# Win rate by team size (bots only), 2026-10-15

Why: friends-only rooms (owner decision D-21, research/24) can start with 1–4 Wardens and no AI, and nobody replaces a
Warden who leaves. The director has **no player-count scaling** (she stays honest: she hunts who is there).

How: `tools/run_match --sweep --seeds 30 --bots N`, every playable Law set (210 sets x 30 seeds = 6300 matches per row).
These are bot matches: bots search perfectly and in parallel, so absolute numbers overstate human teams (reports/balance.md).

| Wardens | Mean win rate | Threat uptime (mean / lowest set) | Sets below 25% | Sets above 90% |
|---|---|---|---|---|
| 1 | 23% | 41% / 30% | 139 | 1 |
| 2 | 70% | 51% / 36% | 1 | 27 |
| 3 | 92% | 61% / 38% | 0 | 126 |
| 4 | 96% | 71% / 41% | 0 | 175 |

Reading: a lone Warden is outmatched (the solo wake-ups help people; bots do not use them well); two is the first fair
team; three and four are comfortable for bots. Nothing was tuned here: a player-count difficulty (e.g. the director's
menace gain or her search radius scaled by Wardens in play) is a design call for the owner, to be judged with people.
