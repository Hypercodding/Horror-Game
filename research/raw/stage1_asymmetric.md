# Stage 1 Research: Asymmetric (Player-Controlled Monster) Horror

**Prepared:** 2026-10-06
**Purpose:** Decide whether an asymmetric (PvP monster) mode is worthwhile for an original mobile-first 4-5 player co-op supernatural horror game.
**Scope:** Research only. No design commitments.

## How to read this

- **FACT**: backed by the source URL given. Where a number comes from a third-party estimator (AppMagic, SteamCharts, and so on), the source type is named.
- **INFERENCE**: my analysis, drawn from the facts. It is not stated by any source.
- **Evidence insufficient**: I could not find a credible source.
- Steam concurrency numbers come from SteamCharts, fetched 2026-10-06. They cover **Steam only**. For games that sell mostly on console, Game Pass or the Epic Games Store (TCM, Evil Dead, Killer Klowns), Steam is a lower bound and does not show the whole population.
- Limitation: many primary pages (publisher blogs, GDC Vault video, some press sites) blocked automated fetching (HTTP 403). Some facts therefore come from search-engine summaries of those pages. They are labeled FACT only where the source URL is given and the claim is specific. Before any numbers go into investor or greenlight material, re-verify them in a browser.

---

## 0. Executive answers (details in section 9)

| Question | Short answer |
|---|---|
| Is asymmetric horror viable? | Yes, but in practice it has been a **two-winner genre**: Dead by Daylight (PC/console) and Identity V (mobile, China/Japan). Almost every other entrant from 2017-2026 lost most of its players within months, and most ended support within 1-3 years. |
| Why do they die in 1-2 years? | A single-IP content ceiling, licensing expiry, small budgets for long-term live ops, role-queue imbalance, a population that drops below what matchmaking needs, paid entry with no F2P funnel, balance problems at launch, cheating and P2P netcode, and competition with DBD's 10-year content library. |
| Minimum healthy population? | No published industry threshold (evidence insufficient). Inference: the useful number is **concurrent players in queue per region per role**, not total players. A 1v4 game needs 4 survivors in queue for every 1 killer. Roughly 1,000+ concurrent per major region is a practical floor (derivation in section 9.2). Games that fall to a few hundred Steam concurrent players (TCM, Evil Dead, F13, VHS) either moved to P2P or shut down. |
| Does it stay scary? | Mostly **no, for experienced players**. Horror fades with mastery, and the meta becomes competitive. DBD keeps some tension by design: a ~60% kill-rate target, the terror radius, and licensed horror icons. Its community openly calls high-MMR play a "sweatfest". |

---

## 1. IDENTITY V (NetEase) — the only proven mobile-first asymmetric horror game

### 1.1 Basics
- FACT: Released in China on April 2, 2018. Global iOS release July 5, 2018; Android July 11, 2018. Platforms: iOS, Android, Windows. Developed and published by NetEase Games. Source: https://en.wikipedia.org/wiki/Identity_V
- FACT: Made with "collaboration with Behaviour Interactive during development" (third-party summary). Source: https://blog.udonis.co/mobile-marketing/mobile-games/identity-v
- FACT: Core loop. 1 Hunter vs 4 Survivors. Survivors decode **five cipher machines** to power the exit gates. The Hunter downs survivors and puts them on **rocket chairs**. Victory goes to the side with 3 or more escapes, or 3 or more eliminations. Source: https://en.wikipedia.org/wiki/Identity_V
- FACT: Survivors drop pallets and vault ledges the Hunter cannot. Source: https://www.pocketgamer.com/identity-v/identity-v-review-coraline-inspired-creeps/
- FACT: Camera is **third person for both sides**, including the Hunter. This differs from DBD, where most killers are first person. On mobile, movement is on the left side of the screen. Source: https://www.bluestacks.com/blog/game-guides/identity-v/iv-beginners-guide-en.html
- INFERENCE: A third-person Hunter is likely a deliberate choice for touch screens. It gives spatial awareness without fine aiming and is easier to read on a small screen. It costs some of the hunter's sense of "first-person menace".

### 1.2 Modes
- FACT: Ranked; Quick Match; Duo/Pack Hunter (2 hunters vs 8 survivors, 10 players); Blackjack (rotating hunter role); Tarot / Minor Arcana (team 3v1 battles, 8 players); Chasing Shadows (obstacle race); Frenzy Rhapsody (dodgeball, Aug 2022); Hide and Seek (prop-hunt, announced Aug 2023); Copycat (10-player social deduction); Final Blowout (Nov 2024). Source: https://en.wikipedia.org/wiki/Identity_V
- FACT: There is a "Five Players" premade ranked mode during weekend time slots, in which a full 5-stack must include a hunter. Source: https://identityv.fandom.com/wiki/Blackjack (via search summary of Identity V wiki and moegirl pages)
- FACT: Rank ladder. Survivors go Worker Bee, Hound, Elk, Mammoth, Griffin, Champion. Hunters go Tarantula, Cobra, Crocodile, Saber-toothed Tiger, Manticore, Dragon. Source: https://bittopup.com/article/Identity-V-Ranking-Guide-2025-How-to-Climb-from-Worker-Bee-to-Champion-Fast (third-party guide)
- INFERENCE: The large set of **party and casual modes** (prop-hunt, social deduction, dodgeball, race) is a retention tool. It gives non-competitive players something to do and spreads the cosmetic catalogue across many modes. This is directly relevant to a co-op game that might add an asymmetric mode.

### 1.3 Business model
- FACT: F2P. Premium currency is "Echoes". Cosmetics (skins, accessories, effects) are "the largest revenue driver". There is a gacha for rare cosmetics, plus limited-time and crossover characters and bundles. Source: https://blog.udonis.co/mobile-marketing/mobile-games/identity-v (published 2026-06-25, data credited to AppMagic)
- FACT (third-party guide; verify in game): Essence (gacha) S-tier base rate **0.5%**, hard pity **250 pulls**, and a guaranteed S has a 60% chance of being the featured S. A-tier ~2.5%, pity 60. Each pull costs 1 Essence or 96 Echoes. Players complain that the in-game pity tooltip is vague. Source: https://topuplist.com/blogs/detail/identity-v-herztier-fianna-s-tier-skin
- FACT: Long list of crossovers: Danganronpa, Persona, Edward Scissorhands, The Promised Neverland, Death Note, Tomie, Bungo Stray Dogs, Case Closed, Frieren, Link Click, Project Zero II, Arthur Conan Doyle Estate (Feb-Mar 2025). Source: https://en.wikipedia.org/wiki/Identity_V
- INFERENCE: Identity V earns money from **cosmetics sold through anime and manga crossovers that suit Japan and China**, not from gameplay power. Its gothic, chibi art style puts cosmetic appeal ahead of realism. That makes it very good at selling skins, and it also lowers how scary the game is.

