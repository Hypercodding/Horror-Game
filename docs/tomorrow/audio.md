# Tomorrow's Files: the sound of Harrow Court (P7)

Presentation only (CLAUDE.md rule 2): nothing here changes a rule or places the Echo. Data in `data/audio/harrow_court.yaml`
(schema `schemas/soundscape.schema.json`, cross-checks `tools/hl/soundscape_check.py`, loaded as
`HollowLaws.Sim.Data.SoundscapeDef`); clips made by `tools/hl/sfx_harrow.py` into `unity/Assets/Resources/HarrowAudio/`.

## What you hear

| | Tomorrow (23:52, the scene) | Today / the Deadline (15:00–18:00 afternoon, then 23:10 on; alive) |
|---|---|---|
| Basement | the boiler through the walls, cooling pipes, rain under the street; pipe knocks, drips, the building settling | the boiler, running pipes, life above; toilets flushed and steps through the ceiling |
| Ground | the lobby at night, rain at the street door, the harbour far off; radiator ticks, a wet car passing | the lobby, neighbours through the walls, rain; doors, steps upstairs, the lift running in the core |
| Flats (1-3) | a dead-night room tone, rain on the windows; radiators, pipes, settling, a ship's horn | room tone, life through the walls, rain; doors, steps above, a toilet, a vacuum next door, the lift |
| Roof | rooftop wind, rain, the harbour wall and a far town; gusts rattling a frame, the ship's horn, a far siren | the same with the port at night (city hum) |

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
