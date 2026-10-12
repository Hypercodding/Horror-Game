# Stage: Monetization + Legal / IP / AI-Rights — "Hollow Laws"

**Status:** RESEARCH ONLY. Nothing here authorises production work.
**Date of research:** 2026-10-06
**Author role:** mobile games business strategist and games-industry legal/IP researcher. **I am not a lawyer. Nothing in this document is legal advice.** Before launch, have a qualified lawyer in your country of residence (and ideally one familiar with US/EU/UK games law) review the RED items.

## Conventions

- **FACT (url)**: verified against the cited page on 2026-10-06, unless the entry says otherwise. Where the source is secondary (for example Wikipedia or a trade blog), it is marked "(secondary)".
- **INFERENCE**: my reasoning from facts. It may be wrong.
- **ESTIMATE**: a modelled number built on stated assumptions. It is not a forecast.
- **Evidence insufficient**: I looked and could not verify this session.

### Method notes and limits (read first)

1. **The web-search budget for this session ran out before this stage started.** All research was done by fetching primary pages directly (WebFetch, curl), plus the four earlier raw files in this folder (`stage1_mobile.md`, `stage1_coop_pc.md`, `stage1_asymmetric.md`, `stage3_horror_design.md`). Facts reused from those files keep their original citations.
2. Some pages blocked automated fetching (HTTP 403): Tripo terms and pricing, the Midjourney ToS, OpenAI terms, the Adobe Firefly FAQ, Fab EULA and help, the Unreal EULA and FAQ, SAG-AFTRA, Ofcom, the California legislature, and businessofapps. Where these matter, the item is marked **Evidence insufficient** and given a manual verification step.
3. **Paid market-intelligence data (Sensor Tower, AppMagic, GameRefinery, Liftoff, AppsFlyer full reports) was not accessible.** Free GameAnalytics retention benchmarks were accessible. **Verified 2025–2026 figures for F2P conversion rate, ARPDAU by genre and battle-pass economics were not obtained.** Scenario inputs for these are explicitly labelled ASSUMPTION.
4. **Trademark search:** the USPTO search backend was queried directly and worked (a control query returned the HOLLOW KNIGHT registrations). EUIPO and TMview were unreachable from this environment, so the **EU trademark position is Evidence insufficient.**

---

# PART A — MONETIZATION

## A1. What the market evidence says

### A1.1 Premium (paid upfront) on mobile

| Title | Evidence | Label |
|---|---|---|
| **Poppy Playtime** (horror, chapters) | Each chapter is a separate **paid** app. iOS: Ch1 $2.99, Ch3 and Ch4 $4.99. Play downloads: Ch1 1M+, Ch2 500K+, Ch3 100K+, Ch4 100K+, a steep falloff from chapter to chapter. | FACT (`raw/stage1_mobile.md`, Play/App Store listings 2026-10-06) |
| Poppy Playtime structure | Ch1 mobile 2022-03-11. "All chapters after the first are available as premium downloadable content." Ch1 was made free on Steam ahead of Ch2. | FACT (secondary) https://en.wikipedia.org/wiki/Poppy_Playtime |
| **Stardew Valley** | iOS 2018-10-24, Android 2019-03-14. Sensor Tower estimated **>$1M revenue in its first three weeks** on the App Store. 50M+ copies across all platforms by Feb 2026 (no mobile breakdown). | FACT (secondary) https://en.wikipedia.org/wiki/Stardew_Valley |
| **Dredge** | Mobile (iOS/Android) released 2025-02-27. No mobile-specific sales figures are public. | FACT (secondary) https://en.wikipedia.org/wiki/Dredge_(video_game). Mobile sales: **Evidence insufficient** |
| **Minecraft** | 400M+ copies across all platforms. The Bedrock Marketplace had generated "over $500 million" by 2022. Mobile-specific revenue not found. | FACT (secondary) https://en.wikipedia.org/wiki/Minecraft. Mobile split: **Evidence insufficient** |
| **Specimen Zero** (solo indie, online co-op horror) | 50M+ on Play (free, with ads and IAP), yet **paid $1.99 on iOS with only 137 ratings**. | FACT (`raw/stage1_mobile.md`) |

- **INFERENCE:** Premium mobile works for (a) ports of games already famous on PC or console (Stardew, Dredge, Minecraft) or (b) a viral IP (Poppy). An unknown new IP charging upfront on mobile gets little store discovery. Specimen Zero is the closest comparison: free on Android reached 50M+, while paid on iOS barely registered.
- **INFERENCE (specific to co-op):** Pure premium is structurally bad for a 1–5 player co-op game on mobile. Every friend must pay before they can join, so the viral loop ("download this and play with me tonight") breaks.

### A1.2 Free-to-play horror on mobile

- FACT: The Ghost (Gameplier) has 10M+ Play downloads and a 3.9★ rating. It monetizes with **ads (including interstitials), XP packs, Gold XP, skins and limited-time offers at $0.99–$4.99**. Reviewers counted 3 lobby ads on first launch and 2 more mid-run. (`raw/stage1_mobile.md`)
- FACT: Across The Ghost, Horrorfield, Ice Scream, Death Park, Mimicry, Backrooms Company, Cursed House Multiplayer 2 and The Boiled One, **ads during a run, or ads that disconnect or restart the game**, are the top complaint. On The Boiled One, ads were behind 51 of 112 negative iOS reviews. (`raw/stage1_mobile.md`)
- FACT: The Baby In Yellow moved to "NO ads, except for optional ones for getting outfits" (review dated 2026-02-13), and sentiment improved (the improvement is an INFERENCE in the source file).
- FACT (Sensor Tower, cited in `raw/stage1_mobile.md`): the US Android horror charts in Q2–Q3 2025 were dominated by kid-skewing, meme-driven titles. One of the top five, Escape from Mental Hospital, peaked at only about **$5.8K revenue per week**.
- FACT: Identity V has an estimated **$880M+ lifetime revenue** and $10–20M per month (AppMagic via Udonis, June 2026). Revenue comes from gacha cosmetics with an S-tier base rate of about 0.5% and pity at 250 pulls (third-party guide). Revenue split: China 44%, Japan 38%, US 9%. (`raw/stage1_asymmetric.md`)
- FACT: In **April 2026**, Identity V faced an organised April 23 boycott over generative-AI art (secondary source). Recent reviews complain about S-tier skins costing about $50. (`raw/stage1_mobile.md`)
- FACT: On PC, The Outlast Trials draws negative reviews that cite **AI-generated imagery in-game**. (`raw/stage1_coop_pc.md`)
- **INFERENCE:** Mobile horror revenue is concentrated in (a) gacha at NetEase scale with China and Japan audiences, which a solo developer cannot replicate, and (b) high-volume ad monetization of kids, which conflicts with "premium-feeling", raises COPPA risk and generates the most-hated complaint. **No Western premium-feeling co-op horror title on mobile shows public evidence of large revenue.** That is both the gap and the risk.

### A1.3 PC co-op horror benchmarks (the "premium-feeling" reference set)

- FACT: Phasmophobia sells at **$19.99** with 25M+ copies reported (developer milestone, secondary). Monetization is the box price only; no paid cosmetic store was found. (`raw/stage1_coop_pc.md`)
- FACT: Lethal Company is from a **solo developer**, priced at $9.99, with an estimated 10M+ copies by Jan 2024 (third-party estimate). (`raw/stage1_coop_pc.md`)
- FACT: In R.E.P.O.'s v0.4.0 "Cosmetic Update" (2026-05-07), **cosmetics are earned, not sold**. SteamCharts shows **+105% in May 2026** after that update. (`raw/stage1_coop_pc.md`)
- FACT: DEVOUR costs $9.99 and sells a Supporter Edition DLC. One negative review complains about "paid skins". (`raw/stage1_coop_pc.md`)
- FACT: The Outlast Trials lists at $39.99. Its first 90% discount ($3.99) drove a record of about 94.5k CCU on 2026-10-04. (`raw/stage1_coop_pc.md`)
- **INFERENCE:** Players see "premium-feeling" as a fair one-time price, with cosmetics that are earned or sold directly and never pay-to-win. Content updates drive the spikes in player counts.

### A1.4 Retention benchmarks (verified)

