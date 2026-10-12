# Stage: Monster System, Level Design and Gameplay Architecture: Hollow Laws (raw research)

Status: PHASE 0, RESEARCH ONLY. This file contains no production code. Pseudocode and YAML appear only as illustrations.
Date: 2026-10-06. Concept: **Hollow Laws** (approved D-01). Pillars P1–P8 (approved D-02, see `03_HORROR_DESIGN.md`).

## 0. Method, labels and limits

**Labels**
- **FACT [Sx]**: verifiable, with a source ID that maps to a URL in §9.
- **INFERENCE**: my reasoning from the facts. It may be wrong.
- **PROPOSAL**: a design recommendation for Hollow Laws. It is a kind of inference and still needs owner review and playtesting.
- **Evidence insufficient**: I looked and could not verify.

**Limits of this pass (read before relying on it)**
- **Web search was unavailable.** The session's search budget was already used up by earlier stages. All evidence came from fetching known primary URLs directly: GDC PDFs, official engine docs, Game Developer articles, and Steam's store API. Some useful sources could therefore not be located, for example GDC talks on companion AI (*The Last of Us*), Behaviour Interactive's own posts on map and loop design, and interviews about Granny's design. Where this matters it is marked **Evidence insufficient**.
- **Fandom wikis** (Phasmophobia, Lethal Company, Dead by Daylight) returned HTTP 402 to normal fetches. I retrieved them through the public MediaWiki API (`api.php?action=parse`). These are **community-maintained** sources. Some values come from dev statements quoted on Discord, so treat the exact numbers as "probably right, verify in play".
- **Game AI Pro chapters and Valve GDC PDFs** were downloaded and converted with `pdftotext`. Quotes are from the converted text.
- **The engine is not chosen yet** (D-05 is pending). §C is therefore engine-agnostic, with a mapping table for Unity, Unreal and Godot.

---

# PART A — MONSTER SYSTEM

## A1. What shipped horror and action AI actually used (evidence)

### A1.1 Alien: Isolation: the "two-brain" Honest Predator
- **FACT [S1]:** The game has a director AI that "always knows the player's location" and manages a **menace gauge**. It periodically hints the alien toward the player, but "the alien must discover them independently".
- **FACT [S1]:** The alien runs on behaviour trees with 100+ nodes (30 at the top level). It hunts through "sensory inputs and behavioral logic rather than clairvoyant knowledge".
- **FACT [S2]:** A second source describes the tree as **36 branches from the root**, covering hunting, vent navigation, fire response and more. *(S1 and S2 disagree on the top-level count, 30 vs 36. Both say "large BT".)*
- **FACT [S1]:** The menace gauge rises with three things: proximity within walking distance, direct line of sight, and motion-tracker proximity combined with reachability. Once menace peaks, the director sends the alien into the vents or a neighbouring area, which gives the player respite.
- **FACT [S2]:** Menace rises "at different rates based on proximity and sensory detection". When it hits the threshold, the alien retreats to **backstage (vent) mode**.
- **FACT [S1][S2]:** Behaviours **unlock** over the campaign. For example, "searching lockers and crawling into smaller vents only activated after the player has repeatedly escaped its clutches using these methods several times" [S2]. Unlock conditions "specifically exclude player deaths" [S1].
- **FACT [S2]:** The senses are four **vision cones** (normal, focused, peripheral, close), audio detection with decay rates, and touch sensors.
- **FACT [S1]:** Ray-cast sensors behind the creature stop players hiding directly behind it. Searching visits designer-placed or dynamically generated **interest points in deliberately sub-optimal sequences**, which creates the look of a methodical search.
- **FACT [S2]:** Its search narrows with a **shrinking radius** on later passes, moving "like a donut" around the target location.
- **FACT [S1]:** Across the 12–18 hour campaign the alien teleports exactly twice, both times in cutscenes.

### A1.2 Left 4 Dead: the AI Director, structured unpredictability and bots (Michael Booth, Valve, 2009)
- **FACT [S3]:** The architecture splits each Actor into **Locomotion** (movement and collision), **Body** (animation), **Vision** (line of sight, field of view, the "recognized set" of entities) and **Intention**. Intention is "a system of concurrent Behaviors (HFSM+Stack)", and Behaviors are built from **Actions**.
- **FACT [S3]:** Actions have `OnStart`, `Update`, `OnEnd`, `OnSuspend` and `OnResume`. Transitions are returned values: `Continue()`, `ChangeTo(next, "reason")`, `SuspendFor(next, "reason")` and `Done("reason")`. "Reason strings help clarify the Action system and are invaluable for realtime debug output." "The only way to go from Action A to Action B is for Action A to return a transition to Action B."
- **FACT [S3]:** Events (`OnSight`, `OnLostSight`, `OnSound`, `OnInjured`, `OnStuck` and others) go to the innermost child Action first. A **Contextual Query System** lets concurrent behaviours coordinate through queries such as `SelectMoreDangerousThreat(me, subject, threat1, threat2)`, `ShouldHurry` and `IsHindrance`.
- **FACT [S3]:** Movement uses A* over a navigation mesh plus **reactive path following**: the actor steers toward a "look ahead" point and relies on local obstacle avoidance. Re-pathing is cheap and the motion looks fluid. The downside is that the actor "can avoid off path too much, requiring repath". Climbing is algorithmic.
- **FACT [S3]:** Spatial reasoning comes from the nav mesh. It answers questions like "Has area A ever been seen by actor B?", "Where is a spot near the Survivors, not visible to any of them?" and **flow distance** (travel distance from the start safe room to each area), which tells the AI whether a spot is "ahead or behind the Survivor group". The **Active Area Set** is the set of nav areas around the team. Population is created and destroyed as it moves.
- **FACT [S3]:** **Structured unpredictability** means "Not purely random, nor deterministically uniform". Example: mobs spawn "at randomized interval between 90 and 180 seconds" at a randomised spot "behind" the team. "75% of Mobs come from behind."
- **FACT [S3]:** **Adaptive dramatic pacing.** Each survivor has an "emotional intensity" value. It rises when they are injured (in proportion to damage), incapacitated, pulled or pushed off a ledge, or when a nearby Infected dies (inversely to distance). It decays toward zero, but **does not decay while Infected are actively engaging**. The director tracks the **max of the 4 survivors**.
- **FACT [S3]:** The pacing state machine runs **Build Up** (full threat until intensity crosses the peak threshold) → **Sustain Peak** (3–5 s more) → **Peak Fade** (minimal threat until intensity decays, waiting "until a natural break in the action") → **Relax** (minimal threat for **30–45 s**, or until the team has travelled far enough) → Build Up again. Relax has no wanderers until the team is calm, no mobs, and no new specials.
- **FACT [S4]:** Bosses are placed "every N units along 'escape path' +/- random amount". The three boss events (Tank, Witch, Nothing) "are shuffled and dealt out" and "Successive repeats are not allowed".
- **FACT [S4]:** "Avoid manually placed scripts/triggers … with respect to 'when' and 'where' ('what' can be ok)". Fixed scripts "Kill replayability", because players learn the locations, and "Kill cooperation", because the game "Becomes a race". Weapon caches and item groups are **designer-placed candidates that the Director chooses among**, because that "Allows visual storytelling/intention".
- **FACT [S4]:** Each special infected exists to address a gameplay problem. The Hunter's purpose is to "Outrun and kill stragglers and 'lone wolf' players". The Smoker's is to "Pull apart tightly coordinated teams". Incapacitating attacks "Make players fear becoming separated from the group" and give teammates "the opportunity to be the hero". Smokers try to choose areas **above** the team.
- **FACT [S4]:** Cooperation is enforced "without seeming heavy-handed": the talk explicitly rejects "invisible leashes, teleporting stragglers closer, dealing 'out of bounds' damage".
- **FACT [S3]:** **Survivor bots:** "Allowed us to assume 4 player Survivor team for game tuning". Drop-in/drop-out was "incredibly valuable". They enabled "Automated stress testing with 4 SurvivorBots and accelerated game time". For believability the bots have "Imperfect knowledge – simulated senses", simulated aiming, reaction times, and "Reliable and predictable decision making". Bots "prioritize human teammates over bots". The game "cheats" to rule out bad outcomes: bots deal no friendly fire, never use Molotovs, and are "teleported near the team when no human is looking". Each bot runs **two concurrent behaviour systems: Main** (decisions, attention, targeting) **and Legs** (staying near the team).

### A1.3 F.E.A.R.: GOAP (Jeff Orkin, Monolith, GDC 2006)
- **FACT [S5]:** The character FSM has only three states, **Goto, Animate and UseSmartObject**. In practice that is two, because "all A.I. ever do is move around and play animations". A STRIPS-style planner using **A\* over actions** decides the transitions.
- **FACT [S5]:** The stated reason is complexity: "it is the complexity of the combination and interaction of all of the behaviors that becomes unmanageable." The benefits listed are decoupling goals from actions (the same goals, different **Action Sets** per character type) and shared **working memory**. Actions carry costs that steer the A* search.
- **FACT [S5]:** Squads: "we actually did not have any complex squad behaviors at all … Dynamic situations emerge … and often create the **illusion** of more complex squad behavior than what actually exists!" Apparent flanking was "just a side effect of moving to the only available valid cover". The paper also describes adding dialogue "that lets the player know what the A.I. is thinking".

### A1.4 Halo 2: behaviour DAG and designer "styles" (Damian Isla, Bungie, GDC 2005)
- **FACT [S6]:** The AI is an HFSM / behaviour DAG with about 50 behaviours. It uses a **prioritised list**: "the first one that can run, does, but higher-priority siblings can always interrupt the winner on subsequent ticks".
- **FACT [S6]:** **Behaviour impulses** raise a behaviour's priority under a condition. **Stimulus behaviours** are added to the tree only when an event fires, so they are not tested every tick. **Tag bitvectors** lock and unlock "large portions of the behavior tree".
- **FACT [S6]:** Designer **Styles** are allow/deny lists: "Defensive styles do not allow charge or search behaviors. Aggressive styles do not allow self-preservation."
- **FACT [S6]:** Memory is split per behaviour and per perceived object (the "prop"), so "the actor can believe things that are not true".
- **INFERENCE:** Halo 2's styles are the closest shipped precedent for **Laws as allow/deny masks over a shared behaviour tree**.