### 1.4 Player counts and revenue
- FACT: 400M+ registrations at the 7th anniversary (2025). Source: https://wnhub.io/news/other/item-47794 (search summary). An earlier milestone was 100M downloads. Source: https://www.pocketgamer.biz/neteases-identity-v-racks-up-100-million-downloads
- FACT (AppMagic estimate, June 2026): ~102M+ downloads (54% China); ~700k DAU; ~3M MAU; lifetime revenue $880M+; monthly $10-20M; revenue split **China 44%, Japan 38%, US 9%**. Source: https://blog.udonis.co/mobile-marketing/mobile-games/identity-v
  - Caveat: AppMagic figures are estimates and usually leave out Chinese Android stores, so China revenue is likely understated (INFERENCE). The gap between 400M "registrations" and 3M MAU is large; registrations count accounts, not unique players.
- FACT: An older Priori Data estimate said Japan was ~80% of revenue at one point, with ~$32.1M in Japan over 30 days (2019). Source: https://gameworldobserver.com/2019/09/17/netease
- FACT: NetEase named Identity V as a driver of game revenue growth in Q2 2025, with growth that "exceeded market expectations". Source: https://investgame.net/news/pdf/netease-fy2025-q2-earnings-release/ and https://longportapp.cn/topics/29717707
- FACT: NetEase's Q2 2026 earnings materials say Identity V set new engagement and revenue records (search summary of the earnings call). Source: https://www.benzinga.com/news/26/08/61327984/full-transcript-netease-q2-2026-earnings-call
- FACT: Identity V and Naraka were named official esports titles for the **2026 Asian Games**. Source: https://wnhub.io/news/other/item-47794
- FACT: Esports structure: COA (global), IVS, IVL (China), IJL (Japan). Source: https://en.wikipedia.org/wiki/Identity_V

### 1.5 Regional performance
- FACT: Strongest in China and Japan; the US is a distant third (see AppMagic split above).
- INFERENCE: Identity V's success did not carry over to Western mobile. A Western-targeted mobile asymmetric game would be competing in a market where the genre has **not** been proven on mobile. DBD Mobile, a Western IP on mobile, shut down (section 2.7).

### 1.6 Community: love, hate, asks
- LOVE (FACT, community quotes via search): unique survivors with "interesting persona builds", strong and distinct hunters, "constant content flow", and seen as more balanced than rivals. Source: search summary of r/IdentityV and Steam threads (Evidence: moderate; anecdotal).
- HATE (FACT, anecdotal): spawn placement that starts a chase immediately; long survivor queue times in Ranked and Quick Match; low gacha base rates and vague pity. Sources: search summaries of r/IdentityV; https://topuplist.com/blogs/detail/identity-v-season-43-essence-3-guide
- FACT: For December 2025, NetEase announced bans for account manipulation and cross-server smurfing, stronger AFK detection, and penalties for abusive voice chat. Source: https://bittopup.com/ar/article/New-Identity-V-2025-Bans-CrossServer-Smurfing-Toxic-Chat-Rules (third-party summary of announcement)
- Evidence insufficient: a systematic sample of App Store or Google Play review complaints. Not collected; it would need manual review scraping.

### 1.7 Lessons for us
- INFERENCE: Identity V shows that mobile asymmetric horror can make money **at China/Japan scale with NetEase-level live ops**: years of continuous seasons, a gacha, anime crossovers, esports, and 8+ alternate modes. It became cute, gothic and competitive. It does not show that a small studio can launch a mobile asymmetric mode in the West.

---

## 2. DEAD BY DAYLIGHT (Behaviour Interactive)

### 2.1 Basics and scale
- FACT: Released June 14, 2016 on PC. PS4/Xbox One 2017, Switch 2019, PS5/Series X|S 2020, Stadia 2020-23. Cross-play 2020; cross-progression 2024. Moved from UE4 to UE5 in April 2024. Source: https://en.wikipedia.org/wiki/Dead_by_Daylight
- FACT: Player milestones: 1M copies after 2 months; 25M players by Aug 2020; 50M by May 2022; 60M by Nov 2023; **70M lifetime and "1 million daily players" by June 2026**. Source: https://en.wikipedia.org/wiki/Dead_by_Daylight
- FACT: Behaviour expected ~300k copies at launch. "2025 was Dead by Daylight's most successful year so far": 6M+ new players and **revenues up more than 50% over the last twelve months** (reported at the 10th anniversary, June 2026). Source: search summary of https://store.epicgames.com/news/from-a-2027-movie-to-scooby-doo-dead-by-daylight-looks-to-shake-up-the-next-decade-of-its-universe-of-horror and https://gamedev.net/news/2258-we-will-support-dead-by-daylight-as-long-as-we-can-how-behaviour-evolved-the/
- FACT (SteamCharts, fetched 2026-10-06): all-time peak **168,845 (May 2026)**. Monthly averages: 2026-05 71,077; 2026-06 70,813; 2026-09 46,295. Launch month 2016-06 averaged 11,248. Source: https://steamcharts.com/app/381210
- INFERENCE: DBD has **grown** in its 10th year. The asymmetric genre is not dying; the market is concentrated in DBD.

### 2.2 Core design
- FACT: 1 killer vs 4 survivors. Survivors use a **third-person** camera. Most killers are **first-person**, with some later exceptions (for example The Good Guy, 2023) that use third person. Source: https://en.wikipedia.org/wiki/Dead_by_Daylight
- FACT: The **terror radius** is the main horror audio mechanic. Survivors hear a heartbeat that gets louder and faster as the killer approaches, and music layers change across three distance bands. A fourth chase layer replaces the third during a chase. Default radius is **32 m** for 115%-speed killers (4.6 m/s) and **24 m** for 110%-speed killers. Some killers use a "lullaby" instead (Huntress, Nightmare). The **Undetectable** status removes the terror radius. The **red stain** shows where the killer is looking. Source: https://deadbydaylight.wiki.gg/wiki/Terror_Radius
- FACT: The mobile port replaced some audio cues with **visual cues** for players without headphones. Source: https://www.pockettactics.com/dead-by-daylight-mobile/review
- FACT: Behaviour targets about a **60% average kill rate** to "support the horror theme… where the Killer is a force to be reckoned with". The Feb 2024 published average was 58.5%, with per-killer rates from ~51% (Doctor) to ~70% (Skull Merchant). Source: https://forums.bhvr.com/dead-by-daylight/discussion/comment/3650175/ and https://redlib.ssps.io/r/deadbydaylight/comments/1arg1o4/developer_update_stats
- INFERENCE: The 60% target is a key design choice. Behaviour **intentionally tilts the balance toward the monster** so that survival feels uncertain, which keeps some horror. Survivors then complain about balance indefinitely.
- Evidence insufficient: an official average match length. Community norm is roughly 8-15 minutes (INFERENCE, not sourced).

