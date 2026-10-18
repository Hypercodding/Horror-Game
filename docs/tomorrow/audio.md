# Tomorrow's Files: the sound of Harrow Court (P7)

Presentation only (CLAUDE.md rule 2): nothing here changes a rule or places the Echo. Data in `data/audio/harrow_court.yaml`
(schema `schemas/soundscape.schema.json`, cross-checks `tools/hl/soundscape_check.py`, loaded as
`HollowLaws.Sim.Data.SoundscapeDef`); clips made by `tools/hl/sfx_harrow.py` into `unity/Assets/Resources/HarrowAudio/`.

## What you hear

| | Tomorrow (23:52, the scene) | Today (15:00–18:00, a dry afternoon) | The Deadline (23:10–23:40, the same night) |
|---|---|---|---|
| Basement | the boiler through the walls, cooling pipes, rain under the street; pipe knocks, drips, the building settling | the boiler, running pipes, life above; toilets flushed and steps through the ceiling | the boiler, cooling pipes, the rain faint under the street; knocks, drips, a late toilet |
| Ground | the lobby at night, rain at the street door, the harbour far off; radiator ticks, a wet car passing | the lobby, neighbours through the walls, the dry street through the windows; doors, steps upstairs, the lift, a passer-by on the pavement, children out of school far off, a dog | the lobby at night, rain at the street door, neighbours faint; radiators, steps above, a late car on the wet street, the last bus pulling away |
| Flats (1-3) | a dead-night room tone, rain on the windows; radiators, pipes, settling, a ship's horn | room tone, life through the walls, the street far off; doors, steps above, a toilet, a vacuum next door, the lift, a radio through a wall, children, a dog | night room tone, a quiet TV through a wall, rain on the windows; radiators, a door, steps above, settling |
| Roof | rooftop wind, rain, the harbour wall and a far town; gusts rattling a frame, the ship's horn, a far siren | wind, the day street below, the harbour; gusts, the ship's horn, a far siren, children, a dog | wind, rain, the harbour at night |

The Deadline's beds (`stages: [deadline]`) come before the afternoon's in the YAML; the afternoon beds have no `stages`
and are the fallback for `state.today` (the validator wants one stage-less bed per floor and state). Unity already picks
by `StoryMatch.Stage` (`Soundscape.Bed(..., HarrowSounds.StageName(m.Stage))`). The televisions (lounge, the Pryces)
are positional loops marked `stages: [deadline]`: in the afternoon nobody has one on. `HarrowAmbience.PlaceEmitters`
must test `Soundscape.EmitterPlays(e.Def, _state, _stageName)` instead of the states alone (until then the TVs also
play in the afternoon). Rain at night is kept: Tomorrow (23:52, the same night) has it.

**Cut 2026-10-17** (`tools/hl/sfx_harrow_day.py`, registered after every older recipe with its own seeds, so a full run
leaves the older clips as they were and `--only` builds the same files as a full run):
- `amb_street_day` (roof) / `amb_street_day_in` (lobby, flats; low-passed 1.8 kHz, through glass): 344 Audio's UK
  residential street (light distant traffic) with West Wolf DT03's far town and birds. They replace `amb_port_city`
  in the afternoon beds (the port at night stays a file, no bed uses it now).
- `os_children_street_0/1` (outside): 344 Audio's school yard, 16 s each, low-passed 1.4 kHz and placed far: shrieks and
  laughter, no words. Also a cue `sound.children_street` (lobby, 40 m) so an `event.school_out` can go back into the
  case's timeline (not added: data/scenarios was out of this change's scope).
- `os_passerby_street` (outside, ground floor): Kenney concrete steps along the pavement and away.
- `os_dog_far_0/1` (outside): synthesised barks a few streets off. `os_radio_through_wall` (flats, `life`): an invented
  light-music tune (seeded progression, no existing song) on a transistor radio through a party wall.
