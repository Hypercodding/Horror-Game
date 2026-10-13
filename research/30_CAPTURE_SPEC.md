# 30 — The Matron's capture: research and spec (2026-10-13)

Owner, after a phone test: the attack is "boring, not scary, very odd". This is the research-backed redesign. It is presentation only: the sim still raises `attack_windup` (at least 0.6 s, the honest monster rule), then `attack_hit` or `attack_miss`.

## Why the current capture reads as odd
1. It snaps straight to FOV 38 with no physical contact, so it reads as a camera cut, not a grab.
2. The string riser telegraphs a movie scare.
3. Slasher-hit and crunch sounds are weapon vocabulary, and she is a ghost with no weapon.
4. Fading to black relaxes the player. Frictional's Thomas Grip: "watching a gory cutscene ain't scary, it makes you relax."

## Spec
**Windup (follows the sim's length)**
- She stops dead; the stillness is the telegraph. Her head snaps up and tilts about 20°, and her arms lift.
- Lights within about 4 m flicker once and dim. Vignette rises 0 → 0.25.
- Audio: a sharp wet inhale panned to her position. Everything except her ducks about −18 dB and is low-passed.
- Haptic: one soft double pulse.

**Miss**
- She lunges through the space, her hand slams the wall or door frame (plaster dust), and she hisses.
- The camera nudges 2° away, with a medium haptic tap. Ambience snaps back up.

**Hit**

| t (s) | Beat | What happens |
|---|---|---|
| 0.00 | Contact | One desaturated flash frame. Her hand enters from the screen edge. Hard mute of everything for 150 ms. One heavy haptic. |
| 0–0.35 | Yank | The camera is pulled 0.4 m toward her (FOV 60→38, roll 8°) and forced onto her head with a little overshoot. Input is locked. Sounds: a grab, the player's gasp. Rumble ramps up. |
| 0.35 to 0.85–1.45 (random) | The stare | Her head is 35–45 cm away, mostly hair. Slow tilt and sway. Chromatic aberration and grain ramp up, with small jitter. Near silence: her wet breath and a 50–80 Hz drone. Haptic pulses follow her breath. |
| then 0.3 | The glimpse | The hair parts to show one milky eye and part of the mouth. Her jaw drops past human range. 2–3 stutter frames and a film burn. A four-layer scream: hers, a −5 semitone copy, a 2–4 kHz distorted layer for phone speakers, and a body thump. Continuous haptic. |
| about +0.4 | Cut | Hard cut to black mid-scream, with no fade. True silence for 0.4 s, then faint tinnitus. |
| +0.8 | Aftermath | A cold period caption (a ward-ledger line), never "YOU DIED". Then the spectator view. |

**Teammates (third person)**
- She lifts the victim by the throat, and every light within 6 m pops dark for about 0.8 s.
- When the lights return, the body is slumped and she walks away calmly.
- The victim's live voice is passed through only, never recorded (rule 5).

**Variety**
- The grab depends on where she comes from: in front, behind (the camera spins round), or an ankle grab from low.
- The stare length is random. The glimpse is the eye, the mouth, or both.
- A pool of 4+ screams, never repeating the last two.
- Rare versions:
  - About 7%: "the quiet one". No scream; she whispers one word.
  - About 3%: she hums a lullaby.
- Later catches in a match are shorter. The last survivor always gets the full version.

**Mobile**
- Effects: vignette, chromatic aberration and grain in the existing Volume. The flash and film burn are UI images. Low tier uses an RGB-fringe overlay instead of chromatic aberration.
- Pre-warm the face material, clips and animations at match start, so there are no allocations and no hitch.
- Haptics respect the system setting and the in-game toggle.
- Mix the scream for phone speakers, limited and never clipped.

**Avoid**
- Snaps with no contact, and fades.
- A long, well-lit look at her face.
- The same scream every time, and weapon sounds.
- Repeated strobing, and comedy ragdolls.

## Sources
- Game Developer, "The time and place for jump scares according to horror devs"
- DSOGaming (Thomas Grip on cutscenes)
- Gamereactor (Amnesia: Rebirth death moments)
- Dread Central (Alien: Isolation)
- Phasmophobia wiki, "Death"
- TCRF, Five Nights at Freddy's
- Granny wiki
- ProGameGuides and Mein-MMO (Dead by Daylight moris)
- StartMenu and PC Gamer (Lethal Company)
- LBB Online (horror sound design)
- The Sound Architect (Alien: Isolation audio)
- Smithsonian and NBC (infrasound)
- Punished Backlog (fair "gotcha" design)
- Kodeco and Apple WWDC19 (Core Haptics)
