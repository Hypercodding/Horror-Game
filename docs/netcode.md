# Netcode: how Hollow Laws plays online

Research: `research/12_MULTIPLAYER_ARCHITECTURE.md` (§4 has the mandatory rules). Plan: `research/27_DAILY_PLAN.md`
Days 31–37. Manual test script: `docs/net-tests.md`.

## 1. The model in one paragraph
Photon Fusion 2.1 **Shared Mode**: one cloud room per match and one phone, the **master client**, that runs the
one authoritative `Match` (the monster, objectives, inventories). Every other phone sends its **inputs** and
**commands** to the master and keeps a **replica** of the match that only the master writes: a full snapshot
(**keyframe**) once a second, a small **digest** every tick and the tick's **events**. Replicas are never stepped:
**there is no lockstep** (CLAUDE.md rule 3). Each phone moves its own Warden at once (**prediction**) and takes a
**correction** when the master disagrees. When the master leaves or stalls, the next phone **restores** its latest
keyframe, **overlays** the latest digest and carries on: the room never dies and nothing visibly resets.

## 2. Where the code is
| Path | What |
|---|---|
| `sim/HollowLaws.Sim/State/MatchSnapshot.cs` (+ `*.State.cs`, `Match.Snapshot.cs`) | Versioned binary snapshot of the whole match; restore into a fresh or running match. Bit-exact run-on within one runtime. |
| `sim/HollowLaws.Sim/State/TickDigest.cs` | Per-tick digest (poses in cm, life, doors/counters as bitsets, clues, marks, components, binding). Replica mode and overlay mode (new master). |
| `sim/HollowLaws.Sim/Match.Commands.cs`, `Model/MatchCommand.cs` | Player actions as data; Background / Return / ClaimSlot (rule 6). |
| `unity/Assets/Game/Net/` (asmdef `HollowLaws.Net`, **no engine references**) | `INetSession`, `NetMatchDriver`, messages, room codes, versions, failures, quick play, prediction, voice levels, loopback cloud, Fusion stub. |
| `unity/Assets/Game/Online/NetService.cs` | DontDestroyOnLoad owner of the session and driver; picks loopback (dev `-loopback`) or Fusion; app pause/resume; telemetry. |
| `unity/Assets/Game/Office/FriendsPanel.cs` | The FRIENDS screens (create / join / quick match / lobby). |
| `unity/Assets/Game/Sim/SimRunner.cs` | Network mode: views read the driver's match; `Command(MatchCommand)` goes to the master. |
| `sim/HollowLaws.Net.Tests/` | xUnit: compiles `unity/Assets/Game/Net/**` with C# 9 and runs 3–5 phone matches headless. |
| `unity/Assets/Tests/EditMode/NetLoopbackTests.cs`, `PlayMode/FriendsFlowTests.cs` | The same scenarios under Unity's runtime; the Friends flow end to end. |

## 3. Roles, step by step
**Master** (`NetMatchDriver.Master.cs`), every frame: apply each seat's newest input (voice level: master-measured if
available, else the client's quantised report) and the queued commands in arrival order, `Match.Step()` at 20 Hz
(at most 4 steps a frame), then send: the tick's events (reliable), the digest (unreliable, every tick), and every
20 ticks a keyframe (reliable). Seats: `p1..pN` in lobby join order, AI up to a team of four (`TeamSize`).

**Other phones** (`NetMatchDriver.Client.cs`): send the last three inputs each tick (one lost packet loses nothing),
commands with a sequence number (resent until the digest acknowledges them), apply keyframes (`MatchSnapshot.Restore`
in place: the same `Player` objects, so views keep their references) and digests (`TickDigest.Apply`), append events
(each tick once: a new master replaying a tick is ignored). Prediction: `Reconciler` remembers the position sent with
each input; the digest's acknowledgement gives the authoritative position, and an error over 0.3 m becomes a
correction (`LocalPlayerFeed` moves the character). The entity is never predicted; `PoseBuffer` gives a smooth pose
~100 ms behind for views that want it.

**Authority checks.** The player id of a command comes from the sender's seat, never from the wire. Clients may only
send Inspect, Hide, Unhide, UseCounter, MarkLaw; Background/Return/ClaimSlot are the master's. Movement is clamped by
the sim (`MaxHumanSpeed`). Messages from an older master epoch are dropped.

