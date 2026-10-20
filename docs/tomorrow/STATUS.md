# Tomorrow's Files: status and handover

Last updated: 2026-10-17, 08:10, after the overnight build. Read this file first when resuming work on the mode. It holds what a new session needs and does not repeat the design (`research/31_TOMORROWS_FILES.md`) or the project rules (`CLAUDE.md`).

## Where things are

- **Branch:** `phase3/delivery-ci-art`. Not merged to `main`, not pushed (no GitHub remote yet).
- **Design:** `research/31_TOMORROWS_FILES.md` (§11 is the phase plan P1–P8).
- **Owner decisions:** `research/24_DECISIONS_PENDING.md`, D-21 to D-23.
  - D-21: an AI never takes the seat of a player who left; that player is marked inactive.
  - D-22: one Matron, no scaling by team size.
  - D-23: build Tomorrow's Files; voice is text plus a radio-style sound, no actors yet.
  - D-24: Today is in daylight. Done in the sim and data (2026-10-17): Today runs 15:00–18:00 (`light: afternoon`),
    then a time jump to the Deadline, 23:10–23:40 at night (`light: night`). The death at 23:20 and Tomorrow are
    unchanged. Every Today schedule, event, window and time-naming line moved to the afternoon. Unity reads
    `StoryMatch.Light` and the `time_jump` event; see `docs/tomorrow/sim.md` "The clock and the time jump". The Unity
    side (HUD strings, test driver times, lighting) still has to follow; run `scripts/sync_sim.sh` first.
    Audit after it (2026-10-17, sim and data only): Irene home from school at 15:50, a dawn milk delivery, Harker's two
    trips (two chances at the sheets), afternoon-wrong lines re-worded, the Wardens put on their floor's landing at the
    jump (a chase ends), D-21 seats in Today/Deadline (away, dropped items), a `Wait` command, a dry afternoon and a
    night soundscape. The Unity and net changes this needs are listed in `docs/tomorrow/sim.md` "For Unity and the net
    layer"; the driver steps in `HarrowTodayTests.TheEmulatorWalkthroughStillWorks`.
  - D-25: the people stay free (no paid character kits).
- **Morning report page:** https://claude.ai/artifact/VpY6MYjNFwkEvmD9P9YHZw
- **Earlier pages:**
  - Design document: https://claude.ai/artifact/B874aDPxg6ZFHsbAagTc7i
  - QA report: https://claude.ai/artifact/MRRFL1QNcf3QobSTTSkwdP
  - Locomotion comparison: https://claude.ai/artifact/LphTS42rTGcm1wopyBTFYr

## Today's notebook (2026-10-20, uncommitted at hand-over)

Owner feedback: "I talked to Irene but I'm clueless what I need to do in Today." Built: the leads notebook (every clue
read in Tomorrow is a lead with where and by when; done/missed resolved by the sim), a NEXT line naming the most
urgent lead, a stuck nudge from the porter (in person or by the lobby phone) after two minutes of play with no
progress, stage directions moved out of shown text into `action:` (played as a late look-up, a glance, a face) and
props on the people (Irene's bag of exercise books, Harker's camera, Ade's newspaper and round book, Mrs Rook's
notebook, Martin's keys, Gemma's washing), plus more afternoon beats. Details: `docs/tomorrow/sim.md` "Leads, deadlines
and the stuck nudge"; spoken-line voice ids: `tools/voice_lines`. Not yet seen in Unity or on a device.

## Phases

