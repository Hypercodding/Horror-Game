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
| `sim/HollowLaws.Sim/Match.Commands.cs`, `Model/MatchCommand.cs` | Player actions as data; the seat rules: Background (away), Return, Leave, ClaimSlot (§5b). |
| `unity/Assets/Game/Net/` (asmdef `HollowLaws.Net`, **no engine references**) | `INetSession`, `NetMatchDriver`, messages, room codes, versions, failures, quick play, prediction, voice levels, loopback cloud. |
| `unity/Assets/Game/NetFusion/` (asmdef `HollowLaws.Net.Fusion`, woven by Fusion, `allowUnsafeCode`) | `FusionNetSession` (Photon Fusion 2.1 Shared Mode), `FusionRelay` (static RPCs), `FusionVoice` (Photon Voice 2), `PhotonSecrets`, `PhotonOnline` (the only door the game uses; no Photon type leaks into Game). |
| `unity/Assets/Photon/` | Photon Fusion 2.1.3 + Voice 2.64 (Realtime 5.1.20, one copy). Licences in `tools/vendored.yaml`. |
| `unity/Assets/Game/Online/NetService.cs` | DontDestroyOnLoad owner of the session and driver; picks loopback (dev `-loopback`) or Fusion; app pause/resume; telemetry. |
| `unity/Assets/Game/Office/FriendsPanel.cs` | The FRIENDS screens (create / join / quick match / lobby). |
| `unity/Assets/Game/Sim/SimRunner.cs` | Network mode: views read the driver's match; `Command(MatchCommand)` goes to the master. |
| `sim/HollowLaws.Net.Tests/` | xUnit: compiles `unity/Assets/Game/Net/**` with C# 9 and runs 3–5 phone matches headless. |
| `unity/Assets/Tests/EditMode/NetLoopbackTests.cs`, `PlayMode/FriendsFlowTests.cs` | The same scenarios under Unity's runtime; the Friends flow end to end. |
| `unity/Assets/Tests/PlayMode/PhotonOnlineTests.cs` | **Real Photon** (opt-in `HL_ONLINE_TESTS=1`): two Fusion runners in one process (multi-peer mode). |

## 3. Roles, step by step
**Master** (`NetMatchDriver.Master.cs`), every frame: apply each seat's newest input (voice level: master-measured if
available, else the client's quantised report) and the queued commands in arrival order, `Match.Step()` at 20 Hz
(at most 4 steps a frame), then send: the tick's events (reliable), the digest (unreliable, every tick), and every
20 ticks a keyframe (reliable). Seats: `p1..pN` in lobby join order; AI up to a team of four (`TeamSize`) only if the
room fills with AI (§5b). Four seconds after a case ends the master takes the room back to its lobby (§5b).

**Other phones** (`NetMatchDriver.Client.cs`): send the last three inputs each tick (one lost packet loses nothing),
commands with a sequence number (resent every second until a digest acknowledges them, and kept until a keyframe holds
them, so a new master gets them again and dedupes), apply keyframes (`MatchSnapshot.Restore`
in place: the same `Player` objects, so views keep their references) and digests (`TickDigest.Apply`), append events
(each tick once per master epoch; a new master continues after the last tick it showed). Prediction: `Reconciler` remembers the position sent with
each input; the digest's acknowledgement gives the authoritative position, and an error over 0.3 m becomes a
correction (`LocalPlayerFeed` blends small ones in over ~0.15 s, snaps big ones). The entity is never predicted:
`MatronView` and `TeammateView` draw the entity and the other Wardens from `PoseBuffer`s, ~100 ms behind the newest
digest, interpolated (measured: never more than 0.07 m between frames at 120 ms + 30 ms jitter + 5 % loss).

**Authority checks.** The player id of a command comes from the sender's seat, never from the wire. Clients may only
send Inspect, Hide, Unhide, UseCounter, MarkLaw; Background/Return/ClaimSlot/Leave are the master's (a client asks to
leave with a Bye, which only ever removes its own seat). Movement is clamped by
the sim (`MaxHumanSpeed`). Messages from an older master epoch are dropped.

