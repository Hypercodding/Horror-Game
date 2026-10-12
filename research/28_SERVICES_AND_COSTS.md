# 28 — Services & Subscriptions

Prices were checked during research in October 2026 and change often. **Re-check each one before paying.**
- ✓ means the price came from the vendor's own page.
- ~ means an estimate, a third-party figure, or not verified.

## Cost summary

- **One-off to start (weeks 1–2):** ≈ $445–575. Apple $99 + Google $25 + 2 test phones ≈ $300–350 + domain(s) ≈ $20–100. Excludes a Mac and your Claude plan.
- **Monthly, weeks 1–8:** ≈ $0–10 + Claude plan. Everything else is free in development. Possibly a small Git LFS pack.
- **Monthly, weeks 9–12 (art):** ≈ $50–75 + Claude plan. Meshy + Tripo during the test month (~$40), Rokoko (~$12), optional concept tool. Plus one-off Auto-Rig Pro $50 and asset packs $20–80.
- **Monthly after launch (10k daily players):** ≈ $320–420. Photon Fusion + Photon Voice at 500 CCU plus voice traffic. Backend mostly free. Estimate.

## Development tools

| Service | What it's for | Needed from | Need | Cost | Free tier | ✓/~ | Notes |
|---|---|---|---|---|---|---|---|
| Claude Code (Claude subscription) | Writes the code, tests, scripts, data and reports | Week 1 | Required | Paid Claude plan (Pro or Max) | — | ~ | Check current plan prices on claude.com/pricing. Heavy daily use may need a Max plan. |
| Unity 6.3 LTS (Personal) | The game engine | Week 1 | Required | Free | Free under $200k revenue + funding per year | ✓ | Unity Pro is $2,310 per seat per year if you go above $200k. |
| Unity AI tools (official MCP, CLI, agent plugin) | Lets Claude control the Unity editor | Week 1 | Required | Free (beta) | Product page says CLI, MCP and plugin are free | ✓ | A May 2026 Unity blog said an AI beta subscription was needed; sources conflict. In-editor assistant is $10/month on Personal (optional). |
| CoplayDev unity-mcp | Backup Unity bridge for Claude | Week 1 | Recommended | Free (MIT) | — | ✓ | Open source. |
| Blender 5.2 LTS | All 3D modelling, cleanup, rigging, animation, export | Week 1 | Required | Free | — | ✓ | Supported until July 2028. |
| mcp-for-blender | Lets Claude control Blender | Week 1 | Required | Free | — | ✓ | Run with safe mode on and telemetry off. |
| Xcode, Android SDK, .NET 8, Python | Building for iPhone and Android; the rules engine and tools | Week 1 | Required | Free | — | ✓ | Xcode needs a Mac. |
| GitHub + Git LFS | Code history, backups, large art files | Week 1 | Required | Free to start; LFS storage packs if you outgrow the free quota | Free private repos; small free LFS quota | ~ | Art files grow quickly. Check GitHub's current LFS quota and pack price before Phase 4. |

## Accounts & store

| Service | What it's for | Needed from | Need | Cost | Free tier | ✓/~ | Notes |
|---|---|---|---|---|---|---|---|
| Apple Developer Program | Install on iPhones, TestFlight, App Store | Week 1 | Required | $99 / year | — | ~ | Long-standing price; confirm at developer.apple.com. |
| Google Play Console | Android testing tracks and Play Store | Week 1 | Required | $25 one-time | — | ~ | Long-standing price; confirm at play.google.com/console. |
| Domain (hollowlaws.com / .game) | Website, invite links, privacy policy | Week 1 | Required | About $10–50 / year per domain | — | ~ | .game domains usually cost more than .com. Check at your registrar. |
| Static web hosting (GitHub Pages / Cloudflare Pages) | Invite-link files, privacy policy, press page | Week 7 | Required | Free | Free tiers are enough | ~ | Needed for iOS Universal Links and Android App Links. |
| Store fees | Apple and Google take a cut of sales | At launch | Required | 15% of revenue (under $1M/year) | — | ✓ | Apple Small Business Program and Google's first-$1M rate. Google's new regional model applies in the US, UK and EEA from June 2026. |

## Hardware

| Service | What it's for | Needed from | Need | Cost | Free tier | ✓/~ | Notes |
|---|---|---|---|---|---|---|---|
| Mac (Apple Silicon, 16 GB+ RAM) | Running everything; required for iPhone builds | Week 1 | Required | Only if you don't already own one | — | ~ | A Windows PC can't build for iPhone. |
| Samsung Galaxy A16 5G | Low-tier Android test phone | Week 1 | Required | About $150 (used) | — | ~ | The phone the game must run well on. |
| iPhone SE (3rd gen) or iPhone 11 | Low-tier iPhone test phone | Week 1 | Required | About $150–200 (used) | — | ~ | iPhone 11 is the oldest iPhone supported by iOS 27. |
| Galaxy A36 + iPhone 13 | Mid-tier test phones | Week 13+ | Later | About $300 each (used) | — | ~ | Rent mid/high phones on a device farm until then. |

## Multiplayer & backend