### A1.5 Utility AI (Dave Mark, Kevin Dill, Rez Graham, Mike Lewis)
- **FACT [S11]:** Dill & Mark (GDC 2010) argue that if/then systems give "overly harsh behavioral transitions". They propose utility theory with response curves and weighted randomisation.
- **FACT [S10]:** Lewis & Mark (GDC 2015, *Guild Wars 2*) present the **Infinite Axis Utility System** with response curves. It lets designers build "new, unique character behavior packages in minutes rather than hours".
- **FACT [S8]:** Graham (Game AI Pro ch. 9) covers normalising considerations, response curves, highest-score versus weighted-random selection, and the risk of oscillation between options with close scores.
- **FACT [S7]:** Game AI Pro ch. 4 (Dawe, Gargolinski, Dicken, Humphreys, Mark): utility systems are adaptive and recover well from disruption, but are "somewhat unpredictable". "If your design calls for specific behaviors at very certain moments, you must make a point to override" them. They are "challenging to tune … more art than science".

### A1.6 HTN (Troy Humphreys, High Moon)
- **FACT [S9]:** An HTN planner recursively decomposes a high-level task into primitive tasks using a "total-order forward decomposition planner". "Unlike behavior trees, however, HTN planners can reason about the effects of possible actions."
- **FACT [S9]:** The HTN planner in *Transformers: Fall of Cybertron* was "considerably faster than our GOAP system used in Transformers: War for Cybertron". GOAP and STRIPS search backward; HTN searches forward from the current world state.
- **FACT [S7]:** HTN was used in *Killzone 2* and *Transformers: Fall of Cybertron*. GOAP "remove[s] a lot of the authorial and directorial control". Its characters can become "loose cannons". Still, GOAP is "significantly easier to design than one based around hierarchical task networks".

### A1.7 Other horror monsters with rule-like behaviour (precedents for Laws)
- **FACT [S29]:** Lethal Company's **Coil-Head** "will only move and attack when not looked at by Employees". It has three states: patrolling, chasing and resting. After chasing for about 35 s it rests for about 15 s. The community counterplay is to "take turns watching" it.
- **FACT [S30]:** Lethal Company's **Bracken** is "fully aware of the locations of every single employee … and which directions they are facing". It always gets behind its target and predicts routes across stairs. Being spotted makes it retreat to its **favourite room**. Staring fills an **anger meter** that can trigger an enraged phase.
- **INFERENCE:** The Bracken is an **explicitly omniscient** monster. Its rule ("retreats when seen") is readable, but its knowledge is a cheat. P5 (Honest Predator) forbids that. The pattern should be copied with **honest sensing**: "it approaches from your blind side when it has detected you".
- **FACT [S23]:** Phasmophobia ghost types change shared hunt parameters rather than using separate AIs. Examples: the Yokai's hunt threshold rises when a player uses voice nearby, and it detects voices and electronics only within 2.5 m instead of 9 m and 7.5 m. The Mare's threshold depends on whether lights are on. The Onryo is blocked by nearby flames and can hunt when "every third flame [is] blown out". Lit fire within 4 m stops an Onryo hunting. The Dayan's speed depends on whether nearby players are moving. The Moroi is blinded by incense for 7 s.
- **INFERENCE:** Phasmophobia is the strongest shipped proof that **one shared hunt core plus per-type modifier data** (thresholds, radii, speeds, conditional overrides) gives about 30 distinct-feeling entities. That is exactly the "body + Laws" model.
- **FACT [S39]:** Thomas Grip on SOMA: "If it's too mechanical, it's a very uninteresting, systemic feel. And if it's too random, monster interactions will be a haze that the player can't make sense of." Players need "mental models" of monster behaviour.

## A2. Architecture comparison for Hollow Laws

