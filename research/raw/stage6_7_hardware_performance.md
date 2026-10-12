# Stage 6 & 7 — Hardware Segmentation and Performance Strategy

**Project:** Hollow Laws (mobile-first 4–5 player online co-op supernatural horror, first person; fog, flashlight cones, a few dynamic shadowed lights, dark interiors; ~15-minute matches; proximity voice)
**Research date:** 2026-10-06
**Scope:** Research only. Engine-agnostic, with Unity, Unreal, Godot, Arm, Apple, Google and Qualcomm guidance cited where it is concrete.

**How claims are labelled**
- **FACT** — a source says it (URL given). Secondary sources such as press, Wikipedia or StatCounter are marked *(secondary)*.
- **INFERENCE** — my reasoning from facts. Treat it as a hypothesis.
- **Evidence insufficient** — I could not find a reliable public number.

> **Method note (limits of this pass):** I hit the session's web-search quota partway through, so some primary sources were fetched by direct URL and others could not be read: the Qualcomm Snapdragon guide, the Arm Mali guide HTML, and some Unreal and Apple pages render only with JavaScript. Where that happened I say so. I made up no numbers. Every per-tier budget below is explicitly a **STARTING HYPOTHESIS** to check against profiling on real devices.

---

## Executive summary

1. **Graphics API baseline:** About 7–9% of active Android devices have no Vulkan, and 62% are on Vulkan 1.1 (FACT, Android dashboard, Nov 2025). OpenGL ES 3.2 covers 98.2% of handhelds. So **Vulkan should be the primary API, with a GLES 3.x fallback**, or the minimum spec should require Vulkan 1.1 and accept losing about 7–11% of devices. On iOS, Metal is universal.
2. **OS baseline:** Android 12+ covers most devices. Android 11 (API 30) is the first version with the ADPF thermal headroom API. **iOS 26** is on 66% of all active iPhones (Feb 2026), and **iOS 27 still supports every A13+ iPhone** (iPhone 11 and later) *(secondary)*.
3. **RAM is the main limit for low-tier Android.** Google's GMS rules push 2–3 GB phones (and, per reporting, 4 GB phones from Android 16 on) to Android Go. **A minimum spec of 4 GB RAM** is defensible only if the game's resident footprint stays very small; **6 GB is the safer floor** (INFERENCE).
4. **Thermals:** Flagship SoCs lose a large share of peak GPU performance under sustained load. One SD 8 Elite Gen 5 reference device fell to about 58% of peak after 4 Wild Life loops, and retail phones showed 46–80% stability (FACT, press). **Budget against sustained performance, not peak.** Unity recommends leaving about **35% idle frame time** on mobile (FACT).
5. **Target frame rate:** **30 fps** locked on LOW, **30 or 60 fps** on MID, **60 fps** on HIGH, with an optional 90/120 fps mode only where the device stays thermally stable. Use frame pacing (Swappy, CADisplayLink) on every tier.
6. **Never let these become expensive:** full-screen transparent overdraw (fog sheets, particles), more than a small fixed number of shadow-casting realtime lights, an unbounded number of shader variants, per-frame managed allocations, separate MSAA resolve passes, and render-target load/store round trips on tile-based GPUs.
7. **Fog:** Real volumetric fog is not in Godot's Mobile renderer (FACT) and is generally unaffordable on mobile (INFERENCE). Use **height or distance fog computed in the shader, plus a few mesh-based light shafts and cone meshes for the flashlight**.
8. **Automation:** Build scripted benchmark scenes. Run them as Firebase Test Lab **Game Loop** tests on Android (FACT: up to 1,024 scenarios; the game writes its own JSON metrics) and through AWS Device Farm or XCTest on iOS. Use Unity's Performance Testing package or Unreal's CSV profiler and Gauntlet for capture. Gate CI on p50/p95/p99 frame time, peak memory and thermal drift.

---

# PART A — HARDWARE SEGMENTATION (Stage 6)

## A1. Android OS version share

| Version | Share | Label |
|---|---|---|
| Android 15 | 19.3% | FACT (secondary: Google data from Dec 1, 2025, as reported) |
| Android 14 | 17.2% | FACT (secondary) |
| Android 13 | 13.9% | FACT (secondary) |
| Android 12 | 11.4% | FACT (secondary) |
| Android 16 | 7.5% | FACT (secondary) |

Sources: https://www.androidheadlines.com/2026/01/android-version-distribution-numbers-2025-2026-market-share.html ; https://heise.de/-11162154

