# Stage: Multiplayer and Backend Architecture for "Hollow Laws"

**Scope:** mobile-first (Android and iOS, maybe PC later) online co-op for 1–5 players against a server-authoritative AI monster. Matches last about 15 minutes. Includes proximity voice with occlusion, private rooms via codes and links, quick-play, AI companions, reconnect, cloud save, store, and live-ops. One solo developer, budget-sensitive, engine not yet chosen.

**Research date:** 2026-10-06. Research only: no code, no purchases.

**Labels:**
- **FACT** means a source was read during this session, and its URL is given.
- **INFERENCE** means my reasoning from facts.
- **Evidence insufficient** means I could not verify the claim.

**Method note:** this session's web-search budget was used up before this stage began. Every fact below therefore comes from directly fetched vendor pages, documentation, GitHub READMEs, the Steam News API, Wikipedia, and earlier stage files in `research/raw/`. Some vendor pages (EOS developer docs, PlayFab pricing, Opensignal) could not be read because they are JavaScript-only or returned 403. Those items are marked "Evidence insufficient". Prices are list prices as fetched today and are not negotiated.

---

## 0. Executive summary

1. **The competitor's #1 complaint (failed room or friend joins, and the room dying when the host leaves) is an architecture choice, not bad luck.** Two current off-the-shelf topologies handle the host leaving as a non-event: **Photon Fusion 2 Shared Mode** (the room holds the state; the master client is reassigned automatically) and **Unity NGO Distributed Authority** (the session owner is promoted automatically). Dedicated servers avoid the problem entirely, at roughly 5–10× the cost.
2. **Primary recommendation:** **Unity 6 + Photon Fusion 2.1 in Shared Mode, using a "master-client-authoritative" pattern.** The monster AI, objectives and inventory are owned by the master client and change hands automatically. Add **Photon Voice 2** (one engine audio source per speaker, so you can add your own occlusion) and **Unity Gaming Services** (UGS) for authentication, cloud save, remote config, analytics and economy validation. Solo and AI-companion runs go offline (Fusion `GameMode.Single`) and cost no CCU.
   - Estimated cost: about **$10–20/mo at 1k DAU**, **about $350–550/mo at 10k DAU**, and **about $5–7k/mo at 100k DAU**.
   - Confidence: **medium-high** for the architecture, **medium** for the costs.
3. **Alternative A (all-Unity, cheapest at scale):** NGO + UGS Multiplayer Sessions with **Distributed Authority**, plus Lobby and **Vivox** (free up to 5,000 voice PCU). The main risk is churn: NGO 3.0 (Sept 2026) made Netcode for Entities a hard dependency.
4. **Alternative B (strongest reliability and anti-cheat, highest cost):** headless authoritative servers on **Edgegap** or **Amazon GameLift Servers**. Use this when public matchmaking or a PC launch makes cheating and host quality matter. **Do not choose Unity Multiplay or Hathora:** both are gone (FACT, §4).
5. **Backend shortlist:**
   - **UGS**, if you choose Unity. It is mostly free at these scales.
   - **Firebase**, for Crashlytics, analytics and anything engine-agnostic.
   - **Nakama**, self-hosted or on Heroic Cloud, if you want one portable server you own.
   - **brainCloud**, as a cheap managed alternative.
   - **LootLocker** and **Beamable** become expensive past their free tiers.
   - **EOS** is free and useful for cross-platform lobbies and P2P if you choose Unreal.
6. **The iOS login rule has changed.** Current App Store guideline 4.8 requires an *equivalent privacy-preserving login option*, not "Sign in with Apple" by name (FACT). Sign in with Apple is still the easiest way to comply (INFERENCE).

---

## 1. Requirements, restated as networking constraints