| Technique | Strengths (evidence) | Weaknesses (evidence) | Fit for Hollow Laws (INFERENCE) |
|---|---|---|---|
| **FSM** | Simple and fast. F.E.A.R. used one at the bottom layer [S5] | "Transition overload" when every state connects to every other [S7] | Good for the **lowest layer** (move/animate) and for the **director's pacing states** (L4D's four-state cycle [S3]). Too flat for the monster's top level |
| **HFSM (+stack)** | L4D's Intention uses "HFSM+Stack", and SuspendFor/Done makes interrupts like "investigate a noise, then resume patrol" natural [S3]. Halo 2 is effectively an HFSM/DAG [S6] | Transitions are hand-written. Can grow tangled | **Strong fit for the monster's top level** (Patrol/Investigate/Stalk/Chase/Search/Retreat). Readable and debuggable, and each state maps to a *readable tell* (P5) |
| **Behaviour tree** | Easy to extend; behaviours don't need to know about each other [S7]. Alien: Isolation, Halo 2 [S1][S6]. Native in UE (BT, StateTree [S14]) and Unity Behavior [S16] | Stateless BTs need extra care to avoid ping-ponging between behaviours [S7]. Large trees are hard to diff as text | Good **inside states** (for example how to Search). Visual-graph assets are binary-ish and hard for an AI coding agent to edit, unless trees are authored as text (§C8) |
| **Utility AI** | Smooth, context-sensitive choices; adapts well [S7][S8][S10][S11] | Unpredictable, hard to tune, needs overrides for scripted beats [S7] | **Good for scoring choices**: target selection, which interest point to search, which ambush spot, which director event. Not for top-level control, because readability (SOMA's "haze" [S39]) matters more than optimality |
| **GOAP** | Decouples goals from actions; emergent tactics; easy to add actions [S5][S7] | Weakens authorial control ("loose cannons") [S7]. The planning search costs CPU | **Not recommended.** Horror needs authored pacing and the director must stay in control. A small set of Laws that *gate* behaviours doesn't need a planner. F.E.A.R.'s "illusion" lesson can be had without GOAP |
| **HTN** | Forward planning; authorable; faster than GOAP in one shipped case [S9] | Harder to design than GOAP [S7]. Plan validity and replanning bugs [S9] | **Not for v1.** It could become useful if multi-step plans appear ("block the exit, then herd them toward the water"). Revisit after the vertical slice |
| **Director (L4D/Alien)** | Proven pacing control [S1][S3] | Can feel like rubber-banding if visible | **Mandatory (P1, P5).** The director never moves the monster directly. It gives hints, changes the menace thresholds, and unlocks behaviours [S1] |

### A2.1 PROPOSAL: the "Honest Predator stack"
```
DIRECTOR (omniscient, server)   — L4D pacing FSM + Alien menace gauge + event deck
   │  only outputs: hint(area), budget(aggression), unlock(behaviour), backstage(), event(card)
   ▼
ENTITY BRAIN (honest, server)   — HFSM with stack (L4D Intention/Behavior/Action)
   │  states: Dormant/Idle, Patrol, Investigate, Stalk, Ambush, Chase, Attack, Search,
   │          LoseTarget, Reposition, Retreat, SpecialAbility, Recover
   │  inside states: small BTs or utility scorers (target choice, search point choice)
   ▼
PERCEPTION (honest)             — sight cones w/ light, graded hearing w/ occlusion, proximity,
   │                              memory (stimulus age), LKP, prediction (bounded)
   ▼
LAW LAYER (data)                — modifiers/gates applied at 6 hook points (A8)
   ▼
BODY (archetype)                — locomotion set, nav agent profile, attacks, tells (audio/anim)
```
- **INFERENCE:** This is L4D's actor decomposition [S3] with Alien's two-brain split on top [S1] and Halo 2's style masks [S6] as the Law mechanism. Each part has shipped in a commercial game. The novelty is only in the combination.
- **PROPOSAL:** Every transition carries a reason string, as in L4D [S3]. This feeds a server-side debug overlay and **text logs that an AI coding agent can read when diagnosing test failures**.

## A3. State catalogue (PROPOSAL, with evidence links)

| State | Entry condition | Behaviour | Exit | Readable tell (P2/P5) | Typical Law hooks |
|---|---|---|---|---|---|
| **Dormant/Idle** | Match start or post-binding stage | Lurks in lair (anchor room) | Director releases it | Ambient lair sounds | Phasmo-style grace/setup [S23] |
| **Patrol** | Default with no stimulus | Walks between interest points, director-hinted area weighted | Stimulus → Investigate/Sense | Distant footsteps or drags | Movement gates (e.g. "moves only unobserved"), nav masks (salt/water) |
| **Investigate** | Noise or disturbance stimulus above threshold | Goes to the stimulus location (LKP) and looks around | Sees player → Stalk/Chase; nothing → Search/Patrol | Stops, head turns, "listening" sound | Hearing modifiers ("hunts whoever spoke its name") |
| **Sense** (alert) | Partial sight (peripheral, dim) | Faces the stimulus and accumulates suspicion (meter) | Meter full → Stalk/Chase; decays → Patrol | Rising audio cue, light flicker | Light modifiers ("blind to candlelight") |
| **Stalk** | Target known, menace below cap, director budget says "tension" | Follows outside line of sight using cover, keeps distance | Budget allows → Ambush/Chase; spotted → Reposition/Retreat | Breathing behind walls, radio static (P4) | "Retreats when seen" style Laws |
| **Ambush** | Unlocked behaviour + predicted route | Waits at a choke point or vent exit on the predicted path | Target arrives → Attack/Chase; timeout → Patrol | Vent rattle, smell/fog cue | Prediction (A4.6), vents (A5) |
| **Chase** | Confirmed sight and director allows a peak | Pursues the LKP continuously; speed ramp (cf. Phasmo: +0.05× base/s up to 1.65× [S23]) | Lost sight → LoseTarget; contact → Attack | Chase music layer (DBD terror-radius layers [S34]) | Speed modifiers, door handling |
| **Attack** | In range + windup | Telegraphed windup → down or grab | → Recover | Wind-up animation and sound (never instant) | Damage type, "marks" (P7) |
| **Search** | Lost target near LKP | Shrinking radius (Alien's "donut" [S2]); checks hides only if unlocked [S2] | Found → Chase; timeout → Patrol | Muttering, opening doors | Hide-check unlock, Law-specific search |
| **LoseTarget** | Search exhausted | Gives up, plays a frustration beat, leaves | → Patrol/Reposition | Audible retreat (relief beat) | Director logs the escape (feeds unlocks) |
| **Reposition** | Director hint, or blocked by a Law (salt line) | Paths to a new region or vent | → Patrol/Stalk | Distant vent sounds | Nav constraint Laws |
| **Retreat (backstage)** | Menace ≥ cap (Alien [S1][S2]) or director Relax | Leaves to the lair or vents; not interactable | Relax ends → Patrol | Clear "it's gone" cue (P1 valley) | — |
| **SpecialAbility** | Law- or body-specific trigger | E.g. mimic voice, rearrange a room, extinguish lights | → previous state (SuspendFor/Done [S3]) | Law-specific omen | Owned by Law modules |
| **Recover** | After an attack, stun or binding step | Vulnerable window, slowed | → Search/Retreat | Stagger animation | Binding-stage escalation |

- **INFERENCE:** "Recover" and "Retreat" are the most important **fairness valves**. Coil-Head's 35 s chase / 15 s rest [S29], Phasmo's 25 s minimum cooldown between hunts [S23], and L4D's 30–45 s Relax [S3] all build in mandatory breathing room.

## A4. Perception

### A4.1 Sight
- **FACT [S12]:** Unreal's AI Perception Sight sense exposes Sight Radius, **Lose Sight Radius** (hysteresis), Peripheral Vision Half Angle, **Auto Success Range from Last Seen Location**, and stimulus **Max Age** (memory decay).
- **FACT [S2]:** Alien: Isolation used four cones: normal, focused, peripheral and close.
- **FACT [S23]:** Phasmophobia gives each player 6 tracking points (an upper and a lower group of 3). The ghost has LoS only if it sees **all 3 points of one group**. It has 360° vision up to 75 m, and most solid objects (including glass) block LoS.
- **PROPOSAL (Hollow Laws sight model):**
  - Cones: close (360°, about 2 m, instant), focused (±20°, long), peripheral (±60°, short, slow to accumulate).
  - Detection is **accumulated**, not instant: `suspicion += rate(cone, distance, light, motion, posture) * dt`. "Sense" shows when suspicion is above 0.3 and "spotted" happens at 1.0.
  - **Light term:** a target's illumination (flashlight on, near a lamp, in darkness) scales the rate. This is what makes "blind to candlelight" a modifier on a term that already exists, not a special case.
  - Multi-point LoS (Phasmo-style): at least 2 of 3 points per group visible. It is cheap, server-side, and stops "toe sticking out" detections.
  - **No perception in the back arc beyond the close radius.** This differs from Phasmo's 360° and is deliberate: it makes "sneak behind it" a real tactic. Alien's rear ray-cast that stops hiding *directly* behind it [S1] maps to the close radius.

### A4.2 Hearing (graded noise events + occlusion)
- **FACT [S12]:** UE hearing registers noise from "Report Noise Event" calls, with loudness and range.
- **FACT [S23]:** Phasmo ghosts hear voice above a volume threshold within 9 m **on the same floor**, and active electronics within 7.5 m. Detection through voice or electronics sets a *last-known-location waypoint* that can't be changed until the ghost reaches it, unless LoS is gained.
- **FACT [S33]:** DBD's fast vaults are "Rushed" actions that trigger a **Loud Noise Notification**. Slow vaults are quiet. *(This is a precedent for player choice between speed and noise.)*
- **FACT [S55]:** Phasmophobia uses offline VOSK speech recognition for named-ghost interactions. (Source carried over from `raw/stage1_coop_pc.md`.)
- **PROPOSAL:** Every sound-producing action emits a `NoiseEvent{pos, loudness_db_equiv, category, source_player, time}`. Categories: footstep_walk, footstep_run, door, item_drop, voice, voice_keyword(name), instrument, scream, ritual.
  - Perceived loudness = `loudness − distance falloff − occlusion(path)`. Occlusion uses **nav-path distance vs straight-line distance**, plus a per-portal penalty for closed doors and floors. This is cheaper and more robust than acoustic simulation. It is an INFERENCE that it is good enough, to be validated in the slice.
  - **Voice:** the client sends only a loudness envelope (VAD level) to the server, never audio, for privacy and bandwidth. The server turns it into NoiseEvents. Keyword detection ("speaking its name") runs **on-device** (VOSK precedent [S55]) and sends only a `keyword_spoken` flag. *(Privacy, consent and fallback design belong in a later voice stage. Mic features must be opt-in, per P4.)*
  - Memory: noise stimuli age out (UE Max Age [S12]). "Investigate" targets the **loudest recent** stimulus weighted by recency.

### A4.3 Proximity / touch
- **FACT [S2]:** Alien has touch sensors (flamethrower contact). **FACT [S1]:** Rear ray-casts stop hiding directly behind it.
- **PROPOSAL:** A close-radius "presence" sense (about 1.5–2 m, 360°). It never instantly kills: it starts Attack wind-up (P5, always counterplay).

### A4.4 Memory and last-known position
- **FACT [S23]:** Phasmo keeps one LKP waypoint per hunt. It searches a 4 m × 4 m × 0.5 m zone for 6 s, then gives up. Between hunts there is a 50% chance it starts at the last-seen location.
- **FACT [S6]:** Halo 2 kept per-object memory "props", so actors could believe false things.
- **PROPOSAL:** A per-target memory record `{last_seen_pos, last_seen_time, last_heard_pos, confidence, believed_velocity}`. Confidence decays over time. **Belief can be wrong** (Halo 2): a thrown bottle creates a believed position. This is what makes distractions work honestly.

### A4.5 Investigation of disturbances
- **FACT [S1]:** Alien's search visits interest points in deliberately sub-optimal order.
- **PROPOSAL:** Level designers place **interest points** (doorways, hides, vantage points) as data. Investigate and Search pick from them with a utility score: distance to LKP, unexplored-recently, hide-check unlocked, plus a small random jitter. Sub-optimal ordering is *intentional* and tunable via a `search_competence` parameter the director can raise across the match (the "it learned" feeling, [S2]).

### A4.6 Prediction (where the player probably went)
- **FACT [S12]:** UE has a **Prediction** sense that computes predicted actor locations.
- **FACT [S13]:** UE EQS scores generated points with distance, trace and pathfinding tests. Its documented uses include "Determining hiding or flanking positions".
- **FACT [S3]:** L4D's flow distance answers "ahead or behind the group".
- **PROPOSAL (bounded, honest prediction):** Predict only from what the entity **actually perceived**: LKP plus last-seen velocity, projected along the nav mesh for t ≤ 3–4 s. Then score candidate exits and hides by (a) consistency with that heading, (b) objective attraction (players are probably heading to known objective rooms, since the entity "knows" the house), and (c) recency of noise. The **omniscient** knowledge stays in the director and only leaks as coarse area hints (Alien [S1]). The Bracken-style "knows where everyone is facing" [S30] is explicitly forbidden.

## A5. Navigation and pathfinding
- **FACT [S19]:** Recast/Detour generates navmeshes by voxelisation. DetourCrowd does avoidance, DetourTileCache does streaming and tiles. It "powers AI navigation features in Unity, Unreal, Godot, O3DE" and is zlib-licensed.
- **FACT [S17]:** Unity's AI Navigation package provides **NavMesh Links** for "opening doors or jumping over gaps or down from a ledge".
- **FACT [S18]:** Unity NavMesh Obstacle can **carve** holes in the navmesh, with options for move threshold, time-to-stationary and "carve only stationary".
- **FACT [S3]:** L4D uses reactive path following with local avoidance, and algorithmic climbing.
- **FACT [S1][S2]:** Alien uses vents as a "backstage" network.
- **PROPOSAL:**
  - **Nav area types** carry costs and flags: `normal`, `running_water`, `salt_line` (dynamic), `candle_light` (dynamic radius), `vent`, `door`. Laws edit the **entity's query filter**. "Cannot cross salt/running water" sets those flags to impassable, and the player-placed salt line becomes a dynamic area modifier. *(INFERENCE: dynamic area re-marking needs tile rebuilds or carving, so the slice must measure the cost. Prefer a small, precomputed set of salt "sockets" over free placement.)*
  - **Off-mesh links** for vents, windows, collapsing floors, and ladders. The entity uses vents for Reposition/Retreat and Ambush. Each vent exit emits a **tell** (Lethal Company vents rumble before a spawn [S26]).
  - **Doors:** the entity opens doors at authored speeds. Coil-Head's slow door-opening is a documented player tactic [S29].
  - **No teleporting into view.** Backstage relocation happens only when no player can see the start point, the end point, or the path segment. This mirrors L4D's "teleport bots when no human is looking" [S3], applied to the monster's off-stage moves only.

## A6. Attack selection and target selection (4–5 players)
- **FACT [S23]:** Phasmo targets the closest detected player by straight-line distance. With active LoS on one player it stays focused unless another player comes within 2 m with LoS. After a kill, the distance check waits 3 s.
- **FACT [S4]:** L4D's Hunter exists to kill stragglers and lone wolves. Incapacitating attacks make separation feared and create rescue moments.
- **FACT [S3]:** L4D tracks the **max** intensity across survivors.
- **PROPOSAL: target scoring (utility, evaluated only over *perceived* targets):**
```
score(p) = w_dist * f(dist_path)            # closer = higher (response curve)
         + w_iso  * isolation(p)            # far from nearest teammate → straggler pressure (P3)
         + w_law  * law_bias(p)             # e.g. "spoke its name" → large bonus
         + w_stick * is_current_target(p)   # hysteresis (prevents oscillation, cf. [S8])
         - w_fair * recent_focus(p)         # downed/chased recently → penalty (anti-griefing)
         - w_down * is_downed(p)            # never camp downed players (P7)
```
  - **Fairness rules (PROPOSAL):** (1) no player is chased twice in a row if another target is available within X m; (2) downed players are never attacked again, and the entity leaves the area (P7); (3) **an echo-touched or just-revived player gets a 20–30 s protection**; (4) the director's "max-intensity player" (L4D [S3]) is excluded from new pursuit while in Peak Fade.
  - **Attack set per body archetype:** grab (downs instantly *after* a ≥0.6 s telegraph), swipe (damage), lunge (gap-closer, long telegraph), environmental (slam a door, put out lights). All attacks have **wind-ups** (P5).

## A7. Multiplayer authority for AI
- **FACT [S20]:** In an authoritative server "the game state is managed by the server alone. Clients send their actions". "Don't trust the player."
- **FACT [S21]:** Other entities are rendered **in the past** with entity interpolation (about 100 ms). Dead reckoning fails for entities that "run, stop, and turn corners at very high speeds".
- **FACT [S22]:** Unity Netcode for Entities distinguishes **predicted** ghosts (for player-controlled entities) from **interpolated** ghosts ("Best for entities the client doesn't control").
- **PROPOSAL:**
  - Monster AI, perception, the director and Laws run **only on the server** (the host in private lobbies, a dedicated server in public lobbies; the topology is decided in the networking stage).
  - Clients **interpolate** the monster (100–150 ms buffer). They **do not predict** it, because its decisions depend on hidden state such as the third Law and director budget. Cosmetic exception: start client-side **anticipation audio** a few frames early on server "wind-up begun" events.
  - **Hit and down resolution:** the server decides. Grab telegraphs (≥0.6 s) are longer than worst-case mobile RTT (assume about 250 ms) so dodges feel fair. *(INFERENCE. Actual mobile RTT distributions must be measured.)*
  - **"Observed" Laws** (e.g. "only moves when unobserved"): the server computes observation from **server-held view direction** (camera yaw/pitch is part of the input commands), plus a multi-point LoS test (cf. Phasmo's 3-point groups [S23]) and a frustum-angle threshold. A ~150–250 ms grace window covers latency. Clients never send "I am looking at it" booleans. *(INFERENCE: view direction is still client input and can be spoofed by modified clients. Accept this for co-op PvE; it is not a competitive integrity problem.)*
  - **Bots** count as observers only if their simulated attention says so, following the same rules (L4D's simulated senses [S3]).

## A8. Laws as plug-in rule modules

### A8.1 Hook points (PROPOSAL)
A Law is a **data file plus, at most, one small code module**. The core exposes six hook points:

| Hook | What a Law can change | Example Laws |
|---|---|---|
| `perception` | Multiply or filter sense rates, add or remove stimulus categories | Blind to candlelight (light term → 0 inside candle radius); hears only voices |
| `movement_gate` | Allow or deny locomotion this tick | Moves only when unobserved (Coil-Head precedent [S29]) |
| `nav_filter` | Change area costs and flags | Cannot cross salt or running water |
| `targeting` | Add a term to the target score | Hunts whoever last spoke its name |
| `ability` | Register a SpecialAbility with trigger, cooldown and tell | Mimics last voice heard; rearranges unobserved rooms |
| `director` | Change menace gain, event deck weights, unlock schedule | "Grows bolder in darkness": menace gain ×1.3 when lights are off |

Every Law also declares the **evidence it produces** (clue emitters), the **counterplay** it enables, the **binding components** it requires, and its **map requirements**.

**FACT precedent [S23]:** Phasmophobia types are mostly parameter overrides (thresholds, detection radii, speeds) on a common hunt core. **FACT precedent [S6]:** Halo 2 styles allow or deny behaviour subsets. **FACT precedent [S15]:** Unreal GAS models abilities, effects and attributes as data-driven objects an actor owns.

### A8.2 Illustrative Law file (YAML, PROPOSAL)
```yaml
id: law.unobserved_motion
display_name: "It moves only when no one watches"
visibility: discoverable          # discoverable | hidden_late
tags: [vision, movement]
hooks:
  movement_gate:
    deny_when: any_observer        # server-evaluated (A7)
    observer_rule: {max_dist_m: 30, max_angle_deg: 35, los_points_required: 2}
  director:
    menace_gain_mult: 0.85
clues:                             # how players discover it
  - {type: footage_gap, instrument: film_camera, weight: 0.6}
  - {type: behaviour_observation, text_key: "clue.statue_moved"}
counterplay: [watch_it, mirror_route, rotate_watchers]
binding_components: [mirror_shard]
map_requires: {mirror_sockets: ">=2"}
conflicts:
  - {law: law.mimics_voice, reason: "watching + voice-lure combo removes safe gaze rotation"}  # example only
fairness:
  must_keep_tells: [audio_scrape_on_move]
tests:
  - scenario: "two players watching from different rooms → entity frozen"
  - scenario: "observer blinks (UI menu open) → entity moves ≤ 0.5 m during grace"
```

### A8.3 Validating unfair combinations (PROPOSAL)
- **Combinatorics (INFERENCE, arithmetic):** 24 Laws taken 3 at a time is C(24,3) = **2,024** sets. Times 8 bodies that is 16,192, which is small enough to **validate exhaustively offline** in CI.
- **Static rules** (a schema validator plus a rule script):
  1. Each set must keep at least **2 independent counterplay channels** (for example sight-break and nav-block).
  2. Each set must keep at least **1 audio tell** and **1 visual tell** for chase onset.
  3. No set may stack more than one "silent" modifier on the same sense.
  4. The `map_requires` of every Law in the set must be met by the chosen map and variant.
  5. Binding components must be **reachable** (graph check over the map's item sockets and locks).
  6. Explicit `conflicts` pairs are excluded.
  7. The hidden Law must not invalidate a discoverable Law's counterplay without a late tell.
- **Dynamic validation:** run headless **bot-vs-entity simulations** (L4D precedent: "Automated stress testing with 4 SurvivorBots and accelerated game time" [S3]) for N seeds per set. Flag sets with outlier wipe rates or zero-escape rates. Output a CSV of "banned or tuned combos" that the matchmaker reads.
- **INFERENCE:** Exhaustive validation is one of the biggest solo-dev advantages of text-defined Laws. Balance becomes a test suite rather than a manual QA sweep.

## A9. AI Director design (15-minute match)

### A9.1 Metrics (PROPOSAL, grounded in [S1][S3])
- **Per-player intensity I_p** (L4D [S3]): rises with damage, being downed, being chased, nearby entity sightings, and teammates being downed nearby. It decays toward 0 but **does not decay while being chased**. The team value is `I = max(I_p)`.
- **Menace M** (Alien [S1]): rises with entity proximity on the nav path, entity LoS to any player, and the entity reachable within N s. When M reaches M_cap, the director orders **Retreat/backstage**.
- **Progress P**: case-board confidence, components collected, binding stage. This drives the unlock schedule and caps on escalation.
- **Isolation index**: mean distance from each player to the nearest teammate. It feeds straggler pressure (P3, L4D Hunter [S4]).

### A9.2 Pacing machine
- L4D's Build Up → Sustain Peak (3–5 s) → Peak Fade → Relax (30–45 s) cycle [S3] runs during Investigate and Prepare.
- **The finale (binding) suspends adaptive pacing** and runs a scripted crescendo. This parallels L4D's finales and crescendo events [S4] and P1's "scripted finale beats".
- **Event deck** (L4D boss deck [S4]): per match, shuffle cards such as {lights_fail, false_ping, mimic_lure, door_slam_wing, radio_jam, nothing}, with **no immediate repeats**. The director deals cards in Build Up only.
- **Behaviour unlock schedule** (Alien [S1][S2]): unlocks depend on escape counts and progress, never on deaths [S1]. Examples: hide-check unlocked after 2 locker escapes; vent ambush after the first component is collected.

### A9.3 15-minute timeline (PROPOSAL)
| Time | Phase | Director | Entity |
|---|---|---|---|
| 0:00–0:45 | Arrive (safe zone) | Locked to Relax | Dormant; no hunts (Phasmo setup-phase precedent [S23]) |
| 0:45–5:30 | Investigate (split up) | 1–2 adaptive cycles; hints only | Patrol/Investigate/Stalk; no Ambush yet |
| ~5:00–8:00 | Deduce (case board) | A wrong mark adds menace and deals a card | Laws 1–2 observable through behaviour |
| 8:00–11:00 | Prepare (components, puzzles) | 1 cycle; unlocks (hide-check, ambush) | Search competence ↑ |
| ~10:00 | **Hidden Law reveal** | Scripted omen | Behaviour change (signature twist) |
| 11:00–13:30 | Bind (finale) | Adaptive off; scripted crescendo per binding step (DEVOUR-style escalation [S56]) | Chase-heavy, but each binding step forces a Recover window |
| 13:30–15:00 | Escape | Final push along the escape route (flow distance [S3]) | Enraged / last chase |
| 15:00 | Tide / dawn | Soft fail: overtime with steep menace growth | — |

- **INFERENCE:** This gives 2–4 peaks plus a finale, which matches P1's "two to four per 15-minute match".

## A10. AI companions (bots filling empty slots)
- **FACT [S3]:** L4D bots: simulated senses and aiming, reaction times, predictable decisions; they prioritise humans; they "cheat" only to *prevent* bad outcomes (no friendly fire, no Molotovs); they teleport when unseen if out of place; Main + Legs concurrency.
- **FACT [S40]:** Apex Legends' ping system lets players communicate locations, enemies and strategy without voice. Respawn playtested a full month without voice chat. EA made the ping patent free to use from August 2021.
- **PROPOSAL: companion design for Hollow Laws:**
  - **Same Main + Legs split** (L4D). Legs keeps a role-dependent leash; Main handles tasks.
  - **Ping vocabulary** that bots obey within ≤1 s and acknowledge with a voice line or icon: *go here, search here, bring this, watch it* (critical for "unobserved" Laws), *hold position, follow me, revive*.
  - **Autonomous support:** collect evidence in assigned rooms, carry components, revive humans first, call out entity sightings with pings, light candles or lay salt when the relevant Law is confirmed on the board.
  - **Bots obey Laws and pillars.** They never say the entity's name. They never solve the case board: they can *add evidence* and a *confidence hint*, but humans make the marks. This keeps deduction human (INFERENCE: otherwise solo play collapses into watching bots).
  - **Allowed bot "cheats"** (L4D-style, only to prevent bad outcomes): no noisy blunders while hiding next to a human; regroup teleport only when unseen; never block doorways in a chase.
  - **Disconnect tolerance (P8):** a bot takes over a dropped player's slot and inventory until rejoin.

## A11. "Feels intelligent without cheating": the checklist
1. **Readable states** with distinct audio and animation tells. FACT basis: SOMA mental models [S39]; DBD terror-radius layers [S34]; Phasmo heartbeat within 10 m with no walls in between [S23].
2. **Barks and tells reveal intent** (F.E.A.R. dialogue [S5]): sniffing means it heard something; a scrape means it moved.
3. **Emergent "cleverness" from simple rules** (F.E.A.R. squad illusion [S5]). Example: search order plus a predicted exit looks like "it cut me off".
4. **Sub-optimal search on purpose**, tightening over time (Alien [S1][S2]).
5. **Unlocks that read as learning**, triggered by player habits and never by deaths [S1][S2].
6. **Mandatory respite** (Retreat/Recover/Relax) [S1][S3][S29].
7. **No teleport into view, no omniscience** [S1]. Avoid the Bracken pattern [S30].
8. **Deterministic, server-side Law checks** so the Laws behave the same way every time. This consistency is what Granny players praise ("granny doesn't teleport & is functionally very consistent") [S38].

---

# PART B — LEVEL DESIGN

## B1. Evidence from shipped horror maps

### Left 4 Dead (linear + director)
- **FACT [S3]:** Flow distance from the start safe room to each nav area; the "Escape Route" is the shortest path to the exit. It is used to populate enemies and loot and to judge ahead versus behind.
- **FACT [S4]:** Designer-placed candidate item groups and weapon caches, with the Director choosing which exist. Fixed "when/where" scripts kill replayability and cooperation.
- **FACT [S4]:** Rescue closets, safe rooms, and the finale escape vehicle all work as "dramatic anticipation".

### Dead by Daylight (tile-based arenas, loops)
- **FACT [S31]:** Maps "consist of Tiles that are placed semi-procedurally". "Minor tiles can be placed and rotated randomly, whereas major tiles with large structures tend to remain in the same location". Most tiles are **16×16, 16×32 or 32×32 m**.
- **FACT [S32]:** Pallet locations vary with procedural generation. Pallets spawn at least **14, 16, 18 or 20 m apart** in predetermined spawn spots. A patch raised the minimum pallet distance from 8 to 10 m, described as a "Survivor Nerf".
- **FACT [S33]:** Windows: the killer vaults in 1.7 s; survivors fast-vault in 0.5 s (loud), medium vault in 0.9 s, slow vault in 1.5 s (quiet).
- **FACT [S35]:** The Killer Shack is a recurring landmark: a window, two doorways (one with a pallet), and possibly the basement.
- **FACT [S36]:** Breakable walls (added in patch 3.6.0) are randomly generated and killer-breakable. They let the killer reshape loops.
- **INFERENCE (loop theory):** A DBD loop is a closed walkable circuit around an obstacle that blocks sight, with a **resource that depletes** (a pallet broken in 2.34 s [S32]) or a **speed asymmetry** (window vault times [S33]). Loops are fair because they **expire**: the killer can break pallets and walls. For Hollow Laws, loops should be **short-lived escape tools, not infinite** (for example a door that jams after N slams, or a candle that burns out). *Evidence insufficient for BHVR's official loop-design guidelines; this is inferred from mechanics.*

### Phasmophobia (fixed maps, random ghost room)
- **FACT [S24]:** There are 17 maps: 9 small, 6 medium, 2 large. Map size drives money, XP, sanity drain and light limits (9, 8 or 7 lights).
- **FACT [S23]:** Hunt duration scales with map size: for example 15, 30 and 40 s on Amateur and 30, 50 and 60 s on High. The grace period is 5 s down to 2 s, depending on difficulty.
- **FACT [S25]:** One room is randomly chosen as the **favourite room** at load. The ghost teleports there after every hunt. Orb evidence is located there.
- **FACT [S23]:** Hiding: if a player is detected in a closet or locker, the ghost walks to it and **forces the door**. Players within 1.5 m behind an open room door can be found. The ghost cannot walk into hiding spots.

### Lethal Company (procedural interiors)
- **FACT [S26]:** There are three interior types (Factory, Mansion, Mineshaft), weighted per moon (for example Experimentation is 98.68% Factory). Each has a main entrance with a dedicated start room and at least one **fire exit** "into a random part of the facility". **Vents** are entity spawn points and **rumble with growing volume** before a spawn. A breaker box controls the power grid.
- **FACT [S27]:** The interior "is procedurally generated upon landing", and its size is set by a moon's **map size multiplier** (1.0 up to 2.2 on Titan). Larger maps bring "a higher possibility of getting lost". Monster count is capped by **power level** budgets per moon.
- **FACT [S28]:** Spawning runs in timed cycles using **animation curves over normalised time** with a deviation range. This is a data-driven director in all but name.
- **FACT [S26]:** Procedural generation sometimes produces bugs, such as bookcases blocking doorways in the Mansion and items spawning inside objects.
- **Evidence insufficient:** whether Lethal Company uses the DunGen asset. I could not verify it in this pass.

### Forewarned (procedural tombs)
- **FACT [S37]:** 1–4 players. "twelve unique maps", each with "a distinct procedurally generated ancient Egyptian tomb that has nearly infinite layout possibilities". The goal is to identify the Mejai's name, enter the inner chamber, take the relic, and perform a banishment ritual "in the tomb's lowest level". Dead players can return "as a servant of the Mejai". It has positional voice chat.

### Granny (single dense house)
- **FACT [S38]** *(via `raw/stage1_mobile.md`: Wikipedia and Play listing)*: escape a house within 5 days; Granny "hears everything"; hide in wardrobes or under beds; multiple exits (front door, car, sewer); 500M+ Play downloads. Players praise its consistency.
- **Evidence insufficient:** official layout or design-intent statements from DVloper.
- **INFERENCE:** Granny shows that **one dense, memorable, multi-exit house** with consistent monster rules sustains massive replay on mobile. Replay comes from item and route permutations, not new geometry.

### Alien: Isolation
- **FACT [S1]:** Vents serve as the creature's backstage network and its retreat path when menace peaks.

### Outlast
- **FACT [S54]:** The asylum was chosen partly because it was "doable by a small team". Playtests showed players "weren't scared early enough", so content was moved between acts.

## B2. Structural principles for Hollow Laws maps (PROPOSAL, each tied to evidence)

1. **Hub-and-spoke with ring loops.** A central **safe-ish hub** (van, lighthouse office, chapel vestry), three or four **wings** reachable from it, and 1–2 **cross-links** between wings that make big loops. INFERENCE: spokes create splitting (P3), rings create chase routes, and the hub creates regroup relief.
2. **Flow-distance metadata** on every nav area (L4D [S3]). It drives the director (spawn behind the team, not ahead) and escape-route generation.
3. **Shortcuts as one-way unlocks.** A door barred from one side, a ladder kicked down, a ferry gangway lowered. Opening shortcuts is the "progress" in a 15-minute map. INFERENCE from classic level design. *Evidence insufficient for a primary source in this pass.*
4. **Locked areas** gated by keys or components, with **2–3 candidate key sockets per lock** chosen by the director (L4D candidate placement [S4]).
5. **Safe zones that follow Laws.** Besides the arrival zone, safety is **conditional on the current Laws**: a salt circle protects only against salt-bound entities, and running water only against water-bound ones. *This is the core level-design hook unique to Hollow Laws (INFERENCE).* Unconditional safe zones exist only at arrival (Phasmo setup precedent [S23]).
6. **Danger zones:** dead-end rooms, long sightline corridors, the lair. Mark them with environmental language (wet floors, hanging nets, cold light) so they read before players enter (P2).
7. **Hiding-spot fairness rules (PROPOSAL):**
   - Hides are never 100% safe: they are **checkable once unlocked** (Alien [S2]). Phasmo forces open hides where a player was detected [S23].
   - **A hide used twice in a row** by the same player raises its check weight (anti-camping that reads as learning).
   - No hide within 8–10 m of another (spacing as with DBD pallets [S32]), so players must move.
   - Every hide gives **audio of the entity approaching** and a peek option. No instant kill from a hide without a ≥1.5 s door-opening telegraph.
   - Echoes (dead players) cannot reveal hides to the entity (P7).
8. **Chase routes:** every room with an objective has ≥2 exits; only flavour rooms are dead ends. Loops are **finite** (doors jam or break, candles burn), following DBD's resource-depletion logic [S32][S36].
9. **Verticality:** 2–3 floors max, with stairs at both ends of each wing and at least one vertical shortcut (a dumbwaiter or hatch). FACT basis: L4D Smokers choose positions *above* survivors [S4], and the Bracken uses stair floors to avoid being seen [S30]. INFERENCE: on mobile, keep vertical traversal simple and avoid precision jumps.
10. **Puzzle areas:** mostly **two-room mechanisms** (P3) and Law-specific setups (mirror routing, water valves). They are placed in wings away from the hub to force splitting.
11. **Monster spawn and lair:**
    - The **anchor room (lair)** is chosen per match from 3–5 authored candidates (Phasmo favourite room [S25]).
    - The entity returns there during Retreat (Phasmo, after a hunt [S25]; Bracken favourite room [S30]).
    - Backstage network: vents, crawlspaces, the sea cave under the pier (Alien vents [S1]).
    - Spawn and egress tells: rumbling vents (LC [S26]).
12. **Randomisation layers (PROPOSAL, ordered from cheap to expensive):**
    a) Laws (3) and body (1) per match.
    b) Lair room from candidates.
    c) Item, clue and component sockets chosen by the director from many authored candidates (L4D [S4]).
    d) Locked-door permutation (which wings start locked).
    e) **Room-variant slots**: 2–3 authored variants per slot, DBD-style "minor tiles rotate, major tiles fixed" [S31].
    f) Weather and fog density.
    g) Event deck.
    - **Avoid full procedural interiors for v1.** INFERENCE: LC and Forewarned show it is possible [S26][S27][S37], but it brings bugs (blocked doors [S26]), weak navigation landmarks ("possibility of getting lost" [S27]), and a heavy content and QA burden for a solo developer. Authored macro-layouts plus variant slots keep landmarks memorable, as in Granny [S38].

