# Tomorrow's Files: the mode shell (P3)

The mode shell lets you play a case from start to finish: open the drawer, answer the phone, play Tomorrow, come home,
play Today into the Deadline, come home again, and read the paper. It works solo and with friends online. Rules live
in `sim/HollowLaws.Sim/Story/`; the text lives in `data/scenarios/<case>_text.yaml`. Unity only shows them.

## The loop

| Step | Where | What happens |
|---|---|---|
| The office | `OfficeMenu` + `OfficeStory` | The desk phone rings for the sister's opening call (`kind: call`, `when: before_case`). |
| The cabinet | tap the cabinet | Choose a drawer: **CASE FILES** (Hollow Laws) or **TOMORROW'S FILES**. |
| The drawer | `OfficeStory.OpenDrawer` | Each case's file shows a photo, a dated stamp, a status and its actions. Locked cases are sealed. |
| Begin | `CaseFiles.Actions` | **BEGIN** waits until you answer the ringing phone. After that the Tomorrow stage loads. |
| Tomorrow | Harrow Court, `map.harrow_tomorrow` (P2) | `StoryStage` installs itself. Clue markers and READ prompts are in the scene. Three key clues means "understood too much". **LEAVE THE SCENE** shows at the lobby. |
| Home | the office | "What you brought back": the clues as cards, the truths they show, and the evidence pinned on the case board. The sister calls between stages (`when: after_tomorrow`, with a variant if you looked under the bed). |
| Today → Deadline | Harrow Court, `map.harrow_today` | Story clock 15:00 → 18:00 (afternoon), a jump, then 23:10 → 23:40 (night; D-24). Stand-in people, TALK and dialogue cards, intervention markers and prompts (or why not yet). At 23:10 the save point is written and the file can resume there. |
| Home | the office | "The morning after": the paper for the outcome (headline, photo, caption, summary). The phone rings with the outcome's voicemail. The drawer offers **REPLAY FROM TODAY**. |

The case is saved at the end of every stage, in `StorySaves` (PlayerPrefs, base64 of `CaseProgress` "HLC"). The phone's
log of which calls you have heard is saved as `DeskLog` "HLD".

## Rules (sim, pure C#)

- `CaseFiles`: a file's status (unopened / tomorrow done / today done / outcome), its actions (BEGIN, CONTINUE,
  CONTINUE AT 23:10, REPLAY FROM TODAY, BACK TO TOMORROW), which session each action starts, and which cases are unlocked
  (case N opens once case N−1 has an outcome).
- `CaseDesk`: which call is ringing now, the list of messages on the machine, and the paper for the latest outcome. Any
  text missing from the `_text` file falls back to a placeholder, and a missing headline falls back to the case YAML's.
- `StorySnapshot.Restore`: restores a snapshot into the session in place. Online replicas use it.

## Text (`data/scenarios/<case>_text.yaml`, schema `story_text`)

- `calls`: `{id, kind: call|voicemail, from, lines: [{who, text, cue?}]}`.
  - A call (`kind: call`) also takes `when` (`before_case`, the default, or `after_tomorrow` or `after_today`) and an
    optional `if_clue` or `unless_clue` that picks a variant.
  - A voicemail is left by the outcome whose `voicemail` names it.
- `papers`: `{outcome, headline, sub?, body?}`.
- `photos`: `{outcome, caption}`.
- `tools/validate` checks the file. Every voicemail must belong to an outcome, every outcome named must exist, and every
  clue named must exist. Each paper and caption must be for a different outcome, and the id must match the case.

The case YAML's words (clue `document`, dialogue `direction` and choice `reply`, `on_notice.says`, intervention `lines`,
`cues`, `understood`) show in the HUD: clue cards, dialogue cards, and subtitles for sounds and lines.

## Online (protocol 4, `NetMatchDriver.Story.cs`)

- **The room's mode.** The host picks it in the lobby. Tap PLAYING to cycle through HOLLOW LAWS, TOMORROW'S FILES ·
  CASE 1 · TOMORROW and TODAY. The `Lobby` message carries it at the end, as `RoomMode` (kind, case id, stage, case
  number). Guests see it on the switch, which is read-only for them, and on every seat card. Quick play stays Hollow
  Laws.
- **START.** The master starts a `StoryMatch` from its own case save (`StoryProgressOf` → `StorySaves`). It sends
  `StoryStart` (epoch, mode, seats, StorySnapshot) to everyone, then sends:
  - `StoryEvents` every tick with events;
  - `StoryFrame` (seats with command acks, plus the snapshot) 4 times a second, about 1 KB.
- **Guests.** Each guest moves its own Warden and sends `StoryInput` (the last three inputs, unreliable) and
  `StoryCommand` (reliable, with a sequence number, resent until a frame acknowledges it). Guests may send InspectClue,
  Talk, Intervene, Release and LeaveScene. The player id always comes from the seat. Replicas restore every frame in
  place.
- **The end of a stage.** The master sends `StoryEnd` with its case save, and every phone saves a copy for its own
  office. Four seconds later the room goes back to its lobby, set to the next stage (Today). The office shows what came
  back first, then BACK TO THE LOBBY.
- **The master leaves.** The next phone carries on from the newest frame (a new epoch) and sends a frame.

Not covered online yet:

- Hollow Laws commands inside Tomorrow (hide, mark a Law).
- Players who join mid-stage are refused. Rejoining with the same token works.
- Away handling inside the story.
- Voice positions in story stages.

## Tests

- **sim:** `ModeShellTests` (12) cover the drawer rules, the desk (calls, voicemails, papers, the between-stages call
  and its variant), the text loading, `DeskLog` round trips, in-place replica restore, and the case on the real Harrow
  map.
- **net:** `StoryNetTests` (4) cover mode, case and stage agreement; a guest's Talk landing on the master; the stage end
  giving everyone the host's save and moving the room to Today; and a story room carrying on when the master leaves.
- **tools:** `test_story_text.py` (7).
- **Unity PlayMode:** `TomorrowShellTests` covers the drawer and the opening call gate, voicemail and headline per
  outcome, the stage flow with saves and resume, and the lobby's mode switch over loopback.
- **Unity EditMode:** `OfficeSceneTests` checks the phone, the paper, the drawer label and the desk view.
- **Device:** `-tomorrowtest` runs office → drawer → call → Tomorrow → home → Today → Deadline → home. It writes
  `tomorrow_shell_NN_*.png` and `tomorrow_shell.json` to the app's files folder.
- **Online:** `StoryHostRig` (`HL_STORY_HOST_RIG=1`) is a real Photon host on the Mac for a phone launched with
  `-online join CODE -online-ready`.

## Placeholders (later phases replace them)

- People are capsules with name tags, driven by the person agents (P5 replaces them).
- The Echo is a dark capsule where the sim puts it (P4).
- Clue and intervention markers are glowing blocks (P6 dresses the rooms).
- The phone is a primitive model, the paper prints its headline with a TextMesh, and the board shows cards (P6 hero art).
- File and paper photos show the photo id until the art pass shoots them.
- The phone's ring is synthesised. There is no recorded voice: the calls are subtitles (P7).
