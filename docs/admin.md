# Admin: accounts, devices, tools (research/27 Days 3–4)

Owner-only items. Claude can't create accounts, sign in, or pay. Fill in the placeholders yourself, never with
passwords or keys (see Secrets). Run `scripts/doctor.sh` to see which tools are still missing.

## Accounts
| Account | Status | Owner email | Renewal | Cost | Needed for | Notes |
|---|---|---|---|---|---|---|
| Unity ID (Personal) | ☐ | `<your email>` | — | free under the revenue cap | Phase 3, Day 21 (opening the Unity project) | Sign in inside Unity Hub |
| Apple ID + Xcode | ☐ | `<your email>` | — | free | Day 22 iOS builds to your own phone | A free Apple ID can install to your own device for 7 days |
| Apple Developer Program | ☐ | `<your email>` | yearly | $99 / year | TestFlight, store release (later) | Not needed for the first phone builds |
| Google Play Console | ☐ | `<your email>` | one-off | $25 | Android store testing (later) | Not needed for sideloaded test builds |
| GitHub | ☐ | `<your email>` | — | free | backups, CI later | Repo is local only today |
| Photon (Fusion + Voice) | ☐ | `<your email>` | — | free 20-CCU dev tier | Phase 4 multiplayer | App IDs go in secrets, not git |
| Firebase (Crashlytics) | ☐ | `<your email>` | — | free tier | crash reports (later) | |
| Domain registrar | ☐ | `<your email>` | yearly | ~$10–60 / year | store pages, email (later) | e.g. hollowlaws.com / .game |

## Devices
| Device | Status | Why |
|---|---|---|
| Android LOW-tier test phone (Galaxy A16 5G or similar) | ☐ | LOW-tier performance budget (research/07) |
| iPhone SE 3 or iPhone 11 (used is fine) | ☐ | iOS MID-tier test |
| A USB cable for each | ☐ | adb / Xcode installs |

## Tools to install (needs your sign-ins)
| Tool | Status today (`scripts/doctor.sh`, 2026-10-12) | How |
|---|---|---|
| Unity Hub + Unity 6.3 LTS (6000.3.x) with Android and iOS modules | missing | unity.com/download → sign in → Installs → Add 6000.3 LTS + modules |
| Xcode (full app) | missing (only command line tools) | App Store → open once → `sudo xcode-select -s /Applications/Xcode.app` |
| Blender 5.2 LTS | missing | blender.org/download/lts |
| .NET 8, Python 3.11+, git-lfs, node, adb | present | — |

## Secrets
- **No keys, passwords, tokens or app IDs in git, ever.** That covers this file, YAML, scripts and Unity assets.
- Locally, secrets live in your keychain or in an untracked `.env.local` (git-ignored).
- Later, CI secrets go in GitHub Actions secrets: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, `PHOTON_APP_ID_FUSION`,
  `PHOTON_APP_ID_VOICE`, `FIREBASE_*` config, `APPLE_*` signing (cert, profile, team id), `ANDROID_KEYSTORE_*`.
