# Tomorrow's Files: the sound of Harrow Court (P7)

Presentation only (CLAUDE.md rule 2): nothing here changes a rule or places the Echo. Data in `data/audio/harrow_court.yaml`
(schema `schemas/soundscape.schema.json`, cross-checks `tools/hl/soundscape_check.py`, loaded as
`HollowLaws.Sim.Data.SoundscapeDef`); clips made by `tools/hl/sfx_harrow.py` into `unity/Assets/Resources/HarrowAudio/`.

## What you hear

| | Tomorrow (23:52, the scene) | Today (15:00–18:00, a dry afternoon) | The Deadline (23:10–23:40, the same night) |
|---|---|---|---|
| Basement | the boiler through the walls, cooling pipes, rain under the street; pipe knocks, drips, the building settling | the boiler, running pipes, life above; toilets flushed and steps through the ceiling | the boiler, cooling pipes, the rain faint under the street; knocks, drips, a late toilet |
| Ground | the lobby at night, rain at the street door, the harbour far off; radiator ticks, a wet car passing | the lobby, neighbours through the walls, the town and port as a far hum; doors, steps upstairs, the lift | the lobby at night, rain at the street door, neighbours faint; radiators, steps above, a late car on the wet street |
| Flats (1-3) | a dead-night room tone, rain on the windows; radiators, pipes, settling, a ship's horn | room tone, life through the walls, the town far off; doors, steps above, a toilet, a vacuum next door, the lift | night room tone, a quiet TV through a wall, rain on the windows; radiators, a door, steps above, settling |
| Roof | rooftop wind, rain, the harbour wall and a far town; gusts rattling a frame, the ship's horn, a far siren | wind, the harbour and the port by day; gusts, the ship's horn, a far siren | wind, rain, the harbour at night |

The Deadline's beds (`stages: [deadline]`) come before the afternoon's in the YAML; the afternoon beds have no `stages`
and are the fallback for `state.today` (the validator wants one stage-less bed per floor and state). Unity already picks
by `StoryMatch.Stage` (`Soundscape.Bed(..., HarrowSounds.StageName(m.Stage))`). The televisions (lounge, the Pryces)
are positional loops marked `stages: [deadline]`: in the afternoon nobody has one on. `HarrowAmbience.PlaceEmitters`
must test `Soundscape.EmitterPlays(e.Def, _state, _stageName)` instead of the states alone (until then the TVs also
play in the afternoon). Rain at night is kept: Tomorrow (23:52, the same night) has it.

**Still to cut** (not made: clips land in `unity/Assets/Resources/HarrowAudio/` and need `tools/hl/sfx_harrow.py` and a
listen): the recordings are already in `audio_incoming/` (`West Wolf - Distant Cities And Morning Parks` for a dry
daytime street with birds, the town bed's daytime part that `harbour()` keeps out; `West Wolf - Quiet School Ambiences`
for children; `InspectorJ - Essentials 04 Chains` for a door chain).
- `amb_street_day` (loop): dry traffic far off, birds, a bus; replaces `amb_port_city` in the Today beds.
- `os_children_street` (one-shot, outside): school out about 15:35; then an `event.school_out` with `sound.children_street`
  can go back into the case's timeline (it was taken out because no clip exists).
- `os_dog_far`, `os_radio_through_wall` (one-shots, `life`): the afternoon flats.
- `os_bus_late` (one-shot, outside): the last bus pulling away, for the Deadline's ground bed (now a wet car).
- `cue_door_chain`: Mrs Rook's chain (`sound.door_chain`, now a door through a wall); `cue_cap_lifted` (`sound.cap_lifted`,
  now the bottle clink, quieter).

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

`Game/Audio/Harrow/`: `HarrowAudioInstaller` (adds the three below to any story stage whose map has a soundscape),
`HarrowAmbience` (beds with crossfades, zones, emitters, one-shots, duck), `HarrowCueAudio` (case cues, stingers),
`HarrowFootsteps` (swaps FootstepAudio's clips by surface), `HarrowSounds` (clip cache). `Office/OfficeCallAudio`
(listens to `OfficeStory.LineShown/CallEnded`). `Editor/HarrowAudioImport`: mono; > 5 s Vorbis compressed in memory at
32 kHz, loaded in the background; short clips ADPCM decompressed on load. Voices per tier from the data: Low 2 beds (+2
fading), 2 loops, 2 one-shots. No allocation per frame (PlayMode test).

## Sources and honesty

Recorded (Sonniss GDC 2023, Kenney CC0): room tones, corridor and stair tones, boiler, pipes, rain, wind, harbour, port,
neighbours (people in a room, through a wall), fluorescent hum, the rotary dial, clocks, doors, toilet, vacuum, bottles,
footsteps, knocks, latches. Synthesised (own work), flagged `synthetic` in provenance: the telephone bell, the door
buzzer, the lift motor run, fridge, sirens, ship's horn, drips, car pass, tape and line noise, stingers' sub layers,
and the ones that may not convince up close: the piano nocturne, the Pryces' row, the baby, the breath and the
radio-style voices (all heard only through a wall, a ceiling or a telephone line). Lino steps are derived (carpet plus
a dulled concrete heel), not recorded on lino.

Rebuild: `tools/.venv/bin/python -m tools.hl.fetch_harrow_audio` (once, ~555 MB into git-ignored `audio_incoming/`),
then `tools/.venv/bin/python -m tools.hl.sfx_harrow --log` (about 4 minutes; deterministic only as a full run).