## 4. Messages and sizes (five players, measured in the tests)
| Message | Direction | Channel | Rate | Size |
|---|---|---|---|---|
| Hello (token, name) | phone → master | reliable | on join / to reclaim a seat | ~45 B |
| Lobby (peers, ready, quick-play countdown) | master → all | reliable | on change | ~10 B + ~45 B/peer |
| Ready | phone → master | reliable | on tap | 2 B |
| Start (options, seats) | master → all | reliable | once | ~250 B |
| Refused (no seat) | master → phone | reliable | rare | 1 B |
| Input (last 3: seq, pos, facing, gait, voice 0–15) | phone → master | unreliable | 20 Hz | ~55 B |
| Command (seq, kind, args) | phone → master | reliable | on action | 10–40 B |
| Digest (epoch, acks, TickDigest) | master → all | unreliable | 20 Hz | 150–200 B |
| Events (tick, kind/actor/detail) | master → all | reliable | ticks with events | 20–150 B |
| Keyframe (epoch, seats, MatchSnapshot) | master → all / a joiner | reliable | 1 Hz + join + handover | 1.2–1.6 KB |
| Away | phone → master | reliable | app paused | 1 B |

Budget: master upload ≈ 5 KB/s per other phone (≈ 20 KB/s with five), each phone ≈ 1 KB/s up. Halve the digest
rate with `DigestEveryTicks = 2` if needed (the monster's brain decides at ~10 Hz anyway). Voice (Photon Voice) is
most of the traffic. Snapshot and digest writing allocate nothing once warm; restoring into a warm match allocates
only the options header (ids are interned by `StringPool`).

## 5. Master migration, reconnect, late join, quick play
- **Master leaves properly:** the cloud picks a new master at once; it restores + overlays; recovery ≈ one round trip.
- **Master killed or frozen (phone call):** the others stop getting digests. After `StallSeconds` = 2 s the next phone
  in line (lowest peer id; others wait 0.75 s more each) sends the master reassign request (Fusion 2.1). The new master:
  restores its newest keyframe (≤ 1 s old), **overlays** the newest digest (clues, marks, items, doors, counters as last
  published, timers started for counters that appeared since; the entity keeps a chase/stalk she was seen in and an
  attack restarts as a chase, so wind-ups are never shortened), hands the old master's Warden to the AI, sends a
  keyframe and goes on. Measured in the loopback tests: **2.28 s** (60 ms links) and **2.65 s** (150 ms, 5 % loss),
  under the 3 s target, zero mismatches afterwards. Lost on handover: up to one second of AI-internal memory (her
  suspicion, the bots' plans), never progress.
- **Background (rule 6):** the phone sends Away (best effort) and the master calls `Match.Background`: the teammate AI
  drives the Warden and the seat is held 120 s (2400 ticks). On return the app **always tears down and rejoins** with
  the stored room and its install token; the master matches the token and calls `Match.Return` (inventory intact).
  After 120 s the seat is freed (the AI keeps it); a returning player then claims it like a late joiner.
- **Late join:** an unknown token takes an AI seat (`Match.ClaimSlot`), or a new seat up to five; else `Refused` (Full).
- **Quick play:** best region by ping; join the fullest open quick-play room of the same build, else create one; the
  creator starts after 5 s with AI filling to four; late humans take AI seats.

## 6. Rooms, versions, failures
- **Codes:** `EU-K7Q9F`: region prefix + 4 random symbols + 1 check symbol from a 31-symbol alphabet without
  I L O U Z. The weighted mod-31 check catches every single wrong symbol and every swap of neighbours. Parsing accepts
  any case, spaces, dashes, invite links (`https://hollowlaws.game/j/EU-K7Q9F`) and reads O→0, I/L→1, Z→2, U→V.
- **Versions:** Photon `AppVersion = NetVersion.PhotonAppVersion` (wire protocol + snapshot format) separates
  incompatible builds completely; the exact `BuildKey` (`Application.version` + protocol) is a session property "v":
  quick play only matches the same key, and a code join to another build's room reports **WrongVersion**.
- **JoinFailure:** InvalidCode, NotFound, Full, Closed, WrongVersion, WrongRegion, Network, OnlineUnavailable, Left —
  each with a player-facing title and message (`JoinFailureText`) and "create a room instead" where it helps.

## 7. What the Fusion adapter must implement (`FusionNetSession`, the only piece left)
| INetSession | Fusion 2.1 Shared Mode |
|---|---|
| CreateRoom(region, quickPlay) | `NetworkRunner.StartGame(GameMode.Shared, SessionName = RoomCode.Generate(...).Key, PlayerCount = 5, IsVisible = quickPlay, IsOpen = true, SessionProperties = {"v": BuildKey, "qp": quickPlay})` with `PhotonAppSettings.FixedRegion = region`, `AppVersion = NetVersion.PhotonAppVersion`. Collision (players already there): leave, new code. |
| JoinRoom(code) | Same with `FixedRegion = code.PhotonRegion`, `SessionName = code.Key`, `EnableClientSessionCreation = false`. Then compare property "v" → WrongVersion. |
| QuickPlay | Best region from the name server pings; `StartGame` with session property filter {"v", "qp": true}, `MatchmakingMode.FillRoom`; `Created` = we made it. |
| JoinCompleted / LastFailure | `StartGameResult.Ok`, else `ShutdownReason`: GameNotFound→NotFound, GameIsFull→Full, GameClosed→Closed, InvalidRegion→WrongRegion, timeouts / refused→Network, else Network. Optional: on NotFound probe other regions for the key → WrongRegion(detail = region). |
| Peers, PeerJoined/Left, LocalPeerId | `Runner.ActivePlayers`, `OnPlayerJoined/OnPlayerLeft`, `PlayerRef.PlayerId`, `Runner.LocalPlayer`. |
| IsMaster, MasterPeerId, MasterChanged | `Runner.IsSharedModeMasterClient`; the master client's PlayerRef; raise on change (poll in `Poll()` or the 2.1 master-change callback). |
| RequestMasterTakeover | Fusion 2.1 master reassign request (`Runner.SetMasterClient` for a voluntary hand-over). |
| Send(target, Reliable) | `Runner.SendReliableDataToPlayer(player, key, bytes)` per target (keyframes, events, commands, lobby). |
| Send(target, Unreliable) | Unreliable RPC with a byte[] on one session-wide NetworkObject (inputs, digests). `NetTarget.Master` → the master PlayerRef. |
| MessageReceived | `OnReliableDataReceived` and the RPC body, as `ArraySegment<byte>`. |
| Poll | Buffer Fusion's callbacks and raise ours here (one order for the driver). |
| RttMs | `Runner.GetPlayerRtt(Runner.LocalPlayer)` in ms. |
| Leave / SetRoomOpen | `Runner.Shutdown()` / `SessionInfo.IsOpen`. |
Then set `FusionNetSession.SdkPresent = true` and run `docs/net-tests.md`. No NetworkTransform or physics sync for
the entity or doors: the digest is the only source. App IDs come from `config/photon.secret.json` (git-ignored) via an
editor script; never commit them.

**Voice (Photon Voice 2, Day 35):** implement `IVoiceLevelSource` on the master (RMS of each received frame for that
player → `VoiceLevels.LevelOf`, smoothed; nothing kept) and `IMicLevel` on each phone (the Recorder's level, and a
keyword flag from on-device spotting if we add it). Set `NetMatchDriver.VoiceMeter`. If voice fails, both report
nothing and the game runs on with level 0 (rule 10). Only a 0–15 level or the keyword flag ever reaches the sim.

## 8. Known limits (honest list)
- The loopback cloud models latency, jitter, loss, silent kills and the 10 s disconnect timeout; it does not model
  bandwidth limits, NAT, Wi-Fi↔LTE switches or Photon's own retransmit timing. Real phones decide (`docs/net-tests.md`).
- The 2 s stall threshold dominates recovery after a kill (2.3–2.7 s measured): little margin under 3 s on bad links.
- Seat tokens are shared with every phone in the room (lobby and keyframes). A live seat cannot be taken by another
  connection, but a cheater could claim a *dropped* friend's seat with their token. Fine with friends; before public
  lobbies send only a hash and check UGS account ids with Cloud Code.
- Stall detection looks only at this phone's own silence: a phone in a 2 s tunnel can ask to take over and resume from
  its ~2 s old keyframe + digest (the room jumps back ~2 s; the healthy old master steps down and gets its Warden back
  by re-sending Hello). Real Fusion may refuse the reassign while the master is healthy; check on phones (C4, E).
- Commands: a new master adopts the acknowledgements in the digest it overlays, so a command is neither lost nor
  applied twice in the usual case; one acknowledged only in a digest the new master never received can still be lost.
- Events of the first tick after a handover may be dropped on phones that already showed that tick from the old
  master (the state is right; a death or found clue may appear without its event sound).
- No wall check on human movement (only the speed clamp): a modified client could walk through master-owned doors.
- The client's local Warden is not yet blended on corrections (it jumps), and remote Wardens/the entity use the
  existing tick interpolation (`SimRunner.Alpha` over digests); `PoseBuffer` is ready for a smoother delay buffer.
- Invite links and the native share sheet are Day 34 (SHARE copies the link today).