**GameAnalytics 2025 Mobile Gaming Benchmarks** (https://www.gameanalytics.com/reports/2025-mobile-gaming-benchmarks). FACT:

| Metric | Bottom 25% | Median | Top 25% |
|---|---|---|---|
| D1 | 10–11.5% | ~17% | 26.5–27.7% |
| D7 | ~1.5% | 3.4–3.9% | 7–8% |
| D28 | ~0% | ~1% | ~2.9% ("75% of games fail to exceed 3%") |

- Top-quartile D1: iOS 31–33% vs Android 25–27%.
- North America medians: D1 20.48%, D7 4.64%, D28 1.46%. Europe medians: D1 21.4%, D7 4.31%, D28 1.21%.
- Median session 5–6 minutes; about 4 sessions per day.

**GameAnalytics 2026 Mobile & PC Benchmarks** (covering 2025 data) (https://www.gameanalytics.com/reports/2026-mobile-pc-gaming-benchmarks). FACT:
- Mobile median: D1 ~22%, D7 just under 4%, D30 ~0.7–0.8%. Top 1%: D1 64–68%, D7 >25%, D30 13–15%.
- Mobile median session length 3.1–3.5 minutes. **PC median session length is about 18 minutes.**
- **INFERENCE:** A co-op horror run of 10–20 minutes behaves more like a PC session than a mobile one. Expect lower session counts and more friction ("need friends online"). The design should support sessions of 8–12 minutes plus a quick-match fill.

### A1.5 Conversion rate, ARPDAU, ARPPU

- **Evidence insufficient** this session for verified 2025–2026 F2P conversion rates and ARPDAU by genre and region. The relevant reports (Sensor Tower, AppMagic, Liftoff/GameRefinery, AppsFlyer "State of Gaming 2026") are paywalled or registration-gated. AppsFlyer's report landing page confirms the report covers "25 billion installs across more than 9,600 games", but gives no figures (https://www.appsflyer.com/resources/reports/gaming-app-marketing/).
- FACT (secondary, low quality): Udonis cites Statista for US mobile game ARPU of "$60.58 in 2025", and Newzoo for "42% of the total gamer population are payers" (this is across all games a person plays, **not a per-game conversion rate**). https://www.blog.udonis.co/mobile-marketing/mobile-games/mobile-gaming-statistics
- FACT (Sensor Tower, Sept 2026): global mobile game spending was **$6.13B for the month**. Revenue share: US 28.7%, China iOS 15.7%, Japan 12.4%. Download share: India 16.2%, US 7.2%, Brazil 6%. https://sensortower.com/blog/top-10-worldwide-mobile-games-by-revenue-and-downloads-in-september-2026
- **INFERENCE:** Downloads and revenue are geographically split. India and Brazil bring installs but little revenue; the US and Japan bring revenue. A paid unlock should use regional price tiers. The stores do this automatically from a USD base, but check the India and Brazil tiers by hand.
- **ASSUMPTION used in scenarios (not verified):** a one-time unlock converts 2–6% of installs. This is a modelling choice to replace with real data after a soft launch.

### A1.6 Battle pass / season pass economics

- FACT: PUBG Mobile's Royale Pass runs in **~8-week cycles with 100 levels**. Elite Pass costs 600–720 UC and Elite Plus 1,800–1,920 UC (secondary). The PUBGM Prime subscription costs $0.99/mo and Prime Plus $9.99/mo (App Store IAP list). (`raw/stage1_mobile.md`)
- FACT: Dead by Daylight's "Rift" (battle pass) sells tiers for 100 Auric Cells each. Licensed characters cannot be bought with the earned currency. (`raw/stage1_asymmetric.md`)
- **Evidence insufficient:** verified figures on battle-pass attach rate and revenue uplift were not obtained this session.
- **INFERENCE:** A battle pass is a content treadmill. Each season needs about 50–100 reward items and a 6–10 week cadence. For a solo developer who makes 3D assets with AI tools and has to clean them up in Blender, that is 5–8 seasons a year of cosmetic production on top of maps, Laws and bug fixing. **Do not launch with a battle pass.**

## A2. Platform fees and payments (2025–2026)

| Item | Detail | Label |
|---|---|---|
| Apple Small Business Program | **15%** commission on paid apps and IAP for developers with **≤$1M proceeds** in the prior calendar year (and for new developers). Associated accounts are combined. | FACT https://developer.apple.com/app-store/small-business-program/ |
| Google Play (legacy global) | **15% on the first $1M** of revenue each year, 30% above that, and 15% on auto-renewing subscriptions. | FACT https://support.google.com/googleplay/android-developer/answer/112622 |
| Google Play (new regional model) | For **EEA, UK and US from 2026-06-30** (and Australia and Japan from 2026-09-30): new installs pay "**10% + 5% billing fee**" on the first $1M and subscriptions, and "20% + 5%" above $1M. Existing installs pay "20% + 5%", or "15% for external web links". Games Level Up participants pay "15% + 5%" on new installs. | FACT (same page) |
| Epic v. Google | Ninth Circuit affirmed 2025-07-31. The Supreme Court declined to stay the injunction on 2025-10-06. The settlement completed on **2026-03-04**. A tiered structure replaced the flat 30%. Aptoide was the first approved third-party store by Aug 2026. | FACT (secondary) https://en.wikipedia.org/wiki/Epic_Games_v._Google |
| Apple US external links | App Review Guideline 3.1.1(a): the ban on buttons and links to other purchase methods applies "**except for the United States storefront, where this prohibition does not apply**". | FACT https://developer.apple.com/app-store/review/guidelines/ |
| Epic v. Apple contempt order (Apr 2025) | Bars Apple from collecting fees on US link-out purchases. The Ninth Circuit denied Apple a stay on 2025-06-04. **Wikipedia reports the Supreme Court granted certiorari, limited to the contempt question, for its 2026 term.** | FACT (secondary) https://en.wikipedia.org/wiki/Epic_Games_v._Apple. **Verify the cert grant before relying on zero-commission links.** |
| Apple EU (DMA) | Unified terms **effective 2026-10-01**. IAP: 26% standard, **15% for Small Business Program members**. Alternative in-app processing: 20% (10% for SBP). Out-of-app link offers: Store Services Commission 15% (10% for SBP), plus a **5% Core Technology Commission**. The per-install Core Technology Fee was removed. | FACT https://developer.apple.com/support/dma-and-apps-in-the-eu/ |

- **INFERENCE (practical):** For a solo developer under $1M, the simplest setup is store IAP at about 15% on both stores. In the US, a web store with an iOS link-out *may* save about 10 points after card fees. It also adds tax, VAT, refund and support work, and legal uncertainty while the Supreme Court case is pending. **Recommendation: store IAP only at launch. Revisit a web store after you pass about $250k/yr.**

## A3. Loot boxes, gacha and age ratings

| Rule | Detail | Label |
|---|---|---|
| Apple 3.1.1 | Apps with "loot boxes" or other randomized purchasable items "**must disclose the odds** … prior to purchase". | FACT https://developer.apple.com/app-store/review/guidelines/ |
| Google Play | Odds must be disclosed "in advance of, and in close and timely proximity to, that purchase". | FACT https://support.google.com/googleplay/android-developer/answer/9858738 |
| China | 2017 rules require disclosure of "draw probability of all virtual items". Restrictions for minors followed in 2019. Draft rules in 2023. | FACT (secondary) https://en.wikipedia.org/wiki/Loot_box |
| Japan | "Complete gacha" banned in 2012. | FACT (secondary) https://en.wikipedia.org/wiki/Gacha_game |
| South Korea | Mandatory probability disclosure under the Game Industry Promotion Act amendment, in force March 2024. | FACT (secondary) https://en.wikipedia.org/wiki/Loot_box |
| Belgium / Netherlands | Belgium's Gaming Commission (2018) found loot boxes in FIFA 18, Overwatch and CS:GO breached gambling law. In the Netherlands, a 2022 court ruling overturned the EA FIFA fine. | FACT (secondary) https://en.wikipedia.org/wiki/Loot_box |
| Australia | Since Sept 2024: loot boxes mean a minimum **M** rating, and simulated gambling means **R18+**. | FACT (secondary) https://en.wikipedia.org/wiki/Loot_box |
| US FTC v. HoYoverse (Genshin Impact) | **$20M** settlement in January 2025 over obscured loot odds and children's privacy. | FACT (secondary) https://en.wikipedia.org/wiki/Gacha_game |
| **PEGI 2026 criteria (very relevant)** | Since **June 2026**: games with **paid random items are rated PEGI 16 or 18**. **Time-limited offers mean PEGI 12** (PEGI 7 if spending is disabled by default). **Daily quests and login streaks mean PEGI 7. Losing rewards or status for not returning means PEGI 12. Voice or text chat *without* blocking, muting or moderation means PEGI 18.** | FACT https://pegi.info/what-do-the-labels-mean |
| Apple age ratings | New **13+, 16+, 18+** tiers with new questions (in-app controls, capabilities, violent themes). Answers were due **2026-01-31**. | FACT https://developer.apple.com/news/?id=ks775ehf |
| Apple 2.3.8 | Store icons and screenshots must suit a **4+** audience even if the game is rated higher. Avoid gruesome images. | FACT https://developer.apple.com/app-store/review/guidelines/ |

- **INFERENCE:** Under PEGI's 2026 rules, monetization design directly sets the age rating. **No paid randomness, no expiring offers and no streak loss** keeps monetization from pushing the rating up. The rating then depends on horror intensity (PEGI 12 for "moderate" horror, PEGI 16 for "intense and sustained" horror) and on chat safety tools. This ties to D-03 (horror intensity) in `24_DECISIONS_PENDING.md`.

## A4. Model-by-model comparison for Hollow Laws

| Model | Fit with "premium-feeling" | Revenue potential (solo) | Live-ops load | Legal/rating burden | Verdict |
|---|---|---|---|---|---|
| Pure premium ($4.99–9.99 upfront) | High | Low without a known IP (INFERENCE from A1.1) | Low | Low | ❌ Breaks the co-op invite loop |
| F2P + interstitial ads | Very low (top complaint) | Volume-dependent, kid-skewed | Medium | High (COPPA, GDPR consent, ad SDK data sharing) | ❌ |
| F2P + **menu-only rewarded ads** | Medium | Small | Low | Medium (ad SDK still brings consent and child-data duties) | ⚠️ Optional later, free tier only |
| F2P + gacha / loot boxes | Very low (Identity V backlash) | High only at scale | High | **High** (odds disclosure, PEGI 16/18, Belgium) | ❌ |
| **Direct-purchase cosmetics** (no randomness) | High if tasteful | Medium-low | Medium | Low | ✅ |
| Battle pass / season pass | Medium | Medium | **Very high** | Medium (FOMO → PEGI 12) | ❌ at launch; maybe year 2, non-expiring |
| Seasonal content (free) | High | Indirect (retention, press) | Medium | Low | ✅ |
| DLC / "Case File" chapter packs | High (Phasmo/Labyrinthine style) | Medium | Medium | Low | ✅ after launch |
| Subscription | Low for a co-op horror title | Low | High | Medium (auto-renew rules) | ❌ |
| **Hybrid: free to start + one-time full unlock ("Founder's / Investigator License")** | **High** | **Best balance** | Low-medium | Low | ✅ **Core model** |

## A5. RECOMMENDATION — the "Free Case, Full License" hybrid (🟡 YELLOW: owner may modify)

1. **Free download.** Includes the tutorial, 1 map, a limited Law pool and full solo or co-op play on that content. **Free players can join any lobby hosted by a License owner and play that host's content in full** ("host-unlocks-for-party"). This keeps the friend loop that pure premium breaks (INFERENCE).
2. **One-time "Investigator License", suggested at $5.99** with regional tiers. It unlocks all current maps, the full Law pool, hosting of private lobbies with everything enabled, ranks and cosmetic slots. **Every future free map and Law update is included for License owners.** A limited **"Founder's" edition at $9.99**, available during the first ~3 months only, adds a permanent cosmetic and a name in the credits. Under PEGI 2026, a time-limited offer can push the rating to PEGI 12 (or PEGI 7 if spending is off by default). Ask the rating authority whether a launch-window edition counts. If in doubt, **keep Founder's permanently available at a fixed price** (INFERENCE).
3. **Direct-purchase cosmetics only, never randomised.** Use flashlight skins, investigator outfits, ritual-tool skins and van or base decor at $0.99–$3.99, visible in-world. Earn-paths should also exist for many cosmetics, R.E.P.O.-style. No premium currency, or if there is one, show real-money prices directly. Never sell perks, XP boosts, revives or Law-reveal hints.
4. **No ads at launch.** This keeps the premium feel, avoids ad-SDK consent and child-data burden, and removes the genre's top complaint. If the free tier needs monetizing later, add **opt-in rewarded ads in the menu only**: never in a run, never in a lobby countdown, never able to break network state. Stop them once the License is bought.
5. **Seasonal free content** keyed to horror holidays (Halloween, Día de Muertos, winter, Friday the 13th): 1 Law pack plus 1 cosmetic set per season, about 4 times a year. Cosmetics stay purchasable after the season, so there is no FOMO.
6. **Paid "Case File" expansions (year 1+)** at $2.99–4.99 each: a new map or wing plus a Law archetype. Hosts who own one can bring free friends in. This is the Phasmophobia/Labyrinthine/DEVOUR pattern.
7. **Not at launch:** battle pass, subscription, gacha, a web store, crypto or NFTs (PEGI 18 under the 2026 criteria).
8. **Pricing honesty rules:** one price per item, no fake "was" prices, no dark-pattern countdowns. Restore purchases and cross-platform account linking should come early. Account loss is a top Identity V complaint (FACT, `raw/stage1_mobile.md`).

### A5.1 Projected scenarios (ESTIMATES, illustrative only)

**Assumptions (all ASSUMPTION unless stated):**
- Organic launch with no paid user acquisition.
- Year-1 installs: Low 50k, Base 250k, High 1.5M. The High case presumes a streamer moment comparable to how co-op horror spreads on PC. The Ghost's 10M+ is the genre ceiling reference (FACT).
- License conversion of installs: 2% / 4% / 6% (unverified; see A1.5).
- Net per License after a 15% store fee and an approximate blended sales-tax/VAT haircut: about **$4.80** on a $5.99 price (INFERENCE).
- Cosmetic buyers: 15% of License owners, about $6 per year gross, 85% net.
- Excludes the cost of servers, relay, voice and moderation.

| Scenario | Installs | Licenses | License net | Cosmetics net | **Year-1 net (ESTIMATE)** |
|---|---|---|---|---|---|
| Low | 50,000 | 1,000 | $4,800 | ~$770 | **≈ $5.6k** |
| Base | 250,000 | 10,000 | $48,000 | ~$7,650 | **≈ $56k** |
| High | 1,500,000 | 90,000 | $432,000 | ~$68,900 | **≈ $500k** |

Counterfactual, pure premium at $4.99 with an assumed 5k / 15k / 100k purchases at about $4.24 net: **≈ $21k / $64k / $424k** (ESTIMATE). It is similar on paper. **INFERENCE:** pure premium carries more downside, because each lost free-joiner is also a lost multiplayer partner and a lost word-of-mouth channel, and that is not captured in the table.

Counterfactual, F2P with ads plus IAP: **Evidence insufficient** for a verified horror ARPDAU. The formula, for later use, is `Revenue ≈ Σ DAU × ARPDAU × 365`. With the GameAnalytics median D30 of about 0.8%, DAU decays fast. That model needs paid UA and ad volume a solo developer cannot sustain (INFERENCE).

**What would change the recommendation:** soft-launch data (D1/D7, License conversion, free-to-host ratio). If License conversion stays below 1.5% with D7 below 4%, revisit a menu-only rewarded-ad tier for free players. If D7 is above 10% and cosmetic attach is above 25%, consider a **non-expiring** cosmetic season track in year 2.

---

# PART B — LEGAL / IP / AI RIGHTS (not legal advice)

## B1. Can you own AI-generated assets? (copyrightability)

### United States
- FACT: Copyright Office *Copyright and AI, Part 2: Copyrightability* was published **2025-01-29**. Part 1 (Digital Replicas) came out 2024-07-31, and Part 3 (Training) as a pre-publication version on 2025-05-09. https://www.copyright.gov/ai/
- FACT: Part 2 conclusions: outputs are protected only where a human contributed sufficient creative expression. **"Mere prompts" do not qualify.** Protection extends to human-authored elements perceptible in the output and to creative selection, arrangement or modification of AI material. AI used as a tool does not defeat protection. No new legislation is needed. https://www.copyright.gov/newsnet/2025/1060.html
- FACT: *Thaler v. Perlmutter*: the DC Circuit affirmed denial of registration for an AI-authored work on **2025-03-18**. Rehearing was denied 2025-05-12. The cert petition (No. 25-449) was filed 2025-10-09 and **denied 2026-03-02**. https://www.supremecourt.gov/docket/docketfiles/html/public/25-449.html
- **INFERENCE for Hollow Laws:** A raw Meshy, Tripo or Hunyuan mesh is probably **not copyrightable by you** in the US. Competitors could legally copy an unmodified AI asset if they could extract it. Your protectable layer is: (a) your human-made modifications in Blender (retopology, sculpting, re-texturing, rigging, animation), (b) your selection and arrangement into levels and characters, (c) your writing, Law design text, UI, music and code you write or substantially direct, and (d) the game as a compilation. **Code written by Claude Code** raises the same question for software. Keep design documents, commit history and review notes that show human creative direction and editing (INFERENCE).

### United Kingdom
- FACT: CDPA s9(3) gives authorship of "computer-generated" works to the person who made the arrangements. The 2024–25 consultation closed on 2025-02-25. The **Report on Copyright and AI** was published **2026-03-19**. It states: "in the absence of evidence of its ongoing value, we propose that this specific type of protection should be removed, while copyright should continue to protect works created with AI assistance." On labelling, it says "We propose to work with industry to explore best practice on labelling AI-generated" content. https://www.gov.uk/government/publications/report-and-impact-assessment-on-copyright-and-artificial-intelligence (PDF: https://assets.publishing.service.gov.uk/media/69ba692226909a14239612e4/CP2602959_-_Report_on_Copyright_and_Artificial_Intelligence_web.pdf)
- **INFERENCE:** Do not rely on UK s9(3). It is proposed for removal, and the UK is moving toward the US position of protecting human-assisted work only.

### EU
- FACT: The EU has no specific protection for computer-generated works (UK report, para 20, same PDF). https://assets.publishing.service.gov.uk/media/69ba692226909a14239612e4/CP2602959_-_Report_on_Copyright_and_Artificial_Intelligence_web.pdf
- **EU AI Act Article 50.** FACT: it applies from **2026-08-02**. Providers of generative systems placed on the market before that date must comply with Art 50(2) marking by **2026-12-02**. https://artificialintelligenceact.eu/implementation-timeline/
  - FACT: Art 50(2) requires *providers* of generative systems to machine-mark outputs. Art 50(4) requires *deployers* of deepfakes to disclose them, but for "evidently artistic, creative, satirical, fictional" works the obligation is "limited to disclosure of the existence of such generated or manipulated content". Art 50(1) requires users to be told when they are interacting with an AI system unless that is obvious. https://artificialintelligenceact.eu/article/50/
  - **INFERENCE:** You are a *deployer*, not a provider, of the 3D or voice tools. Fictional monster meshes are not "deep fakes" of real people. Your Art 50 exposure is low **unless** you (a) create realistic likenesses or voices of real people, or (b) ship a runtime AI (LLM monster dialogue, or AI cloning of a player's voice). A simple "This game contains AI-assisted assets" credit line covers the fictional-work disclosure conservatively.
  - **Evidence insufficient:** whether the Nov 2025 "Digital Omnibus" proposals changed Art 50 beyond the 2026-12-02 grace date. Check before EU launch.

### China (context only)
- FACT (secondary): the Beijing Internet Court recognised copyright in an AI-generated image on 2023-11-27. https://en.wikipedia.org/wiki/Artificial_intelligence_and_copyright

## B2. AI 3D tool licences — output ownership

| Tool | Free tier | Paid tier | Key risks | Label |
|---|---|---|---|---|
| **Meshy** (ToS updated 2026-09-19) | **Meshy owns** the free-tier output and licenses it to you under **CC BY 4.0**, which means attribution is required. | "customers on a paid Meshy plan own their Customer Output". Meshy keeps a broad licence to user content and **may train on inputs and outputs** (non-Enterprise). | "DOES NOT GUARANTEE THE UNIQUENESS … NOR THAT IT WILL NOT RESEMBLE EXISTING 3D MODELS". No warranty. **You indemnify Meshy.** | FACT https://www.meshy.ai/terms-of-use |
| **Tripo** | Evidence insufficient (403) | Evidence insufficient | Verify by hand: free-tier licence (reportedly CC BY / public), paid ownership, training rights | **Evidence insufficient**. Check https://www.tripo3d.ai/terms in a browser and save a PDF. |
| **Hunyuan3D 2.0 / 2.1** (Tencent Community Licence, 2025-01-21 and 2025-06-13) | Open weights | n/a | **Territory: "worldwide … excluding the European Union, United Kingdom and South Korea".** The licence says it "DOES NOT APPLY" there. **Above 1M MAU** across all your products, you need written approval from Tencent. "Tencent claims no rights in Outputs." Acceptable-use policy applies. | FACT https://huggingface.co/tencent/Hunyuan3D-2/blob/main/LICENSE ; https://huggingface.co/tencent/Hunyuan3D-2.1/blob/main/LICENSE |
| **Rodin / Hyper3D** (Deemos) | ChatAvatar free tier: personal use under CC. Rodin free tier terms: Evidence insufficient. | Rodin: "we will not limit your use of such Output" subject to the terms. Deemos may use prompts and outputs to improve services. | Use a paid plan for shipped assets | FACT https://hyper3d.ai/legal/terms |
| **TRELLIS** (Microsoft) | MIT: "TRELLIS models and the majority of the code are licensed under the MIT License" | n/a | Submodules (diffoctreerast, derived from diff-gaussian-rasterization, and modified FlexiCubes) "may have different licenses". Check each before commercial use. | FACT https://github.com/microsoft/TRELLIS |
| **Stability AI Community Licence** | Free up to **USD $1M annual revenue** | Above that, "licenses … shall terminate"; an enterprise licence is needed | You "own any outputs … to the extent permitted by applicable law" | FACT https://stability.ai/community-license-agreement |

**Hunyuan3D territory: INFERENCE and conservative reading.** The text makes the licence inapplicable in the EU, UK and South Korea. It is unclear whether *shipping outputs* to players in those regions, or only *using the model* there, is restricted. Because "Tencent claims no rights in Outputs", the risk is moderate. But the UK, EU and South Korea are revenue markets, and the 1M-MAU clause can be triggered by a hit. **Rule: do not use Hunyuan3D for any shipped asset unless a lawyer clears it.** Use it for blockout or reference only, or not at all.

## B3. Concept art, image models

| Tool | Finding | Label |
|---|---|---|
| **FLUX.1 [dev]** | Model weights are **non-commercial**. Outputs: "You may use Output for any purpose (including for commercial purposes)", but not to train a competing model. | FACT https://huggingface.co/black-forest-labs/FLUX.1-dev/blob/main/LICENSE.md. INFERENCE: running the model *as part of* a commercial pipeline may itself count as commercial use of the model. Use the API or a commercial licence for production. |
| Midjourney | Terms page blocked (403) | **Evidence insufficient.** Check the current ToS for output ownership, the >$1M revenue plan requirement, public-gallery visibility and who indemnifies whom. |
| OpenAI (DALL·E / GPT-image) | Blocked (403) | **Evidence insufficient.** Check "Ownership of content" and the similarity clause. |
| Adobe Firefly | FAQ and enterprise pages fetched but gave no indemnity text | **Evidence insufficient.** IP indemnity is commonly reported as limited to enterprise contracts (unverified). Partner models inside Firefly may not be covered. |

**INFERENCE:** Treat all concept-art generators as giving **no indemnity** to a solo developer. You carry the infringement risk yourself, which is why the similarity-check rules in B11 apply.

## B4. AI voice, performers and likeness

- FACT: ElevenLabs ToS (updated 2026-03-31): **free users may use the service "only for non-commercial purposes"**, and paid users may use it commercially. "You retain all rights in and to your Output." The user warrants that voice inputs do not violate anyone's rights. https://elevenlabs.io/terms-of-use
- FACT (secondary): SAG-AFTRA video game strike ran **2024-07-26 to 2025-06-11**. The agreement was ratified **2025-07-09 (95.04%)**. It includes consent and disclosure for digital replicas, compensation, and the right to suspend consent during a strike. https://en.wikipedia.org/wiki/2024%E2%80%932025_SAG-AFTRA_video_game_strike
- FACT: California **AB 2602** requires contracts to specify digital-replica uses, with professional representation. **AB 1836** bars commercial use of a deceased performer's digital replica, including in video games, without the estate's consent. Signed 2024-09-17. https://www.gov.ca.gov/2024/09/17/governor-newsom-signs-bills-to-protect-digital-likeness-of-performers/
- Tennessee **ELVIS Act**: Evidence insufficient this session (pages unreachable). It is widely reported to protect voice as a likeness right and to create liability for tools whose primary purpose is unauthorized replication. Verify before relying on this.
- FACT: The UK report flags that existing law does "not cover all situations where a digital replica is made without consent" and notes support for stronger protection. (UK report PDF, para 48)
- FACT: Players complain about AI voices in competitor games. An Ice Scream review (Aug 2026) says "The AI voices are the icing on the cake". (`raw/stage1_mobile.md`)
- **INFERENCE for the "mimics the last voice it heard" Law:** **do not use AI voice cloning of players.** That is creating a digital replica of a real person, often a minor, without the safeguards these laws expect. It also triggers COPPA and GDPR voice-data issues (B9) and possibly Art 50. Safer implementations: (a) replay a short **raw clip of the player's own transmitted voice**, distorted, kept in memory on the clients already in that voice session, never stored or sent to a server, behind a clear opt-in. Or (b) use generic, pre-made distorted voice lines. Or (c) mimic text or ping signals instead of audio.

## B5. AI music and sound effects

- FACT (secondary): **Suno** settled with Warner Music Group in **Nov 2025** (an opt-in licensing deal), signed BMG in Aug 2026 and Believe/TuneCore on 2026-09-08. **UMG and Sony are still suing**, and filed a second suit over the v6 models in Sept 2026. Download caps arrived 2026-09-03. https://en.wikipedia.org/wiki/Suno_AI
- FACT (secondary): **Udio** settled with UMG in Oct 2025 and pivoted to a licensed-only, streaming-style platform, giving users 48 hours to download existing creations. https://en.wikipedia.org/wiki/Udio
- **INFERENCE:** AI music is unsettled. Ongoing litigation, shifting download and commercial terms, and doubtful copyrightability mean you may not be able to stop others using your soundtrack. **Prefer human-composed music** (commission, or properly licensed royalty-free libraries), or compose with AI only as a sketch and re-perform it yourself.
- FACT: **Sonniss #GameAudioGDC bundle**: worldwide, royalty-free, commercial use "**without attribution**". You may not resell or redistribute the sounds as sounds. **AI training is prohibited.** English law governs. https://sonniss.com/gdc-bundle-license/
- FACT: **Freesound** licences are CC0 (no attribution), **CC BY** (attribution required), **CC BY-NC (no commercial use)**, and the legacy **Sampling+** (no use in advertising). https://freesound.org/help/faq/
- FACT: Under CC BY-NC 4.0, "A commercial use is one primarily intended for commercial advantage or monetary compensation." Attribution means "appropriate credit, provide a link to the license, and indicate if changes were made". https://creativecommons.org/licenses/by-nc/4.0/
- **INFERENCE:** A game sold or monetized through IAP is commercial, so **NC material is unusable**. Sampling+ should be avoided because trailers count as advertising.

## B6. Marketplace assets

| Source | Games OK? | Key restrictions | Label |
|---|---|---|---|
| **Unity Asset Store EULA** | Yes, embedded in a "Licensed Product". IAP monetization is allowed. | No standalone redistribution. No cost-sharing between people. **No AI or ML training** without consent. Single-Entity vs Multi-Entity licences. The EULA does not explicitly restrict use to the Unity engine. | FACT https://unity.com/legal/as-terms |
| **Fab** (Epic) | Evidence insufficient (403) | Verify by hand: Personal vs Professional licence tiers and their revenue threshold, any-engine use, "UE-only" items, NoAI tags | **Evidence insufficient** |
| **TurboSquid royalty-free** | Yes, on "Console, PC, Mobile". | Must be in a proprietary, non-extractable format. No standalone files. **Editorial-only** models (real brands) are not for commercial use. **No AI-derived generative use** without permission. | FACT https://blog.turbosquid.com/royalty-free-license/ |
| **CGTrader royalty-free** | Yes, if "contained inside a proprietary format". | No extraction or resale. A "No AI" variant exists. | FACT https://www.cgtrader.com/pages/terms-and-conditions |
| **Sketchfab CC models** | Depends on the licence | Help page 404. **Evidence insufficient.** Use the CC rules: CC0 and CC BY are OK with credit; **NC and ND are not**. CC BY-SA requires share-alike, so avoid it. | INFERENCE from CC licence texts |
| **SCP Foundation content** (relevant to Law tropes) | Only under **CC BY-SA 3.0**, and your derivative must be released under CC BY-SA. "The image once featured on SCP-173 is barred from use in any commercial endeavor." | FACT https://scp-wiki.wikidot.com/licensing-guide |

- **INFERENCE (concept-specific):** The Law "*it only moves when no one is looking at it*" is a widely shared horror trope, found in SCP-173, Doctor Who's Weeping Angels and others. **A mechanic or idea is not protected, but names, text and visual design are.** Never use SCP names, numbers, wording or the SCP-173 look, which would force CC BY-SA on your game or infringe Kato's sculpture. Never use "Weeping Angel" imagery or names, which belong to the BBC. Give each Law your own name, lore and creature design.

## B7. Engines and code licences

| Engine / licence | Detail | Label |
|---|---|---|
| **Unity** | Personal tier up to **$200,000 revenue and funding**. Pro has a 5% price increase from 2026-01-12, to **$2,310/yr per seat**. **The Runtime Fee is cancelled** and "will not apply to any games made with Unity 6". | FACT https://unity.com/products/pricing-updates |
| **Unreal** | **5% royalty on revenue above $1M**, waived for Epic Games Store-exclusive sales. | FACT (secondary) https://en.wikipedia.org/wiki/Unreal_Engine. Primary EULA blocked (403). Verify the per-product/lifetime wording. |
| **Godot** | MIT. Include the copyright and licence notice; "a link to this page" is acceptable. Bundled third-party code is permissive (MIT, BSD, Apache, Zlib, MPL-2.0 for CA certs, OFL, FTL and others). **No GPL or LGPL** listed. | FACT https://godotengine.org/license/ ; https://github.com/godotengine/godot/blob/master/COPYRIGHT.txt |
| **GPL** | Combined or derived works must be "licensed as a whole" under the GPL. FSF holds that app-store restrictions conflict with GPL freedoms. | FACT (secondary) https://en.wikipedia.org/wiki/GNU_General_Public_License |
| **LGPL** | Dynamic linking is generally accepted. **Static linking requires providing source or linkable object files so users can relink.** | FACT (secondary) https://en.wikipedia.org/wiki/GNU_Lesser_General_Public_License |

- **INFERENCE:** iOS apps typically link statically, and Apple's terms limit end-user relinking. **Treat GPL as forbidden and LGPL as "avoid on iOS"** unless a lawyer approves a compliance plan. Claude Code can pull in packages silently, so run an automated licence scan (for example `license-checker`, `cargo-deny` or `scancode`) in CI.
- **INFERENCE (AI-written code):** AI coding tools can reproduce snippets from GPL code. Keep code review notes, and reject large verbatim-looking blocks with licence headers or distinctive comments.

## B8. Store and platform AI-disclosure policies

- FACT: **Steam** content survey: disclose **pre-generated** AI content ("content that ships with your game and is consumed by players that is created with the help of AI tools") and **live-generated** content (with guardrails). "Efficiency gains through the use of these tools is not the focus of this section." https://partner.steamgames.com/doc/gettingstarted/contentsurvey
  - **INFERENCE:** AI-made meshes, textures or voices that ship **must be disclosed** if you port to Steam. AI-written code (Claude Code) is a dev-efficiency tool and falls outside the disclosure focus.
- FACT: **Google Play AI-Generated Content policy** covers apps generating content "based on user prompts" and requires **in-app reporting or flagging** without leaving the app. https://support.google.com/googleplay/android-developer/answer/13985936
  - **INFERENCE:** Pre-made AI assets in a game are not "AI-generating apps". The policy applies only if you add runtime generation (for example LLM dialogue or player voice transformation).
- FACT: **Apple** 5.1.2(i) requires disclosure and **explicit permission before sharing personal data "with third-party AI"**. 1.2 requires that user-generated content and social features include **filtering, reporting, blocking and published contact info**. https://developer.apple.com/app-store/review/guidelines/
  - **INFERENCE:** Apple has no general disclosure rule for AI-made art. If voice or chat data goes to any AI service (moderation, transcription, the voice-mimic Law), you need explicit opt-in consent.

## B9. Privacy, children and voice chat

- FACT: **COPPA amended rule** (finalised Jan 2025, published in the Federal Register **2025-04-22**). It requires **separate verifiable parental consent for disclosing children's data to third parties such as targeted advertising**, limits retention to what is "reasonably necessary", and expands personal information to include **biometric identifiers**. The rule took effect 60 days after publication, with compliance one year after publication (**i.e., about 2026-04-22**, INFERENCE from the stated formula). https://www.ftc.gov/news-events/news/press-releases/2025/01/ftc-finalizes-changes-childrens-privacy-rule-limiting-companies-ability-monetize-kids-data ; https://www.ftc.gov/legal-library/browse/rules/childrens-online-privacy-protection-rule-coppa
- FACT: FTC COPPA FAQ: audio of a child's voice collected "solely as a replacement for written words" and deleted immediately is a non-enforcement case. **General-audience** apps may block under-13s. **Age screens must be neutral**, for example free entry of month and year with no default to 13+. https://www.ftc.gov/business-guidance/resources/complying-coppa-frequently-asked-questions
- FACT: FTC Policy Statement of 2026-02-25 encourages age-verification technologies. (Listed on the FTC COPPA rule page above.)
- FACT: **GDPR Art 8**: parental consent below age 16, which member states may lower to 13. You must make "reasonable efforts to verify" it. https://gdpr-info.eu/art-8-gdpr/
- **INFERENCE (design):**
  - Position the game as a **general-audience horror title rated 12+/13+ or higher, with a neutral age gate**.
  - **Under-13s (US) and under the GDPR digital age (EU): disable voice chat and free text.** Allow only quick-chat pings. No ad SDKs, no third-party analytics IDs.
  - **Do not record or store voice on servers.** Use peer or relay transport only. If you add moderation recording, it needs explicit consent, a short retention period and a policy statement.
  - Collect minimal data: an anonymous account ID plus the platform login.

## B10. Voice-chat moderation obligations

- FACT: **UK Online Safety Act** covers "user-to-user services", which includes gaming with chat. Illegal-content duties began **March 2025**, and child-safety and age-assurance duties on **2025-07-25**. Fines reach **£18M or 10% of turnover**. https://en.wikipedia.org/wiki/Online_Safety_Act_2023 (secondary; Ofcom's own page returned 403)
- FACT: **EU DSA** applies to all intermediary services from 2024-02-17. Basic duties include notice-and-action and contact points. Art 28 requires protection of minors, with Commission guidelines published in 2025. https://en.wikipedia.org/wiki/Digital_Services_Act (secondary)
- FACT: DSA Art 19 exempts **micro and small enterprises** from the online-platform section, except Art 24(3). https://www.eu-digital-services-act.com/Digital_Services_Act_Article_19.html
- FACT: PEGI 2026: voice or text chat **without blocking, muting or moderation** means a **PEGI 18** rating. https://pegi.info/what-do-the-labels-mean
- FACT: Apple 1.2 requires filtering, reporting, blocking and contact info. https://developer.apple.com/app-store/review/guidelines/
- **INFERENCE (minimum viable compliance for a solo developer):**
  - Voice is **off by default for strangers** and on for invited friends.
  - Provide per-player **mute and block**, an **in-game report** (player ID, timestamp, category), **proximity-only voice**, a text filter, and quick-chat pings as the default for public lobbies.
  - Publish terms, community rules and a contact email. Write a short **OSA illegal-content risk assessment** and a children's-access assessment, then review them yearly.
  - Note: the OSA has no small-service exemption from risk assessments (INFERENCE; verify against Ofcom guidance).

## B11. Similarity, originality and competitor-mechanic risk

- FACT: In ***Tetris Holding v. Xio Interactive*** (D.N.J., 2012-05-30), rules and mechanics were held not protectable, but the specific visual expression was (20×10 board, piece colours, ghost piece, next-piece display and others). "If one has to squint to find distinctions only at a granular level, then the works are likely to be substantially similar." https://en.wikipedia.org/wiki/Tetris_Holding,_LLC_v._Xio_Interactive,_Inc.
- FACT: In ***Spry Fox v. Lolapps / 6Waves*** (2012), *Yeti Town* versus *Triple Town*: the court denied the motion to dismiss, finding style and expression too similar. The case settled in Oct 2012 with the copyright in *Yeti Town* transferred to Spry Fox. https://en.wikipedia.org/wiki/Triple_Town (secondary)
- **INFERENCE:** Deduction-from-clues (Phasmophobia), co-op investigation (The Ghost) and voice-reactive monsters (MIMESIS) are **ideas and mechanics**. You may use them. The risk lies in copying **expression**: evidence-UI layout and iconography, journal design, named ghost types and their exact tell lists, map layouts, the van, sound cues and monster designs. Hollow Laws' "Law set" deduction is a distinct expression. Keep it that way and do not mirror Phasmophobia's journal grid or ghost-type list.
- FACT: Meshy states its output may resemble existing 3D models. https://www.meshy.ai/terms-of-use
- **INFERENCE:** Image-to-3D from a reference image of someone else's character produces a derivative work. **Only feed AI tools your own sketches, photos you took, or CC0 references.**

## B12. Trademark / name clearance — "Hollow Laws" (quick search, not a clearance opinion)

| Check | Result (2026-10-06) | Label |
|---|---|---|
| USPTO (wordmark query, live backend) | **0 records** for "hollow law", "hollow AND law" or "hollowlaws". | FACT (query to https://tmsearch.uspto.gov backend; control query "hollow knight" returned 6 records, so the search worked) |
| USPTO "HOLLOW" marks in software and games (IC 009/041), live | 881 "HOLLOW" records in total. Live game-software marks include **HOLLOW KNIGHT** and HOLLOW KNIGHT SILKSONG (Team Cherry, IC 009), **DRAKE HOLLOW** (The Molasses Flood / CD PROJEKT RED, IC 009/041), **SATAN'S HOLLOW** (Midway/Warner Bros., IC 009) and **SPOOKIER HOLLOW** (Playtika, IC 009). Others in classes 9 and 41 are music or entertainment marks (e.g. LONG HOLLOW HORROR is music; THE HOLLOW is music and entertainment). | FACT (same source; serials 79236306, 79237422, 88661360, 77129833, 97461667) |
| Apple App Store (US) | No app named "Hollow Laws". Nearest: "Hollow !" (PANGO GAMES), unrelated. | FACT (iTunes Search API) |
| Google Play (US) | "No results for 'Hollow Laws'". | FACT https://play.google.com/store/search?q=%22Hollow%20Laws%22&c=apps |
| Steam | No exact match. Titles containing "Hollow" exist (The Hollow, Hollow Sector, Hollow Descent). | FACT https://store.steampowered.com/search/?term=Hollow+Laws |
| EUIPO / TMview / UKIPO | Not reachable from this environment. | **Evidence insufficient** |
| Domains | hollowlaws.com, hollowlaws.game and hollowlawsgame.com all returned "no match", so they appear unregistered. | FACT (whois, 2026-10-06) |

- **INFERENCE:** "HOLLOW" is a **crowded, diluted term** in games (Hollow Knight, Drake Hollow, Satan's Hollow, Spookier Hollow coexist). Dilution generally lowers the risk that any one HOLLOW owner can block a different composite. "HOLLOW LAWS" has a different overall commercial impression and **no identical or near-identical US mark was found**. Residual risk: Team Cherry's HOLLOW KNIGHT is famous, so avoid knight imagery, similar fonts and bug or insect styling in branding.
- **Next steps (🔴 RED, owner and lawyer):** (1) EUIPO, UKIPO and WIPO Global Brand Database searches. (2) A professional clearance search before spending on marketing. (3) Consider filing intent-to-use applications in IC 009 and 041 (US) and an EUTM. (4) Register the domains and social handles now; they are cheap and reversible.
- **Character names:** `04_GAME_CONCEPTS.md` says all names are working titles. **Evidence insufficient**, because no character names are final. Run each final monster, Law and character name through the same USPTO query and app-store search. Avoid names of famous folklore-based IP characters (for example "Slender Man", which is a trademarked internet character) and SCP numbers.

---

# B13. RISK TABLE

Probability and impact ratings are INFERENCE (H = high, M = medium, L = low).

| # | Risk | Prob. | Impact | Mitigation |
|---|---|---|---|---|
| 1 | Player backlash over visible AI art (Identity V boycott pattern; Outlast Trials reviews) | **H** | H | All visible hero assets (monsters, key art, icons, store screenshots) get substantial human modelling, painting and editing. No AI key art or trailers. Make an honest, short disclosure ("AI-assisted modelling; human-directed and hand-finished") on the website and in the Steam survey. Never deny AI use. |
| 2 | Raw AI assets not copyrightable, so others can rip and reuse them | H | M | Make substantial human modifications. Copyright protection rests on the compilation and the code. Use asset obfuscation and packing. Keep provenance logs to prove human authorship. |
| 3 | Licence breach from free-tier AI outputs (Meshy CC BY with Meshy as owner; ElevenLabs free tier is non-commercial) | M | H | **Paid plans only for any asset that ships.** Archive the ToS PDF, plan and date for each asset. |
| 4 | Hunyuan3D territory or MAU violation (EU/UK/KR excluded; >1M MAU) | M | H | Do not ship Hunyuan outputs. Use it at most for internal blockouts, deleted before production. |
| 5 | AI output resembles existing IP (meshes, concept art) | M | H | Use only your own or CC0 references. Do a reverse-image search and compare against major horror IP. Never prompt with franchise or artist names. Keep the prompt log. |
| 6 | Copying competitor expression (Phasmophobia journal, The Ghost UI) | L–M | H | Run an independent UI and UX design pass. Document original design decisions. No screenshots of competitor UI in your reference boards. |
| 7 | SCP or Weeping Angel trope contamination | M | M | Original names, lore and creature designs. Ban SCP text, numbers and the 173 likeness. |
| 8 | GPL/LGPL contamination via AI-chosen packages | M | H | CI licence scanner. Allow-list (MIT, BSD, Apache-2.0, Zlib, MPL-2.0 file-level). Block GPL and AGPL. LGPL needs a written plan. |
| 9 | NC or Sampling+ sounds slip into the build | M | M | Use Sonniss GDC, CC0 or paid libraries only. An audio-licence ledger. Never download NC. |
| 10 | Voice chat without moderation leads to PEGI 18, store rejection or OSA exposure | M | H | Mute, block and report. Voice off with strangers by default. Proximity-only voice. Ping-only chat for young users. Publish policies and a risk assessment. |
| 11 | COPPA or GDPR-K violation (children in a horror game; voice is biometric or personal data) | M | **H** | Neutral age gate. Under-13 / under-16 mode with no voice, no free text and no third-party SDKs. No voice storage. Minimal data collection. Lawyer review of the privacy policy. |
| 12 | Voice-mimic Law treated as a digital replica of players | M | H | No AI cloning. Ephemeral, distorted replay of the player's own clip, opt-in only. Or generic lines. |
| 13 | Monetization pushes the rating up (paid randomness → PEGI 16/18; FOMO → 12) | L if rules followed | M | No loot boxes. Non-expiring offers. No streak penalties. |
| 14 | Trademark conflict over "Hollow Laws" | L (US); unknown (EU) | H | EU/UK search, a professional clearance search, then filing. Avoid Hollow Knight trade dress. |
| 15 | Pure premium kills the co-op invite loop | H if chosen | H | Hybrid free plus License, with host-unlocks-for-party. |
| 16 | Battle-pass treadmill burns out a solo developer | H if chosen | H | No battle pass at launch. Seasonal content on a 3-month cycle. |
| 17 | Change in platform-fee or link-out rules (pending Supreme Court case on Apple contempt) | M | L | Store IAP only at launch. Web store later. |
| 18 | AI music legal instability (Suno/Udio suits, term changes) | M | M | Human-composed or licensed-library music. |
| 19 | EU AI Act Art 50 if runtime AI is added (LLM monster, voice transform) | L now | M | Clear "AI system" notice. Keep runtime AI out of v1. |
| 20 | Server costs from free players exceed revenue | M | M | Free players join License hosts. Limit free public matchmaking capacity. Monitor cost per DAU. |

# B14. CONCRETE RULES (proposed project policy; 🟡 YELLOW, owner may modify)

**Provenance and AI assets**
1. **Keep a provenance log for every shipped asset.** It is a spreadsheet or JSON file in the repo with: asset ID, tool and version, **plan tier**, date, prompt or input image, the input's source and licence, output file hash, ToS PDF snapshot reference, the human edits made (with hours), and the final file hash.
2. **Ship AI outputs only from paid plans that grant you ownership or commercial rights** (Meshy paid, Rodin paid, ElevenLabs paid). Never ship free-tier output.
3. **Never ship Hunyuan3D outputs** unless a lawyer clears the territory clause in writing.
4. Before use, check every open model's licence for revenue or MAU caps (Stability $1M; Hunyuan 1M MAU) and submodule licences (TRELLIS).
5. **Only feed AI tools inputs you own or that are CC0.** No franchise names, no artist names, no competitor screenshots as prompts.
6. Every hero asset (monsters, investigators, key art, icons, store art) gets **substantial human work in Blender or Photoshop**, logged.
7. Run a **similarity check** (reverse image search plus side-by-side comparison against major horror IP) before an asset is locked.
8. **No AI voice clones of real people. Never clone players' voices.** AI voices only from paid plans, for fictional characters, credited as such.
9. **Disclose honestly:** a credits line, a store FAQ, and Steam content survey answers if you port. Never claim "no AI".

**Audio and marketplace**
10. **Never use NC-licensed (CC BY-NC) or Sampling+ sounds**, and never CC BY-SA or ND assets.
11. Keep an **attribution ledger** for every CC BY asset and surface it in the in-game credits.
12. Sonniss GDC sounds: use freely, never redistribute raw, never use them for AI training.
13. Marketplace models must be **packed in engine formats**. No Editorial-only models. Archive every licence.

**Code**
14. Run a **licence scanner in CI**. Allow-list MIT, BSD, Apache-2.0, Zlib, Boost and MPL-2.0 (file-level). **Block GPL and AGPL.** LGPL only with a written plan, and not on iOS by default.
15. Keep Claude Code session notes and PR descriptions that show human design direction and review. Reject verbatim-looking code with foreign licence headers.

**Monetization**
16. **No paid randomness of any kind.** No loot boxes, gacha or mystery crates.
17. **No ads during runs, lobbies or loading into runs.** Any rewarded ads are menu-only, opt-in, free tier only, and must never break network state.
18. **No pay-to-win.** Never sell perks, XP boosts, revives or clue hints.
19. **No expiring offers and no streak penalties.** Seasonal cosmetics stay purchasable.
20. Show real-money prices. Restore purchases and account linking from day one.

**Safety and privacy**
21. **Voice chat:** off by default with strangers, plus mute, block and report, proximity-only voice and quick-chat pings. Publish community rules and a contact address.
22. **Neutral age gate.** Under-13 (US) and under the GDPR age: no voice, no free text, no third-party SDKs.
23. **Never store voice on servers.** No transcription or AI processing of voice without explicit opt-in.
24. Write a one-page **OSA illegal-harms and children's-access risk assessment**, and update it with each major feature.

**Brand**
25. Before any paid marketing, run EU/UK trademark searches on "Hollow Laws" and a professional clearance search. Register the domains and handles now. Avoid Hollow Knight-like trade dress.

---

# Open items requiring manual verification (Evidence insufficient this session)

1. Tripo terms (free vs paid ownership, training rights).
2. Midjourney, OpenAI and Adobe Firefly output-ownership and indemnity terms.
3. Fab Standard License tiers and threshold. Unreal EULA royalty wording.
4. Tennessee ELVIS Act text. California AB 2602 effective date (likely 2025-01-01, unverified).
5. Supreme Court *Apple v. Epic* certiorari grant (reported by Wikipedia) and its timing.
6. EU Digital Omnibus effect on AI Act Art 50.
7. EUIPO, UKIPO and WIPO searches for "Hollow Laws".
8. Ofcom game-specific OSA guidance and small-service duties.
9. Verified 2025–2026 F2P conversion, ARPDAU and battle-pass benchmarks (Sensor Tower, AppMagic, GameRefinery paid access).
10. Getty v. Stability AI (UK High Court, reportedly Nov 2025): holdings not fetched.

---

# Full source list

**Monetization and market**
- GameAnalytics reports index: https://www.gameanalytics.com/reports
- GameAnalytics 2025 Mobile Gaming Benchmarks: https://www.gameanalytics.com/reports/2025-mobile-gaming-benchmarks
- GameAnalytics 2026 Mobile & PC Benchmarks: https://www.gameanalytics.com/reports/2026-mobile-pc-gaming-benchmarks
- Sensor Tower Sept 2026 top games: https://sensortower.com/blog/top-10-worldwide-mobile-games-by-revenue-and-downloads-in-september-2026
- Sensor Tower Premium PC/Console deep dive: https://sensortower.com/blog/premium-pc-console-deep-dive
- AppsFlyer State of Gaming 2026 (landing page only): https://www.appsflyer.com/resources/reports/gaming-app-marketing/
- Udonis mobile gaming statistics (secondary): https://www.blog.udonis.co/mobile-marketing/mobile-games/mobile-gaming-statistics
- Poppy Playtime: https://en.wikipedia.org/wiki/Poppy_Playtime
- Stardew Valley: https://en.wikipedia.org/wiki/Stardew_Valley
- Dredge: https://en.wikipedia.org/wiki/Dredge_(video_game)
- Minecraft: https://en.wikipedia.org/wiki/Minecraft
- Internal raw files (with their own citations): `raw/stage1_mobile.md`, `raw/stage1_coop_pc.md`, `raw/stage1_asymmetric.md`

**Platform fees and policies**
- Apple App Review Guidelines: https://developer.apple.com/app-store/review/guidelines/
- Apple Small Business Program: https://developer.apple.com/app-store/small-business-program/
- Apple EU DMA terms: https://developer.apple.com/support/dma-and-apps-in-the-eu/
- Apple age ratings update: https://developer.apple.com/news/?id=ks775ehf
- Google Play service fees: https://support.google.com/googleplay/android-developer/answer/112622
- Google Play payments / loot box policy: https://support.google.com/googleplay/android-developer/answer/9858738
- Google Play AI-generated content policy: https://support.google.com/googleplay/android-developer/answer/13985936
- Steam content survey (AI disclosure): https://partner.steamgames.com/doc/gettingstarted/contentsurvey
- Epic v. Apple: https://en.wikipedia.org/wiki/Epic_Games_v._Apple
- Epic v. Google: https://en.wikipedia.org/wiki/Epic_Games_v._Google

**Loot boxes and ratings**
- PEGI labels and 2026 criteria: https://pegi.info/what-do-the-labels-mean
- Loot box regulation overview: https://en.wikipedia.org/wiki/Loot_box
- Gacha game (incl. HoYoverse FTC settlement): https://en.wikipedia.org/wiki/Gacha_game

**Copyright and AI**
- US Copyright Office AI hub: https://www.copyright.gov/ai/
- USCO Part 2 announcement: https://www.copyright.gov/newsnet/2025/1060.html
- Thaler v. Perlmutter cert docket 25-449: https://www.supremecourt.gov/docket/docketfiles/html/public/25-449.html
- AI and copyright overview: https://en.wikipedia.org/wiki/Artificial_intelligence_and_copyright
- UK consultation: https://www.gov.uk/government/consultations/copyright-and-artificial-intelligence
- UK report and impact assessment (2026-03-19): https://www.gov.uk/government/publications/report-and-impact-assessment-on-copyright-and-artificial-intelligence
- UK report PDF: https://assets.publishing.service.gov.uk/media/69ba692226909a14239612e4/CP2602959_-_Report_on_Copyright_and_Artificial_Intelligence_web.pdf
- EU AI Act timeline: https://artificialintelligenceact.eu/implementation-timeline/
- EU AI Act Art 50: https://artificialintelligenceact.eu/article/50/

**AI tool licences**
- Meshy terms: https://www.meshy.ai/terms-of-use
- Tripo terms (blocked): https://www.tripo3d.ai/terms
- Hunyuan3D 2.0 licence: https://huggingface.co/tencent/Hunyuan3D-2/blob/main/LICENSE
- Hunyuan3D 2.1 licence: https://huggingface.co/tencent/Hunyuan3D-2.1/blob/main/LICENSE
- Hyper3D / Rodin terms: https://hyper3d.ai/legal/terms ; https://hyper3d.ai/
- TRELLIS: https://github.com/microsoft/TRELLIS ; https://github.com/microsoft/TRELLIS/blob/main/LICENSE
- Stability AI Community License: https://stability.ai/community-license-agreement
- FLUX.1 [dev] licence: https://huggingface.co/black-forest-labs/FLUX.1-dev/blob/main/LICENSE.md
- ElevenLabs terms: https://elevenlabs.io/terms-of-use

**Performers, likeness and music**
- SAG-AFTRA video game strike 2024–25: https://en.wikipedia.org/wiki/2024%E2%80%932025_SAG-AFTRA_video_game_strike
- California AB 2602 / AB 1836: https://www.gov.ca.gov/2024/09/17/governor-newsom-signs-bills-to-protect-digital-likeness-of-performers/
- Suno: https://en.wikipedia.org/wiki/Suno_AI
- Udio: https://en.wikipedia.org/wiki/Udio

**Sound and marketplace assets**
- Sonniss GDC bundle licence: https://sonniss.com/gdc-bundle-license/
- Freesound FAQ: https://freesound.org/help/faq/
- CC BY-NC 4.0: https://creativecommons.org/licenses/by-nc/4.0/
- Unity Asset Store EULA: https://unity.com/legal/as-terms
- TurboSquid royalty-free licence: https://blog.turbosquid.com/royalty-free-license/
- CGTrader terms: https://www.cgtrader.com/pages/terms-and-conditions
- SCP licensing guide: https://scp-wiki.wikidot.com/licensing-guide

**Engines and code**
- Unity pricing updates: https://unity.com/products/pricing-updates
- Unreal Engine (secondary): https://en.wikipedia.org/wiki/Unreal_Engine
- Godot licence: https://godotengine.org/license/
- Godot COPYRIGHT.txt: https://github.com/godotengine/godot/blob/master/COPYRIGHT.txt
- GPL: https://en.wikipedia.org/wiki/GNU_General_Public_License
- LGPL: https://en.wikipedia.org/wiki/GNU_Lesser_General_Public_License

**Privacy and safety**
- FTC COPPA rule page: https://www.ftc.gov/legal-library/browse/rules/childrens-online-privacy-protection-rule-coppa
- FTC COPPA 2025 final rule press release: https://www.ftc.gov/news-events/news/press-releases/2025/01/ftc-finalizes-changes-childrens-privacy-rule-limiting-companies-ability-monetize-kids-data
- FTC COPPA FAQ: https://www.ftc.gov/business-guidance/resources/complying-coppa-frequently-asked-questions
- GDPR Art 8: https://gdpr-info.eu/art-8-gdpr/
- UK Online Safety Act: https://en.wikipedia.org/wiki/Online_Safety_Act_2023
- EU DSA: https://en.wikipedia.org/wiki/Digital_Services_Act
- DSA Art 19: https://www.eu-digital-services-act.com/Digital_Services_Act_Article_19.html

**Case law**
- Tetris Holding v. Xio: https://en.wikipedia.org/wiki/Tetris_Holding,_LLC_v._Xio_Interactive,_Inc.
- Spry Fox v. 6Waves (via Triple Town): https://en.wikipedia.org/wiki/Triple_Town

**Name search**
- USPTO trademark search (backend queried): https://tmsearch.uspto.gov/
- Apple iTunes Search API: https://itunes.apple.com/search?term=Hollow%20Laws&entity=software&country=us
- Google Play search: https://play.google.com/store/search?q=%22Hollow%20Laws%22&c=apps&hl=en_US&gl=US
- Steam search: https://store.steampowered.com/search/?term=Hollow+Laws

*Not legal advice. Conclusions are research findings and inferences for planning, to be reviewed by qualified counsel before launch.*