| Phase | State | Main docs and code | Key commits |
|---|---|---|---|
| P1 Story sim | Done | `sim/HollowLaws.Sim/Story/*`, `data/scenarios/case1_kitchen_2b.yaml`, `docs/tomorrow/sim.md` | 7e9db62, e048118, eb83277, f1809eb, 6290573 |
| P7 Writing | Done | `data/scenarios/case1_kitchen_2b_text.yaml`, `docs/tomorrow/case1_script.md` (~9,600 words) | 6d5268b, 0f87e78, ce7ceae, 1115c68, a300f85, 6452e82 |
| P2 Harrow Court greybox | Done | `tools/hl/harrow_layout.py` (the one set of numbers), `data/maps/harrow_court.yaml`, `unity/Assets/Editor/Harrow/`, `docs/tomorrow/harrow_greybox.md`, `docs/tomorrow/map.md` | f21bc87 … 325388b |
| P3 Mode shell | Done | `unity/Assets/Game/Story/`, `Game/Office/`, `Editor/Story/`, `scripts/tomorrow_shell.sh`, `docs/tomorrow/` shell doc | 9d6c623, 29513a9, df5632b, a5cd9b3, 18c4abc, 32e3bc5, a1075b2, 269eebe |
| P4 The Echo | Built, **not run on a device** | `sim/.../AI/EntityBrain.Structure.cs`, `Match.Echo.cs`, `Laws/EchoLaws.cs`, `data/bodies/echo.yaml`, `data/director/tomorrow.yaml`, `unity/Assets/Game/Echo/`, `docs/tomorrow/echo.md`, `reports/balance_tomorrow.md` | 9564ea6, 1491587, 4d84e39, 4314222, 950c02a, b490189 |
| P5 People | Built, **not good enough** | `data/people/*.yaml`, `blender/scripts/people/`, `scripts/people_game.sh`, `unity/Assets/Game/People/`, `Editor/Story/PeopleSetup.cs`, `PeopleCapture.cs` | 28301a5, 070c6b8, e727818, 5745b4e, 69bd58c, d5cccd8, e397704, d16040a |
| P6 Golden art | First pass | `tools/hl/harrow_scans.py`, `blender/scripts/harrow/props.py`, `Editor/Harrow/HarrowArt.cs`, `HarrowProps.cs`, `Game/Harrow/FixtureArt.cs`, `reports/harrow_golden.md` | d4ac54e, 4cfd7c7, 0ce3353, 22d8108 |
| P7 Audio | Built, **nobody has listened** | `data/audio/harrow_court.yaml`, `tools/hl/sfx_harrow.py`, `tools/hl/fetch_harrow_audio.py`, `unity/Assets/Game/Audio/Harrow/`, `Office/OfficeCallAudio.cs`, `docs/tomorrow/audio.md` | 78d8e02, 2faedf5 |
| P8 Polish and phone performance | Not started | — | — |

## Test state (last runs, 2026-10-17 morning)

| Suite | Result |
|---|---|
| Sim | 288/288 (305/305 after D-24: the jump, and every bot plan on the real Harrow Court map) |
| Net | 88/88 |
| pytest | 133 (123 + 10 Blender pipeline) |
| Unity EditMode | 86/86 |
| Emulator `-tomorrowtest` | 32/32 on the first APK |
| Online 2-player check (Mac StoryHostRig host + emulator guest) | Passed, including master hand-over |
| `tools/validate`, `tools/provenance check --strict` (640 files), `tools/secrets_check` | OK |

- **Emulator rerun:** 30/32. The two misses were the test script reading a stale log; the script is fixed but not rerun.
- **Not run since the last changes:** the full Unity PlayMode suite. Rerun it with `scripts/test_unity.sh`.

## Open problems, in priority order

1. **No device run for the Echo yet.** The permission classifier blocked P4's adb and build commands, and I did not bypass it. The owner must allow it or run it:
   ```
   scripts/build_android.sh          # check that the install printed "Success"
   adb shell am start -n <app>/com.unity3d.player.UnityPlayerActivity -e unity "-echotest"
   adb shell screenrecord /sdcard/echo.mp4
   ```
   Then pull the video, `echo_*.png` and `echo_test.json` into `reports/screens/echo/`. The test takes 2–3 minutes.
2. **People look fake.**
   - Plastic, too-even, shiny skin; weak expressions (the mouth barely moves).
   - Oversized collars with jagged white patches at the neck.
   - Hair: Irene's reads as a wig with a bare parting; Dorothy's curlers are a heap; Leonard's hair looks like a cap.
   - Dennis, Ade and Leonard were built before the lid and collar fixes. Rebuild them with `scripts/people_game.sh <id> --from game`.
   - Irene's LOD0 is 26.4k triangles against a 25k target.
3. **Elderly walk speed.** Dorothy and Leonard's motion-capture walks are 0.2–0.33 m/s, but the sim moves people at 1.4 m/s, so their feet slide. Set their sim speed to about 0.4 m/s in data.
4. **UI overlaps seen in the screenshots:**
   - The desk-phone "RINGING" banner overlaps the call/voicemail list (`tomorrow_shell_22_voicemail`).
   - Irene's 3D name tag overlaps the top task line (`tomorrow_shell_15_today_irene`).