## 4. Messages and sizes (five players, measured in the tests)
| Message | Direction | Channel | Rate | Size |
|---|---|---|---|---|
| Hello (token, name, look) | phone → master | reliable | on join / to reclaim a seat | ~47 B |
| (seats everywhere else carry `SeatKey` = SHA-256 of the token, never the token; one seat per connection) | | | | |
| Lobby (quick-play countdown, AI fill flag; peers: name, look, ready, ping) | master → all | reliable | on change; ping-only changes at most every 2 s; when a case ends | ~11 B + ~48 B/peer |
| Profile (name, look, ping) | phone → master | reliable | lobby: on a change, ping every 3 s if it moved | ~20 B |
| Ready | phone → master | reliable | on tap | 2 B |
| Start (options, seats) | master → all | reliable | once | ~250 B |
| Refused (no seat; reason Full or LeftThisCase) | master → phone | reliable | rare | 2 B |
| Input (last 3: seq, pos, facing, gait, voice 0–15) | phone → master | unreliable | 20 Hz | ~55 B |
| Command (seq, kind, args) | phone → master | reliable | on action | 10–40 B |
| Digest (epoch, acks, TickDigest) | master → all | unreliable | 20 Hz | 150–200 B |
| Events (tick, kind/actor/detail) | master → all | reliable | ticks with events | 20–150 B |
| Keyframe (epoch, seats, MatchSnapshot) | master → all / a joiner | reliable data stream | 1 Hz + join + handover | 0.8–1.6 KB |
| Away | phone → master | reliable | app paused | 1 B |
| Bye | phone → master | reliable | leaving the case on purpose | 1 B |

Budget: master upload ≈ 5 KB/s per other phone (≈ 20 KB/s with five), each phone ≈ 1 KB/s up. Halve the digest
rate with `DigestEveryTicks = 2` if needed (the monster's brain decides at ~10 Hz anyway). Voice (Photon Voice) is
most of the traffic. Snapshot and digest writing allocate nothing once warm; restoring into a warm match allocates
only the options header (ids are interned by `StringPool`).

## 4b. Names and looks (protocol 2)
Each phone's **display name** (2–16 letters/digits/space/- ' _, a small word guard; `PlayerNames`) and **look**
(`WardenLook`: one of the three Warden bodies + a uniform tint, two bytes) come from the Warden Room
(`PlayerProfile`, PlayerPrefs `hl.profile.v1`). They travel in Hello, Lobby, Profile and every seat (`NetSlot.Look`,
so Start and keyframes carry them). **Every reader sanitises** names (whitelist, collapse, cut, guard; a refused name
becomes "Warden" + 4 symbols of the seat key, or "Warden N" in seats) and clamps looks: a modified client *or master*
cannot inject markup or control characters. A clean name is returned as the same instance and the guard is
allocation-free, so keyframes still apply without garbage. `SlotsVersion` changes only when a seat's identity changes;
`TeamIdentity` (Game) caches by it. AI fill-ins take the bodies nobody chose and a fitting night-shift name
(`TeamLooks`), fixed for the match. The master is authoritative for the seat list as before.

## 5. Master migration, reconnect, late join, quick play
- **Master leaves properly:** the cloud picks a new master at once; it restores + overlays. Real Photon: **0.04–0.06 s**.
- **Master's app goes to the background (a phone call):** it sends a last digest and keyframe and hands the role over
  itself (`HandOverMaster` = `Runner.SetMasterClient`). Real Photon: **0.05 s**.
