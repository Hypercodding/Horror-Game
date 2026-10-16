# Harrow Court greybox (Tomorrow's Files P2)

What phase P2 of `research/31_TOMORROWS_FILES.md` §11 built, how to rebuild and test it, and what it does not do yet.

## One source of numbers

```
tools/hl/harrow_layout.py  ── the plans' numbers (footprint, corridor, core, stair, lift, shafts, flats, rooms)
   ├── tools/hl/harrow_plans.py  -> docs/tomorrow/plans/plan_*.svg
   └── tools/hl/harrow_map.py    -> data/maps/harrow_court.yaml + docs/tomorrow/map.md (room ids)
                                       └── unity/Assets/Editor/Harrow/HarrowBuilder -> 14 scenes
                                                                                  └── data/obstacles/harrow_court.yaml
```

`tools/tests/test_harrow_map.py` fails if the yaml or the room list is not what the layout generates. Room ids, levels
(B..R = floors 0..5) and conventions: `docs/tomorrow/map.md`.

## Sim (sim/HollowLaws.Sim/World)

- **Dog-leg stairs.** A stair door joins the lower floor's flight top (`pos`) to the upper floor's flight start
  (`pos_b`) across the half landing; a solid spine between the flights makes walkers go round by the landing. Each stair
  door carries `travel_m` (the slopes beyond their runs + the half landing, 2.52 m): its route cost (`Door.HopCost`).
