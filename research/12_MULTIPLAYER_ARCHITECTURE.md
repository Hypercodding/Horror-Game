# 12 — Multiplayer Architecture

**Stage:** 15 · **Date:** 2026-10-06 · **Gate:** 🔴 **RED: networking architecture (D-06) and voice SDK (D-07)**
**Full evidence:** `raw/stage_multiplayer.md` (vendor docs fetched directly), `raw/stage5_engine.md` §6

## 1. Market facts that constrain the choice (FACT, verified 2026-10-06)
- **Unity Multiplay game-server hosting** reached end of life on 2026-03-31 and passed to Rocket Science Group. Unity's Relay, Lobby, Distributed Authority, Matchmaker and Vivox services all remain.
- **Hathora** wound down game hosting (announced 2026-03-04) and moved its customers to Nitrado GameFabric. **Rivet** pivoted to AI infrastructure.
- **Netcode for GameObjects 3.0** (Sept 2026) made Netcode for Entities a hard dependency, so Unity's own networking stack is still changing.
- **Photon:** PUN 2 is still supported, but "New projects are advised to use Fusion".
- **Apple guideline 4.8** now requires an *equivalent privacy-preserving login* rather than naming "Sign in with Apple". Sign in with Apple is still the easiest way to comply.
- How the genre's hits were networked:
  - R.E.P.O. and Content Warning used Photon cloud rooms.
  - Lethal Company used Unity's Netcode (NGO) over Steam.
  - Escape the Backrooms used Epic Online Services peer-to-peer.
  - **None used dedicated servers.**

## 2. Topology comparison

| Topology | When the host leaves | Cheating | Ops burden | Cost | Fit |
|---|---|---|---|---|---|
| Dedicated server | No effect | Best | High | Highest (5–10×) | Phase 2 (public lobbies, PC) |
| A player's phone hosts (listen server / host) | **Room dies** without migration | Host can cheat | Low | Very low | ❌ This is The Ghost's top complaint |
| Host via relay | Still dies | Same | Low | Low | Fixes NAT problems, not host-leave |
| Peer-to-peer mesh | Depends on design | Weak | Medium | Lowest | Possible, but authority gets complex |
| **Photon Fusion Shared Mode** (cloud room holds the state; one player is the "master client" and the role passes on automatically) | **New master assigned automatically; state stays in the room** (FACT) | Weaker | Very low | Pay per concurrent user | **Best co-op fit** |
| Unity Distributed Authority (a "session owner" is promoted automatically) | New owner promoted automatically (FACT) | Weaker | Low | Connection-hours | Strong alternative |
| Host with snapshot migration | Recovers with a hitch; recent changes lost | Same as host | Medium | Low | Viable, but players see the migration |

## 3. Recommendation (🔴 your decision)

**Primary option: Unity 6 + Photon Fusion 2.1 Shared Mode** (the master client runs authoritative game logic), plus **Photon Voice 2**, **Unity Gaming Services** for accounts, cloud save, remote config and analytics, and **Firebase Crashlytics**.

**Why:**
- When the host leaves, nothing breaks: the room survives and a new master is chosen (FACT).
- If a master's phone stops responding (for example during a call), the others can request a takeover after about 2 s (FACT, Fusion 2.1).
- There are no servers for you to run.
- Photon Voice plays each speaker through its own engine audio source. That makes occlusion and radio effects straightforward, and native mobile echo cancellation is included (FACT).
- Solo and AI-companion runs go fully offline, so they use no concurrent-user capacity.

**Estimated cost (INFERENCE):**

| Daily players | Monthly cost |
|---|---|
| 1,000 | ~$10–20 |
| 10,000 | ~$320–420 |
| 100,000 | ~$5–7k |

Voice is about 80% of the traffic.

### ⚠️ Tension you should know about (critical thinking)
In Shared Mode, **the monster AI runs on one player's phone** (the master client). Two other research documents assumed a server would run it:
- The performance research (`07_MOBILE_PERFORMANCE.md` §3.8) warns that the weakest phone could end up carrying the simulation.
- The engine research preferred host or server modes.

