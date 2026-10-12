# Threat uptime: counters are windows, not walls (2026-10-12)

**What:** the AI tabletop playtests (`reports/playtest_ai_v1..v3`) showed that the Matron stops being scary whenever a
counter makes players permanently safe. The sim now measures **threat uptime**: once a second while she is active, could
she reach an exposed Warden (same room, or a walk of 25 m or less by doors she may use while free to move)?
`tools/run_match` prints it per match, and the sweep writes a `threat_uptime` column.

**Changes in the sim/data (design rule 1 and 2 from playtest v3):**
- Salt lines fade after 90 s, candles burn out after 60 s, a valve a player opens runs 60 s (per-Law params).
- Only one water channel runs at a time, and the slice map starts with both channels dry (no built-in wall).
- *Moves only when no one is watching*: a Warden can stare for 5 s, then blinks for 1 s. Teams must take turns.
- Held in place by a Law, she still strikes in her own room (it already worked; there is now a scenario test).
- Sudden incidents (research/29) add pressure in Build-up.

**Results** (210 sets × 20 seeds, before `balance_v4_threat_baseline.csv` → after `balance.csv`):

| | Before | After |
|---|---|---|
| Mean threat uptime | 69% | 70% |
| Worst set | 32% | **44%** |
| Sets under 50% uptime | 9 | 8 |
| Player win rate | 74% | 72% |

| Law | Uptime | Player win |
|---|---|---|
| cannot_cross_running_water | 55% → 59% | 73% → 68% |
| cannot_cross_salt | 61% → 64% | 58% → 58% |
| unobserved_motion | 69% → 70% | **85% → 72%** |
| blind_to_candlelight | 72% → 73% | 82% → 81% |
| counts_before_striking | 75% → 75% | 85% → 82% |
| (the other 7 Laws) | 70–72% | 68–77% |

**Honest reading:** the average barely moves, because the bots only use counters when chased. They don't hunt
for safe rooms the way the AI tabletop players did, so the sim *understates* the lock problem. The changes still
matter: the worst sets improved, the watched Law came back toward the middle, and the rules now forbid the
permanent locks the tabletop players found. Water and salt remain the lowest-uptime Laws; revisit their
durations in the Unity slice with real players.
