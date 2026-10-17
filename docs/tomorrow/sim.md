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
| `StoryMatch.Actions.cs` | `StoryCommand`s: InspectClue, Talk, Intervene, Release, LeaveScene. `WhyNot()` says why an intervention is refused. Engage interventions hold while the Warden stays with the person. Hollow Laws `MatchCommand`s pass through in Tomorrow. |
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
- `people`: home, start room (or `offsite`), trust (−2..3), speed, `awareness` (sight, hearing, peephole), `schedule` (each entry is a `room` or a `route`), `hunt`, `on_notice` rules, and `dialogue`. Each dialogue line has 2–3 choices, and each choice can change trust and set flags.
- `events`: `at`/`until`, `actor`, `room`, `requires`/`blocked_by`, `sets`/`clears`, `moves` (`from` is where the person appears, such as the street door or the hatch), `witness`, and `presentation` (a key Unity plays).
- `interventions`: `kind` (`act` or `engage`), rooms, window, person and min_trust, `requires_present`, `blocked_if_present`, `needs_clues_any` (you only know to do it after reading one of these clues in Tomorrow), `sets`/`sets_while`, `gives`, `seen_trust`, and `bot_after_room`.
- `outcomes`: conditions, `best`, headline, photo, voicemail and summary.
- Words (P7, text only; the sim ignores them): a dialogue line's `direction` and each choice's `reply`, a person's `voice`, `says` on notice rules and the hunt (`on_catch_says`), a clue's `document` (title, kind, handwriting, lines and timed `facts` that `CaseWordsTests` checks against the unchanged night), an intervention's `lines`/`release_line`, the `cues` table (what every presentation key is) and the `understood` sequence. The office's words (calls, voicemails, papers, photo captions) are in `<case>_text.yaml`. The readable script for case 1 is `docs/tomorrow/case1_script.md`.

## The clock and the time jump (D-24)

Case 1's Today is the afternoon, 15:00–18:00 at 72 ticks a story minute (3.6 s; 12,960 ticks = 10.8 min, as long as
the old 21:00–23:10 Today). Then the clock jumps to the Deadline, 23:10–23:40 at 240 ticks a minute, at night.

- `Scenario.TickAt` maps every minute inside the jump (after `today.to`, up to `deadline.from`) to the Deadline's first
  tick (`TodayTicks`). So a schedule entry that starts in the jump (Irene's kitchen at 23:05, the porter's 23:00 round)
  starts with the Deadline, and a window lying wholly inside the jump never opens. The loader and `tools/validate`
  refuse an event, intervention or dialogue line that could only happen there. Schedules may sit there: they are the
  night's off-stage truth, and `CaseWordsTests` checks a document's fact that falls wholly in the jump against them.
- `Scenario.MinuteAt` reads 17:59 on the last Today tick and 23:10 on the next. `Scenario.HasJump`, `TodayTo`,
  `InJump(minute)` and `LightOf(stage)` expose it.
- At the jump (`StoryMatch.JumpToDeadline`, the tick the stage turns to the Deadline), conversations end (`engage_end`,
  "time_jump"). Each person is put where their schedule has them at 23:10: a room, or the room of a route they are
  part-way round (by the minutes gone: the porter is on 3). A timeline move's room wins; someone hunting keeps hunting
  from where they are. The Wardens stay where they stood. Flags carry over unchanged, so whatever was done in Today
  holds at night: the poisoned pint waits in the laundry from 17:39 until Irene pulls it up at 23:12, so an afternoon
  swap still saves her. Then `time_jump` (detail "18:00 23:10") and `stage` "deadline" are emitted, in that order, and
  the save point is written (it resumes at 23:10 with everyone placed).
- **For Unity:** `StoryMatch.Light` is the current stage's time of day ("afternoon" in Today, "night" in the Deadline
  and Tomorrow), from the stages' `light` in data. Light the stage by it, and play the jump on the `time_jump` event.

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