### 2.3 Architecture: servers, matchmaking, anti-cheat, bots
- FACT: DBD started as **P2P with the killer as host**. Killer lag hurt everyone, and "lag-switching" exploits followed. In Dec 2018 Behaviour announced dedicated servers for 2019. Game director Mathieu Côté called them "the number one request from the community". Source: https://mein-mmo.de/en/dead-by-daylight-is-finally-getting-its-own-servers-after-years,297363 and https://www.worthplaying.com/article/2018/12/6/news/112073-dead-by-daylight-all-chapter-10-arrives-next-week-dedicated-server-in-2019/
- FACT: **SBMM history.** A first rating-based matchmaking trial was **disabled on Aug 12, 2020** after community complaints, and the game went back to rank-based matching. After further tests, SBMM (MMR) was rolled out "indefinitely" with patch **5.2.0** (2021). Source: https://www.gamerevolution.com/news/689820-dead-by-daylight-sbmm-skill-based-matchmaking-fans and https://www.thesixthaxis.com/2020/08/04/dead-by-daylight-matchmaking-and-rank-update-now-live/
- FACT: **Role imbalance in queues.** 1v4 needs four times as many survivors in queue as killers. In the 2v8 mode, survivor queues were under 30 s while killer queues ran 5-9 minutes, sometimes 30+. Behaviour offered survivors a 400% Bloodpoint incentive to rebalance. Source: https://dotesports.com/dead-by-daylight/news/how-long-is-the-killer-queue-wait-time-in-dbd-2v8-mode and https://www.pcgamesn.com/dead-by-daylight/2v8-mode-extended
- FACT: **Disconnect bots.** Survivors who disconnect are replaced by an AI bot with the same character and perks, and DC penalties remain. Reception is mixed because bots make basic mistakes. Source: https://www.ginx.tv/en/survivor-disconnect-bots and https://www.pcgamesn.com/dead-by-daylight/dbd-dc-penalties
- FACT: **Anti-cheat.** Easy Anti-Cheat, server-side countermeasures and manual bans. From **Sept 2, 2026**, Behaviour is running "Anti-Cheat Trials" of other providers, including Denuvo Anti-Cheat, on PC. Source: http://www.gamingonlinux.com/2026/08/dead-by-daylight-will-be-testing-out-denuvo-anti-cheat-and-other-systems-soon and https://dev.eip.gg/dbd/news/devs-share-update-on-cheating

### 2.4 Monetization and licensing
- FACT: Paid base game plus **51 DLC releases (Aug 2026)**, including **24 licensed chapters** (Halloween, Resident Evil, Alien, Castlevania and others), plus free cosmetic crossovers (Attack on Titan, The Witcher). Source: https://en.wikipedia.org/wiki/Dead_by_Daylight
- FACT: Currencies are Auric Cells (premium) and Iridescent Shards (earned). **Licensed characters cannot be bought with Shards**, only original characters can (9,000 / 4,500 / 2,250 shards by age). The Rift (battle pass) sells tiers for 100 Auric Cells each. Source: https://deadbydaylight.wiki.gg/wiki/Iridescent_Shard and https://deadbydaylight.wiki.gg/wiki/Rift
- FACT: **Licensing risk is real even for DBD.** Hellraiser content was removed in April 2025 over licensing, and became unavailable even to people who had bought it. The Halloween map was removed in January 2026 amid a licensing dispute ahead of a competing Halloween game. Stranger Things was removed in Nov 2021 and restored in Nov 2023. Source: https://en.wikipedia.org/wiki/Dead_by_Daylight
- FACT: Other controversies: an Oct 2021 NFT incident led to review-bombing to "Mostly Negative". In Jan 2022 four masks were removed after reports of harassment. Source: https://en.wikipedia.org/wiki/Dead_by_Daylight

### 2.5 Live-service cadence
- FACT: The 2026 (Year 10) roadmap: Jason Voorhees chapter (June 2026, with original survivor Shane Wiigwaas); "Chorus of Sin", the first chapter co-developed with the community (Aug 2026); Terrifier / Art the Clown (Nov 2026); a Casting of Frank Stone chapter (2027); a character visual overhaul (2027). Source: https://fandomwire.com/dead-by-daylight-2026-roadmap-explained-new-chapters-killers-survivors-and-more/
- FACT: The 2025 "Quality of Life Initiative" included anti-slugging, anti-tunneling and anti-facecamp systems (9.3.0 mid-chapter). Reactions split by role: survivors pushed for them; killers said the changes remove information weaker killers need and push the meta toward endgame builds. Source: https://forums.bhvr.com/dead-by-daylight/discussion/comment/3989970 and https://mp1st.com/news/dead-by-daylight-reveals-2025-quality-of-life-roadmap
- FACT: The **2v8 mode** brought DBD's third-highest Steam concurrency at that time and got friends to try the game, but killer queues were long. Behaviour said it would return in iterations but did not commit to making it permanent. Source: https://gameluster.com/dead-by-daylight-player-count-explodes-with-2v8-game-mode/ and https://www.ginx.tv/en/2v8-mode-will-return-permanent
- FACT: Behaviour's wider portfolio has struggled. Project T was cancelled (Sept 2024) and Midwinter Entertainment closed. Spin-offs include What the Fog (co-op roguelike, 2024) and The Casting of Frank Stone (2024). Source: https://en.wikipedia.org/wiki/Dead_by_Daylight

### 2.6 Dev talks and design statements
- FACT: GDC 2018, "'Dead by Daylight': Object of Obsession" by Dave Richard (Creative Director). It covers roughly 10 years of the concept, prototyping, 18+ months of post-launch balance and content, and cautionary tales. Source: https://gdcvault.com/play/1025096/-Dead-by-Daylight-Object
- FACT: At GDC, **March 2026**, Mathieu Côté (Head of Partnership) said rival games tied to a single licence can "delve much deeper into a universe… But it's also exceedingly restrictive." Dave Richard said: "We were there first." Source: https://www.thegamer.com/dead-by-daylight-dev-why-competition-fails/