- **Master killed:** the others stop getting digests. Fusion 2.1 grants a reassign request only once the master's
  connection has been idle 2 s (so a phone whose own link dropped cannot steal it; the loopback cloud enforces the same
  rule). Each phone asks so its request lands as that passes (2 s minus half its RTT) and retries every 0.25 s. The new master:
  restores its newest keyframe (≤ 1 s old), **overlays** the newest digest (clues, marks, items, doors, counters as last
  published, timers started for counters that appeared since; the entity keeps a chase/stalk she was seen in and an
  attack restarts as a chase, so wind-ups are never shortened), marks the old master's Warden away (out of play), sends a
  keyframe and goes on. Loopback: **2.23 s** (60 ms links) and **2.50 s** (150 ms, 5 % loss), zero mismatches after.
  Lost on handover: up to one second of AI-internal memory (her suspicion, the bots' plans), never progress.
  **Not verified on real Photon:** a killed process needs two devices (net-tests C). What was measured in one process: a
  host that *hangs* with its transport still connected is replaced only when Photon drops it, **~10 s**.
- **Background / lost connection:** a pause sends nothing (a permission dialog or the notification shade pauses the
  app too; lead QA 2026-10-16). The master marks a seat away after **3 s without input** (`SilentAwaySeconds`) and puts it
  back in play at its next input; a phone back within 3 s keeps its connection (no rejoin); a dropped link (no Bye) is
  "disconnected". The master calls `Match.Background(id, "away" | "disconnected")`: the Warden is **out of play** (§5b) and the seat is held 120 s
  (2400 ticks). On return the app **always tears down and rejoins** with the stored room and its install token; the
  master matches the token and calls `Match.Return` (back where it left, empty-handed). After 120 s the person has left.
- **Late join:** an unknown token takes an AI seat (`Match.ClaimSlot`), or a new seat up to five; else `Refused` (Full).
  A token whose Warden has left this case is refused (`LeftThisCase`).
- **Quick play:** best region by ping; join the fullest open quick-play room of the same build, else create one; the
  creator starts after 5 s with AI filling to four (quick-play rooms always fill with AI); late humans take AI seats.

## 5b. Seats: away, left, AI fill (owner decision 2026-10-15, research/24 D-21)
"Never an AI take place of disconnected or left player; a left player must be marked inactive honestly; AI teammates
only if the friends match is marked with AI teammates." This supersedes research/12 rule 6 (AI takeover).
| Situation | Sim (`Match.Commands.cs`) | Everyone sees |
|---|---|---|
| App to the background (Away) or connection lost (peer gone, no Bye) | `Background(id, reason)`: `Player.Away`; out of play (`Active`/`Present` false): no input, no AI, frozen; the Matron forgets and ignores them; items drop where they stood; not a channeler or reviver; the match waits for them before declaring a wipe | Warden hidden; toast "SAM lost connection…" / "SAM is away…"; CREW tab: LOST CONNECTION / AWAY |
| Back within 120 s (rejoin with the same token) | `Return`: in play where they left (or at the entry if that spot is not open floor), empty-handed, 5 s grace | toast "SAM is back"; CREW: OK |
| LEAVE (pause menu "Leave the case", end screen LEAVE ROOM, quitting) | guest sends **Bye** → `Leave(id, "left")`; a leaving master applies it itself, publishes, hands the room over, then closes (0.5 s later so the message gets out) | toast "SAM left the shift"; CREW: LEFT |
| Away past the hold | `Leave(id, "hold_expired")` | toast "SAM didn't come back. They left the shift."; CREW: LEFT |
| Left = `LifeState.Left` | gone for good: never replaced, never revived, cannot rejoin this case | |
| AI fill (lobby switch, host only, **off by default** for friends rooms; quick play always on) | AI only in the empty seats at the start (`AiSeatsAtStart`); never added later | lobby: "AI WARDENS: ON/OFF" (guests read-only) and "Friends only: 2 Wardens…" or "2 AI Wardens fill the empty seats"; empty seat cards OPEN vs the AI Warden; CREW tab marks AI; name tags "MARA · AI" |
A killed app is a lost connection (held, then left): only a deliberate leave sends Bye. `OnApplicationQuit` sends one
best-effort. After a case the master returns the room to its lobby (`BackToLobby`, 4 s after the end; open again,
the host ready, guests tap READY); the next Start is a new epoch. End screens online: BACK TO LOBBY / LEAVE ROOM.

**Balance without AI.** The director has no player-count scaling; the Matron stays honest (she hunts who is there; the
director never gets positions). Bots-only reference sweeps (`tools/run_match --sweep --seeds 30 --bots N`, every Law
set; bots are a weaker instrument than people): see the table in reports/balance_team_size.md.

## 5c. Tomorrow's Files (protocol 4)
The host picks the room's mode in the lobby (`RoomMode`: Hollow Laws, or a case of Tomorrow's Files at Tomorrow or
Today; carried at the end of `Lobby`). START in story mode runs a `StoryMatch` on the master from the host's case save.
It uses snapshot replication, not lockstep:
- `StoryStart`: epoch, mode, seats and a StorySnapshot.
- `StoryFrame`: a snapshot about 1 KB, 4 times a second.
- `StoryEvents`: every tick with events.
- `StoryInput` / `StoryCommand`: from each phone (seq, resent until acked).
- `StoryEnd`: the host's case save; guests keep a copy.

