# Stage 3 — Horror Design Research (Evidence Base)

**Project:** Original mobile-first (Android/iOS) 4–5 player co-op supernatural horror (investigation, puzzles, stealth, chases, downed/revive, escape)
**Date:** 2026-10-06
**Type:** Research only. No design decisions are final.

**How to read the labels**
- **FACT** — backed by a source I actually opened or a primary/credible summary I found (source tag in brackets, full URLs in the Source List at the end).
- **INFERENCE** — my reasoning from the evidence. It is not proven.
- **Evidence insufficient** — I could not find solid support.

**A note on source quality.** Primary sources I read directly: Valve's Left 4 Dead slide decks (2009, two PDFs), the PMC full text of Tashjian et al. (2022), and the APS, Game Developer, Kotaku and Frictional-related articles. Some academic papers (Marak et al. 2024, Andersen et al. 2026, Hye-Knudsen et al. 2024) were paywalled or returned 403 errors. For those I rely on their abstracts, or on university and press summaries, and I say so where it matters.

---

## 1. Executive Summary

1. **Fear has a sweet spot, and it is an inverted U.** Too little fear is boring and too much is unpleasant. Enjoyment peaks at moderate, *fluctuating* arousal, not at maximum terror [Andersen et al. 2020]. Pacing should be designed as a controlled dose.
2. **Anticipation is worth more than shock.** Valve built Left 4 Dead around "Dramatic Anticipation" (event X signals that dangerous event Y is coming soon) [Booth 2009b]. Hitchcock's rule is "fifteen seconds of surprise" versus "fifteen minutes of suspense" [Hitchcock/Truffaut via No Film School]. Clinical research ties anxiety to the *anticipation* of uncertain threat [Grupe & Nitschke 2013].
3. **Unexpected threats produce the strongest physical responses** [Tashjian et al. 2022]. Startle responses fade with repetition (habituation) [general startle literature]. Grip calls repetition "a deadly sin" in horror [Grip, via search results].
4. **Co-op does not simply reduce fear.** The best evidence points the other way: friends *raise* overall arousal through "fear contagion" [Tashjian et al. 2022]. Close pairs show more heart-rate synchrony and more arousal [Andersen et al. 2026, *Emotion*]. Co-op Dark Pictures players showed *more* stress, partly from worrying about their partner [Marak et al. 2024]. **But** co-op also produces laughter. Fear and humour share mechanisms, and people often laugh right after a jump scare [Hye-Knudsen et al. 2024]. Lethal Company openly calls itself "a game about laughing at death" [Zeekerss via PushToTalk].
5. **Separation is the key fear lever in co-op.** L4D's special infected exist to "make players fear becoming separated from the group" [Booth 2009b]. Phasmophobia's shy ghosts respond only to players who are alone, and dead players lose radio contact [Whaley, Revenant]. Proximity voice turns distance into silence, and silence into dread [PushToTalk; Lethal Company press].
6. **A believable monster beats a cheating monster.** Alien: Isolation splits the AI into an all-knowing *director* that controls pacing and an *alien* that must sense the player honestly. A "menace gauge" sends the alien away when pressure peaks. Behaviours unlock over time, which feels like the alien is learning [Thompson, Game Developer].
7. **Repetition and visible mechanics kill fear.** Death and gory death scenes give relief rather than fear. Seeing the monster up close "destroys player's imagination" [Grip via DSOGaming]. Repeated hide-and-seek makes players "impatient rather than terrified" [Kotaku on SOMA]. Too-mechanical AI feels systemic, and too-random AI feels like "a haze" [Grip, Game Developer].
8. **Replayability comes from "structured unpredictability".** L4D curates randomness inside designed limits: shuffled boss slots with no repeats, designer-placed item sites the Director switches on or off. Static placement leads to memorisation and one "optimal strategy" [Booth 2009a].
9. **Mobile is hostile to horror audio and darkness.** One 2022 survey found over 91% of mobile gamers play with sound off [TapResearch]. An older 2013 dataset found 73% sound on but only 3% using headphones [Appington via TouchArcade]. Median mobile session is about 4.5 minutes, and about 10 minutes for multiplayer games [GameAnalytics 2025]. 53% of players play in bed, which suits horror [MocoSpace 2012]. Identity V (asymmetric 4v1 horror on mobile) shows the genre can work at scale (300M+ users claimed) [Identity V press; PocketGamer.biz].

---

## 2. Fear Psychology — What the Research Says

### 2.1 Recreational fear and the "sweet spot"
- **FACT** — Andersen, Schjoedt, Price, Rosas, Scrivner & Clasen (2020), *Psychological Science* 31(12): 110 haunted-house visitors (ages 12–57) wore heart-rate monitors. **Enjoyment has an inverted-U relationship with self-reported fear.** Fright rises in a straight line with *large-scale* heart-rate swings. Enjoyment has an inverted-U relationship with *small-scale* heart-rate swings. The authors conclude enjoyment relates to arousal dynamics that are "just right" [APS Observer; Aarhus RFL].
  - Lead author: "If people are not very scared, they do not enjoy the attraction as much… a 'just-right' amount of fear is central for maximizing enjoyment" [APS Observer].
- **FACT** — Andersen, Kiverstein, Miller & Roepstorff (2023), *Psychological Review*, "Play in Predictive Minds": play deliberately creates uncertainty so the player gets the pleasure of resolving it, within a "sweet spot" of uncertainty [Big Think; PMC/Frontiers listings].
- **INFERENCE** — For a game, fear should *oscillate* (tension, then release, then tension). Holding fear at maximum moves players past the peak of the U and into unpleasantness or quitting. The L4D Director (Section 4.1) puts the same idea into an algorithm.

### 2.2 Who seeks fear, and why
- **FACT** — Clasen, Kjeldgaard-Christiansen & Johnson (2020), *Evolutionary Behavioral Sciences* 14(3): a survey of 1,070 people found sensation seeking and intellect/imagination predict liking horror. This supports **threat-simulation theory**: horror lets people rehearse threats in a safe setting ("benign masochism") [PSU PDF; PsyPost].
- **FACT** — Scrivner, Andersen, Schjødt & Clasen (2023), *Journal of Media Psychology*: three types of horror fan. **Adrenaline junkies** get a mood boost. **White-knucklers** and **dark copers** learn about themselves, and dark copers use horror to manage anxiety [Aarhus Pure; Psychology Today].
- **FACT** — Scrivner, Johnson, Kjeldgaard-Christiansen & Clasen (2021), *Personality and Individual Differences* 168: horror fans were more psychologically resilient during COVID-19 [PsyPost; Improbable].
- **INFERENCE** — A 4–5 player lobby will mix these types. One fear level will not suit everyone. This argues for systems that let *individuals* steer how much fear they get (scouting alone versus staying with the group), not only a global difficulty setting.