## B3. Map size guidance (15 min, 4 players)
- **Evidence insufficient** for published square-metre sizes of Phasmophobia, Granny or LC maps. The DBD wiki measures outdoor maps in 8 m wall segments but gives no official values [S31].
- **INFERENCE (derived):**
  - Phasmo's base ghost speed is 1.7 m/s, capping at 1.65× ≈ 2.8 m/s in a chase [S23]. Assume mobile player jog ≈ 3.0 m/s and sprint ≈ 4.0 m/s. If the entity's chase speed is about 0.9–1.0× player sprint, escapes depend on routes, not raw speed.
  - Investigation gets about 5 minutes, during which 4 players should be able to visit **every wing at least once** with time to examine clues. If each player covers about 4–5 rooms at roughly 45–60 s per room including travel, that is about 16–20 explorable rooms in total.
  - **Recommended envelope: 14–22 meaningful rooms, about 2,500–4,500 m² walkable floor across 2–3 floors, with a farthest shortest-path distance of about 70–110 m** (about 25–35 s of sprinting). Hub to any wing should be ≤ 35 m.
  - The scale should be similar to Phasmo "medium" maps rather than its large ones. *(This is a qualitative comparison only; I have no measured data.)*
  - The slice must test whether voice proximity (Phasmo's local voice carries about 20 m, per `raw/stage1_coop_pc.md`) isolates players too much. One Escape the Backrooms review said that on its large maps "you rarely hear each other" (same file).

## B4. Three first maps on the Marrow Coast (PROPOSAL)

> All three use the same macro grammar: arrival safe zone → hub → 3 wings + backstage network → lair candidates → escape route. Each adds **one signature environmental system** that interacts with specific Laws. This is how a small map count yields varied play.

### Map 1: **Saltmarsh Sanatorium** (vertical, interior: the "teaching map")
- **Setting:** A 1920s tuberculosis sanatorium on a tidal marsh. Its east wing holds a later hydrotherapy annexe (1960s), and its sun-porches face the fog. The basement contains a boiler and **hydrotherapy channels with running water** that can be opened or closed by valve.
- **Story purpose:** The 1979 cataloguers' first field station. The founder's earliest case notes are recovered here. It teaches what a Law is, and starts the season's thread ("the patients were *catalogued*, not cured").
- **Unique mechanic: the Water Valves.** Three valves route running water through floor channels. When "cannot cross running water" is active, players **reshape the entity's nav graph**, creating temporary safe corridors and chase loops. With other Laws the water is just noise: it masks footsteps (a hearing modifier, which works for or against players).
- **Body archetype:** *The Matron.* Tall, slow walk with a sudden lunge. A rolling gurney sound acts as her tell. Uses dumbwaiter shafts as off-mesh links.
- **Hub and wings:** Hub = the reception rotunda with a nurses' station (case board). Wings = **Patient Ward** (two floors; hides are linen closets and beds), **Hydrotherapy Annexe** (valves, tiled sightlines), **Records & Chapel** (clues, the puzzle room). Backstage = dumbwaiters plus a heating-duct crawlspace.
- **Objectives:** Find the anchor room (lair candidates: morgue, chapel crypt, boiler room, solarium). Deduce Laws. Gather components (e.g. salt from the kitchen stores, a patient's name tag, a mirror shard). Bind in the anchor room. Escape to the ambulance bay.
- **Puzzles (templates):** valve routing (2-player: one turns, one watches a gauge in another room); patient-record cross-reference to reveal the entity's "name" (feeds "hunts whoever spoke its name", so speaking it is a risk); a mirror-corridor setup for observation Laws.
- **Replayability:** 4 lair candidates; ward variant slots (an open ward or curtain-maze ward); starting state of locked wings; valve default state; and 3 of 6 records hold the true name.
- **Timeline:** 0:00 ambulance bay → 0:45 rotunda briefing → 1–5 split: ward / annexe / records → ~6 first case-board marks → 8–11 components plus valve routing → ~10 hidden-Law omen (the PA system crackles the last voice heard) → 11–13:30 binding in the lair while partners hold valves → escape through the rotunda (the entity cuts the loop and players use the water corridor).

### Map 2: **Gullhaven Ferry Terminal** (horizontal, tidal: the "routing map")
- **Setting:** A decommissioned 1970s ferry terminal: ticket hall, customs, cafeteria, a car deck in a berthed ferry, the pier, and a **sea-cave undercroft**. Fog horns sound on a cycle.
- **Story purpose:** The cataloguers shipped bound objects *off* the coast from here, and one crate never sailed. It introduces Warden logistics, a faction (the harbourmaster's ledger), and the idea that Laws can be *moved* with their anchors.
- **Unique mechanic: the Tide Clock.** The tide rises over the match (about 3 stages). Rising water **floods the undercroft and the lower car deck**. That closes the entity's backstage routes (or opens new running-water barriers) and shrinks the playable map, a natural finale squeeze. The fog horn is a **map-wide noise event** that masks voice for 4–6 s, a recurring window for loud actions.
- **Body archetype:** *The Deckhand.* A low crawler that climbs walls and ceilings (off-mesh links on hull ribs) and drips water as a tell. Natural verticality on the car deck.
- **Hub and wings:** Hub = the ticket hall (case board in the ticket office). Wings = **Customs & Offices** (paper clues), **Ferry** (car deck, crew cabins; tight loops around vehicles: DBD-style circuits with finite door jams), **Pier & Undercroft** (outdoor fog plus a cave). Backstage = hull vents plus cave tunnels until flooded.
- **Objectives:** Locate the unsent crate (the anchor; candidates are the car deck, the customs cage and the cave), deduce Laws, gather components (a ship's bell clapper, harbour salt, a ledger page), bind, then escape on the pilot boat (an escape route that changes with the tide).
- **Puzzles:** a gangway and crane sequence (2-player: crane cab plus pier spotter, so voice or ping matters); manifest decoding (cross-check customs stamps against the ledger); a tide-timing puzzle (a component reachable only at low tide, which creates an early-route decision).
- **Replayability:** tide speed variants; which gangway is up; vehicle layouts on the car deck (variant slots); fog density; anchor candidates; event-deck cards like "horn fails".
- **Timeline:** 0:00 pilot-boat dock → 1–5 split (offices / ferry / pier), low tide, cave open → ~5 the tide rises (stage 1) and the backstage routes change → 6–8 deduction while the horn cycle gives safe-noise windows → 8–11 components; the low-tide component must already be secured → ~10 hidden-Law reveal → 11–13:30 binding on the car deck at high tide, the lower areas flooded, a compressed arena → escape over the pier to the pilot boat.

### Map 3: **Kettle Cove & the Drowned Church** (semi-open village plus a half-submerged church: the "separation map")
- **Setting:** A dying fishing village: a lane of cottages, a net loft, a smokehouse, the harbour wall. At the end of a causeway stands **St. Ebba's**, a church half-sunk into the shingle, its nave tilted and its crypt flooded. The bell still rings at random.
- **Story purpose:** The founder's family home. Her pages are found in cottages and in the church. Season-1 climax material. It introduces echoes properly, because the village's dead "help".
- **Unique mechanic: Candles & the Bell.** The church has **candle sconces** that players can light. The candle radius is a Law-relevant zone (for example "blind to candlelight" or "drawn to flame"). **The bell** rings when the entity crosses the causeway, giving the *whole team* an honest positional cue (P5). Players can also ring it as a lure, with a cooldown. The causeway floods at intervals (running-water Laws).
- **Body archetype:** *The Choir.* A cluster of shuffling, robed forms that move as one nav agent (one agent, many visual parts). It sings softly as its tell, and the volume encodes distance.
- **Hub and wings:** Hub = the harbourmaster's cottage (case board). Wings = **Cottage Lane** (many small rooms, lots of hides, short loops), **Net Loft & Smokehouse** (vertical, ladders), **St. Ebba's** (nave, tilted gallery, flooded crypt, bell tower). Backstage = cellars linked by smugglers' tunnels.
- **Objectives:** Find the anchor (the crypt, the bell tower, or the founder's cottage), deduce Laws, gather components (consecrated salt, candle stubs, a bell rope fibre, the founder's page), bind, then escape by boat or the coast road, whichever the tide allows.
- **Puzzles:** candle-sequence (light the sconces in an order deduced from a hymn board; 2 players inside and outside the church because the hymn board is at the lych-gate); a smokehouse fire-control puzzle; the causeway timing.
- **Replayability:** which cottages are locked; the anchor; the causeway flood schedule; sconce layouts; fog; the lane's variant slots (collapsed cottage vs intact).
- **Timeline:** 0:00 harbour → 1–5 split across lane / loft / church; the bell gives honest cues → ~5 first causeway flood → 6–8 deduction → 8–11 the candle puzzle plus components → ~10 hidden-Law reveal (bell rings with no entity crossing: *something else* is using its Law) → 11–13:30 binding in the anchor with the causeway flooding at a scripted time → escape by boat.

### Shared map metadata (PROPOSAL, so the director and Laws can read every map)
`nav_area_types`, `flow_distance`, `interest_points`, `hide_spots{type, checkable}`, `lair_candidates`, `component_sockets`, `clue_sockets`, `law_feature_sockets{mirror, salt, candle, water_valve}`, `backstage_links`, `variant_slots`, `escape_routes`, `voice_occlusion_zones`. All of it is exported to **text** (§C8) and validated by the Law validator (A8.3).

---

# PART C — GAMEPLAY ARCHITECTURE

## C1. Pattern evidence
- **FACT [S46]:** Blizzard's Overwatch uses an **Entity Component System** to manage gameplay complexity across very different hero abilities, and "leverages determinism to achieve responsiveness and precision" in its netcode (Tim Ford, GDC 2017).
- **FACT [S41]:** Unity's ScriptableObject architecture guide covers **data containers** (`FloatVariable`), **event channels** that "modularize your code by sending messages between systems that do not directly know about each other", and system-level SOs that replace singletons. Credited to Ryan Hipple.
- **FACT [S42]:** Godot custom **Resources** are data containers saved as human-readable **`.tres` text** in development and binary `.res` on export. "Resource scripts are similar to Unity's ScriptableObjects".
- **FACT [S43]:** Unity scenes and assets can serialise as a YAML subset where objects reference each other by `fileID`. Text serialisation enables version-control merging.
- **FACT [S15]:** Unreal GAS is "a framework for building attributes, abilities, and interactions that an Actor can own and trigger". It is made of Gameplay Abilities, Gameplay Effects ("modify attribute values"), Attribute Sets, Ability Tasks and the Ability System Component. *(The fetched overview did not cover tags, cues or replication, so those are not claimed here.)*
- **FACT [S14]:** Unreal **StateTree** is "a general-purpose hierarchical state machine that combines the Selectors from behavior trees with States and Transitions from state machines".
- **FACT [S16]:** Unity Behavior is a free behaviour-graph package with a Blackboard; in it "branches can merge back".
- **FACT [S44]:** The Command pattern is "a reified method call". Player and AI can emit the same commands; games "record the set of commands every entity performed each frame" for replay and networking.
- **FACT [S45]:** Event queues decouple *when* something happens. Cautions: global event buses act as global variables, queued events can hold stale state, and feedback loops can hide in the system. "Only adopt this pattern when you genuinely need temporal decoupling."
- **FACT [S20]:** In an authoritative server, clients send inputs, not state.
- **FACT [S47]:** Firebase Remote Config changes app behaviour "without requiring users to download an app update". It supports targeting conditions, A/B tests, rollouts and real-time updates, with SDKs for iOS, Android, Unity and C++.
- **FACT [S48]:** Unity Remote Config provides namespaced key-value settings, **Game Overrides** for segments, environments, an Admin API and CLI, and use cases such as toggling seasonal events and tuning difficulty.
- **FACT [S49]:** Unity Cloud Save stores player data, game data and files, with access classes and Cloud Code triggers, "Cross-device access", and pay-as-you-go pricing beyond a free tier.
- **FACT [S50]:** The Unity Test Framework runs NUnit-based Edit Mode and Play Mode tests, including on device targets.
- **FACT [S51][S52]:** ink (MIT) and Yarn Spinner (open source; Unity, Godot and Unreal integrations; VS Code authoring with validation) are **text-based dialogue languages**.
- **FACT [S53]:** JSON Schema is "a declarative language for defining structure and constraints for JSON data", used to validate documents automatically.

## C2. Recommended overall shape (PROPOSAL)
```
/data (text, source of truth)           YAML/JSON: laws/, bodies/, maps/meta/, items/, puzzles/,
                                          objectives/, director/, dialogue(.yarn/.ink), liveops/
      │  validated by JSON Schema + rule scripts (CI)
      ▼
/sim (pure logic, engine-agnostic)       Match state, Laws, director, entity brain, perception math,
      │                                    case board, objectives, damage/downed/revive, economy rules.
      │                                    Deterministic given (seed, command log). Unit-testable headless.
      ▼
/net (authority boundary)                Clients → Commands (inputs incl. view yaw/pitch, interact(id), ping)
      │                                    Server → Snapshots (interpolated entity, replicated state) + Events
      ▼
/engine adapters (presentation)          Rendering, animation, audio, VFX, UI, input mapping, navmesh queries
                                           (adapter interface so /sim can be tested with a fake nav)
```
- **INFERENCE:** Keeping rules in `/sim` with **no engine types** is the single most AI-agent-friendly decision. Claude Code can run and fix unit tests without launching the engine. Navigation and physics stay behind interfaces, with **fake implementations** (a grid nav) for tests.
- **ECS vs component-based (INFERENCE):** Overwatch shows ECS's value for many interacting abilities and for determinism [S46]. Hollow Laws has fewer than about 10 complex agents per match and runs AI server-side, so full ECS isn't needed for performance. Use the **engine's normal component model for presentation**, and **plain data plus systems inside `/sim`**: an "ECS-lite" without an ECS framework. This captures the determinism and testability benefits without the tooling cost.

## C3. Cross-cutting patterns (PROPOSAL)
- **Commands in, events out.** All player and bot intent becomes `Command{tick, player, type, payload}` (Command pattern [S44], authoritative server [S20]). The server validates and applies it, then emits domain events (`EvidenceFound`, `PlayerDowned`, `LawRevealed`). Command logs give **replays** and **regression tests** [S44].
- **Typed event channels, not one global bus** (cautions [S45]). One channel per domain (combat, case board, objectives, audio cues). Events carry the context they need, captured at emit time [S45].
- **State machines everywhere they belong:** match phase (Lobby → Arrive → Investigate → Bind → Escape → Results), player life state (Healthy → Injured → Downed → Dead/Echo → Spectator), director pacing, entity top level. Write them as **data tables** (`state, event, guard, next, action`) so they are diffable text.
- **Ability/Effect/Tag model** (GAS-inspired [S15], engine-agnostic): `Effect{tags, modifiers, duration, stacking}` applied to `Attributes` (health, stamina, noise_mult, visibility_mult). Laws, items, injuries and Warden roles all express themselves as effects and tags. One evaluation path means fewer special cases.

## C4. System-by-system notes (PROPOSAL unless marked)

| System | Design | Data (text) | Authority | Tests |
|---|---|---|---|---|
| **Player controller** | Server-authoritative movement from input commands, with client-side prediction for the local player only (predicted ghosts [S22]). Walk/crouch/sprint set noise and visibility multipliers | `controller.yaml` (speeds, noise per gait, stamina) | Server; client predicts self | Movement-to-noise mapping unit tests |
| **Camera** | FPS in matches; TPS in the hub (cosmetics showcase). The camera is presentation only, but **view yaw/pitch is input** (needed for observation Laws, A7) | `camera.yaml` (FOV, sensitivity defaults, gyro) | Client renders; server stores view dir | Observation-grace tests |
| **Interaction** | `Interactable{id, verbs[], duration, noise, requires_tags}`. Client sends `Interact(id, verb)`; the server checks range, LoS and tags | Per-prefab interactable data | Server | Range/tag validation tests |
| **Inventory & items** | Slot-based (4 slots plus 1 role tool; LC precedent of 4 slots, per `raw/stage1_coop_pc.md`). Items = data + effects | `items/*.yaml` | Server | Pickup/drop/transfer tests |
| **Objectives** | **Objective graph**: nodes (find_anchor, mark_law×2, collect_component×N, bind, escape) with prerequisites; the director reads progress | `objectives/<template>.yaml` | Server | Graph completion tests |
| **Puzzles (template-driven)** | `PuzzleTemplate{id, roles[], sockets_required, params_from_laws, steps[]}` instantiated per match against map sockets (e.g. valve routing) | `puzzles/*.yaml` | Server | Solvability tests per (template, map, seed) |
| **Evidence / case board** | Evidence = facts with `supports[law_ids]`/`contradicts[law_ids]` and reliability. The board shows candidate Laws; a **mark** is a team command; a wrong mark costs menace + a director card | `laws/*.yaml clues:`, `caseboard.yaml` | Server | Deduction-consistency tests (each Law set yields ≥1 clue path) |
| **Laws** | A8 | `laws/*.yaml` + optional module | Server | Per-Law scenario tests + combo validator |
| **Damage / health** | 2-hit model (Healthy → Injured → Downed); entity attacks are mostly "down" or "injure". Effects apply bleeding/marks | `combat.yaml` | Server | Hit resolution tests |
| **Downed / revive** | Bleed-out timer; teammate revive (hold); each down shortens the next timer (P7, L4D "third strike" precedent [S4]) | `downed.yaml` | Server | Timer/escalation tests |
| **Death / echo** | Echo state: see faint entity silhouettes, ping, nudge small objects, and a degraded voice channel (P4/P7). Forewarned precedent: dead "return as a servant" [S37] | `echo.yaml` (abilities, cooldowns) | Server | Echo cannot reveal hides to entity |
| **Escape** | Escape routes from map meta; the director picks the active route; the match ends when all living players exit or wipe | `maps/meta/*.yaml escape_routes` | Server | Reachability tests |
| **Story** | Founder's pages as collectible data; per-season chapter unlocks | `story/pages/*.yaml` | Server records, client displays | Unlock rule tests |
| **Dialogue** | Yarn Spinner or ink (text) for hub NPCs and radio chatter [S51][S52] | `.yarn` / `.ink` | Client (non-gameplay) | Script lint/validation |
| **Cinematics** | Minimal: in-engine sequences for the arrival and the hidden-Law reveal; skippable; never during live threat | Engine timeline assets | Client | — |
| **Progression** | Warden rank XP, Bestiary entries per confirmed Law, cosmetic unlocks found in cases | `progression.yaml` | Server / backend | Economy simulation tests |
| **Save / cloud save** | **All progression server-side** (Cloud Save-class service [S49]); the device only caches. FACT context: lost progress is a top mobile complaint (`raw/stage1_mobile.md` §"Lost progress") | Backend schema | Backend | Migration tests |
| **Cosmetics** | Pure presentation data with no gameplay effects ("no power sold") | `cosmetics/*.yaml` | Backend entitlement | Entitlement tests |
| **Live-ops config** | Remote Config ([S47] or [S48]) holds **tuning overrides, Law pool weights, weekly "Anomalous Case" seeds, event toggles**. The game ships with defaults; the server validates remote values against schemas | `liveops/*.json` mirrors remote keys | Backend → server | Schema validation of every remote payload |

## C5. Testability (PROPOSAL)
1. **Deterministic sim:** fixed tick (e.g. 20–30 Hz on the server), a seeded RNG per subsystem (director, entity, loot), and no wall-clock time in `/sim`. Given `(content_version, seed, command_log)`, the match outcome replays exactly. INFERENCE grounded in [S44] (command logs) and [S46] (determinism).
2. **Unit tests per Law:** each `tests:` scenario in a Law file compiles into a headless test using a **grid-world fake map**.
3. **Combo validator in CI** (A8.3): static rules plus a bot-sim sweep with an accelerated clock, the L4D precedent [S3].
4. **Golden replays:** keep 20–50 recorded command logs from playtests. Any rules change that alters their outcomes fails CI unless the expectations are updated on purpose.
5. **Engine-side tests:** Unity Test Framework Play Mode [S50] (or the Unreal/Godot equivalent) only for adapter integration: navmesh queries, animation events, network serialisation.
6. **AI debug output:** transition reason strings [S3] streamed to a text log per match. Claude Code can read these logs directly to diagnose behaviour.

## C6. Making it AI-agent-friendly (PROPOSAL)
- **One concept per file, small files.** `laws/unobserved_motion.yaml`, `bodies/matron.yaml`, `puzzles/valve_routing.yaml`. Agents edit them safely and diffs stay readable.
- **Schemas for everything** (JSON Schema [S53]; YAML validates against JSON Schema). Run a `validate` CLI on every change, so agents get immediate machine-readable errors.
- **The source of truth is your own YAML or JSON, not engine-serialised assets.** INFERENCE: Unity's YAML carries `fileID` cross-references [S43] that are fragile to hand-edit, and Godot `.tres` is friendlier [S42]. Either way, an importer that **generates engine assets from `/data`** keeps one clean text format no matter which engine D-05 picks.
- **Behaviour trees and state machines as text tables or YAML**, not only visual graphs. Visual editors (StateTree [S14], Unity Behavior [S16]) are fine for viewing, but agent edits need text. *Evidence insufficient on how well each engine's graph assets diff or merge; test this during the engine choice.*
- **Naming conventions and IDs** (`law.*`, `body.*`, `puzzle.*`, `clue.*`) with **localisation keys** rather than inline strings.
- **Docs as data:** each Law file carries its own design intent, counterplay and tests. Generated design docs (Bestiary pages, tuning sheets) come from the same files.
- **A headless match runner CLI:** `run_match --seed 42 --laws a,b,c --bots 4 --speed 20x --log out.jsonl`. This is the main loop for agent-driven balancing.

## C7. Engine mapping (for D-05; descriptive, not a recommendation)
| Need | Unity | Unreal | Godot |
|---|---|---|---|
| Data assets | ScriptableObjects [S41] (YAML on disk [S43]) | Data Assets / GAS data [S15] | Custom Resources `.tres` [S42] |
| AI decision | Unity Behavior graphs [S16] or custom HFSM | Behavior Trees, **StateTree** [S14] | Custom (no first-party BT; *evidence not gathered in this pass*) |
| Perception | Custom | **AI Perception** (sight/hearing/prediction) [S12] | Custom |
| Spatial queries | Custom | **EQS** [S13] | Custom |
| Navmesh | AI Navigation (Recast-based [S19]), links [S17], carving [S18] | Recast-based [S19] | Recast-based [S19] |
| Netcode | NGO / Netcode for Entities (predicted vs interpolated ghosts [S22]); Photon (*docs blocked in this pass*) | Built-in replication (*not researched here*) | High-level multiplayer (*not researched here*) |
| Live-ops / save | Unity Remote Config [S48], Cloud Save [S49]; or Firebase [S47] | Firebase [S47] / third-party | Firebase [S47] / third-party |
| Tests | Unity Test Framework [S50] | Automation framework (*not researched here*) | GUT/GdUnit (*not researched here*) |
- **INFERENCE:** Because the proposed `/sim` layer is engine-agnostic, most of §A and §C survive any engine choice. Unreal gives the most AI scaffolding out of the box (Perception, EQS, StateTree). Unity and Godot need more custom AI code but have friendlier text data paths for agents.

---

## 8. Open questions and risks for the vertical slice
1. Server-side "observation" with 4–5 players and mobile latency. Does the grace window feel fair? (A7)
2. Dynamic salt lines versus navmesh rebuild cost. Prefer sockets? (A5)
3. On-device keyword spotting accuracy for "speaking its name" across accents, plus a ping fallback. (A4.2; voice stage)
4. Do authored maps with variant slots give enough replay with Laws, or is procedural layout needed later? (B2.12)
5. Map size envelope vs proximity voice isolation. (B3)
6. Combo-validator thresholds: what wipe or escape rates count as "unfair"? Needs playtest calibration. (A8.3)
7. Do bots keep deduction human while still being useful solo? (A10)

---

## 9. Sources

Access notes: fandom pages were retrieved via the MediaWiki API (`https://<wiki>.fandom.com/api.php?action=parse&page=<Page>&prop=wikitext&format=json`) on 2026-10-06. Their public page URLs are listed below.

| ID | Source | URL |
|---|---|---|
| S1 | T. Thompson, "The Perfect Organism: The AI of Alien: Isolation", Game Developer | https://www.gamedeveloper.com/design/the-perfect-organism-the-ai-of-alien-isolation |
| S2 | "Revisiting the AI of Alien: Isolation", Game Developer | https://www.gamedeveloper.com/design/revisiting-the-ai-of-alien-isolation |
| S3 | M. Booth, "The AI Systems of Left 4 Dead", Valve, 2009 (PDF) | https://cdn.fastly.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf |
| S4 | M. Booth, "Replayable Cooperative Game Design: Left 4 Dead", GDC 2009 (PDF) | https://cdn.fastly.steamstatic.com/apps/valve/2009/GDC2009_ReplayableCooperativeGameDesign_Left4Dead.pdf |
| S5 | J. Orkin, "Three States and a Plan: The A.I. of F.E.A.R.", GDC 2006 (PDF) | https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf |
| S6 | D. Isla, "Handling Complexity in the Halo 2 AI", GDC 2005 (Game Developer) | https://www.gamedeveloper.com/programming/gdc-2005-proceeding-handling-complexity-in-the-i-halo-2-i-ai |
| S7 | Dawe, Gargolinski, Dicken, Humphreys, Mark, "Behavior Selection Algorithms: An Overview", Game AI Pro ch. 4 | http://www.gameaipro.com/GameAIPro/GameAIPro_Chapter04_Behavior_Selection_Algorithms.pdf |
| S8 | R. Graham, "An Introduction to Utility Theory", Game AI Pro ch. 9 | http://www.gameaipro.com/GameAIPro/GameAIPro_Chapter09_An_Introduction_to_Utility_Theory.pdf |
| S9 | T. Humphreys, "Exploring HTN Planners through Example", Game AI Pro ch. 12 | http://www.gameaipro.com/GameAIPro/GameAIPro_Chapter12_Exploring_HTN_Planners_through_Example.pdf |
| S10 | M. Lewis & D. Mark, "Building a Better Centaur: AI at Massive Scale", GDC 2015 | https://www.gdcvault.com/play/1021848/Building-a-Better-Centaur-AI |
| S11 | K. Dill & D. Mark, "Improving AI Decision Modeling Through Utility Theory", GDC 2010 | https://www.gdcvault.com/play/1012410/Improving-AI-Decision-Modeling-Through |
| S12 | Epic, "AI Perception in Unreal Engine" | https://dev.epicgames.com/documentation/en-us/unreal-engine/ai-perception-in-unreal-engine |
| S13 | Epic, "Environment Query System Overview" | https://dev.epicgames.com/documentation/en-us/unreal-engine/environment-query-system-overview-in-unreal-engine |
| S14 | Epic, "StateTree in Unreal Engine" | https://dev.epicgames.com/documentation/en-us/unreal-engine/state-tree-in-unreal-engine |
| S15 | Epic, "Gameplay Ability System" | https://dev.epicgames.com/documentation/en-us/unreal-engine/gameplay-ability-system-for-unreal-engine |
| S16 | Unity, "Unity Behavior" package manual | https://docs.unity3d.com/Packages/com.unity.behavior@1.0/manual/index.html |
| S17 | Unity, AI Navigation package manual | https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/index.html |
| S18 | Unity, NavMesh Obstacle | https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/NavMeshObstacle.html |
| S19 | Recast Navigation (GitHub) | https://github.com/recastnavigation/recastnavigation |
| S20 | G. Gambetta, "Client-Server Game Architecture" | https://www.gabrielgambetta.com/client-server-game-architecture.html |
| S21 | G. Gambetta, "Entity Interpolation" | https://www.gabrielgambetta.com/entity-interpolation.html |
| S22 | Unity, Netcode for Entities, "Ghost snapshots" | https://docs.unity3d.com/Packages/com.unity.netcode@1.0/manual/ghost-snapshots.html |
| S23 | Phasmophobia Wiki, "Hunt" (community) | https://phasmophobia.fandom.com/wiki/Hunt |
| S24 | Phasmophobia Wiki, "Map" | https://phasmophobia.fandom.com/wiki/Map |
| S25 | Phasmophobia Wiki, "Ghost Room" | https://phasmophobia.fandom.com/wiki/Ghost_Room |
| S26 | Lethal Company Wiki, "Interior" | https://lethal-company.fandom.com/wiki/Interior |
| S27 | Lethal Company Wiki, "Moons" | https://lethal-company.fandom.com/wiki/Moons |
| S28 | Lethal Company Wiki, "Mechanics" | https://lethal-company.fandom.com/wiki/Mechanics |
| S29 | Lethal Company Wiki, "Coil-Head" | https://lethal-company.fandom.com/wiki/Coil-Head |
| S30 | Lethal Company Wiki, "Bracken" | https://lethal-company.fandom.com/wiki/Bracken |
| S31 | Dead by Daylight Wiki, "Realms" (map sizes, tiles) | https://deadbydaylight.fandom.com/wiki/Realms |
| S32 | Dead by Daylight Wiki, "Pallets" | https://deadbydaylight.fandom.com/wiki/Pallets |
| S33 | Dead by Daylight Wiki, "Windows" | https://deadbydaylight.fandom.com/wiki/Windows |
| S34 | Dead by Daylight Wiki, "Terror Radius" | https://deadbydaylight.fandom.com/wiki/Terror_Radius |
| S35 | Dead by Daylight Wiki, "Killer Shack" | https://deadbydaylight.fandom.com/wiki/Killer_Shack |
| S36 | Dead by Daylight Wiki, "Breakable Walls" | https://deadbydaylight.fandom.com/wiki/Breakable_Walls |
| S37 | FOREWARNED, Steam store (app 1562420; text via Steam appdetails API) | https://store.steampowered.com/app/1562420/FOREWARNED/ |
| S38 | Granny facts via `raw/stage1_mobile.md` §2.4 (Wikipedia + Google Play) | https://en.wikipedia.org/wiki/Granny_(video_game_series) · https://play.google.com/store/apps/details?id=com.dvloper.granny&hl=en_US |
| S39 | "The tricky design problem of SOMA's memorable monsters", Game Developer | https://gamedeveloper.com/design/the-tricky-design-problem-of-i-soma-i-s-memorable-monsters |
| S40 | Wikipedia, "Apex Legends" (ping system) | https://en.wikipedia.org/wiki/Apex_Legends |
| S41 | Unity, "Architect game code with ScriptableObjects" | https://unity.com/how-to/architect-game-code-scriptable-objects |
| S42 | Godot Docs, "Resources" | https://docs.godotengine.org/en/stable/tutorials/scripting/resources.html |
| S43 | Unity Manual, "Format of Text Serialized files" | https://docs.unity3d.com/Manual/FormatDescription.html |
| S44 | R. Nystrom, Game Programming Patterns, "Command" | https://gameprogrammingpatterns.com/command.html |
| S45 | R. Nystrom, Game Programming Patterns, "Event Queue" | https://gameprogrammingpatterns.com/event-queue.html |
| S46 | T. Ford, "Overwatch Gameplay Architecture and Netcode", GDC 2017 | https://www.gdcvault.com/play/1024001/-Overwatch-Gameplay-Architecture-and |
| S47 | Firebase Remote Config docs | https://firebase.google.com/docs/remote-config |
| S48 | Unity Remote Config docs | https://docs.unity.com/ugs/manual/remote-config/manual/WhatsRemoteConfig |
| S49 | Unity Cloud Save docs | https://docs.unity.com/ugs/en-us/manual/cloud-save/manual |
| S50 | Unity Test Framework manual | https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/index.html |
| S51 | inkle, ink (GitHub) | https://github.com/inkle/ink |
| S52 | Yarn Spinner | https://www.yarnspinner.dev/ |
| S53 | JSON Schema, "What is JSON Schema" | https://json-schema.org/overview/what-is-jsonschema |
| S54 | "Horror in the making: how Red Barrels outlasted Outlast", Game Developer | https://gamedeveloper.com/design/horror-in-the-making-how-red-barrels-outlasted-i-outlast-i- |
| S55 | Kinetic Games, Phasmophobia voice recognition update (VOSK), via `raw/stage1_coop_pc.md` | https://kineticgames.co.uk/blog/phasmophobia-voice-recognition-update |
| S56 | DEVOUR escalation per ritual item, via `raw/stage1_coop_pc.md` (Wikipedia/Steam) | https://en.wikipedia.org/wiki/Devour_(video_game) |
| S57 | Internal: approved concept and pillars | `../04_GAME_CONCEPTS.md`, `../03_HORROR_DESIGN.md` |

**Sources attempted but unavailable in this pass:** Valve Developer Wiki "Source Multiplayer Networking" (HTTP 403); Photon Fusion docs (bot-check page); Wikipedia "Granny (video game)" (404; the series page was used via earlier research); Unity Netcode for GameObjects latency page (moved); PC Gamer RE2 Mr X interview (body not retrievable); Lethal Company's use of DunGen (unverified); GDC talks on companion AI (could not be located without search).