- Google Play **target API** rule: from **Aug 31, 2026**, new apps and updates must target **Android 16 (API 36)**. Extensions to Nov 1, 2026 are available (FACT, https://developer.android.com/google/play/requirements/target-sdk). This is about the target SDK, not the minimum SDK.
- **16 KB memory page size:** apps with native code that target Android 15+ must support 16 KB pages. The page as fetched on 2026-10-06 gives the Play deadline as **Feb 1, 2027** (FACT, https://developer.android.com/guide/practices/page-sizes). *Earlier communications gave an earlier date. Check this when choosing an engine version.* Unity, Unreal and Godot all ship native code, so the engine version you pick must support 16 KB pages.
- **INFERENCE:** Set minSdk to **API 30 (Android 11)** or higher. That gives the ADPF thermal headroom API (API 30 for Java, API 31 for the NDK) and `setFrameRate` (Android 11+). It costs only the long tail (Android 10 and below). Exact reach for a given minSdk should come from Play Console "Reach and devices", which is more granular than the public dashboard (FACT: the dashboard itself recommends this).

## A2. Graphics API support (Android)

FACT (https://developer.android.com/about/dashboards; 28-day window ending Nov 24, 2025):

| Vulkan | Handheld | All devices |
|---|---|---|
| None | 7.37% | 8.85% |
| 1.0.3 | 3.86% | 3.82% |
| 1.1 | 62.09% | 60.52% |
| 1.3 | 26.01% | 26.22% |
| 1.4 | 0.67% | 0.59% |

| OpenGL ES | Handheld |
|---|---|
| 3.2 | 98.24% |
| 3.0 / 3.1 | 1.25% |
| 2.0 | 0.49% |

Android Vulkan Profiles (share of Vulkan-capable devices, Oct 2025): AVP 2021 95.5%, AVP 2022 86.5%, AVP 2025 80.1% (FACT, same page).

**INFERENCE:** About 11% of handhelds have either no Vulkan or Vulkan 1.0.3, and those are mostly older or very cheap devices with weak drivers. The options are:
- (a) ship Vulkan only and require Vulkan 1.1 (simpler testing, loses about 11%), or
- (b) ship Vulkan with a GLES 3.2 fallback (more QA surface).

For a solo developer, (a) plus a device blocklist and allowlist is probably cheaper. Unity, Unreal and Godot all also let you deny-list buggy Vulkan drivers. Validate this choice against Play Console data from a closed test.

## A3. iOS version share and Metal

- Measured Feb 12, 2026 on devices that transacted on the App Store: **iOS 26 on 66% of all iPhones, iOS 18 on 24%, older on 10%**. For devices from the last 4 years: 74% / 20% / 6% (FACT, Apple https://developer.apple.com/support/app-store/ via https://9to5mac.com/2026/02/13/apple-announces-ios-26-usage-numbers-heres-how-they-compare/).
- **iOS 27** shipped Sep 14, 2026 and supports **A13 Bionic and newer** (iPhone 11 and later), with no devices dropped versus iOS 26 (FACT, secondary, https://en.wikipedia.org/wiki/IOS_27).
- Metal is the only modern graphics API on iOS. Every supported device has an Apple TBDR GPU (FACT, https://developer.apple.com/documentation/metal/tailor-your-apps-for-apple-gpus-and-tile-based-deferred-rendering).
- **INFERENCE:** Make **iOS 17 or 18** the minimum deployment target (to be confirmed by engine requirements). In practice the hardware floor is set by RAM and GPU, not OS version: A13 or A15 with 3–4 GB (iPhone 11, SE 3, 12, 13).

## A4. SoC and GPU families: market shape

- **Global smartphone SoC shipments, Q1 2026:** MediaTek 32%, Qualcomm 23%, Apple 19%, UNISOC 14% (FACT, secondary, citing Counterpoint: https://www.malaysianwireless.com/2026/06/mediatek-leads-smartphone-chipset-market-q1-2026/ ; Counterpoint tracker: https://www.counterpointresearch.com/insight/global-smartphone-apsoc-market-share-quarterly). These are shipments, not installed base.
- **AnTuTu user sample (global excluding mainland China), Q2 2026:** Qualcomm 50.4%, MediaTek 37.7%, Samsung 9.2% (FACT, https://www.antutu.com/web/news/detail?id=137092). *The source itself warns that this covers AnTuTu users only and is not market data.* It skews toward enthusiasts.
- **GPU family mapping (INFERENCE from SoC vendor):**
  - Qualcomm → **Adreno**
  - MediaTek → mostly **Arm Mali/Immortalis** (some old low-end parts used **PowerVR**)
  - UNISOC → mostly Mali (with some PowerVR on older parts)
  - Samsung Exynos → **Xclipse** (AMD RDNA-based) on recent mid/high parts, Mali on low-end parts (e.g., Exynos 1330 → Mali-G57/G68; FACT for that device: https://en.wikipedia.org/wiki/Samsung_Galaxy_A16)
  - Google Tensor G4 → Mali-G715 (FACT, https://www.gsmarena.com/google_pixel_9a-13478.php)
  - Apple → Apple GPU
- **Evidence insufficient:** No current, public, installed-base GPU-family split (Adreno vs Mali vs PowerVR vs Xclipse) is freely available. The last widely cited free figure is from 2019 (Mali about 39%, Adreno about 23%) and is too old to use. **Action:** get your own split from Play Console device catalog and Android vitals once a closed test is live, and from engine analytics (`SystemInfo.graphicsDeviceName` or the equivalent) in telemetry.
- **INFERENCE:** Because MediaTek and UNISOC dominate entry-level and mainstream shipments, **Mali is very likely the most common GPU family in the LOW tier**, especially in India, SE Asia and Brazil. Test on Mali first for low-end. Adreno dominates mid/high Android in the US.

## A5. RAM, storage and per-app memory limits

### Android RAM
- **AnTuTu sample, Q2 2026:** 8 GB 40.0%, 12 GB 35.8%, 6 GB 9.5%, 4 GB 7.6%, 16 GB 6.2% (FACT, https://www.antutu.com/web/news/detail?id=137092). *This skews high (benchmark users). The real installed base in India, Brazil and SE Asia has more 3–6 GB devices (INFERENCE).*
- **Storage, same sample:** 256 GB 49.8%, 128 GB 25.3%, 512 GB 19.9%, 64 GB 3.6% (FACT, same source, same skew).
- **GMS rules:** Android 15 devices with 2–3 GB must ship Android Go, and devices under 2 GB cannot get GMS. **Starting with Android 16, 4 GB devices reportedly also go to Android Go**, which in effect makes 6 GB the floor for full Android on new devices. The minimum storage for GMS on Android 15 is 32 GB (FACT, secondary, https://www.gsmarena.com/here_are_googles_new_minimum_ram_and_storage_requirements_for_android_phones-news-67387.php, citing Android Authority).
- **Market data point:** the global memory shortage reduced entry-level shipments in Q1 2026 (FACT, secondary, Counterpoint via malaysianwireless above). That may slow how fast the RAM floor rises (INFERENCE).

### Android per-app memory and OOM behaviour (FACT, https://developer.android.com/games/optimize/memory-monitoring)
- The **Low Memory Killer (LMK)** kills processes under device-wide pressure. The relevant metric is **RssAnon + VmSwap (zRAM)**. Compressed swap still counts toward your footprint.
- **Android 17+ adds `REASON_MEMORY_LIMITER`:** the process exceeded its *cgroup* memory limit. This can happen **even with plenty of free physical RAM**.
- APIs to use:
  - `onTrimMemory`
  - **Memory Advice API**, described as having "much higher recall and precision" than onTrimMemory at predicting LMKs (FACT, from search summary of the same docs)
  - `ApplicationExitInfo` (log `REASON_LOW_MEMORY` at startup)
  - `ProfilingManager` (Android 15+)
- Tools: `dumpsys meminfo`, Perfetto (`mem.rss.anon`, `mem.swap`), heapprofd. Note that engine pools allocated with `mmap(MAP_ANONYMOUS)` are not tracked by heapprofd.
- **Evidence insufficient:** Google publishes **no universal per-app RAM budget** for games. It depends on device and OEM.
- **INFERENCE (to validate):** On a 4 GB Android device, plan for a resident footprint of about 1.0–1.3 GB at most. On 6 GB, about 1.8 GB. On 8 GB or more, about 2.5 GB. These are conservative ratios commonly used in practice, not documented limits. Measure them with Memory Advice and Perfetto on the reference devices.

### iOS per-app memory limits
- There is a per-app limit (jetsam). Apple's documentation says limits "can change during the app life cycle and don't necessarily correspond to the amount of physical memory." Query them with `os_proc_available_memory()`, treat the result as advisory, and don't cache it (FACT, https://developer.apple.com/documentation/os/os_proc_available_memory).
- The `com.apple.developer.kernel.increased-memory-limit` entitlement (iOS 15+) can raise the limit "on some device models," and your app must still behave correctly without it (FACT, https://developer.apple.com/documentation/bundleresources/entitlements/com.apple.developer.kernel.increased-memory-limit).
- **Developer-reported measurement:** about **6,144 MB** available on both the iPhone 16 Pro Max (8 GB) and the iPhone 17 Pro Max (12 GB), even with the entitlement (FACT that a developer reported this; no Apple response; https://developer.apple.com/forums/thread/834805).
- **Evidence insufficient:** No official Apple numbers exist for the limits on 3–4 GB devices (iPhone SE 3, 11, 12, 13). Community crash-limit tables exist (e.g., the long-running Stack Overflow thread "iOS app maximum memory budget"), but I could not fetch them in this pass. **Action:** measure `os_proc_available_memory()` at launch on each iOS reference device and log it to telemetry.
- **INFERENCE:** Design LOW-tier iOS (3–4 GB) to the **same footprint target as 4 GB Android** (about 1.2 GB) until measured.

### Download size limits (FACT)
- **Google Play:** base module 500 MB compressed. Each asset pack up to 1.5 GB. Install-time total 4 GB. Overall maximum 34 GB (https://support.google.com/googleplay/android-developer/answer/9859372). Install-time packs need **2× their size in free disk space** (https://developer.android.com/guide/playcore/asset-delivery).
- **iOS:** uncompressed app up to 4 GB, executable `__TEXT` up to 80 MB (https://developer.apple.com/help/app-store-connect/reference/maximum-build-file-sizes/). Use **Background Assets** (iOS 16+; managed and Apple-hosted asset packs with essential, prefetch and on-demand policies) for anything larger (https://developer.apple.com/documentation/backgroundassets). *Apple's own docs now point to Background Assets for hosted assets. Treat On-Demand Resources as legacy (INFERENCE).*
- **INFERENCE:** Keep the initial install under about 150–200 MB if possible. Small installs matter for conversion in markets with prepaid data and 64–128 GB devices. Ship extra maps and cosmetics as fast-follow or on-demand packs.

## A6. Thermal throttling: sustained vs peak

Evidence (all FACT unless marked; mostly press or vendor sources):

| Device / SoC | Test | Result | Source |
|---|---|---|---|
| SD 8 Elite Gen 5 reference device | 3DMark Wild Life (stress loops) | Peak 29,258, dropping to about 16,970 (about 58% of peak) after 4 full runs | https://www.androidauthority.com/snapdragon-8-elite-gen-5-benchmarks-3600242/ |
| iQOO 15 (SD 8 Elite Gen 5) | Wild Life Extreme stress | Best 7,174 / lowest 4,550, **63.4% stability** | Vendor community post: https://community.iqoo.com/in/thread/128910 |
| RedMagic 11 Pro (active fan) | Wild Life Extreme stress | **about 80% stability** | Search summary of PhoneArena: https://www.phonearena.com/news/the-snapdragon-8-elite-gen-5-is-fast-but-not-all-phones-can-handle-the-heat_id175544 (page returned 403 to the fetcher) |
| Galaxy S25 Ultra | 3DMark stress | **about 46% stability** | Same as above |
| iPhone 17 Pro Max (modded, with external SSD heatsinks) | Steel Nomad Light stress | about 90% stability, about 21% higher score than stock | https://www.notebookcheck.net/iPhone-17-Pro-Max-mod-with-SSD-cooler-maintains-90-stability-in-3DMark-stress-test.1129821.0.html (*a mod, not stock*) |

- The 3DMark stress tests loop a benchmark many times. "Stability" is generally reported as the lowest loop score divided by the best loop score (INFERENCE from how press uses it; I could not fetch UL's methodology page).
- **Evidence insufficient:** I found no consistent sustained-performance data set for **mid and low** Android devices (Galaxy A-series, Redmi, Moto G) in this pass. **INFERENCE:** lower-power mid-range SoCs often throttle *less in percentage terms*, because their peak is closer to the power their chassis can sustain. Absolute performance is still far lower. Measure every reference device with a 20–30 minute loop of your own benchmark scene, which is longer than one match.
- **INFERENCE (design implication):** A 15-minute match is long enough to reach thermal steady state on most phones. **Every budget must be met in minutes 10–15 of a match**, not in minute 1. Set budgets at about 60–70% of measured *peak* frame time, in line with Unity's 35% idle guidance.

## A7. Screens: resolution and refresh

- Typical panels in the current mid-range: 1080×2340 at 120 Hz on the Galaxy A36 and A56 (FACT, https://www.gsmarena.com/samsung_galaxy_a36-13497.php, https://www.gsmarena.com/samsung_galaxy_a56-13603.php), and 1080×2340 at 90 Hz on the Galaxy A16 (FACT, Wikipedia above). Budget: Galaxy A06 is 720×1600 at 60 Hz (LTE) or 90 Hz (5G) (FACT, https://en.wikipedia.org/wiki/Samsung_Galaxy_A06).
- iPhone 17 (base) now has **ProMotion up to 120 Hz** at 2622×1206 (FACT, https://www.apple.com/iphone-17/specs/). iPhone 17e is 2532×1170 with a 4-core GPU (FACT, https://www.apple.com/iphone-17e/specs/; Apple's page did not state its refresh rate).
- Web viewport statistics (CSS pixels, not render resolution), Sep 2026: 414×896 13.35%, 360×800 7.54%, 384×832 7.1%, 390×844 6.05% (FACT, secondary, https://gs.statcounter.com/screen-resolution-stats/mobile/worldwide).
- On Android, frame rate is negotiated with `Surface.setFrameRate()` (Android 11+). Google's guidance for power-conscious games is to request 60 on high-refresh panels and to avoid calling it often (FACT, https://developer.android.com/media/optimize/performance/frame-rate). Swappy offers 120/90/60/45/40/30 on 60+90+120 Hz devices (FACT, https://developer.android.com/games/sdk/frame-pacing).
- **INFERENCE:** **Never render at native 1080p+ on LOW or MID.** Render the 3D scene at a scaled internal resolution, roughly 0.5–0.75 of native (about 540–810p on a 1080-wide panel), and draw the UI at native resolution. Dark, grainy horror art hides upscaling well, which is a real advantage for this game.

## A8. GPU architecture implications (TBDR / tile-based)

FACT unless marked:
- **Apple GPUs are TBDR** with hidden surface removal.
  - Use `.dontCare` load and store actions wherever possible.
  - Use **memoryless** render targets for intermediates.
  - **MSAA resolves on-tile**, with no framebuffer bandwidth penalty.
  - Draw in this order: **opaque → alpha-test/discard → translucent**, because alpha test and discard defeat HSR for those fragments.
  - Programmable blending (framebuffer fetch) is available.
  - Source: https://developer.apple.com/documentation/metal/tailor-your-apps-for-apple-gpus-and-tile-based-deferred-rendering
- **Mali (Arm-authored Khronos Vulkan Samples):**
  - **4× MSAA with inline resolve** cost only about **3% more bandwidth** on Mali-G76. A **separate resolve pass** added about **5 GB/s, roughly 500 mW, or about 20% of a 2.5 W device budget** (https://github.com/KhronosGroup/Vulkan-Samples/tree/main/samples/performance/msaa).
  - Using `LOAD_OP_CLEAR`/`DONT_CARE` instead of `LOAD` saved about **600 MiB/s**, and `STORE_OP_DONT_CARE` saved about **555 MiB/s** of writes at 60 fps in the sample (https://github.com/KhronosGroup/Vulkan-Samples/tree/main/samples/performance/render_passes).
  - **Subpasses** (keeping a deferred G-buffer on-chip) cut bandwidth by **55%**. Exceeding the **128 bits per pixel** on-tile G-buffer budget breaks subpass merging. Not marking attachments as transient/lazily-allocated **doubled fragment jobs** (https://github.com/KhronosGroup/Vulkan-Samples/tree/main/samples/performance/subpasses).
- **Adreno:** binning or FlexRender (hybrid direct/tiled) with LRZ (low-resolution Z). *The Qualcomm Snapdragon Game Developer Guide (https://docs.qualcomm.com/bundle/publicresource/topics/80-78185-2/overview.html) is JS-rendered and I could not read it in this pass, so I quote no Adreno numbers. Evidence insufficient for Adreno-specific numbers.*
- **INFERENCE: what this means for Hollow Laws**
  1. **Bandwidth is the main currency on mobile.** Every full-screen pass (post effects, fog sheets, depth copies) costs a read and a write of the whole frame.
  2. **4× MSAA is cheap on TBDR** when resolved on-tile. Prefer it over TAA or FXAA on MID and HIGH, but **never** with a separate resolve.
  3. Avoid "copy depth" and "opaque texture" passes unless an effect truly needs them (URP's soft particles and refraction trigger them).
  4. Keep the post chain to a single merged "uber" pass.

## A9. Key markets: device realities

| Market | OS split (StatCounter, Sep 2026) | Top vendors | Notes |
|---|---|---|---|
| **US** | iOS 53.6% / Android 46.4% | — | FACT (secondary) https://gs.statcounter.com/os-market-share/mobile/united-states-of-america. INFERENCE: half the audience is on Apple GPUs, so **iOS is not optional**. Android here leans Samsung/Adreno mid-high. |
| **Brazil** | Android 78.8% / iOS 21.2% | Samsung 29.3%, Apple 21.2%, Motorola 16.1%, Xiaomi 14.3% | FACT (secondary) https://gs.statcounter.com/os-market-share/mobile/brazil, https://gs.statcounter.com/vendor-market-share/mobile/brazil. INFERENCE: Galaxy A-series and Moto G dominate. Test a Samsung A1x/A2x and a Moto G. |
| **India** | Android 93.9% / iOS 6.1% | Vivo 21.3%, Oppo 15.1%, Xiaomi 14.8%, Samsung 12.4%, Realme 8.9% | FACT (secondary) https://gs.statcounter.com/os-market-share/mobile/india, https://gs.statcounter.com/vendor-market-share/mobile/india. 2025: 154.2M units, ASP US$282, sub-$100 segment grew 18% YoY. Top sellers include the Redmi 14C 5G, Vivo Y29 5G and Oppo K13x 5G (FACT, secondary, https://m.gsmarena.com/vivo_led_indias_smartphone_market_in_2025_with_doubledigit_shipment_growth-news-71181.php). INFERENCE: the LOW tier must cover Dimensity 6300 / Helio G-series Mali-G57/G52 class devices if India matters. |
| **Indonesia (SE Asia proxy)** | Android 79.2% / iOS 20.8% | Apple 20.8%, Samsung 14.2%, Oppo 11.8%, Xiaomi 10.9%, Vivo 9.2% | FACT (secondary) https://gs.statcounter.com/os-market-share/mobile/indonesia, https://gs.statcounter.com/vendor-market-share/mobile/indonesia |
| **Japan** | iOS 60.5% / Android 39.5% | — | FACT (secondary) https://gs.statcounter.com/os-market-share/mobile/japan. INFERENCE: iPhone-first market. A13–A15 iPhones still matter. |

*StatCounter measures web traffic share, not installed base or gamer share. Treat it as directional.*

**INFERENCE:** If the launch goal is to **go wide** (India, Brazil, SEA), the LOW tier will decide reach and should be designed in from day one. If the launch is **US/Japan first**, a MID-floor (6 GB, about Snapdragon 6 Gen 3 / A15 class) is a defensible minimum, with LOW added later. Mobile horror co-op is a niche genre, so audience size may favour going wide (Stage 1 research should confirm).

## A10. Tier definitions and reference devices (INFERENCE — STARTING HYPOTHESIS)

Specs in the table are FACT from the linked spec pages. The tier assignment is INFERENCE.

| Tier | Android reference devices to buy | iOS reference devices | Profile |
|---|---|---|---|
| **LOW (floor)** | **Samsung Galaxy A16 5G** (Exynos 1330 or Dimensity 6300, Mali-G57 MC2, 4/6/8 GB, 1080×2340 at 90 Hz). **Samsung Galaxy A06** (Helio G85, Mali-G52 MC2, 4/6 GB, 720p, 60 Hz LTE) as a stress-floor device only if targeting India/SEA. | **iPhone SE (3rd gen)** (A15, 3 GB) or **iPhone 11** (A13, 4 GB, the oldest iOS 27 device) | Mali small-core GPU, 4–6 GB, 60–90 Hz. Target 30 fps at about 540p internal. |
| **MID (main target)** | **Samsung Galaxy A36** (Snapdragon 6 Gen 3, **Adreno 710**, 6–12 GB, 120 Hz). **Samsung Galaxy A56** (Exynos 1580, **Xclipse 540**, 6–12 GB, 120 Hz). Optional: a Dimensity 7300 / Mali-G615 MC2 phone (e.g., Redmi Note 14 Pro 5G class, 8–12 GB, 120 Hz) to cover a modern Mali. | **iPhone 13** (A15, 4 GB) or **iPhone 14/15** (A15/A16, 6 GB) | One device per major GPU family (Adreno, Mali, Xclipse). Target 30–60 fps at about 720p internal. |
| **HIGH** | **Google Pixel 9a** (Tensor G4, Mali-G715 MP7, 8 GB, 120 Hz) as upper-mid Mali. A Snapdragon 8 Elite / 8 Elite Gen 5 phone (e.g., a Galaxy S25/S26-class device) as top Adreno, also used for thermal-throttle testing. | **iPhone 16/16e** (A18, 8 GB) and **iPhone 17** (A19, 5-core GPU, 120 Hz ProMotion) | Target 60 fps, with an optional 90/120 mode if stable at minute 15. |

Sources for specs: Galaxy A16 https://en.wikipedia.org/wiki/Samsung_Galaxy_A16 ; A06 https://en.wikipedia.org/wiki/Samsung_Galaxy_A06 ; A36 https://www.gsmarena.com/samsung_galaxy_a36-13497.php ; A56 https://www.gsmarena.com/samsung_galaxy_a56-13603.php ; Pixel 9a https://www.gsmarena.com/google_pixel_9a-13478.php ; iPhones https://en.wikipedia.org/wiki/List_of_iPhone_models *(secondary)*, https://www.apple.com/iphone-17/specs/

*Caveats:* The Wikipedia iPhone table I fetched contained at least one error: it listed the iPhone 17 without ProMotion, which Apple's spec page contradicts. Check each device's RAM and GPU on the actual unit (log `SystemInfo` or the equivalent). I could not confirm specs for the Redmi Note 14 Pro 5G and Moto G models from primary pages, because GSMArena blocked direct queries.

**Minimum-spec recommendation (INFERENCE — validate):**
- **Android:** Android 11+ (API 30), 64-bit only, **Vulkan 1.1** (with GLES 3.2 fallback optional), **4 GB RAM absolute floor / 6 GB recommended**, roughly Mali-G57 MC2 or Adreno 6xx-class GPU or better, ASTC support, and about 2 GB free storage.
- **iOS:** **A13 / 4 GB (iPhone 11)** to match the iOS 27 support list, or the **A15 (iPhone SE 3 / 13) floor** if the A13 performs badly in testing.
- **Purchase plan for a solo developer (about 6–8 devices):**
  - Galaxy A16 5G (Mali low)
  - Galaxy A36 (Adreno mid)
  - Galaxy A56 (Xclipse mid)
  - Pixel 9a (Mali upper-mid, clean Android, good for ADPF and Perfetto)
  - one Snapdragon 8 Elite-class flagship
  - iPhone SE 3 or 11 (iOS low)
  - iPhone 13 (iOS mid)
  - iPhone 16 or 17 (iOS high)
  - Rent the rest on a device farm.

---

# PART B — PERFORMANCE STRATEGY (Stage 7)

## B1. Frame-rate targets and the battery/thermal tradeoff

- **FACT:** 30 fps = 33.33 ms and 60 fps = 16.66 ms. Unity recommends leaving **about 35% idle** on mobile for thermals and battery, which gives about **21.7 ms usable at 30 fps** and **about 10.8 ms at 60 fps** (https://unity.com/how-to/best-practices-for-profiling-game-performance).
- **FACT:** Swappy fixes uneven 30-on-60 Hz pacing (e.g., frames shown for 49/16/33 ms) and buffer stuffing. Unity has it built in ("Optimized Frame Pacing", 2019.2+). Unreal and Godot need custom AGDK integration (https://developer.android.com/games/sdk/frame-pacing).
- **FACT:** Google advises power-conscious games to request 60 Hz on 90/120 Hz panels (https://developer.android.com/media/optimize/performance/frame-rate).
- **FACT:** Android vitals treats frames over 16 ms at 60 Hz as slow and frames over 700 ms as frozen (https://developer.android.com/topic/performance/vitals/render). *Play Console's game-specific "slow sessions" metric exists, but I did not confirm its thresholds this pass.*
- **INFERENCE: recommendation**

| Tier | Default | Option | Notes |
|---|---|---|---|
| LOW | **30 fps locked** | — | First-person horror is slow-paced and tolerates 30. Steady pacing matters more than a higher rate. |
| MID | **30 fps default, 60 opt-in** | Battery Saver = 30 | Pick the default automatically from a startup benchmark plus telemetry. |
| HIGH | **60 fps** | 90/120 "Smooth" mode | Only enable if a 15-minute soak test holds the target. Show a battery warning. |

  Use 40 fps on 120 Hz panels as a middle option (Swappy supports it). Horror benefits from consistent input latency for flashlight aiming.

## B2. Frame-time budget split (STARTING HYPOTHESIS)

The CPU main thread, render thread and GPU run in parallel (pipelined), so each gets the *full* usable budget, not a share of it.

| Budget (ms, sustained at minute 15) | LOW @30 | MID @30 / @60 | HIGH @60 |
|---|---|---|---|
| Usable frame time (65% rule) | ~21.7 | ~21.7 / ~10.8 | ~10.8 |
| GPU | ≤ 20 | ≤ 20 / ≤ 10.5 | ≤ 10.5 |
| Main thread total | ≤ 18 | ≤ 18 / ≤ 9.5 | ≤ 9.5 |
| — gameplay scripts + AI | ≤ 3 | ≤ 3 / ≤ 2 | ≤ 2 |
| — animation | ≤ 2.5 | ≤ 2.5 / ≤ 1.5 | ≤ 1.5 |
| — physics | ≤ 2 | ≤ 2 / ≤ 1.2 | ≤ 1.2 |
| — networking + voice (main-thread portion) | ≤ 1.5 | ≤ 1.5 / ≤ 1 | ≤ 1 |
| — UI | ≤ 1.5 | ≤ 1.5 / ≤ 1 | ≤ 1 |
| Render thread (culling + command submission) | ≤ 8 | ≤ 8 / ≤ 5 | ≤ 5 |
| GC / allocation spikes | 0 per frame in gameplay | same | same |

All numbers are INFERENCE: proportional splits that follow the 65% rule, not taken from any doc. **Re-baseline after the first vertical-slice capture.**

## B3. Draw calls, SetPass and batching

- **FACT (Unreal):** Epic's mobile guidelines say **≤ 700 draw calls per view** and **≤ 500k triangles per view**. The triangle figure was derived as the maximum for 30 fps on *iPad 4 / iPad Air*, so it is old guidance and a ceiling, not a target (https://dev.epicgames.com/documentation/en-us/unreal-engine/performance-guidelines-for-mobile-devices-in-unreal-engine).
- **FACT (Unity):** The SRP Batcher cuts the CPU cost of draws by keeping material data in persistent GPU buffers. It batches by **shader variant**, so many materials can share one variant cheaply. It works only in URP/HDRP/custom SRPs (https://docs.unity3d.com/6000.0/Documentation/Manual/SRPBatcher.html). Dynamic batching only applies to meshes under 300 vertices / 900 vertex attributes. Use GPU instancing for many identical objects. Static batching costs memory (https://unity.com/how-to/mobile-game-optimization-tips-part-2).
- **FACT (Arm):** Arm's best-practice material deliberately avoids universal draw-call numbers. It recommends putting "as many primitives as possible in one draw call" and treating render-state changes as the key metric. PerfDoc flags *small indexed draw calls* using configurable, "arbitrary" thresholds (https://github.com/ARM-software/perfdoc ; https://developer.arm.com/community/arm-community-blogs/b/mobile-graphics-and-gaming-blog/posts/arm-mali-best-practices).
- **INFERENCE: budgets (STARTING HYPOTHESIS, draw calls after batching)**

| | LOW | MID | HIGH |
|---|---|---|---|
| Draw calls (visible, incl. shadows) | ≤ 150 | ≤ 250 | ≤ 400 |
| SetPass / shader-variant switches | ≤ 40 | ≤ 60 | ≤ 90 |
| Shadow-caster draw calls | ≤ 40 | ≤ 80 | ≤ 150 |

  Indoor horror levels with good occlusion should land well under these.

## B4. Triangles / vertices per frame (STARTING HYPOTHESIS)

- **FACT:** Unreal's ceiling is ≤ 500k per view (old reference hardware, see above). Unity suggests cutting triangles by **about 50% between LOD levels** (https://unity.com/how-to/mobile-game-optimization-tips-part-1).
- **INFERENCE:**

| | LOW | MID | HIGH |
|---|---|---|---|
| Visible tris per frame (incl. shadow passes) | ≤ 150k | ≤ 300k | ≤ 500k |
| Player character (LOD0, first-person arms separate) | 8–12k | 15–20k | 25–35k |
| Monster (LOD0) | 12–15k | 20–30k | 40–50k |
| Bones per skinned mesh | ≤ 50 | ≤ 75 | ≤ 100 |
| Skin weights per vertex | 2 | 4 | 4 |

  Check bone limits against the engine: Unreal mobile has historically enforced a per-section GPU-skin bone limit. *I did not verify the exact current value.*

## B5. Textures, compression and memory

- **FACT:** **ASTC** is supported on more than 75% of active Android devices and **ETC2** on more than 90% (ETC2 needs GLES 3.0). Recommended strategy: ASTC primary, ETC2 fallback, delivered with Play's **Texture Compression Format Targeting** (https://developer.android.com/games/optimize/textures). *That ">75%" figure may be stale relative to the 98% GLES 3.2 share. Check Play Console.* Unity also recommends ASTC on modern iOS and Android (https://unity.com/how-to/mobile-game-optimization-tips-part-1).
- **FACT (ASTC bits per texel):** 4×4 = 8.00, 5×5 = 5.12, 6×6 = 3.56, 8×8 = 2.00, 10×10 = 1.28, 12×12 = 0.89 (https://github.com/ARM-software/astc-encoder/blob/main/Docs/FormatOverview.md). For normal maps, store only XY and reconstruct Z (`-normal`, `rrrg` swizzle). ASTC has no 1-bit punch-through alpha mode (https://github.com/ARM-software/astc-encoder/blob/main/Docs/Encoding.md).
- **FACT (Unity art guidance):** about 1024² for diffuse and 512² for detail maps. Pack channels. Anisotropic filtering ≤ 2× except on critical assets. Bilinear is the default compromise (https://unity.com/how-to/mobile-game-optimization-tips-part-1).
- **INFERENCE: recommendations**

| Asset class | Block size | Notes |
|---|---|---|
| Hero/character albedo | **6×6** | 4×4 for faces and UI-critical assets |
| Environment albedo | **6×6 / 8×8** | Dark scenes hide block artifacts, so lean on 8×8 |
| Normal maps | **5×5 / 6×6** | XY-only mode |
| Packed masks (ORM) | **6×6 / 8×8** | |
| UI | **4×4** or uncompressed for small atlases | |
| Lightmaps | **6×6** | Check for banding in dark gradients, which is a horror-specific risk |

  **Texture memory budget (resident, STARTING HYPOTHESIS):** LOW ≤ 250 MB, MID ≤ 450 MB, HIGH ≤ 700 MB. Use mip streaming and a global texture quality cap per tier (e.g., LOW drops the top mip).

## B6. Mesh compression and vertex formats

- **INFERENCE:**
  - Use 16-bit (half) positions where precision allows, 8-bit normals and tangents, and 16-bit UVs.
  - Strip unused vertex streams. Engine mesh compression (Unity "Mesh Compression", Unreal's default) reduces download size but **not always runtime memory**, so check in the memory profiler.
  - Use meshopt-style index and vertex cache optimization at import.
  - **Evidence insufficient** for vendor-quoted gains in this pass.

## B7. Shaders and variants

- **FACT:** Fewer shader variants means better SRP batching (Unity SRP docs above). Unity advises unlit or simpler lit shaders on low-end, moving math from the pixel to the vertex shader, and avoiding transparency (https://unity.com/how-to/mobile-game-optimization-tips-part-2). Unreal advises few texture lookups and doing UV math in the vertex shader via Customized UVs (Unreal mobile guidelines above).
- **FACT:** Arm guide 2.1 adds advice on checking shader **precision** (use mediump where possible) and **AFBC** (https://developer.arm.com/community/arm-community-blogs/b/mobile-graphics-and-gaming-blog/posts/arm-mali-best-practices).
- **INFERENCE: hard rules**
  1. **A whitelist of about 6–10 master shaders**: environment opaque, environment alpha-test (rare), character, monster, FP arms, fog-card or volume, particles (additive, alpha), UI. Every material instances one of them.
  2. **Variant budget enforced in CI:** strip unused keywords, and fail the build if the compiled variant count or shader memory grows more than X% between commits.
  3. **mediump by default.** highp only for world positions and depth.
  4. **Warm or precompile pipelines (PSOs)** during loading screens to avoid first-use hitches when the monster appears. Hitches are game-breaking in horror. Unity has a PSO-tracing workflow in Unity 6 and Unreal has PSO caching. *I did not fetch either engine's doc this pass.*

## B8. Lighting

- **FACT (URP Forward):** 1 main light plus up to **8 additional lights per object**. Per camera: up to **32 additional lights on mobile** (16 on GLES 3.0 and earlier, 256 on desktop) (https://docs.unity3d.com/6000.0/Documentation/Manual/urp/lighting/light-limits-in-urp.html).
- **FACT (Godot):** Mobile and Compatibility renderers allow **8 omni plus 8 spot lights per mesh**. The Mobile renderer **lacks SSAO, SSIL, volumetric fog, SDFGI, SSR and SSS**, and uses an RGB10A2 colour buffer (https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html).
- **FACT (Unreal mobile guidance):** primarily **static lighting**, with at most one stationary directional light in the top tier. **Precomputed visibility** is mandatory for occlusion (Unreal mobile guidelines above). *This page is old. UE5 mobile also offers a mobile deferred path, but I could not fetch that doc in this pass.*
- **FACT (Unity):** use light probes for dynamic objects, keep reflection probes few and low-resolution, and limit realtime lights (https://unity.com/how-to/mobile-game-optimization-tips-part-2).
- **INFERENCE: lighting model for Hollow Laws**
  - **Baked GI / lightmaps** for all static environment lighting. Dark interiors bake well. Use **light probes** (or probe volumes on HIGH) for characters and the monster.
  - **Forward (or Forward+ on HIGH) rendering, not deferred**, on LOW and MID.
    - Reason: we want MSAA, few lights, and no G-buffer bandwidth.
    - Deferred on TBDR is only reasonable with subpass or on-tile merging, which needs Vulkan or Metal and engine support.
  - **Realtime light budget per frame:**

| Tier | Realtime lights per frame | Shadows |
|---|---|---|
| LOW | The local player's flashlight (spot, unshadowed or with a very small cookie) plus up to 2 other players' flashlights | None |
| MID | 1 shadowed spot (own flashlight) plus up to 4 unshadowed spots | 1 shadow |
| HIGH | Up to 2–3 shadowed spots (own flashlight plus nearest teammate or a scripted lamp) | 2–3 shadows |

  - **Other players' flashlights:** use cookie-textured unshadowed spot lights, or even fake **cone meshes plus a decal or blob**, beyond about 10 m.
  - **Flicker and "supernatural" light events:** drive these with *intensity* animation on baked or mixed lights and emissive materials, not by adding new realtime lights.

## B9. Shadows

- **INFERENCE (Evidence insufficient for vendor numbers):** Shadow map rendering re-draws casters, so it doubles draw calls and triangles for every shadowed light.

| Tier | Directional cascades | Spot shadow map | Max shadow distance |
|---|---|---|---|
| LOW | 0 (no realtime shadows; baked shadows only, blob shadows under characters) | — | — |
| MID | 0–1 (interiors don't need a sun) | 1 at 512² | ~15 m |
| HIGH | 1–2 | Up to 3 at 1024² (atlas) | ~25 m |

  - Exclude small props from shadow casting (Unity explicitly recommends disabling casting per renderer: https://unity.com/how-to/mobile-game-optimization-tips-part-2).
  - The monster should always cast a shadow from the player's own flashlight on MID and above, because that is a **core horror readability feature**. Spend the budget here first.

## B10. Post-processing on mobile

- **FACT:** Unreal warns that Bloom and DoF can cost "**60 milliseconds or more**" on some devices (Unreal mobile guidelines above, old hardware). Unity says to avoid full-screen effects like glow on mobile (https://unity.com/how-to/mobile-game-optimization-tips-part-2). Godot Mobile has no SSAO or SSR (above).
- **INFERENCE: affordability table** (assuming a single merged uber pass at scaled resolution)

| Effect | LOW | MID | HIGH | Notes |
|---|---|---|---|---|
| Tonemapping + colour grading (LUT) | ✅ | ✅ | ✅ | Folds into the final blit. Nearly free when merged. |
| Vignette | ✅ | ✅ | ✅ | Same pass. |
| Film grain / noise | ✅ | ✅ | ✅ | Cheap. **Also hides upscaling and banding.** Strong value for horror. |
| Chromatic aberration (subtle) | ❌ | ✅ | ✅ | Extra taps in the same pass. |
| Bloom | ❌ (fake with emissive halos and sprite glows) | Low-res, few mips | ✅ | Multi-pass downsample is bandwidth-heavy. |
| FXAA/SMAA | (render-scale-based softness instead) | Optional | Optional | Prefer **4× MSAA on-tile** on MID/HIGH. |
| TAA / temporal upscalers | ❌ | ❌ | Maybe | Need motion vectors and history buffers. Evaluate engine-specific mobile upscalers (e.g., Unity STP, Snapdragon GSR) on HIGH only. *Not verified this pass.* |
| SSAO | ❌ | ❌ | ❌ / evaluate | Bake AO into lightmaps and vertex colour instead. |
| Depth of field | ❌ | ❌ | Cutscenes only | |
| Motion blur | ❌ | ❌ | ❌ | Little value at 30–60 fps first person; bandwidth heavy. |
| Screen-space reflections | ❌ | ❌ | ❌ | Use baked probes. |

## B11. Fog and volumetrics (critical for this game)

- **FACT:** Godot's Mobile renderer has **no volumetric fog** (above). The URP-specific "transparency", "decals" and "shadow" scalers exist in Unity Adaptive Performance precisely because these are known costs (https://docs.unity3d.com/Packages/com.unity.adaptiveperformance@5.1/manual/user-guide.html).
- **INFERENCE: a fog stack that will not explode**
  1. **Analytic fog in every opaque shader** (exponential plus height fog, with colour driven by a per-zone LUT). Zero overdraw.
  2. **Flashlight "beam" read:** a **cone mesh with an additive, depth-faded, noise-scrolled shader**, a single layer per light, rendered at low resolution or with soft depth fade done *in-shader* rather than as a separate depth copy if possible.
  3. **Light shafts** through windows or doors: **static authored cards or mesh volumes**, about 1–3 visible at once.
  4. **Low-lying fog / mist:** a **few large, low-alpha particles or cards with distance fade**. Cap them by **screen coverage**, not count.
  5. **HIGH only, optional:** a froxel or raymarched volumetric fog at 1/4–1/8 resolution, after profiling. Never on LOW or MID.
  6. **Overdraw budget (enforced):** average **≤ 2.0× on LOW, ≤ 2.5× on MID, ≤ 3× on HIGH**, and **no pixel above about 6 layers** of transparency. Measure with the engine's overdraw view and GPU counters (Arm Streamline / Mali Offline Compiler, Snapdragon Profiler, Xcode GPU frame capture).

## B12. Particles and VFX

- **FACT:** Transparency causes "substantial GPU overhead". Prefer opaque (Unity, above). On Apple GPUs, alpha-test and discard disable HSR for those fragments, so draw them after opaques (Apple TBDR doc above).
- **INFERENCE:**
  - Per-tier caps on alive particles and **total screen-area coverage**. Use additive or premultiplied alpha.
  - Use **mesh particles with tight geometry** instead of large quads (less overdraw).
  - Avoid soft particles on LOW, because they need depth texture access.
  - Pool all VFX instances.
  - Supernatural effects such as an apparition dissolve should use **opaque or alpha-tested dithered dissolves**, not large transparent sheets.

## B13. Animation

- **FACT:** Unity's Humanoid rig uses **30–50% more CPU** than the Generic rig. Avoid Animator components for simple animations (https://unity.com/how-to/mobile-game-optimization-tips-part-2).
- **INFERENCE:**
  - Use **GPU skinning** (compute or vertex) where the engine supports it on Vulkan/Metal.
  - Only 5 players plus 1–3 monsters exist, so skinning isn't the bottleneck. **Animation graph evaluation** on the CPU can be.
  - **Animation LOD (update-rate optimisation):** full rate within about 10 m and on-screen. Half or quarter rate beyond that. Pause evaluation when off-screen (`cullingMode` or the equivalent), but keep root motion and network position updating.
  - The local first-person arms rig runs at full rate. The local player's own full body only needs to be evaluated for its shadow.

## B14. Physics

- **INFERENCE:**
  - Use a fixed timestep of **30 Hz on LOW (or 1:1 with 30 fps), 50 Hz on MID/HIGH**. Interpolate rigidbodies.
  - Use **simple colliders only** (capsules, boxes, low-poly convex) and layer-based collision matrices.
  - Raycast budget: flashlight hit tests and monster line-of-sight with batched/async raycasts (e.g., Unity RaycastCommand). Cap at about 50–100 per frame.
  - Unity Adaptive Performance includes an **AdaptivePhysics** scaler (FACT, AP user guide above).

## B15. AI tick budgets

- **FACT (PUBG Mobile GDC 2023):** The team grouped its strategy into four areas. Two of them, **"drawing less"** and **"ticking smoothly"**, map directly onto AI and logic, along with "loading less and smoothly" and "lightweight rendering". They break engine functionality into **independently measured modules**, use **separate strategies per device tier**, and support 22,000+ device models, **55%+ of them low-end** (https://www.pocketgamer.biz/interview/81247/pubg-mobile-co-developer-discusses-optimising-unreal-for-thousands-of-phone-types/ ; session: https://gdcvault.com/play/1028709/LIGHTSPEED-STUDIOS-Developer-Summit-PUBG).
- **INFERENCE:**
  - The monster AI should run **authoritatively on the host/server**, not on every client. Clients only animate and interpolate.
  - Tick behaviour trees at **10–15 Hz** and perception at **5–10 Hz**, time-sliced and spread across frames.
  - Run pathfinding queries asynchronously, at no more than 1–2 per frame.
  - Budget: **≤ 1 ms per frame on the host for monster AI**, measured on the LOW device acting as host.
  - If the game uses phone-hosted sessions (listen server), **the weakest phone may be the host**, so all budgets must hold on LOW *while hosting*. That favours **dedicated or relay servers**, which is a Stage 8 networking decision.

## B16. Networking CPU and bandwidth (5 players)

- **FACT:** Opus speech uses about 10 kb/s (wideband) to 16 kb/s (fullband) mono. **10–24 kb/s is the recommended VoIP range.** 20 ms frames are the default. Encoder complexity can drop from 10 to 0 to save CPU (https://wiki.xiph.org/Opus_Recommended_Settings).
- **INFERENCE:**
  - **Voice:** each client sends one stream of about 16–24 kb/s and receives up to 4 streams (about 64–96 kb/s down) before overhead. Proximity culling means a server/SFU only forwards audible speakers, which lowers this further.
  - Set Opus complexity to about **5 on LOW** to save CPU, and use DTX/VAD to cut bandwidth during silence.
  - **Game state:** 5 players plus a few monsters at a **20–30 Hz send rate** with delta compression and quantisation. Budget **≤ 20–30 kb/s per client** for state. *Validate on a real netcode stack (Stage 8).*
  - **Per-frame main-thread budget** for net plus voice: ≤ 1–1.5 ms (B2). Decode voice off the main thread.
  - Mobile radio power matters for battery. **Batch sends** and avoid needlessly high tick rates.

## B17. Loading, streaming and delivery

- **FACT:** Play Asset Delivery offers install-time, fast-follow and on-demand packs. Fast-follow and on-demand packs don't count toward the store-listed size. Texture format targeting is supported (https://developer.android.com/guide/playcore/asset-delivery). iOS uses **Background Assets** (iOS 16+) for managed or Apple-hosted packs with essential, prefetch and on-demand policies (https://developer.apple.com/documentation/backgroundassets).
- **INFERENCE:**
  - Each map is an addressable/streamable bundle. Load the whole map before a match (15-minute matches don't need world streaming), with **no synchronous loads during a match**.
  - Pre-warm the monster, VFX, audio banks and PSOs on the loading screen.
  - **Target load-to-match ≤ 20 s on LOW.** Measure cold and warm load in CI.
  - Use Unity Addressables, Unreal Pak/IoStore chunks plus PAD integration, or Godot PCK packs.

## B18. Visibility: occlusion culling, LOD, HLOD

- **FACT:** Unreal mobile requires precomputed visibility for occlusion (above). Godot's CPU occlusion culling (Embree raster) **helps the Mobile renderer most, because it has no depth prepass**. Don't move occluders; toggle them (e.g., doors) (https://docs.godotengine.org/en/stable/tutorials/3d/occlusion_culling.html). Unity recommends about 50% triangle reduction per LOD (above).
- **INFERENCE:**
  - Indoor horror maps are ideal for **portal/room-based culling or baked occlusion**. Design levels with corners and doors that break sight lines. That is both good horror pacing and good performance.
  - Use 3 LODs plus a cull distance on props. Use HLOD only if exterior areas exist.
  - Fog distance doubles as a hard **far-clip** (e.g., about 30–40 m on LOW).

## B19. Memory and GC

- **FACT:** Unity's incremental GC is on by default and spreads collection across frames, at the cost of write-barrier overhead (https://docs.unity3d.com/6000.0/Documentation/Manual/performance-incremental-garbage-collection.html). Unity notes that allocations can cause thermal and cache side effects on mobile (Unity profiling guide above). Android: use the Memory Advice API, `onTrimMemory`, `ApplicationExitInfo` (FACT, above). iOS: use `os_proc_available_memory()` (FACT, above).
- **INFERENCE: rules**
  - **Zero per-frame managed allocations during gameplay** (enforced by test, see B22).
  - Use object pools for projectiles, VFX, audio sources, network messages and UI elements.
  - Pre-size collections and avoid LINQ, closures and boxing in hot paths (Unity/C#). For Godot GDScript, avoid creating Arrays and Dictionaries per frame.
  - Cap peak memory per tier (A5) and fail CI when it's exceeded.

## B20. Thermal-aware dynamic quality

- **FACT (Android ADPF):**
  - **Thermal API:** `getThermalHeadroom(forecastSeconds)` (Android 11 Java / Android 12 NDK). Call it **no more than once every 10 s**, otherwise it returns NaN.
  - Suggested actions: **>0.85 prepare to reduce, >0.95 reduce, >1.0 reduce immediately, <0.85 safe to raise**. Also `getCurrentThermalStatus` and listeners (https://developer.android.com/games/optimize/adpf/thermal).
  - **Performance Hint API**, **Game Mode/Game State APIs** and **Fixed Performance Mode** (for benchmarking) are also part of ADPF (https://developer.android.com/games/optimize/adpf).
- **FACT (Unity Adaptive Performance):**
  - Reports thermal warning levels (NoWarning, ThrottlingImminent, Throttling) and CPU/GPU bottleneck.
  - An **Indexer** drives scalers: AdaptiveLOD, AdaptiveResolution, AdaptiveFramerate, AdaptiveViewDistance, AdaptivePhysics, AdaptiveLayerCulling, plus URP-specific AdaptiveBatching, LUT, MSAA, ShadowCascade, ShadowDistance, ShadowQuality, ShadowmapResolution, Sorting, Transparency and Decals.
  - Source: https://docs.unity3d.com/Packages/com.unity.adaptiveperformance@5.1/manual/user-guide.html
  - *I did not confirm the exact current Android provider package and version (Samsung and Android/ADPF providers exist).*
- **FACT (iOS):** `ProcessInfo.thermalState` reports nominal, fair, serious or critical (iOS 11+) (https://developer.apple.com/documentation/foundation/processinfo/thermalstate-swift.enum).
- **INFERENCE: one engine-agnostic "quality governor"**
  - Inputs: frame-time p95 over 5 s, GPU-bound vs CPU-bound, Android thermal headroom (every 10 s), iOS thermalState, battery level and low-power mode.
  - Outputs, in order of least visible first:
    1. Render scale (0.5–1.0, step 0.05, with hysteresis)
    2. Fog card density
    3. Particle cap
    4. Shadow resolution
    5. Number of shadowed lights
    6. Drop the frame rate one step (60 → 40 → 30)
  - **Never drop below 30 fps.** Never touch gameplay-relevant readability (monster silhouette, flashlight).
  - Log every governor action to telemetry.

## B21. Frame pacing and battery

- **FACT:** Swappy for Android (above). On iOS, frame rate is set with `CADisplayLink.preferredFrameRateRange`, and iPhones need the `CADisableMinimumFrameDurationOnPhone` Info.plist key to exceed 60 Hz. *Apple's page could not be fetched this pass. This is well-known Apple guidance, but treat it as unverified here.*
- **INFERENCE:**
  - Always lock to a divisor of the display refresh rate. Use the engine's target-frame-rate setting plus vsync, and never run uncapped.
  - Default 30 fps on battery saver.
  - Measure battery drain in mAh or %/hour over a 15-minute bot match, per tier, and track it as a KPI (e.g., ≤ 10–12% per 15-minute match on MID; INFERENCE, to be validated).

## B22. What to optimize, and when

### Day one (architecture you can't retrofit cheaply)
1. **Tier system and scalability settings** wired up from the first prototype. Auto-detect at first launch with a short GPU micro-benchmark plus a device-model allowlist, and let the user override.
2. **Render pipeline choice:** forward (or Forward+), MSAA on-tile, single merged post pass, no unnecessary depth or colour copies, correct load/store and transient attachments.
3. **Shader whitelist plus variant stripping**, with CI checks.
4. **Fog stack design** (B11) and an **overdraw budget** with a debug view.
5. **Lighting strategy:** baked GI, probes and a capped realtime light budget, enforced by a validation script that counts realtime and shadowed lights per scene.
6. **Zero-alloc gameplay loop**, object pooling and an allocation test.
7. **Telemetry plus a benchmark scene** (B23), and frame pacing turned on.
8. **Server-authoritative AI and networking topology** (affects the CPU budget on the host).
9. **Texture import presets** (ASTC per class) and memory budgets per tier.
10. **Asset delivery layout** (base vs fast-follow vs on-demand).

### Can wait (tune after the vertical slice)
- Fine LOD tuning, HLOD, animation LOD thresholds
- Per-device-model overrides (blocklist and allowlist)
- 90/120 Hz mode, temporal upscalers, HIGH-only volumetric fog
- Mesh compression and vertex format squeezing
- Audio memory tuning, streaming banks
- Unity Adaptive Performance scaler tuning, or a custom governor's thresholds

### NEVER allow to become expensive (hard gates in CI)
| Risk | Gate (STARTING HYPOTHESIS) |
|---|---|
| Transparent overdraw (fog, particles, VFX) | Avg overdraw ≤ 2–3× by tier, max layers ≤ 6 |
| Realtime shadowed lights | ≤ 0 / 1 / 3 by tier |
| Realtime lights per object | ≤ 4 on MID, ≤ 2 on LOW (well under engine caps) |
| Shader variants | No growth more than 10% per PR without sign-off |
| Per-frame managed allocations in gameplay | 0 bytes per frame (steady state) |
| Peak memory | Under per-tier cap (A5) |
| Separate MSAA resolves / extra full-screen passes | 0 resolves; full-screen passes ≤ N per tier |
| Synchronous loads / PSO compiles during a match | 0 hitches over 50 ms |
| Unbounded spawns (VFX, decals, audio voices, ragdolls) | Hard caps plus pools |

## B23. Automated performance testing approach

**FACT (tooling):**
- **Firebase Test Lab Game Loop** (Android only)
  - Launches your app with a `scenario` intent extra, up to **1,024 loops**.
  - Your game writes its own metrics, e.g. `avg_frame_time` in a JSON schema.
  - Default timeout is 3 minutes (configurable). Physical devices are recommended.
  - Source: https://firebase.google.com/docs/test-lab/android/game-loop
- **AWS Device Farm**
  - Real Android and **iOS** devices. Automated test runs (Appium, native frameworks, custom test spec), remote access (150-minute session limit).
  - Only in us-west-2.
  - Source: https://docs.aws.amazon.com/devicefarm/latest/developerguide/welcome.html
- **Unity Performance Testing Extension**
  - Captures profiler-marker and custom metrics in the Editor and **built players**.
  - Records config metadata for comparison across hardware. Builds players automatically, so it fits CI.
  - Source: https://docs.unity3d.com/Packages/com.unity.test-framework.performance@3.0/manual/index.html
  - *The fetched doc version lists support up to 2023.2. Check Unity 6 compatibility.*
- **Android ADPF Fixed Performance Mode** gives stable clocks for comparing benchmarks (https://developer.android.com/games/optimize/adpf).
- **Perfetto, `dumpsys meminfo`, Memory Advice API, `ApplicationExitInfo`** for memory (https://developer.android.com/games/optimize/memory-monitoring).
- Unreal: CSV profiler / PerfReportTool and Gauntlet automation exist, but I could not fetch the docs this pass.
- BrowserStack App Automate also offers real devices. *Not researched in depth this pass.*

**INFERENCE: proposed pipeline (automatable by a solo developer plus an AI agent)**
1. **Benchmark scenes (deterministic):**
   - (a) a **flythrough** camera on a spline through the worst-case room (max fog cards, 5 flashlights, monster on screen)
   - (b) a **bot match**: 4 AI-driven "players" plus the monster on a fixed seed for 15 minutes
   - (c) a **VFX stress** scene
   - (d) a **load test** (cold start to in-match)
2. **Metrics written to JSON per run:**
   - frame-time p50/p95/p99, % frames over budget, GPU time (where available)
   - main-thread breakdown by profiler markers, draw calls, SetPass, triangles
   - peak RSS / phys_footprint, managed allocations per frame
   - thermal headroom/state timeline, governor actions, render scale timeline
   - battery % delta, load times
3. **CI cadence:**
   - **Per PR:** editor and static checks (shader variant count, texture import compliance, light counts, overdraw heatmap from a fixed camera, zero-alloc test in a headless build).
   - **Nightly:** Firebase Test Lab Game Loop across the LOW/MID/HIGH Android set. Device Farm XCTest-launched runs on 2–3 iPhones. A **15-minute soak** weekly on owned devices (device farms usually cap session or test time).
4. **Regression gates:** fail if p95 frame time regresses more than 5%, peak memory more than 3%, or any tier misses its target at minutes 10–15. Post a chart artifact to the PR.
5. **Field telemetry:** device model, GPU string, RAM, `os_proc_available_memory` at launch, tier chosen, fps percentiles per match, thermal events, LMK/jetsam exits (`ApplicationExitInfo`; iOS MetricKit). Pair with Play Console Android vitals and Xcode Organizer. Feed results back into the tier allowlist.

---

## Per-tier budget summary (ALL STARTING HYPOTHESES — validate on devices)

| Budget | LOW | MID | HIGH |
|---|---|---|---|
| Target fps | 30 | 30 (60 opt-in) | 60 (90/120 opt-in) |
| Usable frame time | ~21.7 ms | ~21.7 / ~10.8 ms | ~10.8 ms |
| Internal render scale (of a 1080p-wide panel) | ~0.5 (≈540p) | ~0.67 (≈720p) | ~0.8–1.0 |
| Draw calls | ≤150 | ≤250 | ≤400 |
| Visible triangles | ≤150k | ≤300k | ≤500k |
| Realtime lights / shadowed | 1–3 / 0 | ≤5 / 1 | ≤6 / 2–3 |
| Shadow map res | — | 512 | 1024 (atlas) |
| MSAA | Off | 2–4× on-tile | 4× on-tile |
| Post | Merged tonemap + vignette + grain | + low-res bloom, CA | + bloom, optional upscaler |
| Fog | Analytic + ≤3 cards | + cone beams, ≤6 cards | + optional low-res volumetric |
| Avg overdraw | ≤2.0× | ≤2.5× | ≤3.0× |
| Texture memory | ≤250 MB | ≤450 MB | ≤700 MB |
| Total app footprint | ≤1.2 GB | ≤1.8 GB | ≤2.5 GB |
| Physics rate | 30 Hz | 50 Hz | 50 Hz |
| Monster AI (host) | ≤1 ms | ≤1 ms | ≤1 ms |
| Net + voice per client | ≤ ~120 kb/s down | same | same |
| Per-frame GC alloc | 0 | 0 | 0 |
| Load to match | ≤20 s | ≤15 s | ≤10 s |

---

## Open questions and evidence gaps
1. There is no free, current installed-base GPU-family split. Get it from Play Console once live.
2. There are no official iOS per-app memory limits for 3–4 GB devices. Measure `os_proc_available_memory()` on owned devices.
3. Sustained (throttled) performance data for mid/low Android phones is missing. Measure it with your own 20–30 minute loops.
4. Qualcomm Snapdragon Game Developer Guide specifics (FlexRender, LRZ) were not retrievable this pass. Re-fetch in a browser.
5. Unreal UE5 mobile forward vs deferred specifics and the current GPU-skin bone limits were not verified.
6. The 16 KB page-size Play deadline should be re-checked (the fetched page says Feb 1, 2027).
7. The Android Go threshold for 4 GB phones from Android 16 is press-reported, not confirmed from a Google primary source.

---

## Full source list

### Platform and market data
- Android distribution dashboard (Vulkan, GLES, AVP; Nov 24, 2025): https://developer.android.com/about/dashboards
- Android version share (Dec 2025, secondary): https://www.androidheadlines.com/2026/01/android-version-distribution-numbers-2025-2026-market-share.html ; https://heise.de/-11162154
- Play target API level: https://developer.android.com/google/play/requirements/target-sdk
- 16 KB page sizes: https://developer.android.com/guide/practices/page-sizes
- Apple App Store usage (iOS 26): https://developer.apple.com/support/app-store/ ; https://9to5mac.com/2026/02/13/apple-announces-ios-26-usage-numbers-heres-how-they-compare/
- iOS 27 support (secondary): https://en.wikipedia.org/wiki/IOS_27
- Counterpoint SoC share Q1 2026 (secondary): https://www.malaysianwireless.com/2026/06/mediatek-leads-smartphone-chipset-market-q1-2026/ ; https://www.counterpointresearch.com/insight/global-smartphone-apsoc-market-share-quarterly
- AnTuTu Q2 2026 Android user preference report: https://www.antutu.com/web/news/detail?id=137092
- Google GMS RAM/storage minimums (secondary): https://www.gsmarena.com/here_are_googles_new_minimum_ram_and_storage_requirements_for_android_phones-news-67387.php
- India market 2025 (secondary): https://m.gsmarena.com/vivo_led_indias_smartphone_market_in_2025_with_doubledigit_shipment_growth-news-71181.php
- StatCounter OS/vendor/resolution (secondary): https://gs.statcounter.com/os-market-share/mobile/united-states-of-america ; https://gs.statcounter.com/os-market-share/mobile/brazil ; https://gs.statcounter.com/os-market-share/mobile/india ; https://gs.statcounter.com/os-market-share/mobile/indonesia ; https://gs.statcounter.com/os-market-share/mobile/japan ; https://gs.statcounter.com/vendor-market-share/mobile/brazil ; https://gs.statcounter.com/vendor-market-share/mobile/india ; https://gs.statcounter.com/vendor-market-share/mobile/indonesia ; https://gs.statcounter.com/screen-resolution-stats/mobile/worldwide

### Devices
- Galaxy A16: https://en.wikipedia.org/wiki/Samsung_Galaxy_A16
- Galaxy A06: https://en.wikipedia.org/wiki/Samsung_Galaxy_A06
- Galaxy A36: https://www.gsmarena.com/samsung_galaxy_a36-13497.php
- Galaxy A56: https://www.gsmarena.com/samsung_galaxy_a56-13603.php
- Pixel 9a: https://www.gsmarena.com/google_pixel_9a-13478.php
- iPhone models (secondary): https://en.wikipedia.org/wiki/List_of_iPhone_models
- iPhone 17 specs: https://www.apple.com/iphone-17/specs/
- iPhone 17e specs: https://www.apple.com/iphone-17e/specs/

### Thermal evidence
- SD 8 Elite Gen 5 benchmarks: https://www.androidauthority.com/snapdragon-8-elite-gen-5-benchmarks-3600242/
- PhoneArena SD 8 Elite Gen 5 heat (via search summary; 403 on fetch): https://www.phonearena.com/news/the-snapdragon-8-elite-gen-5-is-fast-but-not-all-phones-can-handle-the-heat_id175544
- iQOO 15 stress test (vendor community): https://community.iqoo.com/in/thread/128910
- iPhone 17 Pro Max mod stress test: https://www.notebookcheck.net/iPhone-17-Pro-Max-mod-with-SSD-cooler-maintains-90-stability-in-3DMark-stress-test.1129821.0.html
- iPhone 17 Pro Max sustained test (could not extract): https://www.tomsguide.com/phones/iphones/iphone-17-pro-max-endurance-tested-does-the-new-design-actually-improve-performance

### Memory
- Android memory monitoring: https://developer.android.com/games/optimize/memory-monitoring
- iOS os_proc_available_memory: https://developer.apple.com/documentation/os/os_proc_available_memory
- iOS increased-memory-limit entitlement: https://developer.apple.com/documentation/bundleresources/entitlements/com.apple.developer.kernel.increased-memory-limit
- Apple forums report on the ~6 GB cap: https://developer.apple.com/forums/thread/834805

### GPU architecture and rendering
- Apple TBDR guidance: https://developer.apple.com/documentation/metal/tailor-your-apps-for-apple-gpus-and-tile-based-deferred-rendering
- Khronos/Arm Vulkan Samples: MSAA https://github.com/KhronosGroup/Vulkan-Samples/tree/main/samples/performance/msaa ; render passes https://github.com/KhronosGroup/Vulkan-Samples/tree/main/samples/performance/render_passes ; subpasses https://github.com/KhronosGroup/Vulkan-Samples/tree/main/samples/performance/subpasses
- Arm Mali Best Practices (guide 101897; JS-rendered): https://developer.arm.com/documentation/101897/latest/ ; blog https://developer.arm.com/community/arm-community-blogs/b/mobile-graphics-and-gaming-blog/posts/arm-mali-best-practices ; https://developer.arm.com/community/arm-community-blogs/b/mobile-graphics-and-gaming-blog/posts/p2-best-practices-mobile-game-development
- Arm PerfDoc: https://github.com/ARM-software/perfdoc
- ASTC encoder docs: https://github.com/ARM-software/astc-encoder/blob/main/Docs/FormatOverview.md ; https://github.com/ARM-software/astc-encoder/blob/main/Docs/Encoding.md
- Qualcomm Snapdragon Game Developer Guide (not readable this pass): https://docs.qualcomm.com/bundle/publicresource/topics/80-78185-2/overview.html
- Android texture compression: https://developer.android.com/games/optimize/textures

### Engines
- Unreal mobile performance guidelines: https://dev.epicgames.com/documentation/en-us/unreal-engine/performance-guidelines-for-mobile-devices-in-unreal-engine
- Unity SRP Batcher: https://docs.unity3d.com/6000.0/Documentation/Manual/SRPBatcher.html
- Unity URP light limits: https://docs.unity3d.com/6000.0/Documentation/Manual/urp/lighting/light-limits-in-urp.html
- Unity incremental GC: https://docs.unity3d.com/6000.0/Documentation/Manual/performance-incremental-garbage-collection.html
- Unity Adaptive Performance: https://docs.unity3d.com/Packages/com.unity.adaptiveperformance@5.1/manual/index.html ; https://docs.unity3d.com/Packages/com.unity.adaptiveperformance@5.1/manual/user-guide.html
- Unity Performance Testing Extension: https://docs.unity3d.com/Packages/com.unity.test-framework.performance@3.0/manual/index.html
- Unity e-book (Unity 6 edition, Oct 2024): https://unity.com/resources/mobile-xr-web-game-performance-optimization-unity-6
- Unity mobile tips: https://unity.com/how-to/mobile-game-optimization-tips-part-1 ; https://unity.com/how-to/mobile-game-optimization-tips-part-2
- Unity profiling best practices: https://unity.com/how-to/best-practices-for-profiling-game-performance
- Godot renderers: https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html
- Godot occlusion culling: https://docs.godotengine.org/en/stable/tutorials/3d/occlusion_culling.html

### Android/iOS performance APIs and delivery
- ADPF overview: https://developer.android.com/games/optimize/adpf
- ADPF Thermal API: https://developer.android.com/games/optimize/adpf/thermal
- Frame Pacing (Swappy): https://developer.android.com/games/sdk/frame-pacing
- Frame Rate API: https://developer.android.com/media/optimize/performance/frame-rate
- Android vitals rendering: https://developer.android.com/topic/performance/vitals/render
- Play Asset Delivery: https://developer.android.com/guide/playcore/asset-delivery
- Play size limits: https://support.google.com/googleplay/android-developer/answer/9859372
- iOS max build sizes: https://developer.apple.com/help/app-store-connect/reference/maximum-build-file-sizes/
- Background Assets: https://developer.apple.com/documentation/backgroundassets
- ProcessInfo.ThermalState: https://developer.apple.com/documentation/foundation/processinfo/thermalstate-swift.enum

### Talks
- PUBG Mobile GDC 2023 session page: https://gdcvault.com/play/1028709/LIGHTSPEED-STUDIOS-Developer-Summit-PUBG
- PUBG Mobile interview (PocketGamer.biz): https://www.pocketgamer.biz/interview/81247/pubg-mobile-co-developer-discusses-optimising-unreal-for-thousands-of-phone-types/
- Honor of Kings, "Practical High-Performance Rendering on Mobile Platforms", GDC 2023 (1080p60 across devices): https://www.gdcvault.com/play/1029284/Practical-High-Performance-Rendering-On

### Networking and voice
- Opus recommended settings: https://wiki.xiph.org/Opus_Recommended_Settings

### Testing infrastructure
- Firebase Test Lab Game Loop: https://firebase.google.com/docs/test-lab/android/game-loop
- AWS Device Farm: https://docs.aws.amazon.com/devicefarm/latest/developerguide/welcome.html
