# Tomorrow's Files: the story sim (P1)

The rules of the story mode (research/31) live in `sim/HollowLaws.Sim/Story/` and `data/scenarios/`. Like the rest of
the sim it is pure C# (netstandard2.1). It runs at a fixed 20 Hz, has no wall clock, and compares only whole ticks.

## Architecture

| File | What |
|---|---|
| `ScenarioDefs.cs` | Plain data mirroring `schemas/story_scenario.schema.json` (`CaseDef`, people, events, interventions, outcomes). |
| `ScenarioLoader.cs` | Checks a case against the content and the map it will run on, then builds a `Scenario`. |
| `Scenario.cs` | The compiled case. Story times "HH:MM" become living-session ticks (`TickAt`, `MinuteAt`, `StageAt`). |
| `StoryMatch*.cs` | One session. **Tomorrow**: an inner `Match` runs the Echo with its Laws, and the story adds the case clues, the victim's echoes, "understood too much" (→ `Match.WakeEntity`, a cue rather than a position) and the end of the scene. **Today → Deadline**: one clock, with people, the timeline, dialogue, interventions and the outcome at the end. |
| `StoryMatch.People.cs` | Schedules (rooms and routes such as the porter's rounds), timeline moves, the hunt, and awareness (sight through openings, hearing through walls, the peephole), plus `on_notice` trust rules. |
| `StoryMatch.Timeline.cs` | Authored events fire in data order when their window, flags and actor (in their room) allow. A flag set by one event is visible to later events in the same tick. |
| `StoryMatch.Actions.cs` | `StoryCommand`s: InspectClue, Talk, Intervene, Release, LeaveScene, UseCounter, PickUp, Wait. `WhyNot()` says why an intervention is refused. Engage interventions hold while the Warden stays with the person. Hollow Laws `MatchCommand`s pass through in Tomorrow. |
| `StoryMatch.Seats.cs` | D-21 in the story: `Background` / `Return` / `Leave` (away, back, gone), dropped story items (`Dropped`, `PickUp`), the hunter taking his item back, `LandingSpot`. In Tomorrow they pass to the scene's `Match`. |
| `StoryMatch.Wait.cs` | Letting the afternoon run on (`StoryCommandKind.Wait`): the rule, the bulk stepping, what stops it. |
| `OutcomeEvaluator.cs` | Picks the first outcome (in data order) whose flags hold. The last outcome is the unconditional fallback. |
| `CaseProgress.cs` | The case save ("HLC" v1): stage reached, clues, interventions, outcome, files (every outcome reached), and an optional resume snapshot. |
| `StorySnapshot.cs`, `StoryMatch.State.cs` | Session snapshot ("HLT" v1) in the StateWriter encoding, with the Tomorrow match's own `MatchSnapshot` embedded. A restored session runs on byte-identically. The Today → Deadline save point uses it. |
| `StoryBots.cs` | Headless Wardens. In Tomorrow they read clues round-robin and leave together. In Today they work through a plan of intervention ids: they raise trust first when needed, wait for blockers to leave, and hold engagements. |

**Honest monster:** the story never writes the Echo's position, path or target. `TomorrowTests.TheEchoStaysHonest` checks that windups last at least 0.6 s and that the Echo never teleports while the story events fire.

**Voice:** people read only `VoiceLevel` (a 0..1 loudness) to hear players.

## Data format (`data/scenarios/<case>.yaml`)

- `stages`:
  - `tomorrow`: length, body, Laws, director, exit room, how many key clues count as "understood too much", and the echoes.
  - `today` and `deadline`: `from`/`to`, `ticks_per_minute`, and `light` (time of day for presentation: `morning`, `day`,
    `afternoon`, `dusk` or `night`; the rules never read it). `today.to` may equal `deadline.from` (one continuous clock)
    or come before it (a **time jump**, see below). `tomorrow` has a `light` too (`night`).
- `truths` and `clues`: each clue has a room, `key`, and `reveals`. Every truth needs at least two clues.
- `people`: home, start room (or `offsite`), trust (−2..3), speed, `awareness` (sight, hearing, peephole), `schedule` (each entry is a `room`, `offsite`, or a `route`; someone offsite whose schedule then has them in the building comes in by the street door, event `arrived`: Irene in from school at 15:50), `hunt` (with `on_recover_sets`/`on_recover_clears` for taking his item back off the floor, D-21), `on_notice` rules, and `dialogue`. Each dialogue line has 2–3 choices, and each choice can change trust and set flags.
- `events`: `at`/`until`, `actor`, `room`, `requires`/`blocked_by`, `sets`/`clears`, `moves` (`from` is where the person appears, such as the street door or the hatch), `witness`, and `presentation` (a key Unity plays).
- `interventions`: `kind` (`act` or `engage`), rooms, window, person and min_trust, `requires_present`, `blocked_if_present`, `needs_clues_any` (you only know to do it after reading one of these clues in Tomorrow), `sets`/`sets_while`, `gives`, `seen_trust`, and `bot_after_room`.
- `outcomes`: conditions, `best`, headline, photo, voicemail and summary.
- Words (P7, text only; the sim ignores them): a dialogue line's `direction` and each choice's `reply`, a person's `voice`, `says` on notice rules and the hunt (`on_catch_says`), a clue's `document` (title, kind, handwriting, lines and timed `facts` that `CaseWordsTests` checks against the unchanged night: a person's stated range must hold for most of its minutes, an `absent` one for all of them), an intervention's `lines`/`release_line`, the `cues` table (what every presentation key is) and the `understood` sequence. The office's words (calls, voicemails, papers, photo captions) are in `<case>_text.yaml`. The readable script for case 1 is `docs/tomorrow/case1_script.md`.

## The clock and the time jump (D-24)

Case 1's Today is the afternoon, 15:00–18:00 at 72 ticks a story minute (3.6 s; 12,960 ticks = 10.8 min, as long as
the old 21:00–23:10 Today). Then the clock jumps to the Deadline, 23:10–23:40 at 240 ticks a minute, at night.

- `Scenario.TickAt` maps every minute inside the jump (after `today.to`, up to `deadline.from`) to the Deadline's first
  tick (`TodayTicks`). So a schedule entry that starts in the jump (Irene's kitchen at 23:05, the porter's 23:00 round)
  starts with the Deadline, and a window lying wholly inside it never opens. The loader and `tools/validate` refuse an
  event, intervention or dialogue line that could only happen there. Schedules may sit there: they are the night's
  off-stage truth, and `CaseWordsTests` checks a document's minutes that fall in the jump against them.
- `Scenario.MinuteAt` reads 17:59 on the last Today tick and 23:10 on the next. `Scenario.HasJump`, `TodayTo`,
  `InJump(minute)` and `LightOf(stage)` expose it.
- At the jump (`StoryMatch.JumpToDeadline`, the tick the stage turns to the Deadline), in this order:
  - conversations end (`engage_end`, "time_jump") and any ask to wait (`wait_end`, "time_jump");
  - each person is put where their schedule has them at 23:10: a room, or the room of a route they are part-way round
    (by the minutes gone: the porter is on 3); a timeline move's room wins;
  - **a chase ends** (`hunt_end`, actor the hunter, detail "time_jump"): the hunter is placed by his schedule (Harker in
    his darkroom) and loses his target. If he is still searching (`harker_searching` holds) he starts his search again
    from there, so the outcomes that depend on it are unchanged;
  - **every Warden is put on a neutral spot** (`placed`, actor the player, detail the room): the lobby on the ground floor,
    else the stair landing of the floor they stood on (just inside the stairs room from the corridor, nudged per Warden);
    their inputs are ignored for `JumpInputHoldTicks` (20 ticks, 1 s) so a phone still sending the old place cannot walk
    them back;
  - **nobody reacts**: what each person perceives is taken afresh without a `noticed` (Irene does not find you in her
    kitchen after five hours; someone who sees you later notices you as usual);
  - `time_jump` (detail "18:00 23:10") and `stage` "deadline" are emitted, and the save point is written (it resumes at
    23:10 with everyone placed).
- Flags carry over unchanged, so whatever was done in Today holds at night: the poisoned pint waits in the laundry from
  16:35 until Irene pulls it up at 23:12, so an afternoon swap still saves her.

## Case 1's afternoon (Today) and night (Deadline)

| Story time | What happens (sim) | Who / where | What a Warden can do |
|---|---|---|---|
| 15:00 | Today begins in daylight | Ade at his desk; Harker in his darkroom; Irene at school (offsite); Rook, Hurst, the Pryces at home | sign Ade's book (trust), tell him or ring the docks (Ade trust 1), lock the hatch from the shaft door on 2 |
| 15:10–15:45 | Ade's three o'clock round: 1, 2, 3, B, laundry (15:25–15:44) | the lobby is empty | Rook watches 1's corridor through her peephole |
| 15:20 | the nurse in 2D goes out (`event.nurse_leaves`) | street door | |
| 15:30 | the Pryces row (1) | 1C | |
| 15:50 | Irene in from school (`event.irene_home`; she `arrived` by the street door) | lobby 15:50–16:10, then up to 2B | talk to her at the desk (her lines open at 15:50); trust for "keep Irene talking" |
| 16:30 | Mr Hurst's piano; Harker goes down under it | 2A; Harker on the stairs | |
| 16:33 | Mrs Rook's chain as he passes (`event.rook_sees_harker`, sets `rook_saw_harker`) | 1A | her new line `dlg.rook.down` (16:30–18:00) |
| 16:35–16:55 | Harker doctors 2B's pint (`event.milk_poisoned`, ~16:36) | laundry | **take the sheets** (his darkroom is empty, ~16:30–17:00) |
| 16:55 | the Pryces row (2); Harker back up | | **swap the milk** from now (16:35–23:15, not under his nose) |
| 17:00 | the lobby phone | lobby | |
| 17:15 | the baby in 3B | | |
| 17:30–17:50 | Harker down again to look at the pint (`event.harker_checks_milk`, ~17:36) | laundry | **second chance at the sheets** (~17:30–17:55) |
| 17:45 | the Pryces row (3) | | |
| 17:50+ | if the sheets are gone, Harker misses them when back at his line (`event.harker_misses_sheets`, ~17:52-17:56): the hunt | | keep away from him; don't stand in his route |
| 18:00 → 23:10 | the time jump (see above) | everyone placed | |
| 23:10–23:16 | Irene in her kitchen, kettle on | 2B kitchen | keep Irene talking (trust 2) |
| 23:15–23:35 | the night as before: tea, 23:20 collapse/hatch/stairs, police at 23:25/23:33, Martin 23:16 (called) or 23:31 | | |

Interventions now open across the afternoon: `swap_milk` from 16:35, the sheets only while Harker is down (two windows),
`keep_irene_talking` at 23:10; `tell_porter` and `bring_martin_early` need Ade at his desk (not 15:10–15:45) and his
trust 1 (sign the book first); `lock_hatch` from 15:00.

## D-21 in Today and the Deadline (seats)

The same rules as Hollow Laws (`Match.Commands.cs`, `LeaveTests`), in `StoryMatch.Seats.cs`:

- `Background(playerId, reason)` ("away" or "disconnected"): the Warden is out of play at once (`StoryPlayer.Away`,
  `Active` false). Their inputs are ignored; nobody perceives them (`CanPerceive` is false, the notice bit is cleared,
  a hunter drops them as his target); they cannot be caught; `Talk`/`Intervene`/`PickUp`/`Wait` refuse with "you are
  away"; a conversation they held ends (`engage_end` "... away"); their ask to wait is withdrawn; what they carried drops
  where they stood (`Dropped`, event `dropped` with "item room"). Event `away` (detail = reason). The seat is held
  `AwayHoldSeconds` (120 s); past it they have `left` ("hold_expired").
- `Return(playerId)` within the hold: in play again where they left (or the floor's landing if that spot is blocked),
  hands empty, unseen for `ReturnGraceSeconds` (5 s). Event `returned`.
- `Leave(playerId, reason)` ("left"): gone for good (`StoryPlayer.Left`), items dropped, never replaced. Event `left`.
- A dropped item can be picked up by a Warden within 1.5 m on the same floor (`StoryCommandKind.PickUp`, A = item id;
  event `picked_up`). The person whose hunt seeks it (Harker, `story.contact_sheets`) goes to it when he sees it while
  searching and takes it back (event `recovered`, "item floor"): his hunt's `on_recover_sets/clears` apply (case 1:
  sets `sheets_recovered`, clears `harker_searching` and `sheets_taken`, so nobody holds the sheets). An item still on
  the floor when the night ends is nobody's: the same recovery applies before the outcome ("item end").
- Bots (AI Wardens chosen at the start) never go away. In Tomorrow the three calls pass to the scene's `Match`.
- They count for nothing: no rule reads an away Warden (objectives are flags; the wait counts only Wardens in play).

## Waiting (pacing)

`StoryCommandKind.Wait` (A = "HH:MM" or "+N" minutes; null or "" withdraws): the sim runs the story on in bulk inside
one `Step()`, every tick as usual, the Wardens standing still, so the result is identical to waiting it out
(`WaitTests.WaitingIsTheSameAsStandingStill`). The rule (the simplest safe one online):

- Today only (the Deadline never waits), forward only, at most `MaxWaitMinutes` (30) at a time, never past `today.to`
  (waiting to 18:00 is waiting for the jump; the wait then ends with "time_jump");
- refused while anyone is in a conversation, any hunt flag holds, or any Warden is away (their hold must not race by);
- unanimous: every Warden in play (not bots, not away, not left) must ask; the earliest time asked wins. Solo, one ask is
  everyone. An ask lapses after `WaitAskSeconds` (20 s of play) or is withdrawn;
- it stops early when someone notices a Warden in play, a hunt starts, someone is caught, a conversation begins or a
  Warden goes away.

Events: `wait_ask` (actor the Warden, detail the time, "none" or "lapsed"), `wait_start` (detail "from to"), `wait_end`
(detail "time reason": "reached", "noticed person.x", "hunting person.x", "caught", "engage", "away", "time_jump").
State for the HUD: `WhyNotWait(playerId[, minute])`, `WaitMinute(arg)`, `WaitAsks`, `WaitAsksNeeded`, `WaitTargetTick`.

## Leads, deadlines and the stuck nudge (Today's notebook, 2026-10-20)

The owner played Today and was lost after talking to Irene. Every clue read in Tomorrow now becomes a lead:
`data/scenarios/<case>_leads.yaml` (schema `story_leads`, cross-checks `tools/hl/leads_check.py`; sim guard
`LeadBook.Check`). A lead has its clues (any one makes it known), one note per clue (shown only for the clues you
have, so it never says more than its clue did), what could change, people who help or get in the way, and 1-4 steps.
A step has a room and place words, windows (`from`..`by`, never outside the linked intervention's window), a `done`
condition (flags, `trust_at_least`, an intervention made) and optional `fail_flags`.

- **Resolution (`StoryMatch.Leads`):** each living tick, after the timeline and the people, each step is Waiting, Open,
  Between (Harker's two trips), Done (latched) or Failed (latched: its last window passed undone, or a fail flag).
  Event `lead` (actor the lead id, detail `open|done|failed <step>`), only for leads the Wardens know.
- **Ranking (`RankLeads`, `MostUrgentLead`, `LeadNextLine`):** a step open now that closes in this stage; then one opening
  within 20 story minutes that closes in this stage; then the rest in data order. `LeadText` words the time ("before
  16:55", "15:50 to 16:10", "from 16:35 until 23:15 tonight"). The HUD's NEXT line: "Here: X" when an act is possible
  where you stand, else `NEXT · <step> — <place>, <when>`.
- **The stuck nudge (`StoryMatch.Hints`):** per human Warden in play, the next nudge is due `after_s` (120 s of play, in
  ticks) after their last progress (their talk, intervention, conversation, pick-up, return; a lead step the team has
  done; a wait; the jump), then every `again_s`, at most `max_per_spell`; level 1 gentle, then 2 direct. Source: the porter
  in earshot (`near`), else the lobby phone while he is at his desk (`phone`: he calls a message up the stairwell), else
  it waits (he is on his rounds). Never in Tomorrow, during a wait, a conversation the Warden holds, or a hunt. Event
  `hint` (actor the Warden, detail `<lead> <level> <near|phone>`); only that Warden's HUD shows it, never over a card.
  Leads with no `hints` (Martin: maybe a trap) are never nudged toward.
- **Snapshot:** format 5 adds each step's status and each Warden's `HintDueTick`/`HintsGiven`.
- **Pacing:** Today now has a sound or someone moving at least every 12 story minutes (~43 s of play):
  `TodayPacingTests`. New afternoon beats (data only): the lift (15:05, 17:05), a door upstairs (15:40), children out of
  school (16:00), 2B's wireless (16:18), a cistern (16:45), a hoover on three (17:22), someone home from work (17:56),
  and Gemma Pryce down to the lobby for the post (16:15) and to the laundry with her washing (17:05).

## For Unity and the net layer (what must call or read what)

- **Light:** `StoryMatch.Light` is the current stage's time of day ("afternoon" in Today, "night" in the Deadline and
  Tomorrow). Light the stage by it; play the jump on `time_jump`.
- **The jump:** on `placed` for the local Warden, teleport the character to the sim position (`StoryStage.Respawn(
  ToUnity(sim pos))`), on every phone. `StoryStage.RunUntil` (test helper) must send the sim's own position each tick,
  not the one read before the loop. Stop chase music on `hunt_end`.
- **Seats (net master, `NetMatchDriver.Master.cs` / `.Story.cs`):** in story mode call `Story.Background(slot.PlayerId,
  "away"|"disconnected")` where Hollow Laws calls `Match.Background` (OnAway, SeatLost, the silent-away check,
  NotifyBackground for the master's own Warden), `Story.Return(id)` when that phone's inputs come back / it rejoins,
  and `Story.Leave(id, "left")` on a Bye. Show `away`/`returned`/`left` in the crew list; show `dropped`/`picked_up`.
- **New commands:** `StoryCommandKind.PickUp` (7, A = item id) and `StoryCommandKind.Wait` (8, A = "HH:MM", "+N" or
  null). `NetCodec.ClientMayIssue` must allow both from guests.
- **Wait in the HUD:** a WAIT button in Today (e.g. "+15 MIN", or to a time) enabled when `WhyNotWait(LocalId)` is
  null; show "`WaitAsks`/`WaitAsksNeeded` want to wait"; on `wait_end`, snap people's views to their sim positions (they
  moved a long way in one frame) and toast the reason.
- **Audio:** `Soundscape.Bed(def, floor, state, StageName(m.Stage))` already picks the Deadline's night beds; positional
  loops must use `Soundscape.EmitterPlays(e.Def, _state, _stageName)` instead of the states-only test.

`tools/validate` checks the schema and the cross-references. Rooms are checked against the case's map. The check also confirms that every tested flag is set somewhere, that schedules do not overlap, and that a fallback outcome exists.

**Room contract with P2:** case 1 uses these ids from `data/maps/harrow_court.yaml`: `room.lobby`, `room.g1_living`, `room.laundry`, `room.b_passage`, `room.1_corridor`, `room.2_corridor`, `room.3_corridor`, `room.2_stair`, `room.1a_hall`, `room.1a_living`, `room.2a_living`, `room.2b_hall`, `room.2b_kitchen`, `room.2b_living`, `room.3d_living`, `room.3d_darkroom`. The test `Case1RoomsAllExistInHarrowCourt` and the validator enforce it.

## Case 1 results (headless bots, fixture map; the same on Harrow Court, `HarrowTodayTests`)

| Plan | Outcome |
|---|---|
| nothing | `outcome.unchanged` (Martin convicted) |
| swap milk / keep Irene talking | `saved_harker_free` |
| lock hatch | `dead_killer_named` |
| tell porter | `wrong_man` |
| take sheets | `dead_sheets_kept` |
| bring Martin early | `two_bodies` |
| swap + lock, talk + lock | `saved_named` (best) |
| talk + sheets, swap + sheets | `saved_sheets` (best) |
| lock + porter | `killer_arrested_too_late` |
| swap + lock + porter | `saved_arrested` (best) |
| one Warden: swap, then sheets on Harker's second trip | `saved_sheets` (best; `HarrowTodayTests.OneWardenCanDoTheMilkAndTheSheetsInOneAfternoon`) |

## How to add a case

1. Write `data/scenarios/<name>.yaml`. The id `scenario.<name>` must match the file name.
2. Run `tools/validate` until it is clean.
3. Add tests in `sim/HollowLaws.Sim.Tests/Story/`. Cover every intervention path and its outcome, and include a full bot run.
4. `scripts/sync_sim.sh` copies `data/scenarios` into Unity.

## Not in P1 (deferred)

- Echo Laws and structure movement: done in P4, see `docs/tomorrow/echo.md` (the Echo, its Laws, the imitation, the
  end-of-scene rule, the bots that learn its Laws, balance).
- Crew votes (§9).
- Photographing evidence.
- Unity UI (P3/P5).
- Tomorrow on the real Harrow Court map: P4 runs it there (`EchoTests`); the P1 tests still use the fixture map in `StoryFixture.cs`, where the Echo walks the stairs (no links).
- On the fixture the stairs cost one tick per storey; the real map's dog-leg stairs give them true length.