**Mitigations:**
- The AI budget is capped at ≤1 ms per frame, measured on a LOW-tier device.
- The AI runs at 10 Hz.
- The game can choose the strongest phone as master (custom logic).
- The game logic is written so it can later move to a headless dedicated server (Alternative B) without a rewrite. The engine-agnostic `/sim` layer in `13_GAMEPLAY_ARCHITECTURE.md` makes this possible.

**This should be tested in the networking spike, not decided on paper.**

**Alternatives:**
- **A. All-Unity:** Netcode for GameObjects + Distributed Authority + Vivox (free up to 5,000 concurrent voice users) + UGS. The cheapest option at scale and a single vendor. The risks are Unity's networking churn, and the fact that Vivox mixes 3D audio on its servers, which makes custom occlusion harder (INFERENCE).
- **B. Dedicated servers** (Fusion Server mode or NGO, hosted on Edgegap or GameLift) + Vivox or ODIN. Best fairness and anti-cheat, at 5–10× the cost. The planned **phase-2 migration path** for public lobbies or PC.

## 4. Mandatory design rules (whichever stack is chosen)
1. **Room codes include the region, e.g. `EU-K7Q9F`.** Photon room names are unique only within a region (FACT). In our judgement, a region mismatch is the most likely silent cause of "room not found".
2. **Invite deep links** via Universal Links / App Links, with deferred deep linking for players who haven't installed the game yet.
3. **Version gating:** players on different builds never see each other's rooms.
4. **Always say why a join failed** (full, closed, wrong version, wrong region, not found), and offer one-tap "create instead".
5. **Quick-play:** fill from the best region; if no match within about 5 s, create a room with AI companions. Late-arriving humans replace the AI.
6. **Reconnect:** iOS can reclaim a backgrounded app's network sockets (FACT, Apple TN2277). So:
   - ~~when the app goes to the background, an AI takes over the player's character and their slot is held for **120 s**~~
     **Superseded by the owner, 2026-10-15** (research/24, "Online seats"): no AI ever takes a person's Warden. A
     backgrounded or disconnected player's Warden is out of play (items dropped, the monster ignores it) and the seat is
     held 120 s; after that, or on LEAVE, they have left for good. AI Wardens only fill empty seats at the start, and only
     when the host turned AI fill on.
   - when the app returns, the game always rejoins from scratch using stored region, room and player token
   - each player's state is stored under their account ID in state the master owns
7. **Rewards and currency are granted only by the backend**, never by any client.
8. **Physics-light:** doors are state machines, props are kinematic. R.E.P.O. found syncing physics "the primary challenge" (FACT).
9. **Latency targets** (INFERENCE from Claypool 2006):
   - under 120 ms round trip: excellent
   - 120–200 ms: fine, because each player's own movement is predicted locally
   - 200–300 ms: playable, with generous monster-grab windows
   - over 300 ms: warn the player
10. **Voice loudness for the monster to "hear":** the master measures the loudness of the voice streams it receives (a client can't fake being silent while others hear it). The fallback is each client reporting its own quantised mic level. **If voice fails, the game still runs** (Phasmophobia's lesson).
11. **iOS login:** anonymous device login first, then optional linking to Apple, Google or Game Center. If any social login is offered, also offer Sign in with Apple.
12. **Safety (from `22_IP_AND_LICENSING.md`):**
    - voice is off by default with strangers
    - mute, block and report are built in
    - under-13s get pings only

## 5. Backend shortlist

| Service | Use | Notes |
|---|---|---|
| **UGS** (if Unity) | Accounts, cloud save, remote config, analytics, Cloud Code | Mostly free at these scales (FACT pricing) |
| **Firebase** | **Crashlytics** (always), analytics, remote config | Free tiers (FACT) |
| **Nakama** | A portable server you own (Apache-2.0) | Fallback if Unity services change |
| brainCloud | Cheap managed option ($15–99/mo) | Alternative |
| LootLocker, Beamable | — | Become expensive past their free tiers |

## 6. Networking spike (part of the engine validation; needs approval)
A 5-phone test of Fusion Shared against Unity Distributed Authority:
- kill the master during a chase
- background a client for 60 s
- switch Wi-Fi to LTE
- join by code across regions

Measure recovery time and how much state is lost. **Exit criteria:** zero room deaths, recovery in under 3 s, and 20 out of 20 code-joins succeed.