- `os_bus_late` (outside, the Deadline's ground bed): synthesised air brakes, a diesel pulling away through a gear change,
  tyre hiss on the wet road; the doors a Kenney impact.
- `cue_door_chain` (`sound.door_chain`): Kenney latch and creak, InspectorJ's chain pitched up, the door brought up
  short. `cue_cap_lifted` (`sound.cap_lifted`): synthesised foil crinkle and the edge springing free, the pint lifted
  from the crate (Kenney glass, quiet). Through a wall the cap is almost gone (by design: you have to be near).

## Harker's hunt (HarrowHuntMusic)

There was no chase music in Today or the Deadline. `Game/Audio/Harrow/HarrowHuntMusic` (added by the installer) plays
a layer while anyone with a `hunt` is at it: his flag holds (case 1 `harker_searching`) = searching; the sim's
`HuntTarget` set (he sees a Warden with his sheets) = chasing. Distance is the sim's (floors count, plus 4 m a floor)
from the nearest hunter to your Warden: 0 at 18 m, 1 at 2.5 m. A level, never a direction.

| layer (2D loop) | searching | chasing | near (closeness k) |
|---|---|---|---|
| `hunt_drone` low strings D1 D2 A2 + a rubbing Eb2, a little Atrox drone | 0.32 | 0.55 | - |
| `hunt_pulse` heartbeat lub-dub (80 bpm) + a pressed contrabass | 0.12 | 0.30 | up to 0.6 (k^2), pitch to 1.4 (~112 bpm) |
| `hunt_close` Shepard-Risset rising tremolo strings (never arrives) | 0.22 k^2 | 0.55 k | Mid tier and up only |

In 0.8/s, out 0.18/s (the silence after is earned). Stings (one 2D voice): `hunt_spotted` on `hunting` you (at most
every 8 s), `hunt_caught` on `caught` (full if it is you, 0.55 else) and the layer out for 6 s, `hunt_lost` on
`hunt_end` (the time jump) or `recovered` (he has the sheets back) and the layer out for 4 s; if his flag still holds
after the jump he searches again and the search level comes back. Voices: Low 2 loops + 1 sting (the soundscape's
`beds` budget below 3 drops the rising layer), Mid and up 3 + 1; silent layers are stopped. No allocation per frame
(PlayMode `HarkersHuntHasItsMusicAndAllocatesNothingPerFrame`). Tuning is in the component (presentation constants),
not in `data/audio` (the soundscape schema and `SoundscapeDef` have no hunt section).

## Levels (measured, not heard)

Nobody here can listen: the levels were measured (Python, the WAVs as written). Beds sit at -28 to -30 dBFS RMS like the
older beds (`amb_street_day` -28 RMS / -10.5 peak, `amb_street_day_in` -30 / -12), one-shots peak at -4 to -6 dBFS
(children -6 peak / -21..-23 RMS, dog -6 / -20..-23, radio -6 / -23, bus -5 / -20, passer-by -6 / -38, chain -4 / -33,
cap -6 / -33, the same as the bottle clink they replace), nothing clipped. Hunt: drone -24 RMS / -8.6 peak, pulse -19.5 /
-3, close -26 / -15.7, stings -1.5 to -6 peak. At the layer's loudest (0.55, 0.6, 0.55) the music's worst-case peak sum
is about -3 dBFS before the building's beds (each -30 RMS x 0.1-0.5): listen for the pulse against footsteps on the
device and pull `PulseNear` down if it masks him.

Zones add a room's own layer (boiler room, stair core with or without the lift, corridors, motor room, darkroom).
Positional loops (nearest win, muffled through a wall or floor): the boiler, laundry and basement tubes (failing in
Tomorrow), the lift motor, the lobby and Mrs Rook's clocks (Today), fridges, the lounge TV and the Pryces' TV.
Tomorrow's beds and one-shots marked `ducks` fall to 25 % when the Echo is within 9 m on your floor (the building holds
its breath); the room tone stays.

Case cues (Today/Deadline timeline `sound.*`): played from the event's room, muffled through walls (1.5 kHz) or floors
(500 Hz). Stingers at each stage start. Footsteps by surface: terrazzo (lobby, stairs), lino (corridors, kitchens,
baths), parquet (flat halls, living rooms, bedrooms), concrete (basement, roof, risers). The Echo Law's clocks tick
with a recorded wall clock and play a run-down (last ticks slowing, the wheel spinning free) when they stop.