| Service | What it's for | Needed from | Need | Cost | Free tier | ✓/~ | Notes |
|---|---|---|---|---|---|---|---|
| Photon Fusion 2.1 | Online rooms that survive the host leaving | Week 7 | Required | Free in development | Dev: 20 CCU free. Launch: 100 CCU free (one app) | ✓ | Then $95 per 12 months for 100 CCU, $125/month for 500 CCU, $250/month for 1,000 CCU. |
| Photon Voice 2 | Proximity voice chat | Week 7 | Required | Free in development | Dev: 20 CCU free | ✓ | Then $95 per 12 months for 100 CCU, $95/month for 500, $185/month for 1,000. |
| Unity Gaming Services | Sign-in, cloud save, remote settings, analytics, reward logic | Week 8 | Required | Free at our scale | Auth free; Cloud Save 5 GiB; Cloud Code 1M calls; Analytics to 50k MAU; Remote Config free | ✓ | Paid usage beyond those free tiers is cheap per unit. |
| Firebase Crashlytics | Crash reports from players' phones | Week 8 | Required | Free | Free | ✓ | Works for Android and iOS. |
| Vivox (alternative voice) | Backup voice option | — | Optional | Free to 5,000 peak users | 5,000 PCU free | ✓ | Only if Photon Voice is replaced. |
| Edgegap (dedicated servers) | Future option for public lobbies or PC | After launch | Later | $0.00115 per vCPU-minute | Free trial | ✓ | Not needed for the recommended setup. |

## Testing & build automation

| Service | What it's for | Needed from | Need | Cost | Free tier | ✓/~ | Notes |
|---|---|---|---|---|---|---|---|
| GitHub Actions + game-ci | Automatic builds and tests on every change | Week 8 | Required | Free minutes included; more if builds are heavy | Monthly free minutes for private repos | ~ | Unity builds use many minutes; macOS runners cost more. Check GitHub's current allowance. |
| fastlane | Automated store uploads and signing | Week 8 | Recommended | Free | — | ✓ | Open source. |
| Firebase Test Lab | Run the game on rented Android phones | Week 6 | Recommended | Pay as you go | Small daily free quota | ~ | Check current quota and per-hour price before nightly runs. |
| AWS Device Farm | Run the game on rented iPhones | Week 6 | Optional | Pay per device-minute | Free trial minutes | ~ | Check current pricing; only in the us-west-2 region. |
| Unity Profiler, Android GPU Inspector, Xcode Instruments, Perfetto | Finding what slows the game down | Week 6 | Required | Free | — | ✓ |  |

## Art & animation

| Service | What it's for | Needed from | Need | Cost | Free tier | ✓/~ | Notes |
|---|---|---|---|---|---|---|---|
| Meshy Pro | AI starting shapes for props and monster bases | Week 10 | Recommended | About $20 / month ($16 billed yearly) | Free tier exists but Meshy owns the output; never ship it | ✓ | Paid plan: you own output. Trains on your data unless Enterprise. Studio tier reported at $60–70. |
| Tripo Pro | AI starting shapes; rigging for monster shapes | Week 10 | Recommended | About $19.90 / month | Free tier output is public, CC BY | ~ | Price from a third-party tracker; Tripo's own page blocked access. Top tier tripled in Aug 2026. |
| Auto-Rig Pro | Skeletons for characters and monsters | Week 11 | Required | $50 one-time (12 months of updates) | — | ✓ | Blender add-on with a Unity export preset. |
| Quad Remesher | Turns messy AI geometry into clean geometry | Week 10 | Recommended | Price not verified | 1-month trial | ~ | Check exoside.com before buying. |
| Rokoko Vision | Record monster movements with your phone camera | Week 11 | Recommended | About $10–12 / month (Basic) | Starter: 30 seconds per month | ✓ | Free Blender plugin. |
| Cascadeur Indie | Physics-assisted hand animation | Week 11 | Optional | About $26.60 / month (billed yearly) | Free tier is non-commercial | ✓ | Alternative to Rokoko. Commercial use under $100k revenue. |
| Mixamo / AccuRIG | Placeholder human animations and rigs | Week 5 | Optional | Free | Free | ~ | Verify Mixamo's current licence terms. |
| Poly Haven | Free textures (stone, rust, plaster) | Week 9 | Required | Free (CC0) | — | ✓ | No attribution needed. |
| Unity Asset Store packs | Generic props (beds, chairs, medical equipment) | Week 9 | Recommended | About $20–80 per pack (one-time) | — | ~ | Licence bans using them to train AI. |
| Concept image tool (e.g. Adobe Firefly) | Mood boards and silhouettes only | Week 9 | Optional | About $10–20 / month | Some free credits | ~ | Check output ownership terms before use. |
| Adobe Substance 3D | Advanced texture painting | Later | Optional | About €57.95 / month | Trial | ✓ | Not needed at first; Blender can paint and bake. |

## Audio

| Service | What it's for | Needed from | Need | Cost | Free tier | ✓/~ | Notes |
|---|---|---|---|---|---|---|---|
| Steam Audio | 3D headphone sound | Slice | Recommended | Free (open source) | — | ✓ | Google Resonance Audio is archived; don't use it. |
| FMOD | Adaptive music tools (only if needed) | Slice | Optional | Free under $200k company revenue | Indie: free, or $2,000 per title | ✓ | Engine audio may be enough. |
| Sonniss GDC bundles, Freesound CC0 | Sound effects | Slice | Recommended | Free | — | ✓ | Never use CC BY-NC or Sampling+ sounds. |
| Composer / sound designer | Original music and monster sounds | Slice | Optional | Freelance quote | — | ~ | AI music is legally unstable; prefer human-made. |

## Legal & brand

| Service | What it's for | Needed from | Need | Cost | Free tier | ✓/~ | Notes |
|---|---|---|---|---|---|---|---|
| Trademark clearance (lawyer) | Make sure 'Hollow Laws' is safe to use | Before marketing | Required | Quote needed | — | ~ | US quick search found no conflict; EU/UK not checked. |
| Privacy policy + terms review | Voice chat, children's privacy, store rules | Before soft launch | Required | Quote needed | — | ~ | Required by Apple and Google; voice data is sensitive. |