| Requirement | Networking implication | Severity |
|---|---|---|
| 1–5 players, about 15 min, first-person, physics-light | Small rooms with low entity counts. Bandwidth is dominated by voice, not state (§6). | Low |
| Monster AI, objectives and inventory are authoritative | One trusted simulator: a dedicated server, the host, or a migratable "master client". | High |
| Proximity voice with occlusion; the monster hears loud voices | Voice must be played per speaker in the engine (for occlusion filters). Voice level must be measured somewhere the authority can trust (§7). | High |
| Private rooms via code or link; quick-play | Join-by-code must work across regions. Session names must be region-aware (§8). | **Critical** (competitor's #1 complaint) |
| AI companions fill slots | AI runs on the authority. Solo runs should be fully offline, with no network cost. | Medium |
| Reconnect after a phone call or app backgrounding | iOS can kill sockets while suspended (FACT, §9). You need a rejoin and slot-reservation flow. | **Critical** on mobile |
| Host leaving must not kill the room | Host migration, migratable authority, or dedicated servers. | **Critical** (competitor's #1 complaint) |
| Cross-progression, cloud save, store, live-ops | A BaaS with accounts linked across Apple, Google and device IDs, plus server-side receipt validation. | Medium |
| Solo developer, budget-sensitive | Prefer managed relay or cloud rooms over running server fleets. | High |

---

## 2. Topology comparison

| Topology | How it works | Host leaves | Cheating | Ops burden | Cost | Fit for Hollow Laws |
|---|---|---|---|---|---|---|
| **Dedicated authoritative server** | Headless engine build per match on a hosting provider | No effect (server persists) | Best | **High** (builds, fleets, scaling, regions) | Highest: compute + egress | Good later for public PC lobbies; overkill for launch |
| **Listen server / client host (direct or NAT-punched)** | One phone is the server | **Room dies** unless host migration exists | A rogue host can cheat (FACT, Photon topology doc) | Low | Very low | Risky on mobile: phone calls, backgrounding, battery, thermal throttling |
| **Client host via relay** (Unity Relay, Photon relay fallback, Edgegap relay) | As above, but traffic goes through a relay, so no NAT problems | Same as above; migration needs extra work | Same | Low | Low (relay bandwidth) | Fixes "can't connect" but not "host left" |
| **Pure P2P mesh** (e.g., WebRTC, EOS P2P) | Every peer connects to every other | Depends on design | Weak | Low to medium | Lowest | Possible for 5 players but complex authority; EtB uses EOS P2P (FACT, §11) |
| **Shared authority / cloud-room state** (Photon Fusion Shared, PUN) | Clients simulate the objects they own; the **cloud room keeps a full copy of the state**; one "master client" has special rights and is reassigned automatically | **Master reassigned automatically; state persists in the room** (FACT) | Weaker (clients own objects) | Very low | CCU + traffic | **Best fit for co-op PvE on mobile** |
| **Distributed Authority (Unity)** | Authority is spread across clients; a Unity service relays and tracks the session; one "session owner" | **New session owner promoted automatically** (FACT) | Weaker; "not suitable for high-performance competitive games" (FACT) | Low | Connectivity-hours + bandwidth | Strong alternative (all-Unity) |
| **Hybrid: client host + host migration** (Fusion Host Mode, Unity Sessions host migration for N4E) | Host-authoritative with periodic snapshots to the cloud; a new host rebuilds from the last snapshot | **Recovers with a reload hitch; changes since the last snapshot are lost** (FACT) | Same as host | Medium (migration code) | Low | Viable, but migration is visible and costs more engineering |

### Key facts behind the table
- **FACT (Photon Fusion 2 topology doc):** Dedicated Server "has full and exclusive State Authority". "Photon does not provide servers for hosting a dedicated Fusion server application." Client Host is "much cheaper to run as no server hosting costs are incurred. However… A rogue host can cheat." There is built-in UDP NAT punch-through with relay fallback, which "only happens to approximately 1 in 10 players." In Shared Authority, "The Photon Room controls changes of state authority and holds a complete copy of the networked state." — https://doc.photonengine.com/fusion/v2/manual/network-topologies
- **FACT (Fusion Shared Mode master client):** If the SharedModeMasterClient "leaves or is disconnected; a new SharedModeMasterClient will be automatically assigned". Objects flagged "Is Master Client" move State Authority to the new master. Fusion 2.1 adds the **Master Client Reassign Request**: other clients can take over from a master that is *unresponsive but not disconnected*. The default threshold is 2 seconds, and setting it to 0 "can be abused by malicious clients". The switch is not automatic on unresponsiveness; a client must send the request. — https://doc.photonengine.com/fusion/v2/manual/shared-mode-master-client
- **FACT (Fusion Host Migration):** Host migration must be opted into and needs manual work.
  - Snapshots are pushed to the Photon Cloud, and a 30 s interval is recommended for most games. "Only the latest snapshot is stored… changes made… between the last snapshot and the actual host migration will be lost."
  - A **new NetworkRunner must be created** and game state rebuilt in `HostMigrationResume`.
  - The page is marked "work in progress".
  - Source: https://doc.photonengine.com/fusion/v2/manual/host-migration
  - The reconnect sample also unloads and reloads the scene during migration: https://doc.photonengine.com/fusion/v2/technical-samples/fusion-disconnect-reconnect
- **FACT (Unity Distributed Authority):** "If this client disconnects during the game, a new session owner is automatically selected and promoted." Authority is "distributed across clients depending on a NetworkObject's ownership permission settings". The topology is "typically not suitable for high-performance competitive games that require an accurate predictive motion model". — https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.1/manual/terms-concepts/distributed-authority.html
- **FACT (Unity Multiplayer Services host migration):** "The session system includes a default data migration implementation only for Netcode for Entities. If you use Netcode for GameObjects, use Distributed Authority to handle migration-related operations." N4E migration defaults to "a 3-second snapshot interval and a 5-second upload timeout", and snapshots are stored via the Lobby service. Relay reallocation can preserve the region. — https://docs.unity.com/en-us/mps-sdk/session-host-migration

**INFERENCE:** For a PvE horror game whose biggest competitor complaint is "host leaves, room dies", the best topologies are those where **state lives off the host's phone**. That means a cloud room (Fusion Shared) or a dedicated server. A Distributed Authority session owner is promoted automatically, but how robust that is when the owner drops mid-simulation (for example, monster brain state) needs a prototype test. Evidence is insufficient on that point.

---

## 3. Latency, packet loss and prediction needs

### 3.1 Latency targets
- **FACT (Claypool & Claypool, CACM 2006):** latency sensitivity varies by game model.
  - First-person avatar (FPS, racing): sensitivity high, threshold **100 ms**.
  - Third-person avatar (sports, RPG): medium, **500 ms**.
  - Omnipresent (RTS): low, **1,000 ms**.
  - Degradation is "most pronounced for games with an avatar model, especially… first-person perspective". Source: https://web.cs.wpi.edu/~claypool/papers/precision-deadline/final.pdf
- **INFERENCE:** Hollow Laws is first-person, but its time-critical actions are **low-precision**: walking, hiding, door use, item pickup and fleeing, with no hit-scan. The 100 ms FPS threshold applies to *precision aiming*, which this game lacks. Practical targets:
  - **RTT < 120 ms** is excellent.
  - **120–200 ms** is fine if your own movement is predicted locally.
  - **200–300 ms** is playable with design slack: generous monster-grab windows decided by the authority, and doors that open locally first.
  - **> 300 ms** degrades fairness.
- **Region strategy:** these targets argue for region-locked rooms with a "best region" ping test. Cross-region friend joins should be allowed, with a latency warning.
- **FACT (GME marketing):** "<300 ms end-to-end call latency" for voice — https://www.tencentcloud.com/products/gme. Voice tolerates more latency than input does (INFERENCE).

### 3.2 Packet loss and mobile networks (4G/5G, Wi-Fi handoff)
- **Evidence insufficient:** I could not fetch current quantitative mobile packet-loss or jitter data for 2025–2026 (the Opensignal insights pages returned 403).
- **FACT (Apple TN2277):** "While the app is suspended the system may choose to reclaim resources out from underneath a network socket… The only thing you can do with the socket at this point is to close it." — https://developer.apple.com/library/archive/technotes/tn2277/_index.html
- **INFERENCE:**
  - A Wi-Fi to cellular handoff changes the client's IP address. That breaks UDP 4-tuple sessions unless the transport reconnects by token. Treat every handoff as a disconnect plus a quick rejoin.
  - Design for:
    - 1–3% steady loss;
    - jitter spikes of 100–300 ms;
    - total outages of 2–20 s (tunnels, elevators, handoffs);
    - outages of 30 s or more (phone calls, backgrounding).
- **FACT (Photon):** Fusion's client-side prediction gives "instant response to their own inputs… functioning effectively even during high latency and packet loss" (vendor claim) — https://www.photonengine.com/fusion

### 3.3 Prediction, interpolation and lag compensation
| Technique | Needed? | Why (INFERENCE) |
|---|---|---|
| Local prediction of your own movement | **Yes** | Input lag on first-person movement causes nausea and feels bad. Shared Mode gives this for free because you own your avatar. |
| Snapshot interpolation of others | **Yes** | Smooth remote players and monster at a 10–20 Hz send rate. |
| Monster interpolation with authority-side decisions | **Yes** | The monster's position and "catch" are decided on the authority. Clients show an interpolated monster about 100 ms behind. Make catch logic generous and readable, with wind-up animations. |
| Lag compensation / rewind | **Low** | There is no shooting. Rewind is only needed if you add hit-scan tools such as a camera flash to stun. Even then, accept "favour the defender" or validate with a tolerance window. |
| Physics sync (doors, props) | **Medium** | Keep props kinematic or owned by one client. R.E.P.O. found physics sync "the primary challenge" (stage1 note) and said: "Making all the physics feel smooth for clients was something we struggled with for a long time" (FACT: https://blog.photonengine.com/r-e-p-o-multiplayer-success-powered-by-photon/). **Recommendation: stay physics-light. Doors use state machines, not rigidbodies.** |

---

## 4. Hosting and backend product status (verified 2026-10-06)

| Product | Status | Key facts |
|---|---|---|
| **Unity Multiplay Game Server Hosting** | **Discontinued by Unity; handed to Rocket Science Group** | FACT: the Unity docs URL for Multiplay hosting now 308-redirects to `rocketscience.gg/multiplay/` (fetched). FACT (GameFabric blog, 2026-03-27, a competitor's blog): "On December 4, 2025, Unity announced that Multiplay Game Server Hosting would reach end-of-life on March 31, 2026… On March 31, Unity hands the keys to Rocket Science Group… only Multiplay Hosting is being discontinued. Unity's Matchmaker, Relay, Lobby, and Distributed Authority services remain active." — https://gamefabric.com/blog/unity-multiplay-is-shutting-down-heres-your-clear-path-forward. FACT: Rocket Science markets Multiplay as "Game servers, scaling and 24/7 operations… 40+ locations six regions, five clouds and bare metal" — https://www.rocketscience.gg/ |
| **Hathora** | **Game hosting wound down** | FACT: hathora.dev and hathora.com both 301-redirect to gamefabric.com. FACT (GameFabric blog, 2026-03-04): Hathora "decided to wind down gaming operations to focus on 'compute orchestration for AI inference at scale'". Customers are being migrated to Nitrado's GameFabric — https://gamefabric.com/blog/nitrado-and-hathora-collaborate-on-customer-transition-to-gamefabric |
| **Rivet** | **Pivoted away from game hosting** | FACT: Rivet now sells "infrastructure for AI agents and backend applications" (actors). Free / $20 / $200 tiers — https://rivet.dev/pricing |
| **Edgegap** | Active | FACT: edge cloud at **$0.00115 per vCPU-minute** (≈ $0.069/vCPU-hr) and egress at **$0.10/GB**. Private fleet at $0.0256/vCPU-hr, or $280/host/mo on a 12-month term ($350 monthly), with 6 TB egress per host included. Free trial: 1 app, 1.5 vCPU. Distributed relays: free to 50 CCU, then 100 CCU for $8/mo, 500 for $115, 1,000 for $225, 2,000 for $450. Matchmaking from about $22/mo — https://edgegap.com/pricing |
| **Amazon GameLift Servers** | Active | FACT: billed by instance-hours. Spot saves "50% and 85%" for sessions under 30 min. "Network bandwidth is free for all instance types generation 6 and later". Example: c6a.4xlarge at $0.741/hr. Container packing supported — https://aws.amazon.com/gamelift/servers/pricing/. **Evidence insufficient:** GameLift Anywhere per-server fee and FlexMatch pricing were not shown on the fetched page. |
| **Agones** | Active, open source | FACT: "open source… dedicated game server scaling and orchestration platform that can run anywhere Kubernetes can run". v1.61.0, a CNCF sandbox project — https://agones.dev/site/. INFERENCE: a Kubernetes ops burden is inappropriate for a solo developer. |
| **GameFabric (Nitrado)** | Active | FACT: orchestration across bare metal and cloud, "Scale-to-zero cloud bursting". Pricing is "contact sales" — https://gamefabric.com/ |
| **AccelByte Multiplayer Servers (AMS)** | Active | FACT: example ttx1 at $0.0474/hr. Free trial of 1,200 hours on a 2 vCPU instance. Egress $0.0944–$0.1667/GiB — https://accelbyte.io/ams-pricing |
| **Photon (Fusion, PUN, Voice)** | Active | See §5 and §7. FACT: PUN "will continue to receive support", but "New projects are advised to use Fusion" — https://www.photonengine.com/pun. FACT: PUN 2 v2.56 released 2026-09-10 on the Asset Store — https://assetstore.unity.com/packages/tools/network/pun-2-free-119922 |
| **Unity Gaming Services** | Active | FACT: Relay, Lobby, Distributed Authority, Matchmaker and Vivox remain (see pricing in §10) |
| **Epic Online Services** | Active, free | FACT: "scale up… all for free"; "without royalty or hosting fees"; services include P2P, Sessions, Lobbies, Voice Chat, Player Data Storage, Title Storage, Easy Anti-Cheat; SDKs for "PC (C or C#), Android, or iOS" — https://onlineservices.epicgames.com/en-US/services. **Evidence insufficient:** EOS developer docs pages (P2P relay details, whether voice is 3D/positional) are JS-rendered and could not be read. |
| **Vivox** | Active (Unity) | See §7 |

---

## 5. Netcode libraries per engine

### Unity 6
| Library | Status (FACT) | Topologies | Host leaves | Notes |
|---|---|---|---|---|
| **Photon Fusion 2 (2.1)** | Current; docs updated Aug–Nov 2026 (doc.photonengine.com) | Dedicated Server, Client Host, Shared, Single | Shared: automatic master reassignment. Host: opt-in migration API | Prediction and lag compensation built in. Quick Reconnect from 2.0.5 works only in client/server modes ("Shared Mode is not supported") — https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/lost-connection-handling. Vendor claims bandwidth "6x smaller than MLAPI or Mirror" — https://www.photonengine.com/fusion |
| **Photon PUN 2** | Supported but not for new projects (FACT above) | Shared-style (master client) | Master client switches | Used by R.E.P.O. and Content Warning (§11). INFERENCE: legacy; avoid. |
| **Netcode for GameObjects (NGO)** | **3.1.0 (2026-10-04); 3.0.0 (2026-09-14) made "Netcode for Entities… a hard dependency"**, pulling in Entities, Burst and Collections — https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.1/changelog/CHANGELOG.html | Client-server (host or dedicated), Distributed Authority | DA: automatic session-owner promotion. Host: no built-in NGO data migration (use DA) | INFERENCE: a major-version change three weeks ago adds churn risk; pin versions. |
| **Netcode for Entities (N4E)** | Active; NGO now depends on it | Client-server, prediction | Built-in host data migration via Sessions (FACT §2) | INFERENCE: ECS learning curve is heavy for a solo developer. |
| **Mirror** | Active, MIT | Server/host | Host migration not documented | Prediction is "Researching", i.e. not production-ready. Mobile titles shipped (Zooba 100M+) — https://github.com/MirrorNetworking/Mirror |
| **FishNet** | Active | Server/host | README lists host migration (not verified in depth) | Prediction and lag compensation built in; mobile supported — https://github.com/FirstGearGames/FishNet |

### Unreal Engine 5
- **FACT:** Built-in replication uses "a dedicated server… or a listen server". In both, "a single instance holds ROLE_Authority for the entire world". (This description is in Photon's Fusion Unreal intro.) — https://doc.photonengine.com/fusion-unreal/v3/fusion-intro
- **FACT:** **Iris** is labelled "Experimental… use caution when shipping with it" in the UE 5.8 docs — https://dev.epicgames.com/documentation/en-us/unreal-engine/iris-replication-system-in-unreal-engine
- **FACT:** **Photon Fusion Unreal** (branded "v3") targets UE 5.4 and later with shared authority, a master client, and Forecast physics on Chaos — same URL as above.
- **INFERENCE:** stock Unreal has no turnkey host migration for a listen server, so you would need dedicated servers or Fusion Unreal. EOS (free lobbies, P2P and voice) is the natural Unreal companion.

### Godot 4
- **FACT:** The high-level multiplayer API offers ENet, WebRTC and WebSocket peers. Hosting from home needs port forwarding. The guide recommends "server-authoritative logic for gameplay-critical decisions" — https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html
- **FACT:** **netfox** (MIT) provides rollback, prediction, interpolation and lag compensation, and integrates noray. It supports Godot 4.x and has shipped Steam titles — https://github.com/foxssake/netfox
- **FACT:** **noray** (MIT) is a self-hosted NAT punch-through and relay — https://github.com/foxssake/noray
- **FACT:** **Photon Fusion Godot** is a GDExtension for **Godot 4.6** with Shared-Authority and Client-Server modes and no servers to run — https://doc.photonengine.com/fusion-godot/v3-shared-authority/fusion-intro
- **INFERENCE:** On Godot, Fusion Godot is the lowest-ops path. ENet plus netfox plus self-hosted noray is free but makes *you* the operator of the relay and the host-migration logic.

---

## 6. Bandwidth estimate for 5 players (INFERENCE unless marked)

- **Game state:** 5 avatars at 10–20 Hz (position, yaw, animation state ≈ 20–40 B each), 1 monster, about 10–30 doors and props (event-driven), plus inventory and objectives (event-driven). With Fusion-style delta compression, expect **about 5–15 kbps down per client** and less up. **I use about 10 kbps per player on average (≈ 4.5 MB per player-hour).**
- **Voice (FACT for defaults):** Photon Voice Recorder defaults are **30,000 b/s bitrate, 20 ms frames, 24 kHz** (16 kHz "is enough for speech") — https://doc.photonengine.com/voice/current/getting-started/recorder
  - INFERENCE: if each player talks about 30% of the time, a client sends about 9 kbps on average and receives up to 4 × 9 kbps, so **≈ 45 kbps per player on average (≈ 20 MB per player-hour) through the voice cloud**.
  - Dropping to 16 kHz and about 16–20 kbps roughly halves this.
- **Mobile data use:** ≈ 25 MB per player-hour in total, so a 15-minute match costs ≈ 6 MB. This is acceptable on mobile data (INFERENCE).
- **Conclusion:** at every scale, **voice traffic is about 4× game traffic**. Voice-vendor traffic pricing matters more than netcode pricing (INFERENCE).

---

## 7. Voice chat

### 7.1 Vendor comparison
| Vendor | 3D/proximity | Occlusion | Mobile and AEC | Price (FACT, list) | Notes |
|---|---|---|---|---|---|
| **Vivox (Unity)** | FACT: "proximity-based 3D positional voice"; positional channels attenuate by distance and facing; "Vivox audio processing mixes all of the audio for every player" — https://docs.unity.com/ugs/en-us/manual/vivox-unity/manual/Unity/developer-guide/channels/positional-channels | INFERENCE: audio is **mixed server-side** for 3D channels, so per-speaker occlusion filters in the engine are hard. Evidence is insufficient on whether Vivox exposes per-speaker streams for custom DSP. | FACT: iOS, Android, PC, consoles — https://unity.com/products/vivox-voice-chat. FACT: Phasmophobia's switch to Vivox brought "Echo cancellation, Noise suppression" (Steam, 2024-08-13) | FACT: **free up to 5,000 PCU**; then $2,000 per 5,000 PCU (5,001–50k PCU) — https://unity.com/products/gaming-services/pricing | Cheapest at scale; works with any netcode (INFERENCE). Unreal SDK exists (INFERENCE, not verified this session). |
| **Photon Voice 2** | Speaker components placed on networked objects for 3D position — https://doc.photonengine.com/fusion/v2/concepts-and-patterns/voice-chat | INFERENCE: **each remote speaker plays through its own Unity AudioSource**, so standard engine occlusion (raycast plus low-pass) is straightforward. | FACT: the Photon mic type provides native capture on iOS and Android with "Built-in hardware audio processing… including AEC"; the Unity mic API "lacks… AEC" — https://doc.photonengine.com/voice/current/getting-started/recorder | FACT: 20 CCU dev; 100 CCU for $95 per 12 months; 500 CCU for $95/mo; 1,000 for $185/mo; 2,000 for $370/mo; traffic overage $0.05–0.10/GB; Premium from $580/mo + $0.29 per CCU — https://www.photonengine.com/voice/pricing | Native fit with Fusion. Used by R.E.P.O. (voice drives character animation). |
| **ODIN (4Players)** | FACT: "Spatial audio, occlusion, radio channels" | FACT: listed as a feature | FACT: "Web, Unity, Unreal, mobile SDKs" | FACT: free 25 PCU; Starter €49/mo for 500 PCU; pay-as-you-go €0.29/PCU down to €0.19; "no egress fees" — https://odin.4players.io/pricing/ | Explicit occlusion and radio features match the design (proximity plus walkie-talkie). |
| **Agora** | Evidence insufficient for 3D (not checked) | — | INFERENCE: mature mobile SDKs | FACT: "Starts at $0.59 per 1000 minutes"; first 10,000 minutes per month free — https://www.agora.io/en/pricing/ | Per-minute pricing: 10k DAU × 35 min × 30 ≈ 10.5M min ≈ $6.2k/mo (INFERENCE). **Too expensive.** |
| **Tencent GME** | FACT: "3D spatial voice and proximity voice"; "echo cancellation, noise suppressoin" [sic]; iOS, Android, Unity, Unreal — https://www.tencentcloud.com/products/gme | Evidence insufficient | FACT, as above | FACT: promotional "5,000 PCU Free Quota". Standard pricing: evidence insufficient | Strong in Asia. Data-residency and geopolitics risk (INFERENCE). |
| **EOS Voice** | Evidence insufficient (docs not readable) | Evidence insufficient | FACT: SDK covers Android and iOS | FACT: free | Natural with Unreal and EOS lobbies. |

### 7.2 Monster hearing voice: where to measure loudness
- **FACT (Phasmophobia precedent):**
  - Patch notes for v0.10.1.0 (2024-08-13) replaced Photon Voice with Vivox and "Fixed the issue where the ghost can't hear you".
  - The v0.10.1.1 hotfix says: "If you fail to connect to Vivox, you will now still be able to play, but without voice chat", and "The ghost can no longer always hear you in single-player if you using either push to talk or toggle mute".
  - Source: https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/5963414363408853544 and …/5963414363409838226
  - Voice history: Photon Voice → Dissonance (2021) → Photon Voice (2023) → Vivox (2024). Steam news, same feed.
- **INFERENCE (recommended design):**
  1. **The authority measures voice loudness from the received stream.** With Photon Voice or ODIN in a 5-player room, the master client (or host) already receives and decodes every other player's voice, so it can compute per-speaker RMS or peak energy each frame. That signal is trustworthy relative to the clients because a client cannot fake *silence* while actually being heard.
  2. **Fallback:** each client reports its own mic level, quantised to 0–7 at 5–10 Hz, over the netcode. This is cheap but spoofable; acceptable in PvE.
  3. **Fail open:** if voice fails to connect, the game must still run. Use push-to-talk, toggle-mute and solo edge cases (the Phasmophobia lesson).
  4. **Dedicated server variant:** a server cannot hear voice unless it joins the voice channel. Use client-reported levels, or route voice through a vendor whose server-side API exposes energy (evidence insufficient for any vendor).

---

## 8. Matchmaking, rooms, invite links: fixing "can't join my friend"

- **FACT (The Ghost, stage1_mobile):** joining friends and room creation failures are the largest pain point (21 of 160 negative iOS reviews hit server or lobby keywords). Patch notes cite "fallback API", "Lobby connection improvements" and an IPv6 fix. — `research/raw/stage1_mobile.md`
- **FACT (Photon):** session names "must be unique within a **Region**". Sessions can be visible or hidden, open or closed, with custom properties and lobbies — https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking
- **FACT (Unity Sessions):** sessions carry a `Code` (join code), and Relay routes "through a single region selected by the host" — https://docs.unity.com/en-us/mps-sdk/sessions-overview · https://docs.unity.com/en-us/mps-sdk/relay-limitations
- **INFERENCE (design rules that remove most join failures):**
  1. **Room code = region + ID**, for example `EU-K7Q9F`, where the prefix encodes the Photon or Relay region. Joiners connect to *that* region and never to their own "best region". In my judgement, a region mismatch is the most likely silent cause of "room not found" on cloud-room stacks.
  2. **Invite links** use iOS Universal Links and Android App Links (`https://hollowlaws.gg/j/EU-K7Q9F`), with deferred deep linking if the game is not installed.
  3. **Private room** = hidden session (`IsVisible=false`), joinable only by code.
  4. **Quick-play** = filtered random join within the best region; if nothing matches within about 5 s, create a room and fill empty slots with AI companions. Late humans replace AI.
  5. **Version gating:** put the build or protocol version in the session properties or app version so mismatched clients never see each other. The PUN and Photon AppVersion pattern does this (INFERENCE).
  6. **Always show *why* a join failed** (full, closed, wrong version, wrong region, not found) and offer one-tap "create instead".
  7. **IPv6:** Apple requires IPv6-only network compatibility (INFERENCE from general knowledge; The Ghost shipped an IPv6 fix). Test on NAT64.
  8. **Matchmaker:** at launch, Photon's or Unity Lobby's built-in "random join with filters" is enough. Add skill or level banding later. Edgegap matchmaking costs about $22–105/mo if needed (FACT, above).

---

## 9. Reconnect after a phone call or backgrounding

- **FACT:** iOS may reclaim sockets while suspended (TN2277, above).
- **FACT (Fusion):** Quick reconnect makes up to five automatic attempts (client/server modes only). **ConnectionTokens** let a returning player "retake input authority" of their old avatar. The reconnect sample covers Shared and Client Host modes — https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/lost-connection-handling · https://doc.photonengine.com/fusion/v2/technical-samples/fusion-disconnect-reconnect
- **FACT (Unity Sessions):** a `Disconnected` state is meant for "show reconnect UI" — https://docs.unity.com/en-us/mps-sdk/session-states
- **INFERENCE (recommended flow):**
  1. When the app goes to the background, mark the player as "away". An AI companion takes over their avatar (or the avatar freezes or hides in a safe "trance") and stays in the room for **up to 120 s**.
  2. When the app returns to the foreground, *always* tear down and rejoin by stored region + session name + persistent player token. Never trust old sockets.
  3. If the backgrounded player was the **master client**, other clients detect stale updates (more than 2 s) and send the Fusion 2.1 master reassign request, so the game continues without them.
  4. Persist the minimum per-player state (inventory, health, objective flags) in master-owned networked state keyed by account ID, *not* on the player's own object, so it survives their disconnect.
  5. After the match, write rewards server-side (Cloud Code, Cloud Functions or Nakama RPC), so a mid-match crash never loses progression.

---

## 10. Authority split (recommended, for Shared-mode master-client authority)

| System | Authority | Sync | Rationale (INFERENCE) |
|---|---|---|---|
| Own avatar movement and look | Owning client | Predicted locally; others interpolate | Responsiveness; low cheat value in PvE |
| Player health, downed, dead state | Master client | Networked properties | The monster deals damage; must be consistent |
| Monster AI (perception, path, state, catch) | Master client (object flagged "Is Master Client") | 10–20 Hz transform + state enum | Moves automatically on master change (FACT §2) |
| Monster hearing input | Master client (voice RMS from decoded streams) + footstep and noise events | Local to master | §7.2 |
| Objectives and ritual progress | Master client | Networked properties; clients request via RPC | One source of truth |
| Inventory and item pickups | Master client validates; item objects master-owned | RPC request → state change | Prevents double pickup and duplication |
| Doors and props | Master-owned state machines; optional local open-first | Event-driven | Physics-light |
| AI companions | Master client | Same as avatars | Ownership moves with the master |
| Currency, unlocks, XP, store | **Backend only** (Cloud Code / Functions / Nakama) | REST | Never trust any client |

**Cheating risk:**
- FACT: in Among Us's October 2020 hacking incidents, a hacker "targeted North American servers" and Innersloth pushed an "emergency server update" — https://en.wikipedia.org/wiki/Among_Us
- FACT: Among Us uses Hazel, a UDP/RUDP C# library, "for all platforms" — https://github.com/willardf/Hazel-Networking
- INFERENCE:
  - In private friend rooms, cheating mostly hurts the cheater.
  - In public quick-play, the risks are griefing (teleporting, killing the monster, spamming) and fake rewards.
  - Mitigations:
    - validate master-side RPCs;
    - cap rewards server-side per match and per day;
    - vote-kick;
    - add a reportable "trusted host" flag;
    - move public lobbies to dedicated servers (Alternative B) only if abuse becomes measurable.

---

## 11. How comparable games did it

| Game | Stack | Evidence |
|---|---|---|
| **R.E.P.O.** | Photon **PUN** + Photon Voice + Photon Cloud; scaled to "hundreds of thousands of concurrent users" | FACT: https://blog.photonengine.com/r-e-p-o-multiplayer-success-powered-by-photon/ |
| **Content Warning** | Photon; Landfall's rooms capped at 4; lobby codes added Nov 2025 | FACT (mod docs / Steam, via stage1): https://thunderstore.io/c/content-warning/p/cantaloops/Unserious/v/1.0.4/required |
| **Lethal Company** | Unity **NGO**; Steam lobby/P2P transport is INFERENCE from modding | FACT (mod tooling targets NGO): https://thunderstore.io/c/lethal-company/p/DrFeederino/LC_API_V50/v/3.4.13/ |
| **Phasmophobia** | Voice: Photon Voice → Dissonance (Jul 2021) → Photon Voice (Aug 2023) → **Vivox (Aug 2024)**. A "netcode update" is planned on the 2026 roadmap. Gameplay netcode is not stated in fetched sources (Photon is likely: INFERENCE; evidence insufficient) | FACT: Steam news https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/5963414363408853544 ; roadmap https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1823191198607342 |
| **Escape the Backrooms** | Moved to **EOS** matchmaking "without the need to sign into an Epic account"; lobby codes for public and private; "connecting people via a peer-to-peer network"; "built on multiple different APIs, which meant creating custom implementations" | FACT: https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1832700592791551 · https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1833968530887848 |
| **Among Us** | Unity + **Hazel** (custom UDP/RUDP) "for all platforms". Early servers were "a totally free Amazon server, and it was terrible". Hacked in 2020. Host-based logic with server relay is commonly described (INFERENCE; not verified this session) | FACT: https://github.com/willardf/Hazel-Networking · https://en.wikipedia.org/wiki/Among_Us |
| **PUBG Mobile** | Unreal Engine 4 (mobile-optimised fork). Server architecture: evidence insufficient (INFERENCE: dedicated servers, as is standard for battle royale) | FACT: https://en.wikipedia.org/wiki/PUBG_Mobile |
| **Identity V** | Evidence insufficient: no technical networking info in fetched sources | https://en.wikipedia.org/wiki/Identity_V |
| **The Ghost** (competitor) | Backend API + room sessions (INFERENCE); join and host-leave failures are its top complaint | FACT: `research/raw/stage1_mobile.md` |
| **Backrooms Company Multiplayer** | "When the host leaves mid game the room is no longer playable" (review) | FACT: `research/raw/stage1_mobile.md` |

**INFERENCE (pattern):** the indie co-op horror hits (R.E.P.O., Content Warning, early Phasmophobia) shipped on **Photon cloud rooms**. Lethal Company used NGO and Steam P2P. EtB consolidated onto **EOS** for crossplay. None of them used dedicated servers. The mobile competitors that fail do so on **join reliability and host-leave**, which cloud-room state solves.

---

## 12. Backend (BaaS) evaluation

### 12.1 Requirements
- Accounts: device-anonymous, Apple, Google and Game Center, with linking for cross-progression.
- Cloud save.
- Economy (soft currency, cosmetics).
- IAP receipt validation.
- Remote config / live-ops.
- Analytics.
- Crash reporting.
- Moderation and reporting.

### 12.2 iOS login rule (verify App Store guideline 4.8)
- **FACT (current text):** apps that use a third-party or social login "to set up or authenticate the user's primary account… must also offer as an equivalent option another login service" that:
  - limits data collection to name and email;
  - lets users keep their email private;
  - does not collect interactions for advertising without consent.

  Exceptions include apps that "exclusively use your company's own account setup and sign-in systems". — https://developer.apple.com/app-store/review/guidelines/
- **INFERENCE:**
  - If you offer Google Sign-In (or Facebook, etc.) on iOS, add **Sign in with Apple**. It meets all three criteria and is the cheapest way to comply.
  - If you only use device-anonymous accounts plus your own email accounts, plus Game Center (Apple's own service), 4.8 is not triggered.
  - Recommendation: anonymous device login first (zero friction), then optional linking to Apple, Google Play Games or Game Center for cross-progression.

### 12.3 Shortlist
| BaaS | Pricing (FACT) | Fit (INFERENCE) |
|---|---|---|
| **Unity Gaming Services** | Authentication "Free". Cloud Save 5 GiB free, then $0.009 per 10k reads and $0.025 per 10k writes. Cloud Code 1M invocations + 20 compute-hrs free. Analytics free to 50k MAU. Remote Config and A/B testing free. Relay free for the first 50 average CCU, then $0.16 per average CCU + $0.09–0.16/GiB. Distributed Authority 6,000 connectivity-hours free, then $0.001/hr + $0.09–0.16/GiB beyond 100 GiB. Lobby 10 GiB free. Vivox free to 5,000 PCU — https://unity.com/products/gaming-services/pricing | **Best if Unity.** Near-zero cost to 10k+ DAU. Integrated with Unity IAP, Sessions, Vivox. Economy pricing not shown (evidence insufficient). |
| **Firebase** | Auth free to 50K MAU. Firestore 50K reads and 20K writes per day free. Remote Config free to 100k requests/day, then $0.000006 per request. **Crashlytics and Analytics free**. Functions 2M per month free (Blaze) — https://firebase.google.com/pricing | Engine-agnostic. **Use Crashlytics regardless of engine.** Good for Godot and Unreal. |
| **Nakama** (open source, Apache-2.0) | Free to self-host. Heroic Cloud pricing is dynamic per CPU, not shown as numbers, with "No DAU/MAU/CCU limits" — https://heroiclabs.com/pricing/ · https://github.com/heroiclabs/nakama | One server for auth (social/device), storage, IAP validation, leaderboards, parties and authoritative matches. Clients for Unity, Unreal and Godot. Self-hosting costs about $20–60/mo on a small VPS plus Postgres (INFERENCE), but you become the operator. |
| **brainCloud** | Dev free (100 DAU). Lite $15/mo, Standard $30, Business $99 with unlimited DAU and 1–10M API calls, then $12 per extra million — https://getbraincloud.com/pricing | Cheap managed option for any engine. |
| **LootLocker** | Free to **10,000 MAU**, only if revenue + funding < $100k. Pro **$500/mo** + $0.015 per extra MAU — https://lootlocker.com/pricing | Expensive past 10k MAU: 45k MAU ≈ $1,025/mo (INFERENCE). |
| **Beamable** | 90-day trial, then $125/mo (1k MAU), $595 (30k MAU), $1,895 (200k MAU) — https://beamable.com/pricing | Expensive for this budget. |
| **Supabase** | Free tier: 50k MAU, 500 MB DB, paused after 1 week inactive. Pro $25/mo with 100k MAU — https://supabase.com/pricing | Fine as a generic DB and auth, but has no game features (IAP validation, economy). |
| **PlayFab** | **Evidence insufficient**: the pricing page returned 403 | Mature, but Azure-centric. |
| **AccelByte AGS** | Backend pricing not fetched (only AMS hosting) | Enterprise-oriented (INFERENCE). |
| **EOS** | Free | Lobbies, P2P, voice, storage and anti-cheat; strongest for Unreal and crossplay. Not a full economy/IAP backend (INFERENCE). |

---

## 13. Cost model (ESTIMATES; INFERENCE)

### 13.1 Assumptions
- Average 35 online minutes per DAU per day (2 matches × 15 min + 5 min lobby).
- Average CCU = DAU × 35/1440; peak CCU = 2 × average.
- 30-day month.
- Game traffic ≈ 4.5 MB per player-hour; voice ≈ 20 MB per player-hour (§6).
- Average 3 humans per online room.
- MAU ≈ 4.5 × DAU.
- Solo and AI runs are offline: this lowers real costs; ignored here as a safety margin.
- List prices only.

| | 1k DAU | 10k DAU | 100k DAU |
|---|---|---|---|
| Average / peak CCU | 24 / 49 | 243 / 486 | 2,431 / 4,861 |
| Player-hours per month | 17.5k | 175k | 1.75M |
| Game traffic per month | 79 GB | 0.79 TB | 7.9 TB |
| Voice traffic per month | 0.35 TB | 3.5 TB | 35 TB |

### 13.2 Option costs per month (USD; EUR ≈ USD for ODIN)
| Stack | 1k DAU | 10k DAU | 100k DAU |
|---|---|---|---|
| **Primary: Fusion Shared + Photon Voice + UGS backend** | Fusion Free 100 CCU ($0; one app only) + Voice 100 CCU ($95/yr ≈ $8) + small voice overage ≈ **$10–20** | Fusion 500 CCU $125 + Voice 500 CCU $95 + voice overage about 2 TB × $0.05–0.10 = $100–200 ≈ **$320–420** (+ backend ≈ $0–50) | Fusion Premium $1,000 + 2,861 × $0.50 ≈ $2.4k; Voice Premium $580 + 2,861 × $0.29 ≈ $1.4k; traffic overage about $1.5–3k ≈ **$5–7k** |
| **Primary variant: Fusion Shared + Vivox** (cheaper voice, weaker occlusion) | ≈ $0–10 | ≈ $125–150 | Fusion ≈ $2.5k + Vivox $0–2k (around the 5,000 PCU free line) ≈ **$2.5–4.5k** |
| **Alt A: NGO + Distributed Authority + Vivox + UGS** | DA (17.5k − 6k hrs) × $0.001 ≈ $12; bandwidth within the free 100 GiB ≈ **$10–15** | $169 + 690 GB × $0.09–0.16 = $62–110 ≈ **$230–280** | $1,744 + 7.8 TB × $0.09–0.16 = $0.7–1.25k + Vivox $0–2k ≈ **$2.5–5k** |
| **Alt A′: NGO + Relay (client host, no migration) + Vivox** | ≈ $7 | ≈ $100–160 | ≈ $1.1–1.6k + Vivox. **Does not solve host-leave.** |
| **Alt B: Dedicated servers (Edgegap) + Vivox or ODIN + UGS** (0.5 vCPU per room) | 8 rooms → 4 vCPU × 730 h × $0.069 ≈ $200 + egress $8 + voice $0–49 ≈ **$210–260** | 81 rooms → 40 vCPU: on-demand ≈ $2.0k, or private fleet baseline ≈ $750 + burst ≈ **$1.0–2.1k** | 810 rooms → 405 vCPU: ≈ **$8–20k** (fleet + burst) + voice $0–1.4k |

**INFERENCE:**
- Up to about 10k DAU, every cloud-room or Distributed Authority option costs **under about $500/mo**.
- Dedicated servers cost about 5–10× more and add ops work.
- At 100k DAU, the voice vendor choice swings cost by thousands per month. Plan to renegotiate (Photon Enterprise) or move voice to Vivox if occlusion can be faked another way (for example, client-side volume or low-pass per Vivox participant, if exposed: evidence insufficient).
- Ads and IAP revenue at 100k DAU should dwarf $5–7k/mo, but that is outside this stage's scope.

---

## 14. Recommendations

### 14.1 Primary: Unity 6 + Photon Fusion 2.1 Shared Mode ("master-client-authoritative") + Photon Voice 2 + UGS + Firebase Crashlytics
- **Why:**
  - Host leaving is a non-event: the room holds state and the master is reassigned automatically (FACT).
  - Unresponsive masters (phone calls) can be replaced in about 2 s via the Fusion 2.1 reassign request (FACT).
  - There are no servers to operate.
  - Photon is the proven stack of the genre's indie hits (R.E.P.O. and Content Warning used PUN, the predecessor).
  - Free to about 100 CCU.
  - Photon Voice gives per-speaker engine audio for occlusion, plus native AEC on iOS and Android (FACT).
- **Rules:**
  - Monster, objectives and inventory are flagged "Is Master Client".
  - Clients request changes by RPC; the master validates.
  - Solo runs use `GameMode.Single`.
  - Room code = region + ID.
  - Rewards are granted only via UGS Cloud Code.
- **Risks:**
  1. Fusion Quick Reconnect is not supported in Shared mode, so you build your own rejoin (the sample exists) (FACT).
  2. Shared authority is weaker against cheats in public lobbies.
  3. Monster AI CPU runs on a phone (the master); keep it light.
  4. Photon Voice traffic cost grows at scale.
  5. Vendor lock-in to Photon.
- **Confidence:** medium-high.

### 14.2 Alternative A: all-Unity (NGO + Multiplayer Services Sessions with Distributed Authority + Vivox + UGS)
- **Why:** one vendor and one dashboard; automatic session-owner promotion (FACT); Vivox free to 5,000 PCU; cheapest at 100k DAU.
- **Risks:**
  - NGO 3.0 changed dependencies in Sept 2026 (FACT), so expect churn.
  - Distributed Authority robustness when the owner drops mid-AI-simulation is unverified.
  - Vivox 3D audio is mixed server-side, so occlusion is harder (INFERENCE).
  - Unity has a track record of discontinuing products (Multiplay, FACT).
- **Confidence:** medium.

### 14.3 Alternative B: dedicated authoritative servers (Fusion Server mode or NGO server, on Edgegap or GameLift) + Vivox or ODIN + Nakama/UGS
- **Why:** best fairness and anti-cheat; host phone quality doesn't matter; a natural fit for a later PC and public-matchmaking launch.
- **Risks:**
  - Cost (§13), ops work, and headless build pipelines.
  - Hosting-market churn: Multiplay and Hathora both exited by 2026 (FACT).
  - The server can't "hear" voice natively.
- **Confidence:** medium. Recommended as a *phase 2 migration path*, not the launch architecture.

### 14.4 Per-engine stack
| Engine | Netcode | Voice | Backend | Notes (INFERENCE) |
|---|---|---|---|---|
| **Unity 6 (recommended)** | Fusion 2.1 Shared (primary) or NGO + DA (Alt A) | Photon Voice 2 / Vivox / ODIN | UGS + Firebase Crashlytics (or Nakama) | Richest options, best mobile tooling, and Claude Code familiarity with C#. |
| **Unreal 5** | Fusion Unreal (shared authority, UE 5.4+), **or** listen server via EOS P2P (no migration), **or** dedicated servers on GameLift or Edgegap | EOS Voice (free; 3D support unverified) / Vivox / ODIN | EOS (accounts, lobbies, storage) + Firebase or Nakama | Iris is experimental. Mobile Unreal is heavier for a solo developer. |
| **Godot 4** | Fusion Godot (Godot 4.6), **or** ENet + netfox + self-hosted noray | ODIN (Godot support not verified) / Photon Voice (Godot availability not verified) | Nakama (official Godot client, FACT) + Firebase | Fewest turnkey voice and backend options. Evidence is insufficient for proximity voice with occlusion on Godot mobile. |

---

## 15. Risks register

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| Vendor discontinues a product (precedent: Multiplay, Hathora, Rivet pivot; FACT) | Medium | High | Keep netcode behind an interface; avoid exotic vendors; keep the BaaS portable (Nakama is open source) |
| Join failures from region or version mismatch | High if ignored | **Critical** | Region-encoded codes, version gating, explicit error UI (§8) |
| Master/host on a phone gets a call or is backgrounded | High | High | Fusion 2.1 reassign request; AI takeover; 120 s slot hold (§9) |
| Physics desync (R.E.P.O. lesson; FACT) | Medium | Medium | Kinematic props, state-machine doors |
| Voice cost at scale | Medium | Medium | 16 kHz / lower bitrate; switch to Vivox; negotiate Enterprise |
| Public-lobby griefing and cheats (Among Us 2020; FACT) | Medium | Medium | Master validation, backend reward caps, vote-kick; dedicated servers later |
| NGO 3.x churn (FACT) | Medium (Alt A only) | Medium | Pin versions |
| Monster AI CPU on low-end phones | Medium | Medium | Low tick AI (10 Hz), simple perception; elect the strongest device as master (custom) |
| Apple 4.8 rejection | Low | Medium | Offer Sign in with Apple whenever any social login exists |

---

## 16. Open questions / evidence gaps
1. Real 4G/5G packet loss, jitter and handoff statistics for 2025–2026 in target markets. Evidence insufficient.
2. EOS Voice: positional/3D support and per-speaker DSP. Evidence insufficient.
3. Whether Vivox exposes per-participant audio for custom occlusion or energy on the receiving side. Evidence insufficient.
4. Whether Photon Voice and Fusion CCU are billed as separate apps. Pricing implies separate products; not explicitly confirmed.
5. Distributed Authority behaviour when the session owner drops mid-simulation (latency of promotion, state loss). Needs a prototype.
6. Current PlayFab, GameLift Anywhere and FlexMatch pricing. Not fetched.
7. Rocket Science's Multiplay terms for new customers. Not stated on the fetched page.
8. Netcode used by Phasmophobia, Identity V and PUBG Mobile. Not verified.

**Recommended prototype spike (INFERENCE):** spend 1–2 weeks on a 5-phone test of Fusion Shared. Kill the master mid-chase, background a client for 60 s, switch Wi-Fi to LTE, and join by code across regions. Measure recovery time and state loss. Repeat with NGO + Distributed Authority. Decide on data.

---

## 17. Sources (all fetched 2026-10-06 unless noted)

**Photon**
- Fusion pricing: https://www.photonengine.com/fusion/pricing
- Fusion product page: https://www.photonengine.com/fusion
- Voice pricing: https://www.photonengine.com/voice/pricing
- PUN status: https://www.photonengine.com/pun
- PUN 2 Asset Store: https://assetstore.unity.com/packages/tools/network/pun-2-free-119922
- Fusion 2 intro: https://doc.photonengine.com/fusion/current/fusion-intro
- Network topologies: https://doc.photonengine.com/fusion/v2/manual/network-topologies
- Shared Mode master client: https://doc.photonengine.com/fusion/v2/manual/shared-mode-master-client
- Host migration: https://doc.photonengine.com/fusion/current/manual/host-migration
- Lost connection / quick reconnect: https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/lost-connection-handling
- Disconnect/reconnect sample: https://doc.photonengine.com/fusion/v2/technical-samples/fusion-disconnect-reconnect
- Matchmaking: https://doc.photonengine.com/fusion/v2/manual/connection-and-matchmaking/matchmaking
- Fusion voice chat: https://doc.photonengine.com/fusion/v2/concepts-and-patterns/voice-chat
- Photon Voice Recorder: https://doc.photonengine.com/voice/current/getting-started/recorder
- Fusion Godot: https://doc.photonengine.com/fusion-godot/v3-shared-authority/fusion-intro
- Fusion Unreal: https://doc.photonengine.com/fusion-unreal/v3/fusion-intro
- R.E.P.O. case study: https://blog.photonengine.com/r-e-p-o-multiplayer-success-powered-by-photon/

**Unity**
- UGS pricing: https://unity.com/products/gaming-services/pricing
- Vivox product page: https://unity.com/products/vivox-voice-chat
- Vivox positional channels: https://docs.unity.com/ugs/en-us/manual/vivox-unity/manual/Unity/developer-guide/channels/positional-channels
- Vivox Unity SDK: https://docs.unity.com/ugs/en-us/manual/vivox-unity/manual/Unity/Unity
- NGO Distributed Authority: https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.1/manual/terms-concepts/distributed-authority.html
- NGO changelog: https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.1/changelog/CHANGELOG.html
- Session host migration: https://docs.unity.com/en-us/mps-sdk/session-host-migration
- Sessions overview: https://docs.unity.com/en-us/mps-sdk/sessions-overview
- Session states: https://docs.unity.com/en-us/mps-sdk/session-states
- Relay limitations: https://docs.unity.com/en-us/mps-sdk/relay-limitations
- Connect players through a relay: https://docs.unity.com/en-us/mps-sdk/connect-players
- Game server hosting support: https://docs.unity.com/en-us/mps-sdk/game-server-hosting-support
- Matchmaker overview: https://docs.unity.com/ugs/en-us/manual/matchmaker/manual/matchmaker-overview
- Multiplay docs redirect (now points to Rocket Science): https://docs.unity.com/ugs/en-us/manual/game-server-hosting/manual/welcome-to-multiplay → https://www.rocketscience.gg/multiplay/
- Rocket Science: https://www.rocketscience.gg/

**Hosting**
- GameFabric, Unity Multiplay shutdown: https://gamefabric.com/blog/unity-multiplay-is-shutting-down-heres-your-clear-path-forward
- GameFabric, Hathora transition: https://gamefabric.com/blog/nitrado-and-hathora-collaborate-on-customer-transition-to-gamefabric
- GameFabric home: https://gamefabric.com/
- GameFabric blog index: https://gamefabric.com/blog
- Hathora redirect: https://hathora.dev
- Edgegap pricing: https://edgegap.com/pricing
- Amazon GameLift Servers pricing: https://aws.amazon.com/gamelift/servers/pricing/
- Agones: https://agones.dev/site/
- Rivet pricing: https://rivet.dev/pricing
- AccelByte AMS pricing: https://accelbyte.io/ams-pricing

**Other netcode**
- Mirror: https://github.com/MirrorNetworking/Mirror
- FishNet: https://github.com/FirstGearGames/FishNet
- netfox: https://github.com/foxssake/netfox
- noray: https://github.com/foxssake/noray
- Godot high-level multiplayer: https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html
- Unreal Iris: https://dev.epicgames.com/documentation/en-us/unreal-engine/iris-replication-system-in-unreal-engine
- Hazel: https://github.com/willardf/Hazel-Networking

**Voice**
- ODIN pricing: https://odin.4players.io/pricing/
- Agora pricing: https://www.agora.io/en/pricing/
- Tencent GME: https://www.tencentcloud.com/products/gme

**Backend**
- EOS services: https://onlineservices.epicgames.com/en-US/services
- Firebase pricing: https://firebase.google.com/pricing
- Supabase pricing: https://supabase.com/pricing
- Heroic Labs pricing: https://heroiclabs.com/pricing/
- Nakama: https://github.com/heroiclabs/nakama
- brainCloud pricing: https://getbraincloud.com/pricing
- LootLocker pricing: https://lootlocker.com/pricing
- Beamable pricing: https://beamable.com/pricing
- PlayFab pricing (403, not read): https://playfab.com/pricing/

**Platform and research**
- App Store Review Guidelines 4.8: https://developer.apple.com/app-store/review/guidelines/
- Apple TN2277: https://developer.apple.com/library/archive/technotes/tn2277/_index.html
- Claypool & Claypool 2006: https://web.cs.wpi.edu/~claypool/papers/precision-deadline/final.pdf

**Comparable games**
- Phasmophobia, Vivox switch: https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/5963414363408853544
- Phasmophobia, Vivox hotfix: https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/5963414363409838226
- Phasmophobia, 2026 roadmap: https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1823191198607342
- Escape the Backrooms, EOS matchmaking: https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1832700592791551
- Escape the Backrooms, console launch patch: https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1833968530887848
- Wikipedia: https://en.wikipedia.org/wiki/Among_Us · https://en.wikipedia.org/wiki/PUBG_Mobile · https://en.wikipedia.org/wiki/Identity_V · https://en.wikipedia.org/wiki/Unity_Technologies
- Content Warning: https://thunderstore.io/c/content-warning/p/cantaloops/Unserious/v/1.0.4/required
- Lethal Company: https://thunderstore.io/c/lethal-company/p/DrFeederino/LC_API_V50/v/3.4.13/

**Internal (earlier stages)**
- `research/raw/stage1_mobile.md`: The Ghost and other mobile competitor review evidence
- `research/raw/stage1_coop_pc.md`: PC co-op horror stacks