A new master carries on from its newest frame. Details, limits and tests: `docs/tomorrow/shell.md`.

## 6. Rooms, versions, failures
- **Codes:** `EU-K7Q9F`: region prefix + 4 random symbols + 1 check symbol from a 31-symbol alphabet without
  I L O U Z. The weighted mod-31 check catches every single wrong symbol and every swap of neighbours. Parsing accepts
  any case, spaces, dashes, invite links (`https://hollowlaws.game/j/EU-K7Q9F`) and reads O→0, I/L→1, Z→2, U→V.
- **Versions:** Photon `AppVersion = NetVersion.PhotonAppVersion` (wire protocol + snapshot format) separates
  incompatible builds completely; the exact `BuildKey` (`Application.version` + protocol) is a session property "v":
  quick play only matches the same key, and a code join to another build's room reports **WrongVersion**.
- **JoinFailure:** InvalidCode, NotFound, Full, Closed, WrongVersion, WrongRegion, Network, OnlineUnavailable, Left —
  each with a player-facing title and message (`JoinFailureText`) and "create a room instead" where it helps.

## 7. The Fusion adapter (`FusionNetSession`, done 2026-10-15)
| INetSession | Fusion 2.1 Shared Mode (as implemented) |
|---|---|
| CreateRoom(region, quickPlay) | `NetworkRunner.StartGame(GameMode.Shared, SessionName = RoomCode.Generate(...).Key, PlayerCount = 5, IsVisible = quickPlay, IsOpen = true, SessionProperties = {"v": BuildKey, "qp": 0/1})`, a copy of `PhotonAppSettings` with the App IDs, `FixedRegion` = region or empty (Photon's best; the code prefix comes from `SessionInfo.Region`), `AppVersion = NetVersion.PhotonAppVersion`; a `NetworkProjectConfig` copy with `AllowMasterClientReassignRequest`. Collision: leave, new code (3 tries). |
| JoinRoom(code) | Same with `FixedRegion = code.PhotonRegion`, `SessionName = code.Key`, `EnableClientSessionCreation = false`. Then compare property "v" → WrongVersion. |
| QuickPlay | Best region from the name server pings; `StartGame` with session property filter {"v", "qp": true}, `MatchmakingMode.FillRoom`; `Created` = we made it. |
| JoinCompleted / LastFailure | `StartGameResult.Ok`, else `ShutdownReason`: GameNotFound→NotFound, GameIsFull→Full, GameClosed→Closed, InvalidRegion→WrongRegion, timeouts / refused→Network, else Network. Optional: on NotFound probe other regions for the key → WrongRegion(detail = region). |
| Peers, PeerJoined/Left, LocalPeerId | Diffed from `Runner.ActivePlayers` every 10 polls (in practice the join callback did not always arrive in multi-peer tests), `PlayerRef.PlayerId`, `Runner.LocalPlayer`. |
| IsMaster, MasterPeerId, MasterChanged | `Runner.IsSharedModeMasterClient` / `GetMasterClient()`, read every poll; raised on change. |
| RequestMasterTakeover / HandOverMaster | `Runner.RequestMasterClientReassign()` / `Runner.SetMasterClient(other)`. |
| Send(target, Reliable) | Static reliable RPC `FusionRelay.RpcReliable(runner, [RpcTarget] player, byte[])`, order kept; big messages (keyframes) are split into ≤ 400 B chunks and reassembled per sender. The sender is always the server-stamped `RpcInfo.Source`. Reliable data streams are **not** used: their receive callback cannot tell the sender, so a peer could pose as the master. |
| Send(target, Unreliable) | Static unreliable RPC `FusionRelay.RpcUnreliable` (inputs, digests). No NetworkObject or prefab. `NetTarget.Master` → `GetMasterClient()`. |
| MessageReceived | The RPC body (copied to pooled buffers), raised from `Poll`. |
| Poll | Buffer Fusion's callbacks and raise ours here (one order for the driver). |
| RttMs | `Runner.GetPlayerRtt(Runner.LocalPlayer)` in ms. |
| Leave / SetRoomOpen | `Runner.Shutdown()` / `SessionInfo.IsOpen`. |
No NetworkTransform or physics sync for the entity or doors: the digest is the only source.

**Weaving.** The adapter assembly is woven via `versionDefines` → `FUSION_FORCE_WEAVING` (no edit to
`NetworkProjectConfig`). The woven RPCs call Fusion internals; Mono allows that only from code compiled `/unsafe`
(`SkipVerification`), hence `allowUnsafeCode` on this assembly (Fusion's installer set it for the player too).

**Secrets.** App IDs never enter a tracked file: `scripts/sync_sim.sh` copies `config/photon.secret.json` into the
git-ignored `Resources/HollowLawsSecrets/photon.json` (only fusionAppId, voiceAppId, region); the adapter puts them into a *copy* of the settings at runtime.
The committed `PhotonAppSettings.asset` is blank; `tools/secrets_check` (and a pytest) fails on any leak.

**Voice (Photon Voice 2.64).** `FusionVoice` (a `FusionVoiceClient`) follows the runner into `<session>_voice`, sends
the microphone with the seat id as user data and plays each Warden through their own positional `AudioSource`. The
master measures the RMS of every decoded frame it receives (smoothed, kept as one number per seat; frames are not
copied) → `IVoiceLevelSource`; each phone's Recorder level → `IMicLevel` → its input (0–15). Quick-play rooms start
with voice off (strangers, rule 12). Game code sees only `IRoomVoice`. Voice compiles and wires up; it has **not** been
heard or measured on devices yet (tests run with voice off: no microphone in batch mode).

**Microphone consent (lead QA 2026-10-16).** Voice never asks for the microphone when a room starts. The first friends
lobby shows the game's own card (crew hears you; the Matron hears loud voices; nothing is recorded) with ALLOW / NOT
NOW; only ALLOW asks the OS (`VoiceConsent`, PlayerPrefs `hl.voice.consent.v1`). `FusionVoice` records only while the
player agreed, the OS allows it and the voice room is joined; a recorder that cannot open its input (no meter after
2.5 s) is stopped for the room with one log line. Declined / no mic: listen-only, "YOU · MIC OFF" in the crew list,
Settings "Voice chat (mic)" asks again. Online, How to play is shown in the lobby (first time and a button), never over
a running match. The app never lets the screen sleep (`Screen.sleepTimeout = NeverSleep`): an idle player (hiding,
reading, waiting) touches nothing for minutes, and a sleeping screen pauses the app (reproduced: emulator with a 60 s
screen timeout, idle guest away at t=54; with the screen awake, 0 away over 150 s). Device check (Mac host rig + emulator guest, reports/screens/qa/online2/): granted and revoked, no
dialog in the match, 0 microphone errors, the guest walks, never AWAY on the host.

**Launch flags (dev):** `-online create | join CODE | quick`, `-online-ready`, `-online-start N`, `-voice on|off` (see
`scripts/online_pair.sh` for two devices).

## 7b. SDKs and licences
| Component | Version | Licence |
|---|---|---|
| Photon Fusion, Realtime, PhotonClient, Voice, Chat | 2.1.3 / 5.1.20 / 2.64 | Photon SDK licence (Exit Games, proprietary) |
| NanoSockets (Fusion transport) | bundled | MIT |
| Opus codec, WebRTC audio processing (Voice) | bundled | BSD-3-Clause |
| websocket-sharp (WebGL only, not shipped) | bundled | MIT |
| Oswald, JetBrains Mono (editor / unused overlay) | bundled | OFL 1.1 |
No GPL/AGPL anywhere (licence files and native binaries scanned). `tools/licences` checks `tools/vendored.yaml`.

## 7c. The guest's own view (first two-device test, 2026-10-15)
The owner's guest phone saw "bugs moving like vertigo" and then a blank screen. What was found (the loopback tests had
only checked sim state, never the guest's rendered view):
1. **Two input writers.** `WardenController` and `LocalPlayerFeed` both submitted the local input every frame;
   WardenController's (floor = round(y / 4), which flips halfway up a stair) won. The phone's corrections compared
   against LocalPlayerFeed's floor (with hysteresis), so on a stair the master and the phone disagreed on the floor and
   the correction snapped the camera 4 m up into the ceiling: the blank screen. Now LocalPlayerFeed is the only writer.
2. **Spawn mismatch.** Every phone starts at the scene's player start (p1's spot); a guest's seat is 1.2–3 m away. The
   master walked p2 there at the speed clamp while the phone was corrected back toward the master's lagging position:
   corrections fighting the joystick from the first second. Now the guest is placed at its seat when the match begins.
3. **Corrections were too eager.** Any 0.3 m error at one acknowledgement moved the player, and more than 2 m (or any
   floor difference) teleported it. Now: an error must exceed 0.5 m and persist over 3 acknowledgements; the target
   must be walkable (inside a room on that floor, not in furniture); a floor change is never applied mid-stair; the view
   direction is never corrected.
4. **Speed clamp vs bunched packets.** The master applied the newest input per tick at one tick's travel, so packets
   that bunched and gapped (mobile networks) left the master behind and produced corrections. `PlayerInput.Ticks`
   now allows the travel of the ticks since the previous input (max 10).
Regression test: `PlayMode/OnlineGuestViewTests` loads Saltmarsh as an online guest (link 150 ms ± 50 ms, 5 % loss)
and samples the camera every frame for 45 s: no turn without look input, inside the map on the right floor, within
2.5 m of the master's view of the seat. Before the fix: 1019 bad frames (the guest 3 m from its seat); after: 0, and 0
corrections. `HL_GUEST_CODE=<code>` runs it as the guest of a real Photon room: with the emulator hosting
(`-online create`), 0 bad frames. On the emulator as guest of a Mac host (`PlayMode/OnlineHostRig`, opt-in
`HL_HOST_RIG=1`): recordings and frames in `reports/screens/online/` (guest_before*, guest_after*).
Not reproduced here: the owner's continuous spin on the A05s (the emulator's guest view never turned by itself, before
or after); the stair floor snap and correction fights above are the causes found that match "vertigo, then blank".