Office phone (D-23): the GPO bell; under a call the line (rain, hiss, crackle), under a voicemail the cassette; each
spoken line plays its speaker's radio-style line sound (noise shaped like a voice through a 1960s telephone band, no
words); bracketed lines play their cue (breath, static, beep, line dead, kitchen down the line...).

## Unity

`Game/Audio/Harrow/`: `HarrowAudioInstaller` (adds the four below to any story stage whose map has a soundscape),
`HarrowAmbience` (beds with crossfades, zones, emitters, one-shots, duck), `HarrowCueAudio` (case cues, stingers),
`HarrowFootsteps` (swaps FootstepAudio's clips by surface), `HarrowHuntMusic` (Harker's hunt, above), `HarrowSounds`
(clip cache). `Office/OfficeCallAudio`
(listens to `OfficeStory.LineShown/CallEnded`). `Editor/HarrowAudioImport`: mono; > 5 s Vorbis compressed in memory at
32 kHz, loaded in the background; short clips ADPCM decompressed on load. Voices per tier from the data: Low 2 beds (+2
fading), 2 loops, 2 one-shots. No allocation per frame (PlayMode test).

## Sources and honesty

Recorded (Sonniss GDC 2023, Kenney CC0): room tones, corridor and stair tones, boiler, pipes, rain, wind, harbour, port,
neighbours (people in a room, through a wall), fluorescent hum, the rotary dial, clocks, doors, toilet, vacuum, bottles,
footsteps, knocks, latches; the day street, the school yard, the door chain. Synthesised (own work), flagged `synthetic` in provenance: the telephone bell, the door
buzzer, the lift motor run, fridge, sirens, ship's horn, drips, car pass, tape and line noise, stingers' sub layers,
the hunt music (strings, heartbeat, Shepard riser, stings; a little Atrox drone under the bed), the bus, the foil cap,
and the ones that may not convince up close: the piano nocturne, the Pryces' row, the baby, the breath, the
radio-style voices, the radio's tune and the dog (all heard only through a wall, a ceiling, a telephone line or far off). Lino steps are derived (carpet plus
a dulled concrete heel), not recorded on lino.

Rebuild: `tools/.venv/bin/python -m tools.hl.fetch_harrow_audio` (once, ~660 MB into git-ignored `audio_incoming/`),
then `tools/.venv/bin/python -m tools.hl.sfx_harrow --log` (about 4 minutes; the older clips are deterministic only as a
full run, the 2026-10-17 ones also alone: `--only amb_street_day,os_children_street,os_passerby,os_dog_far,os_radio,os_bus_late,cue_door_chain,cue_cap_lifted,hunt_`).

## Tomorrow's unease (2026-10-18)

Owner verdict on Tomorrow: "readable but still not frightening". A scripted layer of sudden incidents, data in
`data/scenarios/case1_kitchen_2b_unease.yaml` (schema `schemas/story_unease.schema.json`, checks `tools/hl/unease_check.py`),
scheduled in the sim (`Story/UneaseScheduler.cs`, `UneasePlaces.cs`, `StoryMatch.Unease.cs`: seeded `Rng.For(seed,"unease")`,
whole ticks, once each, a tension curve, beats on entering a room or reading a clue, held near the Echo / around Irene's echoes /
after "understood") and emitted as `unease` story events (detail `id presentation room x y floor ref`), so online phones agree.
Staged by `unity/Assets/Game/Story/Unease/` (installer, presenter, lamp, steps, shadow, shake); hooks added:
`HarrowAmbience.Hush`, `LiftView.Shudder`. New clips (`tools/hl/sfx_harrow_unease.py`, provenance logged, unheard):
`inc_lamp_die`, `inc_door_slam`, `inc_clock_tick`, `inc_lift_bell`, `inc_radio_on`, `inc_floor_creak`, `inc_breath_close`;
the steps above reuse `step_parquet_0..4`. Rebuild: `tools/.venv/bin/python -m tools.hl.sfx_harrow --only inc_ --log`.