### 2.7 DBD Mobile: history and shutdown
- FACT: Launched worldwide **April 17, 2020** (iOS/Android). NetEase published it in Japan, Korea and Southeast Asia. Sources: https://en.wikipedia.org/wiki/Dead_by_Daylight ; https://www.neteasegames.com/jp/news/game/20200228/31362_866288.html
- FACT: "Dead by Daylight Mobile – NetEase" (Asian version with unique features) opened pre-registration on Mar 10, 2022 and launched in Japan on **Apr 28, 2022** with 1M+ pre-registrations. Source: https://www.famitsu.com/news/202204/28259998.html ; https://gamebiz.jp/news/344952
- FACT: The global version shut down in Dec 2022 and was replaced by a NetEase-run version in March 2023. Source: https://en.wikipedia.org/wiki/Dead_by_Daylight. Account migration problems followed: resets, and lost cosmetics and friends lists. Source: https://piunikaweb.com/2023/03/16/dead-by-daylight-mobile-account-migration-issues-trouble-players/
- FACT: India blocked DBD Mobile as part of the government ban on Chinese-linked apps. Source: https://sportskeeda.com/esports/news-dead-daylight-mobile-banned-government-india-confirms-official-twitter-account
- FACT: **Shutdown.** Announced Dec 2024. Delisted and IAP ended **Jan 16, 2025**. Servers off **Mar 20, 2025**. The official reason was "shifts in the company's [NetEase's] development and operational strategies". Players got a Welcome Package in the PC/console game (500k Bloodpoints, 2,250 Iridescent Shards, plus tiers by spend and level). No refunds for past US purchases. Source: https://www.siliconera.com/dead-by-daylight-mobile-dies-in-march-2024-as-shutdown-announced/ ; https://sportskeeda.com/mobile-games/netease-shut-dead-daylight-mobile-operations-2025
- FACT: The 2020 review praised fair monetization ("one of the least greedy F2P games") and smooth 30/60fps. It criticized "iffy touch controls", unresponsive buttons, camera issues, tiny skill-check tap targets, and "insanely long" load times. Score 8/10. Source: https://www.pockettactics.com/dead-by-daylight-mobile/review
- Evidence insufficient: no public revenue or DAU figures for DBD Mobile, and no detailed official post-mortem.
- INFERENCE on why it failed: (1) it competed with NetEase's own Identity V for the same players; (2) a direct port of a PC game with **precision-heavy inputs** (skill checks, 360 loops, first-person killer camera) does not suit touch; (3) generous cosmetic-only monetization on top of an expensive licensed roster may not have covered costs; (4) two publisher changes and a failed account migration damaged trust; (5) splitting the mobile population from PC/console, with no cross-play, kept the matchmaking pool small. Of these, only the touch-control and migration problems are directly sourced.

### 2.8 DBD community summary
- LOVE: horror icons and licences; the variety of killer powers; the tension of the terror radius; playing with friends (SWF); free events; 2v8. (Sources above; 2v8 praise cited.)
- HATE: tunneling, camping and slugging; "gen-rushing"; killer and survivor balance swinging back and forth; cheaters; long killer queues in special modes; licensed content removed after purchase; very bright maps and a sweaty meta that removes the horror. Source for the "sweatfest" sentiment: Steam community threads, for example https://steamcommunity.com/app/381210/discussions/0/2946999778481607057 (anecdotal)
- ASK DEVS TO FIX: anti-tunnel and anti-camp systems; anti-cheat; matchmaking quality; a permanent 2v8; DC penalties and bots.

---

## 3. THE TEXAS CHAIN SAW MASSACRE (Gun Interactive / Sumo Nottingham), Aug 2023 – support ended May 2025

- FACT: Launched Aug 18, 2023 on PS4/PS5/Xbox/PC and **day-one Game Pass**. Format **3 Family vs 4 Victims** (7 players). 1M players on launch day; **4M+ in the first month**; 4.5M on Game Pass by six months. Sources: https://exputer.com/news/games/the-texas-chain-saw-massacre-4-million-players/ ; https://www.purexbox.com/news/2023/09/xbox-game-pass-helps-the-texas-chain-saw-massacre-to-huge-first-month-milestone
- FACT: Later announced "1 million units sold and over 5 million total players". Source: https://www.ick.com/?p=160494
- FACT (SteamCharts): all-time Steam peak **17,141**. Highest monthly average 10,524 (Aug 2023). Sept 2026 average 421.85; 192 playing at fetch time. Source: https://steamcharts.com/app/1433140
- FACT: Gun ended content and support with the **May 2025** update: "we've seen this vision through to the natural creative end." No more DLC, balance changes or bug fixes, apart from patches to **move to P2P matchmaking**. The game stays on sale. Source: https://www.pcgamesinsider.biz/news/75168/gun-interactive-ends-support-for-texas-chain-saw-massacre/ ; https://www.psu.com/news/the-texas-chain-saw-massacre-developer-confirms-no-new-content-or-support-is-planned/
- FACT: Steam peak was ~1,677 in April 2025, just before the announcement. Source: https://wnhub.io/news/qa-and-support/item-47775
- FACT: Queue and balance complaints were contradictory. Some players reported long victim queues and fast family queues; others said "the game is victim sided, which is why nobody wants to play family". Map-specific imbalance: Family House favours the Family, Gas Station favours Victims. Sources: https://steamcommunity.com/app/1433140/discussions/0/7007113145231517869 ; https://thesixthaxis.com/2023/09/25/the-texas-chain-saw-massacre-review
- INFERENCE: A 7-player, two-team-of-specialists format **makes queues harder**. Every match needs 3 players willing to be Family and 4 willing to be Victims, and whichever role feels weaker in the current patch empties out. Game Pass gave a large trial population and did not keep it: Steam average fell ~96% from Aug 2023 to 2026.

## 4. EVIL DEAD: THE GAME (Saber Interactive / Boss Team), May 2022 – content ended Sept 2023 – delisted May 2025

- FACT: Launched May 2022 (Epic exclusive on PC, plus consoles). **500k sold in 5 days**. The CEO said it was tracking ahead of World War Z. Source: https://www.pcgamesn.com/evil-dead-the-game/500k-sales
- FACT: Format 4 survivors vs 1 **top-down / possession-based Demon** (RTS-like overseer; INFERENCE from the gameplay descriptions in reviews). Demon players complained that "keeping Infernal Energy topped up is the worst aspect". One reviewer lost one game in 10+ hours as Demon and barely won as a survivor. Early queue problems were fixed by merging regions. There was no proper skill matchmaking (level 100+ players matched with new players). Sources: https://press-start.com.au/reviews/xbox-series-x-reviews/2022/05/20/evil-dead-the-game-review-a-surprisingly-robust-multiplayer-experience/ ; https://steamcommunity.com/app/1493750/discussions/0/3834297567122036256 ; https://www.psu.com/news/evil-dead-the-game-update-1-11-patch-notes-confirm-parties-are-now-maintained-between-games-stability-fixes/
- FACT: **Sept 2023**, under 18 months after launch: "we have made the decision not to pursue the development of new content", and the Switch port was cancelled. Context: parent company Embracer's cost cuts. Source: https://www.gameinformer.com/2023/09/19/evil-dead-the-game-will-not-receive-any-more-content-switch-version-canceled ; https://Gamespot.Com/articles/evil-dead-the-game-canceled-for-switch-no-future-content-planned-for-all-platforms/1100-6517845/
- FACT: **May 2, 2025**: removal from digital storefronts began, with servers staying online for owners. No reason was given; fans suspected the licence. Source: https://www.nme.com/news/gaming-news/evil-dead-the-game-shut-down-servers-multiplayer-3860034
- FACT (SteamCharts, Steam release only, May 2023 onward): all-time Steam peak 568; 3 playing at fetch. Source: https://steamcharts.com/app/1493750 (Most PC sales were on Epic, so this undercounts.)
- INFERENCE: Strong launch sales, then a fast drop. Causes: balance (Demon role unrewarding, survivors favoured or not depending on skill), no SBMM, a parent company in financial trouble, and a licence that limits which demons and survivors can be added.

