# 17 — Audio Direction & Audio Design Pillars

**Stage:** 20 · **Date:** 2026-10-06 · **Gate:** 🟡 pillars · 🔴 audio middleware (decided with the engine) and voice SDK (decided with networking)
**Full evidence:** `raw/stage_story_art_audio.md` Part C. The brief also asked for `AUDIO_DESIGN_PILLARS.md`; this file covers both.

## 1. Key facts
- **Dead Space** used "Fear Emitters", which set music and SFX volume by distance to threats, plus a randomised ambience layer system (FACT).
- **Silent Hill 2** (Yamaoka): "selecting moments of silence is another way of producing sound" (FACT).
- **Left 4 Dead** built "dramatic anticipation" around signature sounds, such as the Witch sobbing and the Tank's footsteps (FACT).
- **Mobile players often play with the sound off.** One survey says 91%; another says 3% use headphones. The data conflicts (FACT). Phone speakers lose sub-bass.
- **Steam Audio** is open source (Apache-2.0) and supports Android and iOS, with Unity, Unreal, FMOD and Wwise integrations (FACT). **Google's Resonance Audio was archived in 2023** (FACT).
  - Unity ships no production spatializer: its own example is "for example purposes only" (FACT).
- **FMOD licensing** (FACT, fetched 2026-10-06):
  - Free when company revenue is under $200k per year.
  - Indie tier: $2,000 per title for budgets under $600k.
  - Wwise's 2026 pricing could not be verified.
- **Android's haptics guidance:** "less is more"; given buzzy haptics or none, choose none (FACT).

## 2. Audio Design Pillars (proposed, 🟡)

1. **Every Threat Has an Omen.** Each entity follows a learnable ladder: far omen (10–30 m) → near omen (3–10 m) → strike, plus a sound that confirms a Law.
   - Do: tune omens to survive phone speakers (identity in the 1–4 kHz range).
   - Do: keep strikes rare and make them matter.
   - Don't: use one generic monster growl.
2. **Silence Is a Cue.** The sea never stops, except when something terrible is near.
   - Silence always comes with a visual twin (the fog freezes, the gulls stop) and a haptic twin (the heartbeat stops).
3. **The Monster Hears What You Do,** but only when its Laws say so.
   - Do: always show a mic-loudness meter.
   - Do: make surfaces readable as loud (shingle, grating) or quiet (silt, carpet).
   - Do: let a tape recorder serve as a decoy.
   - Don't: make every entity hear voices (that would copy Phasmophobia).
4. **Voices Belong to the World.** Proximity voice is muffled through walls. The radio is a band-passed tool whose static rises near the entity.
   - Do: duck music under voice.
   - Don't: ever duck the omens.
   - Always include mute, push-to-talk, and pings for players without a mic.
5. **Three Channels for Every Threat.** One "dread parameter" drives the audio mix, music layers, fog density and haptic heartbeat together.
   - Do: caption important sounds with direction ("[counting — behind you]").
   - Don't: carry essential information in sound alone.
6. **The Coast Is Always Breathing.** Each area has 2–4 ambience layers plus random one-shots. Use real recorded coastal and building sources.
   - Don't: use the generic "creepy drone".
7. **Analogue Tools Sound Analogue.** Tape warbles near the entity. The camera shutter marks the binding moment.
   - Don't: use digital UI bleeps or VHS-glitch clichés.
8. **Built for the Phone in Your Hand.**
   - Two mix presets: speaker and headphones.
   - 24–32 sounds playing at once, with priority order: omens > voice > teammates > footsteps > ambience.
   - Compressed streaming for ambience beds.
   - 3D headphone audio (HRTF) is a bonus, never a dependency.

## 3. Technical approach (INFERENCE)
- **Spatial audio:**
  - Engine panning, plus a low-pass filter for distance, plus occlusion from 1–3 raycasts per important sound at 5–10 Hz, plus reverb zones.
  - Steam Audio's 3D headphone mode as an optional setting.
- **Music:** vertical layering driven by the dread parameter:
  1. no music, only the sea
  2. a low drone
  3. a pulse
  4. a dissonant layer
  5. the chase layer

  Stingers play **on confirmed Law tells and bindings**, which rewards understanding, and rarely on threats.
- **Haptic language** (about 6 patterns), with a fallback of no haptics on basic Android devices:
  - heartbeat for proximity
  - a long swell for the far omen
  - a sharp double tick when a Law is confirmed
  - the heartbeat stopping for "the sea goes quiet"
  - a static flutter for the radio
  - a thud for a strike or being downed
- **Accessibility:**
  - separate volume sliders for voice chat, NPC voice-over, SFX, music and ambience
  - a mono option
  - a haptics slider
  - sound-description captions
  - an optional directional sound ring
- **Sources:** record through objects (a bed frame, a muffled bell, a ferry hull, slowed tape) to get distinctive sounds that are cheap and fully owned. **Licensing:** Sonniss GDC bundles and CC0 sounds are fine. **Never use CC BY-NC or Sampling+ material** (see `22_IP_AND_LICENSING.md`).
- **Music:** composed by a human, or properly licensed. AI music is legally unstable: UMG and Sony are still suing Suno (FACT).

## 4. Decisions that depend on this
- **Audio middleware** (🔴, with the engine): engine audio plus Steam Audio is cheapest; FMOD is free under the revenue threshold. **Recommendation: start with engine audio plus Steam Audio, and move to FMOD if adaptive music needs it.**
- **Voice SDK** (🔴, with networking): **it must give the engine access to each speaker's audio stream** so occlusion and radio effects can be applied. Photon Voice does (INFERENCE from its docs); whether Vivox does is unverified.