## 8. Known limits (honest list)
- Verified on real Photon (one Mac, two runners): create, join by code (1.1 s), messages both ways (RPC + 2.5 KB reliable
  data), NotFound, WrongVersion, a two-phone match, proper-leave handover (0.06 s), background handover (0.05 s). Not
  verified: two separate devices, mobile networks, a killed process (the 2 s reassign), voice, Android IL2CPP (the
  player scripts compile for Android; IL2CPP's C++ step runs only in a build), iOS (needs a microphone usage string).
- A master that hangs while its transport stays connected is replaced only when Photon drops it (~10 s).
- The loopback cloud models latency, jitter, loss, silent kills, the 10 s timeout and Fusion's 2 s reassign rule; not
  bandwidth limits, NAT, Wi-Fi↔LTE switches or Photon's own retransmit timing.
- Recovery after a kill is dominated by Fusion's 2 s idle rule (loopback 2.2–2.5 s): little margin under 3 s.
- The master that receives a Hello sees that player's token (it must, to verify a reconnect). Everyone else sees only
  its hash. Before public lobbies: UGS account ids checked by Cloud Code.
- A command can still be lost only if the new master missed both the keyframe and every digest that held it.
- After a handover, events between the new master's resume tick and a phone's last seen tick are the new timeline's;
  the old master's last unpublished moments are gone (state is consistent).
- Voice loudness is filed under the seat id the *sender* puts in its voice stream: a modified client could make the
  monster "hear" another Warden. Fix: map the voice-room actor to the Fusion player by UserId (needs PublishUserId on
  the voice room, i.e. a custom voice client). Until then the master trusts it like the client-reported fallback.
- A master that declines (no keyframe yet) hands the role to the next seated phone; a background handover goes to the
  lowest-numbered seated phone.
- No wall check on human movement (only the speed clamp): a modified client could walk through master-owned doors.
- Allocations: Fusion's RPC receive creates a byte[] per message (its deserialiser); sending reuses buffers.
- Invite links and the native share sheet are Day 34 (SHARE copies the link today).
