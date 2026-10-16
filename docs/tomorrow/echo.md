# Tomorrow's Files: the Echo (P4)

The threat in *tomorrow* (research/31 §6, §11 P4). Rules in `sim/` and `data/`; Unity only presents them
(`unity/Assets/Game/Echo/`). It obeys the honest-monster rules of CLAUDE.md rule 4 like the Matron: it only knows what it
sees and hears, the director only nudges it (aggression, area hints, unlocks, backstage), attacks wind up for at least
0.6 s, and it never appears anywhere.

## What it is (data/bodies/echo.yaml)

| | |
|---|---|
| Moves | `moves: structure`: on a floor it walks doors like anyone; **between floors it never takes the stairs**. It climbs the lift shaft (pit to motor room), the dumbwaiter, the rubbish chute (down only) and the 1B wall cavity, by the openings `data/maps/harrow_court.yaml` gives the `echo` walker (painted-shut hatches never). |
| In a shaft | It sees nothing, nobody can see or watch it, it hears (muffled ×0.7). It climbs at 1.6 m/s (Vec2 distance: floors weigh 4 m), and makes a sound every 1.5 s. |
| Coming out | At the far opening it **knocks for 0.9 s** (`emerge_windup_s`, schema minimum 0.6, the code never less than 0.6), then comes out of that hatch. If a Law shuts the room meanwhile, it turns back (or waits in the shaft and tries again). If its way goes on through the same shaft, it climbs on instead of coming out (a knock that goes away). A lunge never enters a shaft. |
| Rests | When it has had nobody in mind for 75 s, and when the director sends it back, it goes to rest in the lair rooms: the **lift pit (B)** or the **lift motor room (R)**, whichever is farther from the Wardens. |
| Senses, attacks | The provisional P1 values, kept: grab 0.9 s windup (down), swipe 0.7 s (injure). |

Events (`Match.Emit`, passed on as story events so they reach every phone; detail ends with `x y h`, h in storeys):

| Event | Detail | Presentation |
|---|---|---|
| `echo_enter` | `link node x y h` | the hatch slides open; it goes in |
| `echo_travel` | `kind link - x y h` | cable creak (lift), rope (dumbwaiter), rattle (chute), scrape (cavity), placed in the shaft |
| `lift_rattle` | `link.lift <car height>` | the stuck car shudders as it climbs past |
| `echo_windup` | `link node x y h` | the hatch knocks and rattles; a darker shape in the opening |
| `echo_emerge` | `link node x y h` | the hatch swings open; it is out |
| `echo_turned_back` | `link node x y h` | a knock, then it goes away (a ticking clock in that room) |
| `imitation_start/line/end` | see below | the copy of a teammate, its radio bursts |

## The Echo's Laws (data/laws, docs/laws.md)

Case 1 chooses `[law.repeats_victims_route, law.cannot_cross_ticking_clock, law.blind_in_reflected_light]`; the last is the
hidden third Law (it shows at 5.5 min, `director.tomorrow`: every mirror fogs, then clears). Each has test hints, clue
text (physical 0.5 + document 0.4 to search, a 0.6 behaviour clue to witness), YAML tests, and a bot counter.

| Law | Rule (module) | Counter | Cost |
|---|---|---|---|
| **It repeats the victim's last movements.** | When one of the case's echoes plays, it is drawn to that echo's room (a goal room it walks at its own pace, through the shafts it may use) and stands there for 14 s after it; while it repeats her, anyone farther than 5 m is not its business. Her echo calls it out of a rest. (`repeats_victims_route`) | Learn her timings: the kitchen from 0:40 to about 2:45, the stair hatch at 3:10, the hall at 4:20 and 6:40. | That is where the evidence is. Within arm's reach you are still its business. |
| **It cannot cross a threshold where a clock is ticking.** | A room whose clock ticks is shut to it, doors and hatches both ways (`DoorPassable`, `LinkPassable`, `CanEnterRoom`). Every clock stopped at 23:20 except Mrs Rook's; **WIND THE CLOCK** (1.5 m) makes one tick for 75 s. (`cannot_cross_ticking_clock`) | Wind the clock of the room you work in before you start. | Winding is heard (0.3), it can wait outside, and if it is inside you shut it in with you. |
| **It cannot see you in reflected light.** | In a hall mirror's light (1.4–1.6 m in front, torch on or a room not dark) or the darkroom under the red safelight (**SAFELIGHT ON**, 90 s), its sight is zero. (`blind_in_reflected_light`) | Step into a mirror's light when it comes; switch on the safelight. | Four mirrors, one safelight; it still hears every step. |

The scene's fixtures are the case's dressing (`stages.tomorrow.fixtures`, validated against the map; `fixtures_require`
on the Laws): clocks in the 2B kitchen, the 2B living room, Mrs Rook's hall (ticking), the lobby desk, the porter's
living room, the laundry, Mr Hurst's piano; mirrors in the lobby, the Vales' hall, Mrs Rook's hall, Harker's hall; the
safelight in 3D's darkroom. The Echo's Law clues lie only in the scene's rooms (`law_clue_rooms`), with two decoys.

## The victim's echoes

The 13 echoes of case 1 play in order at their times (`echo` events: actor = room, detail = presentation key), each with a
place in its room (`pos`: the chair, the tap, the kettle, the hatch...). With `law.repeats_victims_route` they are also the
Echo's route: following them leads you toward it, which is the point (fair tension: you hear where it will be).