### 2.3 Fear in games specifically: interactivity and vulnerability
- **FACT** — Lynch & Martins (2015), *Journal of Broadcasting & Electronic Media* 59(2): 269 students. About 53% had been frightened by horror games, and just over 40% enjoyed that fear. **"Interactivity emerged as the most spontaneously reported cause of fear."** Players described feeling "helpless, hunted, and overwhelmed." Darkness, the unknown and disfigured humans were common triggers. Graphic realism mattered more than realistic scenarios. Men and women reported fear equally often [ScienceDaily/EurekAlert; BPS Research Digest].
- **FACT** — Perron's *The World of Scary Video Games* (Bloomsbury, 2018) is the main book-length study of videoludic horror, covering *Haunted House* (1981) through *Amnesia* and *The Evil Within* [publisher/library listings]. **Evidence insufficient**: I could not get the full text of Perron's fear categories (e.g., gameplay emotions and anticipation), and the Game Studies review returned a connection error. Do not quote Perron's frameworks until someone has read the book.
- **FACT** — Outlast: Red Barrels chose "no-combat-at-all" for "a more focused experience." Early playtests found players "weren't scared early enough. They felt like a spectator and not a protagonist." The team restructured the first act [Game Developer, Outlast article].

### 2.4 Uncertainty and anticipation
- **FACT** — Grupe & Nitschke (2013), *Nature Reviews Neuroscience*: "Uncertainty about a possible future threat disrupts our ability to avoid it… and thus results in anxiety." Their model puts *anticipation* of uncertain threat at the centre of anxiety [PMC4276319].
- **FACT** — Hitchcock to Truffaut: a surprise bomb gives "fifteen seconds of surprise", while a bomb the audience knows about gives "fifteen minutes of suspense" [No Film School; Bordwell].
- **FACT** — Booth (Valve, GDC 2009): "Dramatic Anticipation — set up moments where event X implies interesting event Y after a short delay. Anticipation of imminent reward/punishment is very powerful." Examples: the Witch's sobbing ("particularly when her position is unknown"), the Tank's distant yells and footsteps, Boomer bile signalling a horde, car alarms as "double anticipation", and survivors on their "third strike" [Booth 2009b].
- **FACT** — Tashjian et al. (2022), *Psychological Science*, 156 adults in a 30-minute haunted house: **unexpected** scares produced more frequent and larger skin-conductance responses than predictable ones. When expected and unexpected elements were mixed, responses were *blunted* [PMC9096462; APS release].
- **INFERENCE** — Use both, in layers. *Telegraphed* threats (sound cues, rising signs) give sustained dread. *Rare, unpredictable* strikes give phasic peaks. Do not stack every scare type at once. Tashjian's blunting result hints that overload flattens the response.

### 2.5 Social fear: does co-op reduce fear?
**Short answer: the evidence says co-op mostly *increases* arousal and stress, while also adding humour and comfort.**
- **FACT** — Tashjian et al. (2022): being with friends raised *tonic* (baseline) arousal, which went with stronger fright. The authors read this as **fear contagion**: "arousal projected by friends was more relevant than that of strangers" [PMC9096462; Scientific American].
- **FACT** — Andersen et al. (2026), *Emotion*, "Scared together", N = 347 haunted-house visitors in groups: heart-rate synchrony appeared on timescales from about 25 s to about 55 min. More synchrony meant more arousal, and socially close pairs synchronised more [NYU IFP abstract listing; press summaries]. (Full text not read.)
- **FACT** — Marak, Markocki & Siuda (2024), HICSS-57, analysing 42 co-op Let's Play runs of the Dark Pictures Anthology: co-op "cause[s] players to feel more discomfort compared to a single-player mode." The split view raises stress because players fear for *the other player too* [HICSS ScholarSpace abstract].
- **FACT** — Zillmann et al. (1986, and later work with Mundorf) found horror enjoyment depends on how a companion reacts, which the authors linked to gender-role socialisation (the "snuggle theory") [Marginal Revolution summary; SAGE DOI listing]. Old, culturally dated findings, but they show that *other people's reactions change your own experience*.
- **FACT** — Booth (2009b): incapacitating special-infected attacks "make players fear becoming separated from the group" and "give players near the incapacitated victim the opportunity to be the hero… Players really enjoy helping each other."
- **INFERENCE** — Co-op changes *what* players fear more than *how much*. Fear moves from "I will die" toward "I will be cut off", "my friend is in danger", and "I can't hear them anymore." Design should use these social fears and not try to rebuild single-player isolation.