- **Typed walkers** (`Walker`: player, person, echo). Doors may list `walkers` (stairs: players and people). Links
  (`WorldMap.Links`): `link.lift` (stops G–3 for riders, the pit and the motor room for the Echo), `link.dumbwaiter`
  (only 2B's kitchen hatch and the stair-wall core hatches open), `link.chute` (one way down to the bin store),
  `link.cavity_1b` (1B kitchen ↔ the lift shaft). `FindRoute` routes a walker through what it may use; with no links it is
  exactly `FindPath` (tested on Saltmarsh).
- **LiftCar**: deterministic (whole mm, whole ticks): calls, gate shut/open, travel at 0.4 m/s, dwell; jammed between two
  stops. **LinkState** applies a map state: `state.today` (works) / `state.tomorrow` (stuck between 1 and 2, tape on 2B).
- Tests: `sim/HollowLaws.Sim.Tests/HarrowMapTests.cs` (reachability by stairs, locked flats, links' rooms, walker
  permissions, lift, no route through walls/solids walked with the furniture, stair cost, sockets).

## Unity

- `HarrowBuilder` (menu *Hollow Laws/Maps/Build Harrow Court greybox*, or
  `Unity -batchmode -nographics -projectPath unity -executeMethod HollowLaws.EditorTools.Harrow.HarrowBuilder.BuildFromCommandLine [-nobake]`):
  per state a **core** scene `Assets/Maps/Harrow/<state>/Harrow_<state>_Core.unity` and six **level** scenes `..._L0`..`_L5`.
  Geometry `HarrowGeometry`, dressing `HarrowDressing`, lift `HarrowLift`, shared meshes in `Assets/Maps/Harrow/Generated`.
  Editor pictures: `...HarrowBuilder.CaptureFromCommandLine` (needs the GPU: no `-nographics`) ->
  `reports/screens/harrow_greybox/editor_*.jpg`.
- Runtime (`Assets/Game/Harrow`): `HarrowRuntime` (map + LinkState ticked at 20 Hz), `HarrowStreamer`, `LiftView`,
  `HarrowWalkTest`.

### Streaming (research/31 §3.2)

- Each level is its own Addressables **scene** (keys `map.harrow_<state>_l0`..`_l5`); the core scene (stairwell, lift
  shaft and car, the player, the sim adapter) is what `SceneFlow`/`Boot` load as the map (`map.harrow_<state>`) and it
  stays loaded. All 14 scenes share one group and bundle, `Map_Harrow` (a dev map, left out of release builds): with a
  bundle per scene the kit's textures were repeated in each (14 × 50–80 MB, a 2.2 GB APK). A bundle is read lazily, so
  loading one section reads only that scene and what it uses.
- `HarrowStreamer` keeps the player's floor and the floors either side loaded (radius 1), loads nearest first, one at a
  time, and unloads (releasing the bundle) anything two floors away. The player is held still until its floor and the
  neighbours are in. When the core unloads it takes the levels with it.
- Each scene's lightmaps are baked alone (greybox resolution 5 texels/m). Shadows of the floor above are therefore not
  in a level's bake; P6 decides whether to bake neighbours together.
- Memory is logged on every load/unload (`[HarrowStream]`, Unity's own counters); the device's PSS comes from
  `adb shell dumpsys meminfo`.

### States

| | today | tomorrow |
|---|---|---|
| Lamps | every room by its light level (baked) | dark; dim lamp in the lobby, 2B's kitchen, the 2nd-floor corridor |
| Lift | works (call at a landing gate, button in the car) | jammed between floors 1 and 2, gates shut |
| 2B front door | shut | ajar behind police tape |
| Grade | evening, low contrast | night, fog, heavier grain/vignette |

## How to open it

- Launch flag: `adb shell am start -n com.hollowlaws.game/com.unity3d.player.UnityPlayerGameActivity -e unity '-map harrow -state today'`
  (`tomorrow` is the default).
- Office (development builds that carry the map): two small links bottom right, *DEV · HARROW TOMORROW / TODAY*.
- Walk test: add `-harrowtour` (climbs B→R on foot, rides/checks the lift, a picture of three rooms per level, frame
  times and memory per level; `harrow_tour_<state>.json` + PNGs in the app's files folder).

## Not done here (later phases)

- Art (P6): every surface is the kit's photoscan materials on boxes; furniture is blocks; no props, no exterior, no
  harbour backdrop; door leaves are the Saltmarsh kit's.
- Occlusion culling per flat (doors as portals) is not baked; light probes are not placed (moving things take ambient).
- People, the Echo, clues and the case flow (P3–P5): the scenes only carry the map and the lift.

## Perf baseline (2026-10-17, emulator — not a phone)

`scripts/harrow_tour.sh <state> <tier>` on the Android emulator (`sdk_gphone64_arm64`, 4 GB, the Mac's GPU) with
`-perf`. The emulator is not an A05s: its frame times follow the Mac's load (load average 9–14 during these runs, other
agents building) and vsync caps them at 33.3 ms. GPU time, draw calls, triangles and memory are the useful numbers;
the A05s pass is P8. Raw sessions: `reports/perf/raw/harrow_*`; tour results and pictures:
`reports/screens/harrow_greybox/device/` (`t0_` Low, `t1_` Mid).

| Run | Climb B→R on foot | Lift | Frame median / worst p95 (ms) | GPU median / max (ms) | Draw calls median / max | Triangles median / max | PSS at the end | Unity allocated |
|---|---|---|---|---|---|---|---|---|
| tomorrow, Low | 5/5 floors OK | stuck at 7.5 m (between 1 and 2) | 33.3 / 1033 (host load) | 5.9 / 12.0 | 111 / 190 | 15.5k / 40k | 342 MB | 157–158 MB |
| tomorrow, Mid | 5/5 OK | stuck | 33.3 / 66.7 | 5.5 / 11.0 | 165 / 269 | 28k / 65k | 351 MB | 157–158 MB |
| today, Low | 5/5 OK | G → 3 in 28.6 s, rider carried | 33.3 / 1033 (level load) | 7.1 / 9.8 | 101 / 200 | 21k / 65k | 345 MB | 157–159 MB |
| today, Mid | 5/5 OK | G → 3 in 28.7 s | 33.3 / 300 | 7.2 / 13.1 | 129 / 298 | 29k / 93k | 355 MB | 157–168 MB |

- Memory stays flat while levels stream in and out (Unity allocated 156–168 MB whichever floors are loaded); PSS
  342–355 MB, under the 450 MB Low target of research/31 §3.2. A level loads in about 100 ms (the first, with the bundle,
  420 ms).
- Draw calls (up to ~300 on Mid) are high for a greybox: the kit doors are many objects and nothing is occlusion culled.
  Static batching is on; occlusion culling per flat is the P6/P8 fix.
- GC: 50–140 bytes a frame on average, spikes to ~0.5 KB, in these test runs (the walk test logs and keeps lists, the
  HUD prompts); the zero-allocation check on gameplay frames belongs to P8 with a real phone.