## 5. FRIDAY THE 13TH: THE GAME (Gun / IllFonic), 2017 – content frozen 2018 – servers off Dec 31, 2024

- FACT: Steam all-time peak **16,077 (May 2017)**. Monthly average 1,670 in Jul 2019 and 134 in Jan 2024; 2026 averages ~13. Source: https://steamcharts.com/app/438740
- FACT: **June 11, 2018**: all future content cancelled because of the Victor Miller / Sean Cunningham rights lawsuit. Source: https://www.gameinformer.com/2018/06/11/friday-the-13th-game-permanently-halts-all-future-content-due-to-lawsuit
- FACT: Dedicated servers were later removed and quick play went back to P2P. Database servers were kept for progression. Source: https://gamespot.com/articles/friday-the-13th-the-game-will-lose-dedicated-servers/1100-6484039/
- FACT: Licence expired and the game was delisted **Dec 31, 2023**. Servers shut **Dec 31, 2024**; players get a "Database login failure!" message. Sources: https://www.fangoria.com/friday-the-13th-the-game-retrospective/ ; https://soapcentral.com/lifestyle/news-so-sad-see-go-fans-saddened-friday-13th-the-game-ends-online-service
  - Note: one report says offline modes also stopped working, but SteamCharts still shows ~13 average players in 2026. Evidence on what can still be played offline is **inconclusive**.
- FACT: 1 Jason vs up to 7 counselors (8 players). (Common knowledge; not separately sourced.)
- INFERENCE: F13 is the clearest case of **licence risk**. A rights dispute stopped content within 13 months, and server shutdown made purchased games unplayable. The community still mourns it, which means the design had lasting appeal even without updates.

## 6. KILLER KLOWNS FROM OUTER SPACE: THE GAME (IllFonic / Teravision), June 4, 2024

- FACT: Format **3 Klowns vs 7 Humans** (10 players), on PC/PS5/Xbox Series. ~80% positive Steam reviews at launch. Source: https://www.pcgamesn.com/killer-klowns/steam-performance
- FACT: Steam peak: SteamCharts says **3,335** (June 2024). PCGamesN/Steambase reported 4,333 the day after launch, so sources disagree. June 2024 average 850; Jul 2024 194 (-77%); Sept 2024 54; Sept 2026 ~14. Source: https://steamcharts.com/app/1556100
- FACT: Early complaints: Klowns felt underpowered, and cheating. Source: https://www.gamenguide.com/articles/105729/20240618/killer-klowns-struggle-attract-new-players-steam-initial-release.htm
- FACT: Still received updates (Epic Games Store launch Jan 2025; Anniversary Update June 2025). No end-of-support announcement found. Source: https://bloody-disgusting.com/video-games/3871224/anniversary-update-for-killer-klowns-from-outer-space-the-game-now-live-trailer/
- INFERENCE: 94% of the launch-month Steam average was gone within three months. A cult licence brings curious buyers once; a 10-player lobby then needs **twice** the players of a 5-player game to fill.

## 7. PROJECT WINTER (Other Ocean), 2019: social-deduction survival, not a monster game

- FACT: 8-player social-deception survival with hidden traitors; 2.5M+ players. Platforms: PC, PS4/5, Xbox (Game Pass), Switch, and free mobile (iOS/Android). A Traitor rework added Immune and Necromancer sub-roles. Sources: https://www.gamingnexus.com/News/49440/Social-deception-survival-game-Project-Winter-reaches-major-milestone2c-receives-new-content-and-price ; https://gametyrant.com/news/project-winter-shadow-drops-big-content-update
- FACT: In Jan 2024 Steam added a "play free twice a day without owning" system with cross-play. Source: https://automaton-media.com/articles/newsjp/20240111-278587/
- FACT: Project Winter Mobile (Boltrend Games) launched Aug 31, 2022. Source: https://www.pocketgamer.com/project-winter/pre-register/
- FACT (Steambase): 2025 monthly averages ~32-70. Sept 2025 spiked to ~686 average / 1,710 peak, coinciding with "Project Winter 2.0: Cabin Fever" and a free promo on the Epic Games Store, then dropped back to ~46-97. Sources: https://steambase.io/apps/774861 ; https://cogconnected.com/2025/09/project-winter-2-0-cabin-fever-arrives-on-epic-games-store-with-free-promo-this-month/
- Evidence insufficient: Project Winter Mobile player counts and current status.
- INFERENCE: The "hidden traitor" form of asymmetry, where the antagonist is secret, is cheaper to build than a dedicated monster kit and works in co-op lobbies. Its retention depends on playing with friends and voice chat. A free or ownership-optional funnel briefly revived the game.

## 8. Other asymmetric launches and their fate (2022-2026)

| Game | Launch | Format | Fate | Source |
|---|---|---|---|---|
| Video Horror Society (VHS) | 2021-2022 | 1v4 | Delisted and shut down **Sept 8, 2023**: "not found the commercial success needed to cover costs". Moved to P2P first. A community server mod exists. | https://delistedgames.com/?p=22076 |
| Propnight (Fntastic) | 2021 | 1v4 prop horror | Shut down **Jan 22, 2024** when the studio closed. | https://en.wikipedia.org/wiki/Propnight |
| Ghostbusters: Spirits Unleashed (IllFonic) | Oct 2022 | 4v1 (players can be the ghost) | Reviewed as "too small" (5 maps at launch). End-of-support status: **evidence insufficient**. | https://slantmagazine.com/games/ghostbusters-spirits-unleashed-review |
| Puppet Master: The Game | Mar 2023 (EA, F2P) | 1 human vs 3 puppets | Kickstarter cancelled Mar 2025; **delisted from Steam Feb 25, 2026**. | https://en.wikipedia.org/wiki/Puppet_Master:_The_Game |
| Level Zero: Extraction | 2024 EA, 1.0 Jan 2025 | PvPvE mercs vs aliens | Development stopped at 1.0: "performance… below expectations". Steam peak 2,601 (Sept 2024), 5-30 players by Jan 2025. | https://mezha.ua/en/2025/02/15/further-development-of-the-ukrainian-shooter-level-zero-extraction-has-been-suspended/ |
| Inverse (VR) | — | 4v1 VR | Servers shut **Mar 31, 2026**. | https://www.uploadvr.com/asymmetric-vr-horror-game-inverse-shutting-down-in-march/ |
| Deceit (original) | 2017 | Social deduction horror | Servers shut **Nov 6, 2025**. Reasons given: outdated engine, DDoS attacks, cheating, regulatory compliance. Moved into Deceit 2's "Legacy Mode". | https://en.wikipedia.org/wiki/Deceit_(video_game) |
| Damned 2 | Aug 7, 2025 (EA) | Asymmetric | Status not researched in depth; evidence insufficient. | https://en.wikipedia.org/wiki/Dead_by_Daylight (search listing) |
| BlackGate (Quest VR) | 2025 EA | 4v1 | Evidence insufficient. | https://www.meta.com/blog/blackgate-early-access-launch/ |
| **Carnival Hunt** | **Jul 23, 2026 (EA)** | **5v1, first-person** | Steam peak **1,771 (Jul 2026)**; Aug avg 491 (-57%); Sept 239 (-51%); 115 playing on Oct 6, 2026. | https://steamcharts.com/app/1181550 ; https://store.steampowered.com/app/1181550/Carnival_Hunt/ |
| **Halloween: The Game** (IllFonic + Gun) | **Sept 8, 2026** (advance access Sept 4) | 1v4 plus a 6-chapter solo Michael Myers campaign, offline bots, **NPC townsfolk**, ~20-min matches, 3 maps | Steam peak **26,907 (Sept 2026)**; 1,326 playing and 4,399 24-h peak on Oct 6, 2026; last-30-day average already down ~13%. Review 3/5: clunky grabs, objective pacing drags, civilians need much more effort than the killer, worries about long-term repetitiveness. | https://steamcharts.com/app/3219630 ; https://www.dreadcentral.com/reviews/587298/halloween-the-game-become-the-boogeyman-in-unusually-strong-asymmetrical-horror-game-review/ ; https://insider-gaming.com/halloween-the-game-officially-announced-for-2026/ |

