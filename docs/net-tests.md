# Network test script: 2–5 phones (research/27 Days 31–37)

**Who:** the owner plus 2–4 friends. **Time:** ~2 hours. **Needs:** a build with the Photon Fusion SDK imported and
`FusionNetSession` finished (`docs/netcode.md` §7), 2–5 phones (at least one LOW tier, e.g. Galaxy A16), Wi-Fi plus
mobile data on at least two phones. **Targets:** 20/20 code joins, 0 room deaths, master recovery < 3 s, rejoin after
background < 10 s with inventory intact, every failure shows the right message.

**Before you start:** install the same build on every phone (each shows as "Warden" + four letters of its install id), start a perf recording
(launch with `-perf`, or `scripts/selftest_android.sh` style launch args). Afterwards pull logs from each phone with
`scripts/pull_perf.sh`: the perf JSON gets `net.*` events (`join_ok`, `join_fail <reason>`, `master_stall`,
`master_change`, `master_recovered <seconds>`, `reconnect`, `late_join`, `background`, `resume`).
**Rehearse first:** a development build launched with `-loopback` runs the same screens and match on fake phones in one
process (the join screen lists codes that trigger each failure). On a Mac, `HL_ONLINE_TESTS=1` runs
`PhotonOnlineTests` against real Photon (two runners in one process). For two emulators or phones without taps:
`scripts/online_pair.sh <host-serial> <guest-serial>` (launch flags `-online create -online-start 2` and
`-online join CODE -online-ready`). The build needs the App IDs: run `scripts/sync_sim.sh` before building.
**Voice:** the first online match asks for the microphone; allow it on every phone. Quick-match rooms start with voice
off (strangers).

## A. Joining (20 joins)
1. Phone 1: PLAY → FRIENDS → CREATE ROOM. Note the code (e.g. `EU-K7Q9F`). Tap SHARE and paste the link to the others.
2. Phones 2–5: FRIENDS → JOIN WITH CODE → type it **in lower case with a space** (`eu k7q9f`) → JOIN. All appear in
   the lobby within 3 s; everyone taps READY; phone 1 taps START.
3. Leave and repeat until **20 joins** are done, half on Wi-Fi and half on mobile data, at least 4 joins across
   networks (host on Wi-Fi, joiner on LTE).
4. Quick match: two phones tap QUICK MATCH within 3 s of each other → same room; after ~5 s it starts with AI filling
   the team; a third phone taps QUICK MATCH during the match → it takes an AI Warden's place.

## B. Failures (each once; the message must match)
| # | Do this | Expected message | Create-instead button |
|---|---|---|---|
| B1 | Type a code with one character changed | "That code doesn't add up: one character is probably wrong." | — |
| B2 | Type a valid but unused code (from an earlier, closed room) | "Room not found" | yes |
| B3 | Join a room that already has 5 phones | "Room is full" | yes |
| B4 | Join after the host ended the case / closed the room | "Room is closed" | yes |
| B5 | Phone on an older build joins a room by code | "Different game version" | yes |
| B6 | Change the region letters (`US-` for an `EU-` room) | "Wrong region … Try EU-" (or "Room not found" if the probe is off) | yes |
| B7 | Airplane mode, then JOIN | "Can't connect" | no |

## C. Host leaves (master migration) — 5 times
1. Four phones in a match. Wait until the Matron is chasing someone (or walk to her lair).
2. **Swipe phone 1 (the host) out of the app switcher** (kill, not background). Start a stopwatch.
3. The others: the match keeps going; she does not reset or teleport; clues found and Laws marked are still there;
   the host's Warden is now played by the AI. Stop the stopwatch when she moves again on your screen.
4. Repeat with the master's phone **taking a phone call** instead: the app pauses and hands the master role over at
   once (measured 0.05 s on Photon); when the call ends that phone rejoins and gets its Warden back.
5. Note the time when the host app **hangs** without pausing (rare): expect ~10 s (Photon drops it), not 3 s.

## D. Background — 5 times
1. During a match, phone 2 presses Home for **60 s** (count it). Others: phone 2's Warden keeps moving (AI).
2. Phone 2 returns to the game: within 10 s it is back in its own Warden, carrying what it carried.
3. Once, stay away **over 2 minutes**: on return the phone joins as a late joiner (it may get an AI seat).

## E. Network switch — 5 times
Mid-match on a non-host phone, turn Wi-Fi off (falls to LTE). Expected: a short freeze at most, then it rejoins
(as in D) with its Warden. Repeat once on the host phone (expect a migration as in C).

## Results
| Test | Runs | Passed | Worst time | Notes (phone, network, what you saw) |
|---|---|---|---|---|
| A. Code joins (target 20/20) | 20 | | s to lobby | |
| A4. Quick match + late joiner | 2 | | | |
| B1–B7. Failure messages | 7 | | | |
| C. Host killed (target < 3 s, no reset) | 5 | | s | |
| C4. Host on a call (target < 1 s) | 2 | | s | |
| V. Voice: hear each other; shouting near her draws her (sim log `heard`) | 2 | | | |
| D. Background 60 s (target < 10 s, inventory) | 5 | | s | |
| D3. Background > 2 min | 1 | | | |
| E. Wi-Fi → LTE | 5 | | s | |
| Room deaths (target 0) | — | | | |
| Monster AI ms/frame on the LOW phone as host (target ≤ 1 ms) | — | | ms | profiler capture |

**Pass:** every row at target. Send the pulled perf JSONs and this table to Claude (Day 37 analysis): every failure gets
a cause and a fix.