5. **Dialogue UI not wired to `PersonView`.** `Focus`, `SetFace` and `SetTalking` exist but the P3 dialogue UI doesn't call them.
6. **Art gaps:**
   - Still greybox: the exterior and harbour backdrop, the roof tanks and motor room, the basement plant.
   - Lobby mailboxes and bathroom basin: scripted but not baked.
   - Living rooms are sparse (no TV, fire or clutter).
   - The mantel clock's hands don't turn.
   - One lightmap bake for all tiers, not one per tier.
7. **Audio unheard.** The synthetic clips most likely to sound fake: the piano in 2A, the Pryces' argument, the baby in 3B, breath on the line, the radio-style phone voices. Mix volumes in the YAML are guesses. People in Today have no footsteps.
8. **Performance not measured** for the golden art and the people. The greybox baseline is in `reports/perf/raw/harrow_*`: up to about 300 draw calls on Mid, 50–140 B allocated per frame in test runs. That is not zero; it's P8 work on the A05s.
9. **Balance.** Bots in co-op win 100% against the Echo; solo, staying for every clue is the risk. Real players will be slower, so judge after a human test.
10. **Smaller items:**
    - The Echo's imitation copy is driven by sim replay, not a full-rate animation stream.
    - The lift car isn't in the snapshot.
    - `PeopleSetup` changed `m_CurrentQuality` 1→2 in `QualitySettings.asset` (committed in e397704); check it's wanted.
    - The Mac has Blender 4.2, but CLAUDE.md says 5.2.
    - P5 edited P3's `StoryActors.cs` (8 lines); review it.

## Uncommitted in the working tree (at handover)

Mostly Unity editor churn from test and build runs, not hand edits:
- material `.mat` files for the people and some shared materials;
- `QualitySettings.asset` and Addressables/PlayAssetDelivery build data;
- `reports/unity_tests_*.xml`, `reports/shader_variants.json`, `reports/builds.md` (P2's APK build rows);
- `reports/screens/online_create.png`;
- `unity/Assets/Tests/EditMode/HarrowStairTests.cs.meta` (Unity-generated, should be committed).

Before committing, review this churn with `git diff --stat`; don't blindly add it all.

## How to resume

1. After the restart:
   - check `df -h /` and `sysctl vm.swapusage`;
   - start `caffeinate` if working unattended;
   - restart the emulator if needed:
     `ANDROID_SDK_ROOT=ANDROID_HOME=/Applications/Unity/Hub/Editor/6000.3.26f1/PlaybackEngines/AndroidPlayer/SDK`, AVD `hollowlaws_android16`, `-no-snapshot`;
   - then `adb shell settings put secure immersive_mode_confirmations confirmed`.
2. Run the tests:
   - `~/.dotnet/dotnet test sim/`
   - `tools/.venv/bin/pytest tools/tests`
   - `tools/validate`
   - `scripts/test_unity.sh`
3. Next work, suggested:
   - (a) the Echo device run and video, once allowed;
   - (b) a second pass on the people;
   - (c) the UI overlaps and the elderly walk speed;
   - (d) clutter and lived-in detail, then perf on the A05s (P8).

## Working rules learned overnight

- **One heavy process at a time:** one Unity and one Blender, and one APK build at a time. Check with `pgrep -x Blender` (`pgrep -f Blender.app` also matches wait loops).
- **Starting Unity restarts adb,** so wait for the device afterwards.
- **A build needs about 12–13 GB free.** Stop below 2 GB (agents used 5 GB). Clean `unity/Library/Bee` and `~/.gradle/caches/*/transforms` after builds. Swap can take 8–10 GB of disk; a restart frees it.
- **Never play sound on the Mac:** batch Unity is muted by `BatchAudioMute.cs`.
- **The usage limit can stop all agents at once** (it happened 02:00–04:50). Resume each one with a message.
- **Owner preferences:**
  - Decisions are asked in chat.
  - The owner judges only real visuals in Unity or on the phone.
  - Never delete anything belonging to the owner's other projects (Rocket, mindrush, art-store).