## "Understood too much" and the end of the scene

- On the third key clue: `understood_too_much`, the Echo wakes (`Match.WakeEntity`) and is **roused** (`Brain.Roused`: it
  no longer keeps its distance; a budget, never a position). Then the `understood_sounds` play as `understood_cue` events,
  timed and placed: the buzzer and the street door in the lobby, wet steps, the stair light, steps climbing G → 1 → 2, the
  light going off, and the steps stopping on the case floor's landing. Nobody arrives.
- **Leaving vs staying is a real choice.** Leaving by the lobby keeps every clue read. If the scene ends any other way
  (everyone taken, or time), the clues read *after* it noticed you are lost (`clues_lost`); what you read before it noticed
  you is kept.

## The imitation (co-op; solo decided)

Once a case, out of everyone's sight, after 2:30, it may wear a Warden: it walks a 6–14 s stretch of the route that Warden
really walked at least 15 s ago (`Match.Trails`: 2 samples a second of the last minute, quantised to centimetres, the only
thing it can repeat), starting within 2 m of where it stands. Co-op: the Warden worn is at least 10 m away (the copy is
out of place). It never goes faster than its own top speed: when the Warden ran, the copy falls behind (wrong timing). A
Warden within 2.5 m drops the mask; it never attacks masked. Its recorded radio bursts (a voice level over 0.25: never
audio, CLAUDE.md rule 5) replay as `imitation_line`; the presentation plays a burst of static and murmur, the first one
twice (a repeated line). The copy has no torch beam.

**Solo (decided):** it wears the player's own past (a stretch walked at least 35 s ago). Seeing yourself walk where you
walked is a scare, not a trick; the tells are the same.

## Presentation (Unity, greybox; the hero look is P6)

`EchoInstaller` puts three components on a Tomorrow stage (no edits to the stage's code):
- `EchoView`: no body by default; a near-black shape when it is on you (chase or a windup within 8 m) and in the hatch it
  knocks at; hatch panels that rattle through the windup and swing open; the stuck lift car shudders; bulbs near it on
  its floor flicker; the imitation copy (crew colour and name, no torch); it hides the story's stand-in capsule.
- `EchoAudio`: every event above as a 3D sound in its place; its steps a beat late while it chases.
- `EchoFixtures`: clocks (ticking ones tick and move), mirrors, the safelight (a red light when on); the WIND THE CLOCK /
  SAFELIGHT ON prompt sends `StoryCommandKind.UseCounter` (online too).
- Sounds: `tools/hl/sfx_echo.py` (own synthesis) → `unity/Assets/Resources/Echo/`, provenance logged.
- `-echotest`: a device run that waits in the 2B kitchen for her echoes and the Echo, then the stair core and the mirror.

## Balance (reports/balance_tomorrow.md, `tools/run_match --tomorrow --sweep --seeds 30`)

Bots: 0 read fast and never run (P1); 1 run (by the stairs, which it cannot take); 2 also learn its Laws; 3 also use them.
A win is leaving with the three key clues.

| | leave once understood | stay for every clue |
|---|---|---|
| Solo, runs (1) | 93 % | 80 % |
| Solo, learns only (2) | 50 % | 23 % |
| Solo, learns and uses (3) | 93 % | 40 % |
| Two, learns and uses (3) | 100 % | 100 % |
| Four, learns and uses (3) | 100 % | 100 % |

Reading: learning costs time in the scene (2 is the worst); using what you learnt pays it back (3). Staying for every clue
alone is the real risk (40 %, 2.9 clues lost on average when taken). Co-op is safe for bots that never get lost; people
will be slower. Downs per scene (skill 3, leaving / staying): solo 0.9 / 2.5, two 0.6 / 0.9, four 0.2 / 0.7. The
imitation fires in 0–57 % of scenes (most when one or two stay long; it needs a stretch of someone's route next to it,
out of sight, after 2:30).

## Tests

`sim/HollowLaws.Sim.Tests/Story/EchoTests.cs` (on the real Harrow Court): structure travel honest over three seeds
(floors change only in a shaft, no jumps, only openings its walker may use, every emerge after a ≥ 0.6 s knock at that
hatch, attacks wound up ≥ 0.6 s and never from a shaft, nobody sees it in a shaft), the director never moves it in a shaft,
a snapshot taken with it in a shaft runs on identically, determinism, her echoes draw it to the kitchen and on along her
route, a wound clock keeps it out and then lets it in, the hall mirror and the safelight, the 13 echoes in order with their
places, the understood sounds, leaving vs being taken, the imitation repeats only the recording (and solo wears you), once
a case, and bots that learn and use its Laws survive more often than bots that only learn. Law YAML tests: 7.
Unity: `EchoPresentationTests` (EditMode).

## Not done in P4

- Hero art (P6): the Echo has no modelled body; the copy is a stand-in capsule; hatches are panels over the baked holes.
- The copy is driven by the sim's replay of the recorded trail (2 samples/s), not by the teammate's full-rate animation
  stream; limbs are not animated.
- The lift car's own state is not in the match snapshot (it is stuck in tomorrow; nothing moves it in the scene).
- Bulb flicker swaps the bulb's material: the baked lamps themselves cannot flicker.
- The radio burst is a fixed synthetic clip, not shaped by the recorded loudness.
