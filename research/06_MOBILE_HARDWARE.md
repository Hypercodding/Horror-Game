# 06 — Mobile Hardware Segmentation

**Stage:** 6 · **Date:** 2026-10-06 · **Gate:** 🔴 for the minimum spec / target tier (D-09); the rest is 🟢
**Full evidence:** `raw/stage6_7_hardware_performance.md` (Part A)

## 1. Facts that set the baseline

| Topic | Finding | Label |
|---|---|---|
| Vulkan on Android | No Vulkan 7.4% · Vulkan 1.0.3 3.9% · **Vulkan 1.1 62.1%** · Vulkan 1.3 26.0% (handhelds, Nov 2025) | FACT (Android dashboard) |
| OpenGL ES 3.2 | 98.2% of handhelds | FACT |
| Android versions | Android 15 19.3%, 14 17.2%, 13 13.9%, 12 11.4%, 16 7.5% | FACT (secondary) |
| Google Play target API | Apps must target Android 16 (API 36) from Aug 31 2026. 16 KB page-size support for native code is due Feb 1 2027 (re-check the date) | FACT |
| Low-RAM rules | Phones with 2–3 GB must ship Android Go. Press reports say 4 GB phones also move to Go from Android 16 | FACT (secondary) |
| Android 17 | A new **per-process memory limiter** can kill the app even when free RAM remains | FACT |
| iOS versions | iOS 26 is on 66% of iPhones (Feb 2026). **iOS 27 supports A13 and newer** (iPhone 11+) | FACT |
| iOS memory per app | No official limit for 3–4 GB devices. One developer measured about 6 GB available on 8 GB and 12 GB Pro Max models | Evidence insufficient / FACT (developer report) |
| Chip shipments, Q1 2026 | MediaTek 32%, Qualcomm 23%, Apple 19%, UNISOC 14% | FACT (secondary, Counterpoint) |
| Graphics-chip family share | **No current public data.** Mali is very likely the most common on low-end phones | Evidence insufficient / INFERENCE |
| Thermal throttling | Flagships keep **46–80%** of peak graphics performance under sustained stress; one reference device fell to 58% after 4 runs | FACT (press) |
| Store size limits | Google Play base module ≤ 500 MB, asset packs ≤ 1.5 GB each. iOS uses Background Assets for large content | FACT |
| iPhone share by market | **US 54%, Japan 61%**, Brazil 21%, India 6%, Indonesia 21% | FACT (StatCounter, web traffic) |

## 2. What this means for the game (INFERENCE)
- **A 15-minute match is long enough for a phone to heat up and throttle.** All performance budgets must hold during **minutes 10–15**, not just at the start.
- **iOS is not optional** if the US or Japan matters.
- **Low-end Android is the deciding factor** if India, Brazil or SE Asia matter.
- Render the 3D scene at a reduced resolution and draw the UI at full resolution. The game's dark, grainy look hides the upscaling, which is a real advantage.

## 3. Proposed device tiers (INFERENCE, starting hypothesis)

| Tier | Android reference phones | iOS reference phones | Target |
|---|---|---|---|
| **LOW (floor)** | Galaxy A16 5G (Mali-G57 MC2, 4–8 GB). *Optional stress test:* Galaxy A06 (Mali-G52, 720p) for India and SE Asia | iPhone SE 3 (A15, 3 GB) or iPhone 11 (A13, 4 GB) | 30 fps at about 540p internal resolution |
| **MID (main target)** | Galaxy A36 (Adreno 710), Galaxy A56 (Xclipse 540) | iPhone 13 (A15, 4 GB) / iPhone 14–15 (6 GB) | 30 fps (60 optional) at about 720p |
| **HIGH** | Pixel 9a (Mali-G715), a Snapdragon 8 Elite-class flagship | iPhone 16 / 17 | 60 fps (90/120 if it holds steady) |

## 4. Proposed minimum spec (🔴 D-09, your decision)

| Option | Spec | Reach | Cost to us |
|---|---|---|---|
| **A: wide** | Android 11+, 64-bit, Vulkan 1.1 (GLES 3.2 fallback), **4 GB**; iPhone 11 / A13 | Widest, including India, Brazil and SE Asia | Highest optimisation and testing burden |
| **B: balanced (recommended)** | Android 11+, Vulkan 1.1, **6 GB recommended, 4 GB best-effort**; iPhone 11+ | Good | Moderate |
| **C: premium-first** | 6 GB+, Snapdragon 6 Gen 3 / A15 class and up | US and Japan focused | Lowest burden, smallest reach |

**Recommendation: B.** Decide the launch markets first. This choice follows from them (see D-10 in `24_DECISIONS_PENDING.md`).

## 5. Test devices to buy (when production is approved)

| Phone | Role | Approx. used price (unverified) |
|---|---|---|
| Galaxy A16 5G | Low Android (Mali) | ~US$150 |
| Galaxy A36 | Mid Android (Adreno) | ~US$300 |
| iPhone SE 3 or 11 | Low iOS | ~US$150–200 |
| iPhone 13 | Mid iOS | ~US$300 |

**Prices are INFERENCE.** Check at purchase.

**Total starting set: about US$900–1,000.** Rent the high-tier and extra devices from Firebase Test Lab or AWS Device Farm instead of buying them.