### 2.6 Laughter: when fear tips into comedy
- **FACT** — Hye-Knudsen, Kjeldgaard-Christiansen, Boutwell & Clasen (2024), *Evolutionary Psychology*, "First They Scream, Then They Laugh": fear and humour overlap. Humour depends on judging a violation as *benign*. Startle responses "tend to pull audiences out of the narrative," which frees them to find their own fear funny. Haunted-house CCTV showed visitors fleeing and then laughing after jump scares [Aarhus RFL blog]. (A circulating figure of "74–77% laughed" appeared only in a secondary summary that I could not verify. **Do not cite it.**)
- **FACT** — Lethal Company: Zeekerss says "it's actually a game about laughing at death." Proximity chat, "ridiculous creatures" and "retro jank" produce emotional whiplash that players share [PushToTalk]. Critics note Zeekerss "understands comic/horrific timing… with jumps or jokes; often both" [Yahoo/PC Gamer syndication].
- **FACT** — "Friendslop" is slang (originally mocking) for cheap indie co-op games, mostly horror, such as Lethal Company, Content Warning and R.E.P.O., where "the fun comes almost entirely from the people you play with" [Know Your Meme; Insider Gaming; AV Club].
- **FACT** — A critic found Phasmophobia "hilariously creepy," with fun in "laughing at your friends' screams" [Whaley, Revenant Journal].
- **INFERENCE: what makes players laugh instead of fear** (drawn from the above):
  1. **Benign appraisal**: the threat is plainly harmless or absurd, or the cost of failure is trivial.
  2. **Startle without stakes**: a jump scare with nothing after it breaks immersion, and laughing at yourself follows (Hye-Knudsen).
  3. **Physics comedy**: ragdolls, clipping and silly animation (Lethal Company's deliberate jank).
  4. **Hearing a friend panic while you are safe**: the asymmetric view turns their fear into your entertainment.
  5. **Visible mechanics**: a monster stuck on geometry or looping a path.
  6. **Too much exposure**: an up-close monster loses mystery (Grip).
- **INFERENCE** — Laughter is not failure in co-op horror. It is the release half of the tension cycle, and it is a big driver of virality. The design goal is **laugh and then re-scare**: let the laughter happen, then use it. For example, noise from laughing could attract the entity (as Phasmophobia's voice detection does), so the comic release creates new danger.

### 2.7 The uncanny
- **FACT** — Tinwell et al., "Uncanny behaviour in survival horror games" (N = 100, 13 clips): strangeness and fear rose when voice, facial expression and lip-sync were less human-like. **Characters with the worst sync were rated most frightening.** A lack of upper-face expression during speech made things more uncanny, especially for fear and sadness [Aalborg VBN PDF].
- **INFERENCE** — On mobile, where render budgets are tight, *deliberate* uncanniness (wrong timing, mismatched voice, still faces) is a cheap and research-backed fear tool. It can work better than high-fidelity gore.

---

## 3. Craft Topics

### 3.1 Anticipation vs. shock (jump scares)
- **FACT** — Startle responses get smaller with repeated exposure (habituation) [startle-reflex literature, summarised in search results; one grey-seal study found the *opposite* (sensitisation) for sustained avoidance, PMC3101131].
- **FACT** — Unexpected scares give the biggest phasic responses [Tashjian 2022].
- **FACT** — Grip: monsters should not be introduced in cutscenes ("devastating", "a crutch"). Do not rely only on jump scares [Vice].
- **INFERENCE: when jump scares work.** (a) They are rare. (b) They come after a period of built-up tension, so they release that tension. (c) What is behind them is a real threat with consequences. (d) They vary in timing and form. **When they fail.** (a) They are frequent or rhythmic. (b) They are scripted at the same spot on every run (memorised by run two, which matters for replayable co-op). (c) They have no consequence afterwards, which means laughter. (d) They are loud stings standing in for fear (likely annoying to speaker-less mobile players).

### 3.2 Uncertainty, darkness, limited information
- **FACT** — Lynch & Martins: darkness and the unknown are top self-reported fear triggers.
- **FACT** — Identity V devs: "Fear always springs from the unknown"; "That feeling that you never know what is there hiding behind you… is the feeling we want to deliver" [PocketGamer.biz].
- **FACT** — Kotaku on SOMA: "the most frightening parts of SOMA come when the player is imagining things." Grip calls the horror "existential dread that's slowly unveiled."
- **FACT** — Outlast's night-vision camcorder runs on scarce batteries and is the only way through many pitch-black areas [GamingBolt; Wikipedia summary].
- **INFERENCE (mobile)** — Pure blackness fails on a phone in a bright room because of glare and low perceived contrast. Design *information limits* that do not depend on luminance: narrow field of view, fog, occluding geometry, audio-only cues with visual subtitles or indicators, unreliable instruments (flickering EMF-style readers), and gaps in teammate communication.

### 3.3 Isolation and vulnerability
- **FACT** — L4D treats the whole survivor team as "the player". "Abandoning the team = death." Separation is enforced through enemy design, not "invisible leashes, teleporting stragglers… 'out of bounds' damage" [Booth 2009b].
- **FACT** — Phasmophobia: some ghosts give evidence only to lone investigators, which pushes the group to split up. Dead players lose radio for the rest of the match [Whaley, Revenant]. Hunts trigger off team sanity (about 50% average for most ghosts) [Phasmophobia Wiki — community source, lower confidence].
- **FACT** — Red Barrels: no combat, because "we didn't want him to know how to fight" [GamingBolt interview].
- **INFERENCE** — The best co-op horror loop is **"incentivised separation"**: objectives that reward splitting up (more coverage, solo-only evidence, two-person puzzles in separate rooms), set against threats that punish being alone. The tension comes from the player's own choice.

### 3.4 Audio horror and silence
- **FACT** — Dead Space (Don Veca): music "sometimes very subtle, but can at a moment's notice move seamlessly into a blaring dissonant cacophony" [Designing Sound]. A "fear emitter" system drives music by what the player is doing, so sounds rarely repeat [search-result summary of Game Informer / Designing Sound coverage; the full technical write-up was not read].
- **FACT** — Alien: Isolation keeps simulating the alien while it is unseen in vents, and its sounds play from its true position [Thompson, Game Developer]. L4D gives each boss a sound signature: the Witch's crying, the Tank's music and footfalls [Booth 2009b].
- **FACT** — Ekman & Lankoski (2009) analyse sound and emotional structure in *Silent Hill 2* and *Fatal Frame* (McFarland, *Horror Video Games*) [Aalto]. Full text not read.
- **FACT (mobile)** — TapResearch (2022, n = 2,400 mobile gamers): ">91%… play their games with sound off"; about 60% listen to music or TV while playing. Appington (2013): 73% had volume at 10% or more, but **only 3% used headphones**; 90% sound-on in China/Korea versus 58% in the UK [TapResearch; TouchArcade]. *These conflict. Methods differ (self-report versus device telemetry), samples differ (casual app gamers versus a wider base), and the data is nine years apart.*
- **INFERENCE** — Audio cannot be the *only* channel for threat. Every key audio cue needs a redundant visual or haptic form (directional indicators, vibration patterns, subtitles that describe sound). At the same time, the game should openly *push* players toward headphones ("best with headphones, in the dark"), because co-op voice players are probably already wearing headsets. **Evidence insufficient** on headset rates among mobile *multiplayer voice* users specifically.

### 3.5 Environmental storytelling
- **FACT** — Valve: item caches are *designer-placed* even though the Director chooses which ones appear, partly because it "allows visual storytelling/intention" [Booth 2009a].
- **FACT** — Phasmophobia's maps use a "familiar sense of every-day Americana" turned threatening [Whaley].
- **FACT** — Grip wants horror that "grows over time" rather than short-term monster scares, and wants narrative depth beyond "primal lizard brain" scares [Vice; search summaries].
- **Evidence insufficient** — I found no controlled study on environmental storytelling and fear. Treat this as craft knowledge.

### 3.6 False safety
- **FACT** — L4D's "Relax" phase holds minimal threat for 30–45 s, *except* that bosses are not affected by adaptive pacing [Booth 2009b]. So even the "safe" time can contain a Tank.
- **FACT** — Alien: Isolation added locker searching and small-vent crawling "only after the player has repeatedly escaped" using those methods [Thompson, Game Developer revisit]. A hiding place that was safe stops being safe.
- **INFERENCE** — Safe zones should be *mostly* reliable, so they actually let players relax, but not *perfectly* reliable. Eroding safety slowly over a match (the entity learns hiding spots, the lights in the safe room flicker) keeps the U-curve from flattening into routine.

### 3.7 Monster behaviour design (case studies)

**Alien: Isolation (Creative Assembly, 2014)** [Thompson, Game Developer ×2]
- **FACT** — Two brains. The **Director** always knows where the player is and manages a **menace gauge**, which rises when the alien is close, in line of sight, or quickly reachable. At the threshold it sends the alien *backstage* (into vents). The **Alien** uses sensors only: four vision cones (normal, focused, peripheral, close), vision that builds over time and is affected by smoke and light, and graded sound (gunfire is loudest; crouch, walk and run are graded). "The alien is never allowed to cheat."
- **FACT** — A behaviour tree of 100+ nodes with branches that unlock over time ("never tied to player deaths"), which creates the illusion of learning. Search radius tightens on repeat passes. The alien teleports only twice in a 12–18 hour campaign (for cutscenes).
- **FACT** — Criticism from Grip: dying and watching a gory scene "makes you relax," and close-up exposure "destroys player's imagination" [DSOGaming].

**Resident Evil 2 (2019) — Mr. X**
- **FACT (community/secondary, lower confidence)** — He investigates noise, wanders on search routes when he loses the player, and his senses reportedly sharpen if he goes undiscovered. Players escape by breaking line of sight and avoiding noise [Steam discussions; a hobbyist behaviour-tree study]. Capcom has not published the AI design. A PC Gamer interview with the director exists, but the article body did not load. **Evidence insufficient** for Capcom's actual intent.
- **INFERENCE** — Mr. X's strength is *audible relentlessness*: heavy footsteps let players track him without seeing him, which is pure anticipation.

**Amnesia: The Bunker (Frictional, 2023)**
- **FACT** — A systemic, sound- and light-sensitive Beast. A generator that keeps lights on makes the Beast less likely to pursue. Procedural elements and replayability were explicit goals. Director Fredrik Olsson wanted to avoid "linearity and predictability" [Wikipedia; GodIsAGeek; MP1st].
- **FACT** — Death design changed across the series. Rebirth returns the player to just past the encounter, with hidden narrative costs. The Bunker treats death as learning [Dread Central, author interpretation].

**SOMA (Frictional, 2015)** [Game Developer; Vice/Motherboard; PC Gamer; Kotaku]
- **FACT** — Ambiguous monster behaviour backfired: players "either… ran straight up to the monsters… or they'd stay away." Grip on the core tension: "If it's too mechanical, it's a very uninteresting, systemic feel. And if it's too random, monster interactions will be a haze." The fix was to make behaviour polarised and readable.
- **FACT** — Players found monsters "too stressful or frustrating". The fan "Wuss Mode" mod became the most-subscribed Workshop mod. Frictional added an official **Safe Mode** in 2017, where monsters stay but don't kill unless provoked.
- **FACT** — Grip on death: it moves the player from terror to "I need to beat this gameplay section." He suggests a "fate worse than death" that progressively worsens the player's state [Kotaku].

**Left 4 Dead (Valve, 2008)** — see Section 4.1.

### 3.8 Chase design
- **FACT** — L4D: Hunter "outrun[s] and kill[s] stragglers"; Smoker "pull[s] apart tightly coordinated teams"; the Tank "halts forward momentum" and forces the team onto defence [Booth 2009b].
- **FACT** — Alien: Isolation's designers built crawlspaces so the alien's chance of seeing the player is "drastically reduced," which keeps hiding feeling fair [Thompson].
- **INFERENCE: chase rules.** (1) Chases must be escapable through *player skill or team action*, not scripted luck. (2) The terrain must give readable escape options (loops, doors, vents). (3) Chases should be short and spiky, consistent with L4D's 3–5 s sustain-peak and then fade. (4) Losing a chase should create a *team* problem (a downed teammate), not a reload screen. (5) Mobile touch controls make precise evasion harder than on PC, so chase difficulty should come from route choice and timing, not twitch aiming. **Evidence insufficient** on mobile-specific chase usability. Playtest it.

### 3.9 Resource scarcity and risk/reward
- **FACT** — L4D: limited, required resources "encourage cooperation." Sharing "breaks the ice, builds group solidarity." A helpless teammate "demands cooperation" because "you will likely be in a similar situation soon" [Booth 2009b].
- **FACT** — Content Warning: three-day runs where filming scarier things earns more views, and views buy gear [Landfall press]. Risk is turned straight into reward.
- **FACT** — Outlast: camcorder batteries are the scarce resource that gates sight [GamingBolt].
- **INFERENCE** — The best scarcity in horror is *scarce safety* (light, battery, sanity, time), not scarce ammo. Risk/reward loops like "the scariest room holds the best loot or evidence" let each player self-select into fear (Section 2.2).

### 3.10 Pacing
- **FACT** — Valve's adaptive pacing came from Counter-Strike: "Constant, unchanging combat is fatiguing. Long periods of inactivity are boring. Unpredictable peaks and valleys of intensity create a powerfully compelling and replayable experience" [Booth 2009a/b].
- **FACT** — Outlast restructured its opening because players weren't scared early enough [Game Developer].

---

## 4. Systems Deep-Dives

### 4.1 The Left 4 Dead AI Director (primary source: Booth 2009a, 2009b)
- **FACT — Intensity model.** Each survivor's intensity value rises with damage taken, being incapacitated, being pulled or pushed off a ledge, and nearby infected dying (inversely by distance). It decays toward zero over time, **but does not decay while infected are actively engaging**. The Director tracks the **maximum** across all four survivors.
- **FACT — State machine.**
  - **Build Up**: full threat population until intensity crosses the peak threshold.
  - **Sustain Peak**: keep full threats for 3–5 s after the peak.
  - **Peak Fade**: switch to minimal population and wait for a natural break.
  - **Relax**: minimal threats for 30–45 s, or until survivors have travelled far enough. Then back to Build Up.
  - Bosses are *not* affected by adaptive pacing.
- **FACT — Structured Unpredictability.** This is "Not purely random, nor deterministically uniform": "collections of interesting possibilities selected at runtime using intentionally designed randomized constraints." Boss events (Tank, Witch, Nothing) are shuffled, and the same event cannot come twice in a row. "Low probability + High drama = Memorable… Set up many possible moments, knowing few will happen at any run." Static placement means "Players are good at memorizing… Removes suspense… Results in 'optimal strategy.'"
- **FACT — Spawning** happens out of sight, ahead of the team on the "flow distance", using the Active Area Set.
- **INFERENCE (adaptation)** — For a *horror* game (not an action shooter), the intensity inputs should include fear signals: proximity to the entity, time spent alone, darkness exposure, a teammate being downed, and voice loudness spikes if voice detection exists. Tracking the **max** across 4–5 players protects the most-stressed player. A second variable for the **group** could tune social beats such as "separation events". Mobile session limits (Section 5) mean the full cycle needs to fit inside a roughly 10–20 minute match, so expect multiple shorter cycles.

### 4.2 Player communication as a mechanic
- **FACT — Phasmophobia.** Speech recognition lets the ghost and some equipment hear key words. Saying the ghost's name raises its activity. Loud voices can be tracked during hunts. Kinetic added voice tracking because "lots of people thought it was a feature" already [GameSpot; Kinetic Games blog; Voicebot]. Console versions use VOSK speech recognition [Kinetic Games].
- **FACT — Lethal Company.** Always-on proximity voice. Distant players are reachable only by walkie-talkie. "Silence is an alarming sign" [Yahoo/PC Gamer; PushToTalk].
- **FACT — L4D** automatic vocalisations ("Hunter's got Zoey!", "Witch!") improve awareness and set "a baseline of camaraderie" [Booth 2009b]. These are a non-voice fallback.
- **FACT — Mobile voice context.** A Unity/Harris Poll survey reported that 78% of mobile multiplayer gamers communicate while playing, versus 89% on console and 87% on PC. A cited figure says 90.6% of Chinese gamers use built-in voice [search-result summaries of the Unity/Harris PDF and a FutureFive article; full PDF not read, medium confidence].
- **INFERENCE** — Proximity voice is the strongest "social horror" mechanic found. It turns physical separation into communication loss, makes silence meaningful, and creates the "hear your friend scream, then nothing" moment. On mobile, many players won't or can't use voice (public places, no mic etiquette, sound off). A **contextual ping and vocalisation system** like L4D's is required for parity. Voice-detection mechanics must be **opt-in or tunable**, so players in noisy places are not punished unfairly. Background noise on a phone mic could trigger false detections, so cap or smooth the input. **Evidence insufficient** on false-trigger rates.

---

## 5. Mobile-Specific Horror Constraints

| Constraint | Evidence | Label |
|---|---|---|
| Short sessions | Global median mobile session is about 4.45 min (top 25%: 8–9 min). **Multiplayer has the highest median, about 10 min, and top multiplayer games reach 22–23 min** [GameAnalytics 2025 benchmarks via search and Substack summary] | FACT |
| Where people play | MocoSpace 2012 (n ≈ 15,000): 96% play at home daily, 53% in bed, 72% while commuting, 83% while waiting [GamesBeat] | FACT (old, social-game sample) |
| Sound off / no headphones | TapResearch 2022: >91% sound off. Appington 2013: 73% sound on, 3% headphones | FACT (conflicting) |
| Small screen, glare | No controlled data found on horror readability under ambient light | Evidence insufficient |
| Interruptions (calls, notifications, app switch) | No horror-specific data found | Evidence insufficient; INFERENCE: matches must tolerate short disconnects (bot or "frozen in fear" stand-in, rejoin) |
| Mobile horror at scale is possible | Identity V (NetEase, 4v1 asymmetric horror, 2018): 100M downloads early on, later 300M+ users claimed. The devs focus on fear of the unknown and tune controls carefully [PocketGamer.biz; Identity V press release] | FACT (publisher-reported numbers) |
| Mobile horror ports can fail | Dead by Daylight Mobile (NetEase) shut down March 2025, citing "shifts in development and operational strategies" [Stevivor; Sportskeeda] | FACT. The cause is unclear, so do not read it as "horror fails on mobile" |
| Viral, simple mobile horror | Granny (DVloper, 2017) is widely reported as a 100M+ Play Store hit with a single house, single antagonist and YouTuber-driven spread | **Low confidence**: the sources found were low quality and are not cited as FACT. Verify against the Play Store listing |

**INFERENCE — Mobile implications**
1. **The match length budget** is about 10–20 minutes, matching multiplayer medians and leaving room for lobby time. The tension arc (Section 4.1) must compress into this. Plan 2–4 Build-Up/Relax cycles per match plus a finale.
2. **Multi-channel threat cues**: audio plus visual plus haptic. Haptics are a mobile advantage. A heartbeat vibration that tracks entity proximity works with the sound off.
3. **Contrast-safe darkness**: rely on occlusion, fog, narrow light cones and silhouettes rather than absolute black. Offer a brightness calibration screen.
4. **A "bed mode" fantasy**: market and design for the night-in-bed context (53% in bed). Recommend headphones and darkness at launch.
5. **Disconnect tolerance**: an interrupted player should not doom the team.
6. **Touch-friendly fear**: fear should come from decisions (go or stay, split or group, hide or run), not from precise aim or dexterity, which is frustrating on touch.

---

## 6. The Five Questions — Answers

### 6.1 What creates genuine fear?
1. **Anticipation of an uncertain, credible threat** [Grupe & Nitschke; Booth 2009b; Hitchcock].
2. **Vulnerability and loss of control** ("helpless, hunted, overwhelmed") [Lynch & Martins; Outlast].
3. **Unexpected but legitimate threat events** [Tashjian 2022], *rarely*.
4. **The unknown and imagination**: unseen, partly seen, heard-not-seen [Lynch & Martins; Kotaku/SOMA; Identity V devs; Grip].
5. **An honest, sensing monster that feels intelligent** [Alien: Isolation].
6. **Social stakes**: fear for friends, fear of separation, fear contagion [Tashjian; Marak et al.; Booth].
7. **Moderate, oscillating arousal**, the sweet spot [Andersen 2020].
8. **Uncanny wrongness** in faces, voice and timing [Tinwell].

### 6.2 What creates cheap frustration?
1. **Trial-and-error death loops**: death becomes a puzzle to beat, not a fear [Grip/Kotaku]. SOMA players' frustration produced a mod and then an official Safe Mode.
2. **Cheating or unreadable AI**: too random feels like "a haze", too mechanical feels "systemic" [Grip]. Players also need fair hiding [Thompson].
3. **Heavy-handed enforcement**: invisible leashes, teleporting stragglers, out-of-bounds damage. "Players rebel" [Booth 2009b].
4. **Constant intensity** ("fatiguing") or long dead time ("boring") [Booth 2009b].
5. **INFERENCE (mobile)**: fiddly touch controls in chases, audio-only cues for players with sound off, losing progress to an interruption.

### 6.3 What makes players laugh instead of being scared?
See Section 2.6. Summary: a **benign appraisal** (absurd threat or trivial cost), **startles with no follow-up**, **visible jank or physics**, **seeing friends panic from safety**, **over-exposed monsters**. **INFERENCE**: in co-op, laughter is inevitable and valuable for virality and bonding. Design the *re-scare after the laugh*.

### 6.4 What makes horror repetitive?
1. **Static scares and spawns**, leading to memorisation and one optimal strategy [Booth 2009a].
2. **Habituated startles** [startle literature].
3. **Repeated hide-and-seek** making players "impatient rather than terrified" [Kotaku; Grip].
4. **A monster with a fixed, fully learned behaviour set**. Alien: Isolation counters this by unlocking behaviours.
5. **Death and retry**, which strips away the unknown [Grip].

### 6.5 What makes horror replayable?
1. **Structured unpredictability**: designed possibility spaces with constrained randomness and no repeats [Booth 2009a/b].
2. **An adaptive director** reacting to the players, so peaks land in different places [Booth].
3. **Variable threat identity**: different entity types and rules per run, which players must *deduce* (Phasmophobia's ghost-type investigation, inferred from its design; Section 4.2).
4. **Emergent social stories**: "an interactive system that generates stories… some scary, some funny" [PushToTalk on Lethal Company]. Proximity voice multiplies these.
5. **Progression that feeds back into risk** (Content Warning views → gear).
6. **Escalating, learning monsters** [Alien: Isolation].
- **INFERENCE** — There is a real tension here. Grip's best horror is authored and slow-burn, while replayable co-op needs systems. The likely answer is **authored building blocks (rooms, events, entity "moves") combined by a director**, which is Valve's method.

---

## 7. Proposed HORROR DESIGN PILLARS (co-op, mobile-first)

> These are proposals for discussion, derived from the evidence above. Each pillar carries a confidence note.

### Pillar 1 — "Dose, Don't Flood" (Adaptive Tension Director)
**Rationale:** Enjoyment peaks at moderate, fluctuating fear. Constant intensity tires players and constant calm bores them.
**Evidence:** Andersen et al. 2020 (inverted U); Booth 2009a/b (Build Up, Sustain, Fade, Relax; intensity tracking; max across players); Alien: Isolation menace gauge.
**Do:** Track per-player and team stress. Run peak and valley cycles that fit a 10–20 minute match. Protect the most-stressed player by tracking the max. Let scripted boss or finale beats bypass adaptive pacing.
**Don't:** Hold maximum threat for minutes. Make valleys completely threat-free every time. Use a fixed timeline that ignores what players are doing.
*Confidence: High.*

### Pillar 2 — "Dread Over Jolt" (Telegraph, Then Strike Rarely)
**Rationale:** Anticipation lasts longer and holds up better than surprise. Startles habituate. Unexpected strikes are powerful precisely because they are rare.
**Evidence:** Booth's Dramatic Anticipation; Hitchcock's bomb; Grupe & Nitschke; Tashjian 2022; habituation literature; Grip on repetition.
**Do:** Give every entity a recognisable sound or omen signature that warns of danger. Build up to a payoff. Keep true jump scares rare, varied in timing, and *always* followed by real consequence.
**Don't:** Put scripted jump scares in fixed places (dead after run one). Use loud stings as a stand-in for threat. Stack many scare types at once.
*Confidence: High.*

### Pillar 3 — "Together Is Safer; Apart Is Necessary" (Incentivised Separation)
**Rationale:** In co-op, the main fear moves from death to *separation*. Players fear being cut off and fear for their friends. The tension should come from the *choice* to split up.
**Evidence:** Booth (special infected purpose, "Abandoning the team = death", no invisible leashes); Phasmophobia (solo-only evidence, radio loss on death); Marak et al. 2024 (fear for partner); Tashjian (friend contagion).
**Do:** Create objectives that reward splitting up: parallel puzzles, solo-only clues, coverage bonuses. Make threats that hunt stragglers. Make reunions feel like relief.
**Don't:** Force separation with cutscenes or hard leashes. Build objectives where staying in a clump is always best. Punish separation so harshly that players never try it.
*Confidence: High.*

### Pillar 4 — "Voices in the Dark" (Communication Is a Resource and a Risk)
**Rationale:** Proximity voice turns distance into silence and silence into dread. Voice detection turns talking (and laughing) into risk. Mobile needs a non-voice fallback.
**Evidence:** Lethal Company proximity voice and walkie-talkies; Phasmophobia speech recognition and loudness tracking; L4D vocalisations; Unity/Harris mobile communication data (medium confidence).
**Do:** Proximity voice plus scarce long-range radios. A contextual ping and auto-vocalisation system so muted players stay included. *Optional, tunable* voice detection (the entity reacts to loudness or its name). Dead players become "lost signals".
**Don't:** Require voice to play well. Let phone background noise cause unfair detection. Give free, unlimited global chat that removes the fear of isolation.
*Confidence: Medium-High. Mobile voice adoption needs testing.*

### Pillar 5 — "An Honest Predator" (Sensing AI, Directed From Above)
**Rationale:** Fear depends on believing the monster is intelligent and fair. Cheating feels like frustration, and pure randomness feels meaningless.
**Evidence:** Alien: Isolation's two brains (no cheating, menace gauge, backstage/frontstage, graded senses); Grip on mechanical versus random; SOMA's ambiguity failure.
**Do:** Separate a pacing director that knows everything from an entity that senses honestly (sight cones, graded noise, light). Make behaviour states *readable* through sound and animation. Unlock new behaviours over a match or campaign (it "learns" your hiding spots).
**Don't:** Teleport the entity onto players in view. Give it perfect knowledge. Make behaviour so ambiguous that players either ignore it or never engage.
*Confidence: High.*

### Pillar 6 — "Imagine More, Show Less" (Information Scarcity Without Pitch Black)
**Rationale:** The unknown and imagination drive fear. Over-exposure kills it. Mobile screens in bright rooms make pure darkness unreliable.
**Evidence:** Lynch & Martins (darkness, the unknown); Grip (seeing the monster "destroys player's imagination"; no cutscene reveals); Kotaku on SOMA; Identity V devs; Outlast camcorder.
**Do:** Partial sightings, silhouettes, sound-only presence, unreliable tools, limited light as a *resource*, fog and occlusion. Keep the entity's full form for rare moments. Calibrate for brightness.
**Don't:** Show the entity in full light for long. Rely on near-black scenes that disappear in daylight. Use cutscene monster reveals.
*Confidence: High on principle, Medium on mobile execution.*

### Pillar 7 — "Down, Not Out" (Failure Keeps the Fear Alive)
**Rationale:** Death and retry turn terror into relief and repetitive puzzle-solving. A teammate who is downed and helpless creates the strongest cooperative drama.
**Evidence:** Grip ("relief", "fate worse than death"); Booth (incapacitation gives "anticipation for both the victim and his teammates", hero rescues, "third strike"); SOMA Safe Mode history.
**Do:** Downed states with a bleed-out timer and team rescue. Escalating costs (fewer revives, lingering debuffs, "marked" by the entity). Spectating or "ghost" roles that keep dead players involved and scared. No gore death-cams that release tension.
**Don't:** Use instant game-over and reload. Use long death cutscenes. Leave dead players with nothing to do for 10 minutes (on mobile they will leave).
*Confidence: High.*

### Pillar 8 — "Structured Unpredictability" (Authored Blocks, Shuffled Runs)
**Rationale:** Replayable co-op needs runs that can't be memorised, but pure randomness produces mush.
**Evidence:** Booth 2009a/b (no repeats, designer-placed candidate sites, "low probability + high drama = memorable"); Amnesia: The Bunker's replayability goal; Phasmophobia's variable ghost identity.
**Do:** Author many possible events, rooms and entity "moves", and let the director pick a constrained subset each run. Vary the entity type or its rules each match, so players must *deduce* what they are facing. Include rare "legend" events.
**Don't:** Ship a single static script. Use unconstrained randomness that breaks fairness or storytelling. Insist every player sees every scare.
*Confidence: High.*

### Pillar 9 — "Laugh, Then Pay" (Use the Comedy Release)
**Rationale:** Co-op horror will produce laughter. Laughter is part of the fear-release cycle, and it drives sharing. Rather than fight it, turn it into the setup for the next scare.
**Evidence:** Hye-Knudsen et al. 2024 (scream, then laugh; benign appraisal); Lethal Company ("laughing at death", viral spread); friendslop discourse; Phasmophobia "hilariously creepy".
**Do:** Allow funny emergent moments (ragdolls, mimicry, mishaps). Then make noise and laughter matter (the entity hears it). Make stakes feel real again quickly after a laugh. Build in shareable moments (replays, clips).
**Don't:** Design deliberate slapstick that makes the entity a joke. Let the main monster become harmless or glitchy-looking. Over-expose it to the point of parody.
*Confidence: Medium. This balance is a tuning problem that needs playtests.*

### Pillar 10 — "Scarce Safety" (Risk/Reward Lets Players Choose Their Dose)
**Rationale:** Lobbies mix adrenaline junkies, white-knucklers and dark copers. Risk/reward lets each player choose how much fear to take on.
**Evidence:** Scrivner et al. 2023 (three fan types); Booth (limited resources encourage cooperation); Content Warning (risk becomes reward); Outlast batteries.
**Do:** Make light, battery, sanity, time and safe-room access the scarce currencies. Put the best loot or evidence in the most dangerous places. Make sharing resources between teammates easy.
**Don't:** Make ammo or combat the main currency (it turns horror into action). Use a single global difficulty as the only fear dial.
*Confidence: Medium-High.*

### Pillar 11 — "Built for the Phone in the Dark" (Mobile-Native Fear)
**Rationale:** Mobile players often have sound off, play in short sessions, are interrupted, and use touch. They also often play in bed at night, which is ideal for horror.
**Evidence:** TapResearch 2022 / Appington 2013 (audio); GameAnalytics 2025 (about 10 min multiplayer median); MocoSpace (53% in bed); Identity V success (control tuning, fear of the unknown); DBD Mobile shutdown (warning, cause unclear).
**Do:** Threat cues on three channels: audio, a visual indicator, and haptic heartbeat. 10–20 minute matches. Rejoin and bot stand-ins for disconnects. Fear from decisions rather than dexterity. A brightness calibration screen. A "headphones + dark" prompt.
**Don't:** Make threat cues audio-only. Make 40-minute matches the default. Require precise aim during chases. Rely on near-black visuals.
*Confidence: Medium. Several sub-claims are "evidence insufficient" and need playtests.*

### Pillar 12 — "Uncanny, Not Gory" (Cheap, Research-Backed Wrongness)
**Rationale:** Mobile render budgets favour stylised art. Uncanny timing, voice and faces scare people without high fidelity, and imagination beats gore.
**Evidence:** Tinwell (asynchrony and frozen upper faces are most frightening); Lynch & Martins (disfigured humans as a trigger; graphic realism matters); Grip (imagination); Identity V (stylised gothic art succeeded on mobile).
**Do:** Wrong motion timing, mismatched lip-sync, still faces, mimicry of teammates' voices or names (an extension of the Phasmophobia/Lethal Company pattern). Use human-but-wrong silhouettes.
**Don't:** Rely on gore volume. Chase photorealism at the cost of frame rate. Give the main entity cartoonish proportions that read as funny.
*Confidence: Medium. Tinwell's findings are from clip-rating studies, not gameplay.*

---

## 8. Open Questions and Evidence Gaps
1. **Mobile headphone and sound usage specifically in multiplayer and voice horror.** The data conflicts and is old. Commission a survey or check analytics from comparable titles.
2. **Whether Perron's fear taxonomy** applies to co-op. Read the book (not accessed).
3. **Capcom's real Mr. X design intent.** No primary source found.
4. **Controlled studies of co-op versus solo fear in *games*** (not haunted houses or Let's Plays). There is evidence from haunted houses (Tashjian, Andersen 2026) and a Let's Play analysis (Marak), but **no controlled lab study of co-op horror games was found**.
5. **Horror readability under bright ambient light on phones.** No data found.
6. **Fair voice detection on phone mics** (noise, false triggers). No data found.
7. **Why Dead by Daylight Mobile was shut down.** Only "strategy shifts" was stated.

---

## 9. Source List (all URLs were found during this research)

### Academic / scientific
- Andersen, Schjoedt, Price, Rosas, Scrivner & Clasen (2020). *Playing With Fear: A Field Study in Recreational Horror.* Psychological Science 31(12).
  - APS Observer: https://www.psychologicalscience.org/observer/playing-with-fear
  - Aarhus RFL: https://cc.au.dk/recreational-fear-lab/news-and-events/show/artikel/new-publication-playing-with-fear
  - Interacting Minds: https://interactingminds.au.dk/news/enkelt/artikel/playing-with-fear-a-field-study-in-recreational-horror
  - ResearchGate: https://www.researchgate.net/publication/346604693_Playing_With_Fear_A_Field_Study_in_Recreational_Horror
- Andersen, Kiverstein, Miller & Roepstorff (2023). *Play in Predictive Minds.* Psychological Review. Summary: https://bigthink.com/mind-behavior/why-play-brings-us-pleasure/ ; related: https://pmc.ncbi.nlm.nih.gov/articles/PMC9363017
- Andersen et al. (2026). *Scared together: Heart rate synchrony and social closeness in a high-intensity horror setting.* Emotion. https://ifp.nyu.edu/2026/journal-article-abstracts/emo0001556/ ; https://www.researchgate.net/publication/394070546_Scared_together_Heart_rate_synchrony_and_social_closeness_in_a_high-intensity_horror_setting
- Tashjian, Fedrigo, Molapour, Mobbs & Camerer (2022). *Physiological responses to a haunted-house threat experience: Distinct tonic and phasic effects.* Psychological Science. https://pmc.ncbi.nlm.nih.gov/articles/PMC9096462 ; APS release: https://psychologicalscience.org/news/releases/2022-jan-haunted-house-threats.html ; Scientific American: https://www.scientificamerican.com/article/at-a-haunted-house-friends-heighten-the-terror/
- Clasen, Kjeldgaard-Christiansen & Johnson (2020). *Horror, Personality, and Threat Simulation.* Evolutionary Behavioral Sciences 14(3). https://bpb-us-e1.wpmucdn.com/sites.psu.edu/dist/1/163537/files/2023/07/Poetics2021.pdf ; https://www.psypost.org/2021/01/study-suggests-the-paradoxical-enjoyment-of-horror-media-serves-an-evolutionary-function-59127
- Scrivner, Johnson, Kjeldgaard-Christiansen & Clasen (2021). *Pandemic Practice.* Personality and Individual Differences 168. https://www.psypost.org/2020/10/horror-fandom-linked-to-reduced-psychological-distress-amid-the-covid-19-pandemic-58165 ; https://improbable.com/2020/07/01/how-well-do-horror-fans-survive-real-pandemics/
- Scrivner, Andersen, Schjødt & Clasen (2023). *The Psychological Benefits of Scary Play in Three Types of Horror Fans.* Journal of Media Psychology. https://pure.au.dk/portal/en/publications/the-psychological-benefits-of-scary-play-in-three-types-of-horror/ ; https://www.psychologytoday.com/us/blog/morbid-minds/202110/how-3-types-of-fans-benefit-from-horror
- Hye-Knudsen, Kjeldgaard-Christiansen, Boutwell & Clasen (2024). *First They Scream, Then They Laugh.* Evolutionary Psychology. https://cc.au.dk/recreational-fear-lab/blog/view/artikel/risky-play-as-a-recreational-fear-activity-1 ; https://doaj.org/article/84207e440abc467a9ddfe5ca519b714e
- Lynch & Martins (2015). *Nothing to Fear?* Journal of Broadcasting & Electronic Media 59(2). https://www.sciencedaily.com/releases/2015/06/150629124506.htm ; https://www.bps.org.uk/research-digest/how-do-horror-video-games-work-and-why-do-people-play-them
- Grupe & Nitschke (2013). *Uncertainty and Anticipation in Anxiety.* Nature Reviews Neuroscience. https://pmc.ncbi.nlm.nih.gov/articles/PMC4276319/
- Marak, Markocki & Siuda (2024). *The Next Level of Horror Entertainment: Facing Fear in Cooperative Interactive Drama Survival Horror Games.* HICSS-57. https://scholarspace.manoa.hawaii.edu/items/3f16df70-ddd8-47d8-8b58-a7698eee2d62
- Tinwell, Grimshaw & Williams. *Uncanny behaviour in survival horror games.* https://vbn.aau.dk/en/publications/uncanny-behaviour-in-survival-horror-games ; PDF: https://vbn.aau.dk/ws/files/63140720/Uncanny_behaviour_in_survival_horror_games.pdf
- Ekman & Lankoski (2009). *Hair-Raising Entertainment.* In *Horror Video Games* (McFarland). https://research.aalto.fi/en/publications/hair-raising-entertainment-emotion-sound-and-structure-in-silent-
- Perron, B. (2018). *The World of Scary Video Games.* Bloomsbury. https://mitpressbookstore.mit.edu/book/9781501316203 (not read in full)
- Zillmann et al., snuggle theory: https://marginalrevolution.com/marginalrevolution/2011/10/the-cuddle-theory-of-horror.html ; https://journals.sagepub.com/doi/10.1177/009365087014004003
- Wahyudin & Supratman (2026). *Consuming fear as entertainment…* Frontiers in Communication. https://www.frontiersin.org/journals/communication/articles/10.3389/fcomm.2026.1816356/full
- Startle sensitisation (grey seals): https://www.ncbi.nlm.nih.gov/pmc/articles/PMC3101131/

### Developer primary sources / talks
- Booth, M. (2009a). *The AI Systems of Left 4 Dead.* Valve (AIIDE keynote). https://cdn.fastly.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf
- Booth, M. (2009b). *Replayable Cooperative Game Design: Left 4 Dead.* GDC 2009. https://cdn.fastly.steamstatic.com/apps/valve/2009/GDC2009_ReplayableCooperativeGameDesign_Left4Dead.pdf
- Kinetic Games, Phasmophobia voice recognition: https://kineticgames.co.uk/blog/phasmophobia-voice-recognition-update
- Landfall, Content Warning: https://landfall.se/content-warning ; https://www.gematsu.com/2024/04/landfall-releases-four-player-co-op-horror-game-content-warning-for-pc

### Industry analyses / interviews
- Thompson, T. *The Perfect Organism: The AI of Alien: Isolation.* https://www.gamedeveloper.com/design/the-perfect-organism-the-ai-of-alien-isolation
- Thompson, T. *Revisiting the AI of Alien: Isolation.* https://www.gamedeveloper.com/design/revisiting-the-ai-of-alien-isolation
- *The tricky design problem of SOMA's memorable monsters* (Grip). https://gamedeveloper.com/design/the-tricky-design-problem-of-i-soma-i-s-memorable-monsters
- Grip on Alien: Isolation's issues: https://www.dsogaming.com/news/frictional-games-dev-on-alien-isolation-horror-game-suffers-from-two-major-horror-design-issues
- Grip, horror dos and don'ts (Vice): https://www.vice.com/sv/article/the-dos-and-donts-of-horror-game-making-323/
- Kotaku, *There are things worse than death in video games*: https://kotaku.com/there-are-things-worse-than-death-in-video-games-1573207459
- Kotaku, *SOMA is scarier when the monsters aren't around*: https://kotaku.com/soma-is-scarier-when-the-monsters-aren-t-around-1734378666
- SOMA Safe Mode: https://www.pcgamer.com/uk/frictional-on-designing-somas-new-monster-free-safe-mode/ ; https://www.theringer.com/2017/12/8/16750916/soma-safe-mode-frictional-games ; https://motherboard.vice.com/en/article/ywbad7/why-two-years-later-a-popular-horror-game-is-nerfing-its-scary-monsters
- Outlast: https://gamedeveloper.com/design/horror-in-the-making-how-red-barrels-outlasted-i-outlast-i- ; https://gamingbolt.com/outlast-interview-with-red-barrels-ps4-version-gameplay-details-indie-gaming-and-more
- Amnesia: The Bunker: https://en.wikipedia.org/wiki/Amnesia:_The_Bunker ; https://godisageek.com/2023/05/amnesia-the-bunker-developer-diary-released/ ; https://dreadcentral.com/editorials/457052/the-changing-face-of-death-in-the-amnesia-series
- RE2 Mr. X (community/secondary): https://steamcommunity.com/app/883710/discussions/0/1643170903506720650 ; https://jackpettigrew.itch.io/game-ai-study-mr-x-re2/devlog/663811/creating-the-ai-of-mr-x-with-behaviour-trees ; https://www.pcgamer.com/uk/resident-evil-2s-director-talks-mr-xs-ai-scary-footsteps-and-the-dmx-mod/ (body not retrieved)
- Dead Space audio: https://designingsound.org/2009/06/all-about-the-sound-of-dead-space/ ; https://designingsound.org/2009/09/24/interview-with-don-veca-audio-director-for-dead-space-extraction/
- Lethal Company: https://www.pushtotalk.gg/p/how-lethal-company-sold-10-million-copies ; https://sg.news.yahoo.com/lethal-companys-co-op-horror-182857583.html
- Phasmophobia: https://gamespot.com/articles/phasmophobia-adds-scary-feature-that-people-thought-it-already-had/1100-6486154/ ; https://voicebot.ai/2021/01/13/speak-too-loudly-while-playing-phasmophobia-and-video-game-ghosts-will-hunt-you-down/ ; https://www.revenantjournal.com/contents/phasmophobia-developed-by-kinetic-games/ ; https://phasmophobia.fandom.com/wiki/Hunt (community wiki)
- Friendslop: https://amp.knowyourmeme.com/memes/friendslop ; https://www.avclub.com/not-every-co-op-game-is-friendslop ; https://insider-gaming.com/best-friendslop-games-you-need-to-play/
- Hitchcock/Truffaut bomb theory: https://nofilmschool.com/alfred-hitchcock-and-francois-truffaut-explain-surprise-vs-suspense ; https://www.davidbordwell.net/blog/2013/11/29/hitchcock-lessing-and-the-bomb-under-the-table/

### Mobile data
- GameAnalytics 2025 Mobile Gaming Benchmarks: https://investgame.net/wp-content/uploads/2025/02/2025-GameAnalytics-Mobile-Gaming-Benchmarks.pdf ; https://gamedevreports.substack.com/p/gameanalytics-mobile-gaming-benchmarks
- TapResearch (2022) sound preferences: https://blog.tapresearch.com/how-sound-preferences-impact-player-engagement
- Appington (2013) via TouchArcade: https://toucharcade.com/2013/11/05/73-of-mobile-gamers-play-with-the-sound-on/
- MocoSpace (2012) play locations: https://gamesbeat.com/people-are-playing-mobile-games-in-the-home-and-in-bed/
- Unity/Harris Poll (voice and communication; via search summary): https://images.response.unity3d.com/Web/Unity/%7Bf8de8201-1c40-4a2a-952a-2468de7b3ce6%7D_Unity_HarrisPoll_ToxicityinGaming.pdf ; https://futurefive.com.au/story/voip-and-gaming-go-hand-hand
- Identity V: https://www.pocketgamer.biz/asia/interview/68562/asymmetrical-horror-neteases-sylar-pan-and-qi-chen-on-hitting-100m-downloads-and-identity-v/ ; https://www.pocketgamer.biz/asia/news/68517/neteases-identity-v-racks-up-100-million-downloads/ ; https://gamespress.westeu-v2.propressroom.com/Identity-V-Achieves-300-Million-Visitors-Worldwide-Luxury-Rewards-inco
- Dead by Daylight Mobile shutdown: https://stevivor.com/news/dead-by-daylight-mobile-shutting-down-in-march-2025/ ; https://sportskeeda.com/mobile-games/netease-shut-dead-daylight-mobile-operations-2025