- INFERENCE on Halloween (2026): this is the newest well-funded licensed entrant. It already looks like the pattern: strong launch week, then decline. Too early to call. It is worth watching because it adds what other entrants lacked: **solo content (a campaign), offline bots, and NPCs**. If it keeps players at 3 and 6 months, that suggests "PvE fallback" helps asymmetric games survive.

---

## 9. Cross-game lessons

### 9.1 Why do so many asymmetric horror games die within 1-2 years?
Each cause is tied to evidence above.

1. **Licence ceiling and licence expiry.** Behaviour itself calls single-licence rivals "exceedingly restrictive" (GDC 2026). F13 lost content to a lawsuit and then lost its servers; Evil Dead was delisted; even DBD lost Hellraiser and the Halloween map. One-monster IPs run out of killers, maps and cosmetics to sell.
2. **Launch spike, not a sustained population.** Game Pass, free promos and strong first-week sales (TCM 4M, Evil Dead 500k in 5 days, Killer Klowns, Halloween) bring curious players. Steam averages then drop ~75-95% within 1-3 months (Killer Klowns, Carnival Hunt, TCM).
3. **Role-queue mismatch.** Every match needs a fixed ratio of roles. Whichever role is weaker, less fun or more stressful in the current patch empties out, and queue times grow for the other role. Examples: DBD 2v8 killer queues of 5-30 minutes; TCM Family/Victim complaints; the Evil Dead Demon role "worst aspect". Larger lobbies (7-10 players) make this worse.
4. **A falling population breaks matchmaking.** That means longer queues, no SBMM (Evil Dead), mismatched skill, frustration, more quitting. Studios then move to P2P to cut server costs (TCM, VHS, F13), which brings host advantage, lag and cheating (DBD's original lag-switch problem).
5. **Balance is hard, and launches are imbalanced.** Killer Klowns felt underpowered; the Evil Dead Demon felt overpowered; TCM was argued both ways. The first weeks decide whether players stay.
6. **Paid entry with no F2P funnel** (TCM, Evil Dead, Killer Klowns, Halloween are all premium). The genre needs a constant flow of new survivors, and premium pricing restricts it. INFERENCE: Project Winter's "free twice a day" and Identity V's F2P support this.
7. **Small live-ops budgets against DBD's 10-year catalogue.** DBD ships 4-5 chapters a year, events, a 2v8 mode and UE5 upgrades. Small teams cannot keep up (Hellbent/VHS, Fntastic/Propnight, Level Zero). Parent-company finances also end games (Embracer/Saber).
8. **Cheating and infrastructure costs** (Deceit shutdown reasons; DBD still testing anti-cheat vendors in 2026; cheating complaints about Killer Klowns).
9. **"We were there first."** Players already invested in DBD skins and perks have high switching costs.

### 9.2 What is the minimum player population for healthy asymmetric matchmaking?
- **Evidence insufficient** for any published industry threshold. No developer I found has stated one.
- FACT anchors:
  - DBD at ~30-70k Steam concurrent players plus consoles with cross-play still has **5-9 minute killer queues in 2v8** and needs Bloodpoint incentives to balance roles.
  - Games in the ~150-1,700 Steam concurrent range (TCM 2025, Evil Dead 2023, F13 2019-23, VHS) reported queue complaints, moved to P2P, or ended support. TCM and Evil Dead also had console populations that Steam does not show.
- INFERENCE (back-of-envelope model, not sourced):
  - A 5-player match lasting ~12 minutes, with ~1 minute of lobby time, uses each player for ~13 minutes.
  - For a target queue of **≤90 seconds** at ~3 MMR bands × 2-3 regions × the 1:4 role ratio, each bucket needs about **one complete match forming every 90 s**.
  - That works out to roughly 5 players entering a bucket every 90 s, so about **45-60 concurrent players per bucket** (in match plus in queue).
  - 3 skill bands × 3 regions ≈ 9 buckets, so **~400-550 concurrent players** is the floor for 5-player 1v4 with loose SBMM.
  - Mobile has more device and latency variety and wants faster queues (≤30-45 s). Platform pools also split populations unless there is cross-play. A **practical floor of ~1,000-2,000 concurrent players per major region at the daily trough** is a safer planning number.
  - Off-peak hours (troughs often 30-50% of peak) and the role imbalance (survivor surplus or deficit) increase this.
  - Mitigations: cross-play, wide or loose SBMM at low population, bots to fill the survivor or killer slot, role incentives (DBD Bloodpoint bonuses), and **a co-op PvE mode as the primary mode, with asymmetric as an optional queue**.

### 9.3 Does asymmetric horror stay scary, or become competitive and sweaty?
- FACT (community and review sentiment): DBD players describe high-level play as a "toxic sweatfest" with bright maps, and say the horror fades as players learn both roles. Meta perks, add-ons and map offerings work like a MOBA. Sources: Steam community threads (e.g., https://steamcommunity.com/app/381210/discussions/0/2946999778481607057); https://pcgamer.com/dead-by-daylight-review
- FACT: Behaviour uses a ~60% kill target explicitly to keep the killer "a force to be reckoned with", which is a horror justification.
- FACT: Identity V turned into an esports title (Asian Games 2026, COA, IVL, IJL), which completes the competitive direction.
- INFERENCE: **Horror fades as mastery grows. Competition is what keeps players long term.** New players feel fear in the first 10-50 hours, which comes from not knowing what will happen. Veterans play for the contest. Asymmetric PvP in effect becomes a competitive game with a horror theme. Co-op PvE against an AI monster can keep fear longer, because the designer controls pacing and can vary the AI. A human monster becomes predictable as people learn the meta, and a human prey becomes efficient.

### 9.4 What players love / hate / ask for / return for / quit over (genre-wide)
| | Findings |
|---|---|
| **Love** | Being the monster: a power fantasy of hunting friends. Chase tension from the heartbeat and terror radius. Horror icons. Playing with friends (SWF). Variety in killer powers. Party modes (2v8, Identity V's casual modes). Fair cosmetic-only monetization (praised in the DBD Mobile review). |
| **Hate** | Tunneling, camping, slugging. Imbalance and patch whiplash. Cheaters and lag (especially P2P). Long queues for one role. Licensed content removed after purchase. Low gacha rates. Teammates disconnecting. Clunky touch controls (DBD Mobile). Long load times on mobile. |
| **Ask devs to fix** | Anti-tunnel and anti-camp systems, anti-cheat, dedicated servers ("number one request" for DBD in 2018), SBMM quality, DC penalties and bots, a permanent fun mode (2v8), more content and maps. |
| **Return for** | New chapters and killers, licensed crossovers, limited events and modes, seasonal passes, cosmetic drops, ranked seasons, friends coming back. |
| **Quit over** | Repetition (few maps or monsters), unfun or overpowered role balance, toxic behaviour, cheaters, queue times, support ending, licence-driven delisting, devices not handling it (mobile). |

### 9.5 What a new game can do better (INFERENCE, for our mobile-first co-op horror game)
1. **Make co-op PvE the main mode and asymmetric an optional mode, possibly later.** Co-op needs no role ratio or monster-player supply and keeps horror (AI-paced scares). This hedges against every population failure in section 9.1.
2. If we add asymmetric, **use a "hybrid monster slot"**: the monster is AI by default, and a human can take it over when the queue allows. Bots fill missing survivors. Matches then never wait for the scarce role. (Supported by DBD disconnect bots, Halloween's offline bots and NPCs, and Identity V's alternate modes.)
3. **Use an original IP with many monsters** to avoid the licence ceiling and licence expiry. Crossovers can come later as cosmetics, as Identity V does.
4. **F2P with cosmetic monetization** for mobile, plus clear and fair gacha disclosures (the rule in China and Japan). Avoid selling gameplay power, because the asymmetric balance cannot take it.
5. **Design for touch first.** Avoid tiny skill-check tap targets, keep load times short, and use a third-person camera for every role (as Identity V does). Give visual equivalents of audio cues (heartbeat as a screen pulse) for players without headphones.
6. **Structural anti-frustration from day one:** anti-tunnel and anti-camp rules, rescue rules, and a DC bot.
7. **Dedicated or authoritative servers and anti-cheat from launch**; never let the monster host P2P.
8. **Party and alternate modes** (prop-hunt, traitor or social deduction like Project Winter, 2v8-style chaos) so the cosmetic catalogue has many places to be used.
9. **Plan the content pipeline before launch** (new monster and map cadence). Each competitor's decline started when content slowed.
10. **Cross-play across iOS, Android and (optionally) PC** to pool matchmaking, rather than DBD Mobile's separate population.

### 9.6 Bottom line on "Is an asymmetric mode worthwhile?" (INFERENCE)
- **Not as the launch pillar** of a small-to-mid studio's mobile co-op game. The genre's survivors had either a first-mover lead with 10 years of content (DBD) or NetEase-scale operations in Asian markets (Identity V). DBD Mobile, with the strongest brand in the genre, did not survive on mobile.
- **Worth prototyping as a later, optional mode** built on the co-op systems (same maps, AI monster, downed and revive). It could start as a "possess the monster" limited event, judged on queue health and retention before it is made permanent.

---

## 10. Full source list

### Identity V
- https://en.wikipedia.org/wiki/Identity_V
- https://blog.udonis.co/mobile-marketing/mobile-games/identity-v (AppMagic data, 2026-06-25)
- https://www.pocketgamer.biz/neteases-identity-v-racks-up-100-million-downloads
- https://wnhub.io/news/other/item-47794
- https://gameworldobserver.com/2019/09/17/netease
- https://investgame.net/news/pdf/netease-fy2025-q2-earnings-release/
- https://longportapp.cn/topics/29717707
- https://www.benzinga.com/news/26/08/61327984/full-transcript-netease-q2-2026-earnings-call
- https://www.pocketgamer.com/identity-v/identity-v-review-coraline-inspired-creeps/
- https://www.bluestacks.com/blog/game-guides/identity-v/iv-beginners-guide-en.html
- https://identityv.fandom.com/wiki/Blackjack
- https://bittopup.com/article/Identity-V-Ranking-Guide-2025-How-to-Climb-from-Worker-Bee-to-Champion-Fast
- https://bittopup.com/ar/article/New-Identity-V-2025-Bans-CrossServer-Smurfing-Toxic-Chat-Rules
- https://topuplist.com/blogs/detail/identity-v-herztier-fianna-s-tier-skin
- https://topuplist.com/blogs/detail/identity-v-season-43-essence-3-guide

### Dead by Daylight / DBD Mobile
- https://en.wikipedia.org/wiki/Dead_by_Daylight
- https://steamcharts.com/app/381210
- https://store.epicgames.com/news/from-a-2027-movie-to-scooby-doo-dead-by-daylight-looks-to-shake-up-the-next-decade-of-its-universe-of-horror
- https://gamedev.net/news/2258-we-will-support-dead-by-daylight-as-long-as-we-can-how-behaviour-evolved-the/
- https://www.gonintendo.com/contents/29203-dead-by-daylight-hits-60-million-players-worldwide
- https://fandomwire.com/dead-by-daylight-2026-roadmap-explained-new-chapters-killers-survivors-and-more/
- https://gdcvault.com/play/1025096/-Dead-by-Daylight-Object
- https://www.thegamer.com/dead-by-daylight-dev-why-competition-fails/
- https://deadbydaylight.wiki.gg/wiki/Terror_Radius
- https://deadbydaylight.wiki.gg/wiki/Iridescent_Shard
- https://deadbydaylight.wiki.gg/wiki/Rift
- https://forums.bhvr.com/dead-by-daylight/discussion/comment/3650175/
- https://redlib.ssps.io/r/deadbydaylight/comments/1arg1o4/developer_update_stats
- https://forums.bhvr.com/dead-by-daylight/discussion/comment/3989970
- https://mp1st.com/news/dead-by-daylight-reveals-2025-quality-of-life-roadmap
- https://mein-mmo.de/en/dead-by-daylight-is-finally-getting-its-own-servers-after-years,297363
- https://www.worthplaying.com/article/2018/12/6/news/112073-dead-by-daylight-all-chapter-10-arrives-next-week-dedicated-server-in-2019/
- https://www.gamerevolution.com/news/689820-dead-by-daylight-sbmm-skill-based-matchmaking-fans
- https://www.thesixthaxis.com/2020/08/04/dead-by-daylight-matchmaking-and-rank-update-now-live/
- https://dotesports.com/dead-by-daylight/news/how-long-is-the-killer-queue-wait-time-in-dbd-2v8-mode
- https://www.pcgamesn.com/dead-by-daylight/2v8-mode-extended
- https://gameluster.com/dead-by-daylight-player-count-explodes-with-2v8-game-mode/
- https://www.ginx.tv/en/2v8-mode-will-return-permanent
- https://www.ginx.tv/en/survivor-disconnect-bots
- https://www.pcgamesn.com/dead-by-daylight/dbd-dc-penalties
- http://www.gamingonlinux.com/2026/08/dead-by-daylight-will-be-testing-out-denuvo-anti-cheat-and-other-systems-soon
- https://dev.eip.gg/dbd/news/devs-share-update-on-cheating
- https://steamcommunity.com/app/381210/discussions/0/2946999778481607057
- https://pcgamer.com/dead-by-daylight-review
- https://www.siliconera.com/dead-by-daylight-mobile-dies-in-march-2024-as-shutdown-announced/
- https://sportskeeda.com/mobile-games/netease-shut-dead-daylight-mobile-operations-2025
- https://stevivor.com/news/dead-by-daylight-mobile-shutting-down-in-march-2025/
- https://www.pockettactics.com/dead-by-daylight-mobile/review
- https://www.neteasegames.com/jp/news/game/20200228/31362_866288.html
- https://www.famitsu.com/news/202204/28259998.html
- https://gamebiz.jp/news/344952
- https://piunikaweb.com/2023/03/16/dead-by-daylight-mobile-account-migration-issues-trouble-players/
- https://sportskeeda.com/esports/news-dead-daylight-mobile-banned-government-india-confirms-official-twitter-account

### Texas Chain Saw Massacre
- https://steamcharts.com/app/1433140
- https://exputer.com/news/games/the-texas-chain-saw-massacre-4-million-players/
- https://www.purexbox.com/news/2023/09/xbox-game-pass-helps-the-texas-chain-saw-massacre-to-huge-first-month-milestone
- https://www.ick.com/?p=160494
- https://www.pcgamesinsider.biz/news/75168/gun-interactive-ends-support-for-texas-chain-saw-massacre/
- https://www.psu.com/news/the-texas-chain-saw-massacre-developer-confirms-no-new-content-or-support-is-planned/
- https://wnhub.io/news/qa-and-support/item-47775
- https://www.purexbox.com/news/2025/05/the-texas-chain-saw-massacre-becomes-fully-realized-as-dev-ends-support-on-xbox-title
- https://steamcommunity.com/app/1433140/discussions/0/7007113145231517869
- https://thesixthaxis.com/2023/09/25/the-texas-chain-saw-massacre-review

### Evil Dead: The Game
- https://www.pcgamesn.com/evil-dead-the-game/500k-sales
- https://www.gameinformer.com/2023/09/19/evil-dead-the-game-will-not-receive-any-more-content-switch-version-canceled
- https://Gamespot.Com/articles/evil-dead-the-game-canceled-for-switch-no-future-content-planned-for-all-platforms/1100-6517845/
- https://www.nme.com/news/gaming-news/evil-dead-the-game-shut-down-servers-multiplayer-3860034
- https://steamcharts.com/app/1493750
- https://press-start.com.au/reviews/xbox-series-x-reviews/2022/05/20/evil-dead-the-game-review-a-surprisingly-robust-multiplayer-experience/
- https://steamcommunity.com/app/1493750/discussions/0/3834297567122036256
- https://www.psu.com/news/evil-dead-the-game-update-1-11-patch-notes-confirm-parties-are-now-maintained-between-games-stability-fixes/

### Friday the 13th: The Game
- https://steamcharts.com/app/438740
- https://www.gameinformer.com/2018/06/11/friday-the-13th-game-permanently-halts-all-future-content-due-to-lawsuit
- https://gamespot.com/articles/friday-the-13th-the-game-will-lose-dedicated-servers/1100-6484039/
- https://www.fangoria.com/friday-the-13th-the-game-retrospective/
- https://soapcentral.com/lifestyle/news-so-sad-see-go-fans-saddened-friday-13th-the-game-ends-online-service

### Killer Klowns From Outer Space
- https://steamcharts.com/app/1556100
- https://www.pcgamesn.com/killer-klowns/steam-performance
- https://www.gamenguide.com/articles/105729/20240618/killer-klowns-struggle-attract-new-players-steam-initial-release.htm
- https://bloody-disgusting.com/video-games/3871224/anniversary-update-for-killer-klowns-from-outer-space-the-game-now-live-trailer/

### Project Winter
- https://www.gamingnexus.com/News/49440/Social-deception-survival-game-Project-Winter-reaches-major-milestone2c-receives-new-content-and-price
- https://gametyrant.com/news/project-winter-shadow-drops-big-content-update
- https://automaton-media.com/articles/newsjp/20240111-278587/
- https://www.pocketgamer.com/project-winter/pre-register/
- https://steambase.io/apps/774861
- https://cogconnected.com/2025/09/project-winter-2-0-cabin-fever-arrives-on-epic-games-store-with-free-promo-this-month/

### Other 2021-2026 asymmetric titles
- https://delistedgames.com/?p=22076 (VHS)
- https://en.wikipedia.org/wiki/Propnight
- https://slantmagazine.com/games/ghostbusters-spirits-unleashed-review
- https://en.wikipedia.org/wiki/Puppet_Master:_The_Game
- https://mezha.ua/en/2025/02/15/further-development-of-the-ukrainian-shooter-level-zero-extraction-has-been-suspended/
- https://www.uploadvr.com/asymmetric-vr-horror-game-inverse-shutting-down-in-march/
- https://en.wikipedia.org/wiki/Deceit_(video_game)
- https://www.meta.com/blog/blackgate-early-access-launch/
- https://steamcharts.com/app/1181550 ; https://store.steampowered.com/app/1181550/Carnival_Hunt/
- https://steamcharts.com/app/3219630 ; https://store.steampowered.com/app/3219630/Halloween_The_Game/
- https://www.dreadcentral.com/reviews/587298/halloween-the-game-become-the-boogeyman-in-unusually-strong-asymmetrical-horror-game-review/
- https://insider-gaming.com/halloween-the-game-officially-announced-for-2026/
- https://www.purexbox.com/news/2026/09/halloween-the-game-launches-in-advance-access-today-and-heres-what-the-reviews-are-saying
- https://gamerant.com/dead-asymmetrical-multiplayer-horror-games-deserved-better/

## 11. Gaps and next steps
- GDC Vault video of the 2018 Dave Richard talk was not watched (needs a login). Watch it for design lessons.
- No App Store or Google Play review scrape for Identity V. Do one to measure mobile-specific complaints.
- Identity V match length, Western DAU, and its PC/mobile cross-play matchmaking details were not verified.
- DBD official average match length and queue-time telemetry: not found.
- Ghostbusters: Spirits Unleashed, Damned 2 and Project Winter Mobile current status: not verified.
- Re-check Halloween: The Game at 90 days (early Dec 2026). It is the best current test of whether "solo campaign + bots + NPCs" changes the asymmetric retention curve.
