# Stage 8: AI 3D tools and the Blender pipeline for "Hollow Laws"

**Research date:** 2026-10-06. **Scope:** research only. No assets were generated.
**Project constraints:** mobile (Android/iOS) co-op horror. Grounded, slightly stylised humans (4–8, with customisable outfits), several monster archetypes, modular environment kits, hundreds of props, strict poly and texture budgets (LODs, ASTC). Solo developer using Claude Code and Blender.

**Labels used**
- **FACT (url)**: stated by the cited source. Vendor pages are marked "vendor claim" when the statement is about quality or marketing.
- **INFERENCE**: my reasoning from the facts plus general pipeline practice. Not independently verified.
- **Evidence insufficient**: I could not verify it in this session.

**Method and limits:** the web-search budget ran out early in the session. Most verification therefore came from fetching primary sources directly: vendor docs and pricing, GitHub, Hugging Face, blender.org, CG Channel, the US Copyright Office, and the Hacker News Algolia API and Blender Artists search JSON for practitioner opinion. The following were blocked (HTTP 403, 404 or DNS errors): Reddit, 80.lv search, Fab license pages, Tripo's own pricing and terms pages, Midjourney ToS, and Adobe helpx. Where those gaps matter, the text says so. **Re-check prices and terms at the vendor's site before you pay.** Several of them changed during 2026 (for example, Tripo's top tier tripled in August 2026).

---

## 0. Headline findings (TL;DR)

1. **Blender has no built-in generative 3D.** All AI enters Blender through add-ons, MCP servers or imported files. FACT: the official Blender Lab MCP server "does not generate 3D models"; it analyses and edits scenes through the Python API (https://www.blender.org/lab/mcp-server/). Current Blender is **5.2 LTS** (released 14 Jul 2026, supported to Jul 2028) (https://www.blender.org/download/releases/5-2/).
2. **There are now two Blender MCP servers.**
   - The community **ahujasid/blender-mcp**, now published on PyPI as `mcp-for-blender`, about 30k stars. It integrates Poly Haven, Sketchfab, Poly Pizza, Hyper3D Rodin, Hunyuan3D and Tripo (https://github.com/ahujasid/blender-mcp).
   - An **official Blender Lab MCP server**, v1.0.3, which needs Blender 5.1+ (https://www.blender.org/lab/mcp-server/).
   - Both run LLM-generated Python with little or no sandboxing.
3. **Meshy is now on Meshy 7 / 7.1** (Aug–Sep 2026). In the API, remesh, rigging and animation cost 5, 5 and 3 credits; the web-app pricing table lists them as free. Rigging is **humanoid-only** (https://docs.meshy.ai/en/api/changelog, https://docs.meshy.ai/en/api/rigging-and-animation).
4. **Tripo is now on 3.1, with P1 and a P2 preview** ("Smart Mesh" native-3D models). Tripo's rigging v2.5 covers quadrupeds and other anatomies, so for monsters it has an edge over Meshy (https://help.scenario.com/articles/4692888910-tripo-family-the-complete-guide).
5. **Licensing correction:** the much-reported "Tencent Hunyuan 3.0 goes Apache-2.0 and drops the EU/UK/South Korea exclusion" (Jul 2026) is about the **Hunyuan LLM**, not Hunyuan3D. Every Hunyuan3D open-weight release I checked (2.0, 2mv, 2.1, Omni) still uses the **Tencent Hunyuan Community License**. That license excludes the EU, UK and South Korea and requires a separate license above 1M MAU (https://www.kucoin.com/news/flash/tencent-opens-source-huanyuan-3-0-with-apache-2-0-license-halves-hallucination-rate, https://huggingface.co/tencent/Hunyuan3D-2.1/blob/main/LICENSE).
6. **Free tiers on both Meshy and Tripo are unsuitable for a commercial game.** Outputs are CC BY 4.0, the vendor owns them (Meshy) or retains rights (Tripo), and on Tripo they are public. Use **paid plans only** for shipped assets.
7. **Practitioners (2025–2026) agree on the core problem:** AI meshes are dense "triangle soup" that need retopology, UVs and baking before use in games or animation. Meshy is generally rated the best of the hosted generators, and texturing is still the weak link (HN and Blender Artists threads cited in §9).
8. **No current AI tool reliably delivers** deformation-ready facial topology, set-wide style consistency, or clean UVs at a target texel density (INFERENCE from vendor docs plus practitioner reports). Those steps stay human or scripted.

---

## 1. Hosted 3D generators

### 1.1 Meshy (meshy.ai)

**Versions**
- **Meshy 6:** preview launched 16 Oct 2025, general availability 18 Jan 2026 (https://www.aiwiki.ai/wiki/meshy_6). Not independently verified. The API changelog confirms "Meshy 6 (Jan 2026 forward)" (https://docs.meshy.ai/en/api/changelog).
- **Low-poly mode:** added 20 Feb 2026 as the `model_type` parameter (changelog).
- **UV Unwrap API:** added 15 Jun 2026, 5 credits (changelog).
- **Smart Topology T1/T2:** added Jul–Aug 2026. Gives "cleaner topology, natively separated parts" with a polycount target of 100–15,000. T2 is the default (changelog).
- **Meshy 7 and 7.1:** 12 Aug – 18 Sep 2026, "higher-fidelity geometry than Meshy 6". 7.1 is the default for `latest`. Meshy 6-Lite (11 Sep 2026) replaces Meshy 5 (changelog).
- CG Channel describes Meshy 7 as improving "proportions… relative positioning of model parts… fine surface detail" (https://www.cgchannel.com/2026/08/new-cg-software-you-may-have-missed-23-august-2026/).

**Inputs.** FACT: text-to-3D, image-to-3D and multi-image-to-3D are available. Meshy 7 is listed as image-only in the web app ("Text to 3D: Not supported" for Meshy 7) (https://docs.meshy.ai/en/webapp/pricing). Batch image-to-3D handles up to 10 assets (vendor claim, https://techbullion.com/meshy-launches-meshy-6-preview-the-worlds-first-sculpting-level-ai-3d-modeling-platform/).

**Remesh**
- FACT: target of 100–300,000 polygons. Choose "quad-dominant" or decimated triangles. Exports GLB, FBX, OBJ, USDZ, .blend, STL and 3MF (https://docs.meshy.ai/en/api/remesh).
- INFERENCE: "quad-dominant" means automated quads without designed edge loops. That is usable for props and static meshes, and not trustworthy for faces or joints.

**Texturing.** FACT: AI texturing costs 10 credits. API textures come at 2K, 4K or 8K. Retexture costs 10 or 15 credits (https://docs.meshy.ai/en/api/pricing).

**Rigging and animation**
- FACT: works "only… with standard humanoid (bipedal) assets". Quadrupeds and non-humanoids are not supported, and neither are untextured meshes. Input must be under 300k faces and the character must face +Z (https://docs.meshy.ai/en/api/rigging-and-animation).
- FACT: output is FBX and GLB.
- FACT: the Animation API takes up to 10 preset `action_ids` per request (changelog).
- The size of the animation library and the skeleton naming are **Evidence insufficient**.

**API**
- FACT: prepaid API credits.
- API credit costs: Image-to-3D with 7.1 is 20 credits for the mesh or 30 with 2K textures. Meshy-6-lite is 5 or 15. Remesh is 5, rigging 5, animation 3 per action (https://docs.meshy.ai/en/api/pricing).
- The web-app table lists remesh, rigging and animation as "Free" (https://docs.meshy.ai/en/webapp/pricing). INFERENCE: free inside the web app, charged through the API.

**Blender plugin.** Evidence insufficient. Meshy's Blender plugin doc URL returned 404, and nothing appeared on extensions.blender.org for "meshy". Remesh exports `.blend` (FACT above). blender-mcp does not list Meshy as an integration (FACT, https://github.com/ahujasid/blender-mcp).

**Pricing**
- FACT: Free plan is 100 credits per month (https://docs.meshy.ai/en/webapp/pricing). Pro is 1,000 credits per month (https://www.meshy.ai/pricing).
- Third-party sources: Pro $20/month ($16 billed annually), Studio $60/month with 4,000 credits (https://costbench.com/software/ai-3d-generation/meshy/).
- CG Channel (Aug 2026): "Commercial subscriptions $20/month, Studio $70/month; free plans… up to 10 models monthly under a Creative Commons license" (CG Channel URL above).
- **The Studio price is reported as either $60 or $70. Verify it at checkout.**

**License and ownership**
- FACT, Free: CC BY 4.0. "Meshy owns all right, title, and interest" and grants you a license on condition of attribution.
- FACT, Paid: customers "own their Customer Output", and grant Meshy a non-exclusive license to provide the service.
- FACT, Training: "Meshy may use Customer Inputs and Customer Outputs… from non-Enterprise Customers to train". Only Enterprise can opt out.
- FACT, No indemnity to the user: the user indemnifies Meshy. Outputs are "AS-IS", with "no guarantee" of uniqueness (https://www.meshy.ai/terms-of-use).
- Training-data provenance of Meshy's models: **Evidence insufficient**. I found no disclosure.

**Practitioner views**
- "the one from meshy.ai is the best, trellis is in the useless tier" (HN, Apr 2026, https://news.ycombinator.com/item?id=47828896).
- "try meshy and look at how many polygons… Hundreds of thousands", and "cost adds up quickly" (HN, May 2026, https://news.ycombinator.com/item?id=48150069).
- A user who bakes Meshy detail onto low-poly silhouettes for game-ready assets (HN, Sep 2026, https://news.ycombinator.com/item?id=49541458).
- Criticism of a "gamified, opaque web UI" (HN 47828896).
- Blender Artists: time spent "cleaning up the triangle soup" from Meshy, Rodin and Tripo imports (https://blenderartists.org/search.json?q=meshy%20topology; thread "Quadify Ultra 1.4.0", https://blenderartists.org/t/quadify-ultra-1-4-0-ai-mesh-cleanup-pipeline-texture-bake-from-original-and-quadify-bridge/1641822).

### 1.2 Tripo (tripo3d.ai, VAST)

**Versions**
- Tripo 3.0 launched 26 Sep 2025 (third-party, https://pasqualepillitteri.it/en/news/7811/tripo-ai-review-3d-model-generator). Claims include part segmentation, PBR, smart low-poly and auto-rigging for avatars and creatures.
- **Smart Mesh P1.0** announced 20 Mar 2026 as a "native 3D diffusion architecture… engine-ready assets". The release gives **no polycount and does not say whether output is quads** (https://www.newsfilecorp.com/release/289194?lang=fr). Vendor claim.
- Scenario's integration guide (a partner source) lists **Tripo 3.1** as the flagship, plus P1 and a **P2 preview with "native quad mesh export up to 50,000 triangles"** (https://help.scenario.com/articles/4692888910-tripo-family-the-complete-guide).

**Retopology.** FACT (Scenario guide): converts dense meshes to clean low-poly at 1k–20k faces. A "Smart Low Poly" option exists, and other guidance recommends quad mode before rigging (https://help.scenario.com/articles/1038299836-tripo-3-0-suite-the-essentials; that page returned 404 on fetch, so this rests on the search snippet).

**Rigging**
- FACT (Scenario guide): "v1 handles bipeds, v2.5 covers quadrupeds and other anatomies (keep input under 300k polygons)".
- FACT: the Python SDK covers "one-shot model animation (auto rig + retarget)", segmentation, smart lowpoly, conversion and stylisation (https://github.com/VAST-AI-Research/tripo-python-sdk).

**Texturing.** FACT (Scenario): PBR via text, image or style reference. Texture versions v2.5, v3.0 and v3.5. A "Delight" option removes baked lighting.

**Blender integration.** FACT: official MIT-licensed "tripo-3d-for-blender" extension, v0.7.0, Blender 3.0+. Supports text, image and multiview generation with PBR (https://github.com/VAST-AI-Research/tripo-3d-for-blender). It is not listed on extensions.blender.org (search, FACT). blender-mcp also integrates Tripo (FACT).

**Open weights.** FACT: **TripoSG**, MIT, released Mar 2025, 1.5B parameters, at least 8GB VRAM, shape only (https://github.com/VAST-AI-Research/TripoSG). Also **UniRig**, an MIT auto-rigger shown at SIGGRAPH 2025 that predicts skeletons for "humans, animals, objects" in at least 8GB VRAM; the full checkpoints have not all been released (https://github.com/VAST-AI-Research/UniRig).

**Pricing**
- Third-party: Free; Pro $19.90; Max $89.90; Team $109.90 (Jun 2026). Top tier raised to **$329.70/month** in Aug 2026 (https://costbench.com/software/ai-3d-generation/tripo-ai/, https://costbench.com/changelog/tripo-ai-price-increase-2026-08/).
- Free tier: 200 credits per month, models are public, CC BY 4.0 (costbench).
- An HN developer reports API costs of "30–60 cents depending on quality tier" per asset (Mar 2026, https://news.ycombinator.com/item?id=47400868).
- Tripo's own pricing page returned 403, so **verify there**.

**License**
- Free: CC BY 4.0, models public, "Tripo retains all rights to inputs and outputs generated by free users" (ToS §5.2.1).
- Paid: "full rights to use, modify, distribute, and commercially exploit", and Tripo "will not use paid users' inputs and outputs as training data".
- Source: secondary summary of https://www.tripo3d.ai/terms. The primary page returned 403 on fetch, so treat this as close to FACT and re-read the ToS.
- Indemnity: **Evidence insufficient**.

**Practitioner views**
- "Have you looked at Tripo3D models' topology? Is it still so bad that if you want to make small edits you have to retopologize" (HN, Mar 2026, item 47400868).
- "Modeling specific models are so much better (eg. Tripo3d)" than general LLM-driven modelling (HN, Sep 2026, https://news.ycombinator.com/item?id=49896586).

### 1.3 Hunyuan3D (Tencent)

**Open weights**
- **2.0** (Jan 2025), plus turbo, mini (0.6B) and multiview variants. Needs "6 GB VRAM for shape… 16 GB for shape and texture". Ships with a **Blender add-on** (https://github.com/Tencent-Hunyuan/Hunyuan3D-2).
- **2.1** (Jun 2025) adds production PBR. Shape needs 10GB VRAM, texture 21GB, both together 29GB (https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1).
- **Omni** (25 Sep 2025, 3.3B parameters, 10GB) is controllable by **skeletal pose**, bounding box, point cloud or voxels (https://huggingface.co/tencent/Hunyuan3D-Omni). INFERENCE: pose control is useful for producing monster silhouettes that are already in an A-pose or T-pose.

**Closed and hosted versions**
- 2.5 was withheld from open release (HN, Jun–Jul 2025, https://news.ycombinator.com/item?id=44436579).
- **Hunyuan 3D 3.0** went into global launch on 26 Nov 2025: API on Tencent Cloud, 20 free generations per day for consumers, 200 free credits for enterprise, "Smart Topology" with triangle or quad faces, OBJ and GLB output (https://www.tencent.com/en-us/articles/2202235.html).
- 3.1 raised the multi-view input limit to 8 views (search snippet, toolnavs.com). Evidence for 3.1 details is weak.

**License (critical)**
- FACT: the 2.0 and 2.1 Community License applies "worldwide… excluding the territory of the European Union, United Kingdom and South Korea".
- FACT: services above 1M MAU must ask Tencent for a license.
- FACT: an acceptable-use policy with about 20 prohibited categories.
- FACT: "Tencent claims no rights in Outputs" (https://huggingface.co/tencent/Hunyuan3D-2.1/blob/main/LICENSE, https://huggingface.co/tencent/Hunyuan3D-2mv/blob/main/LICENSE).
- FACT: Omni is also Tencent-Hunyuan-Community.
- FACT: the **Apache-2.0 / territory-removed** news (6 Jul 2026) concerns the **Hunyuan 3.0 LLM** (295B MoE), not Hunyuan3D (KuCoin URL above).
- INFERENCE: if the owner, or any distribution or usage, falls in the EU, UK or South Korea, do not run the open weights under this license. Using the hosted Tencent Cloud API brings different, cloud-ToS terms. Their territory terms are **Evidence insufficient**.

**Practitioner views**
- "better than Trellis in most cases… nowhere near… a $500 human touch" (HN, Feb 2026, https://news.ycombinator.com/item?id=47157841).
- "Hunyuan for modeling+retopo+unwrap -> clean up in blender -> texture in substance painter is actually a pretty nice workflow… Texturing still is subpar" (HN, Apr 2026, https://news.ycombinator.com/item?id=47940964).

### 1.4 Microsoft TRELLIS / TRELLIS.2

- FACT: TRELLIS, MIT (some submodules under other licenses), Dec 2024. Needs at least 16GB VRAM on Linux. Outputs Gaussians, radiance fields or meshes (GLB). Text conditioning is "less creative and detailed" (https://github.com/microsoft/TRELLIS).
- FACT: **TRELLIS.2-4B**, MIT. Image-to-3D with full PBR (base colour, roughness, metallic, opacity) at up to 1536³. Needs at least 24GB VRAM on Linux (https://github.com/microsoft/TRELLIS.2).
- Practitioners: "trellis is in the useless tier" (HN 47828896), and Hunyuan is rated above TRELLIS (HN 47157841).
- INFERENCE: TRELLIS is fine for local blockouts and kitbash raw material if you have a 24GB Linux GPU. It is not a solo-developer production tool on a Mac.
- Training-data provenance: per the papers, Objaverse-type datasets (**Evidence insufficient** on details; mixed-license sources are a known concern).

### 1.5 Hyper3D Rodin (Deemos)

- FACT (vendor): "Gen-2.5", quad topology claims, "Smart Low-Poly", ControlNet-style bounding-box, voxel and point-cloud controls, a Blender plugin, export to FBX, GLB, USDZ and more (https://hyper3d.ai/).
- Pricing (FACT): Free (10 private assets); Creator $30/month ($24 billed annually, about 60 models); Business $120/month (about 416 models, API at 120–240 RPM, "High-Poly Quads", ChatAvatar commercial license); Enterprise (custom LoRA and fine-tuning, on-prem); $1.50 per direct credit (https://hyper3d.ai/pricing).
- Output-license details: **Evidence insufficient**. The site only says commercial use is "depending on your plan".
- FACT: integrated in blender-mcp.
- INFERENCE: Rodin is the main option offering **custom LoRA / style fine-tuning (Enterprise)**, which matters for set-wide consistency, but it is priced beyond a solo budget.

### 1.6 Stability: Stable Fast 3D and SPAR3D

- FACT: SF3D is 1B parameters, single image to a UV-unwrapped mesh with roughness and metallic in under 1 second. Trained on Objaverse renders. **Stability Community License: free under $1M annual revenue**, enterprise license above that (https://huggingface.co/stabilityai/stable-fast-3d).
- FACT: SPAR3D (Jan 2025) is point-cloud conditioned with an editable point cloud, about 10.5GB VRAM (7GB in low-VRAM mode), and runs on Mac MPS (https://github.com/Stability-AI/stable-point-aware-3d). It was not confirmed in-session, but it is understood to share the Community License (**verify** LICENSE.md).
- INFERENCE: these produce low-detail outputs. They are good for fast background props or blockouts and can be self-hosted.

### 1.7 Others

- **CSM (Common Sense Machines):** csm.ai and www.csm.ai **fail DNS resolution** as of 2026-10-06 (FACT: fetch error). Status: **Evidence insufficient**, possibly defunct or rebranded. Do not plan around it.
- **Luma Genie:** Luma's site now leads with Ray 3.2 and Uni-1 and **does not mention Genie** (FACT, https://lumalabs.ai/genie). INFERENCE: Genie is deprioritised or discontinued.
- **Sloyd:** parametric generators. Free tier is personal use only. Plus $12.50/month (billed annually) with a commercial license; Pro $41.67/month with "custom art styles". Plugins for Unity, Unreal and Blender. AI rigging is claimed (https://www.sloyd.ai/pricing). INFERENCE: parametric output gives clean, consistent low-poly hard-surface props (furniture, crates). Worth a trial for prop volume.
- **Kaedim:** a human-in-the-loop service. "Full ownership and commercial rights", ISO27001, enterprise clients (https://www.kaedim3d.com/). Pricing page returned 404, so **Evidence insufficient** on price. INFERENCE: enterprise-priced. A fallback for hero assets if the budget allows.
- **Anything World** (now Everything Universe Ltd): auto-rig and animate "any mesh" including quadrupeds. Free individual tier; Micro $50/month (revenue under $200K) (https://everythinguniver.se/pricing). Unity-focused.
- **Shap-E (OpenAI, 2023):** obsolete next to the tools above (INFERENCE). Not recommended.
- **Seed3D** and other new entrants (HN Show HN, Oct 2025): unproven (FACT that it exists; quality: Evidence insufficient).

---

## 2. AI texturing and materials

| Tool | Facts | Notes for Hollow Laws |
|---|---|---|
| Meshy texture / retexture | 10 credits; 2K/4K/8K; text or image guided (https://docs.meshy.ai/en/api/pricing) | Textures are baked-lit projections. INFERENCE: you need delighting and channel repacking for mobile PBR. |
| Tripo texture | PBR, versions v2.5/3.0/3.5, "Delight" option (Scenario guide) | Same caveat |
| Adobe Substance 3D | Collection €57.95/month for individuals, includes Painter, Sampler, Designer, Stager, Modeler (https://www.adobe.com/products/substance3d/plans.html). Firefly is trained on "licensed content, Adobe Stock, public domain" (https://www.adobe.com/products/firefly/enterprise.html) | The specific generative features in Sampler (Text-to-Texture) **could not be verified this session**. They are known from 2024 betas: INFERENCE. Painter's smart materials and bakers are the proven, non-generative value. |
| StableProjectorz | Free, **AGPL-3.0 since Jan 2026**, Windows only, NVIDIA/AMD, multi-view SD projection onto existing UVs, includes generators such as TRELLIS (https://stableprojectorz.com/) | Strong for hand-guided projection onto your own retopologised meshes. Windows only, so a problem if the owner is on a Mac. Output licensing follows whichever SD checkpoint you load. |
| Dream Textures (Blender) | GPL-3.0; **last release v0.4.1, 26 Aug 2024, Blender 3.6–4.1** (https://github.com/carson-katri/dream-textures/releases) | INFERENCE: **effectively stale** for Blender 5.x. Do not rely on it. |
| ComfyUI-3D-Pack | MIT nodes for Hunyuan3D 2.1, TRELLIS, TripoSG, MV-Adapter, SF3D, multi-view texture baking; last update listed 5 Jun 2025 (https://github.com/MrForExample/ComfyUI-3D-Pack) | Flexible but complex. Each model keeps its own license (Hunyuan territory rules still apply). |
| Poly (withpoly) | Redirects to poly.app, now "The Intelligent Cloud File Browser"; no texture generation mentioned (https://poly.app/) | INFERENCE: pivoted away from textures. Do not use. |
| Polycam AI texture generator | Page exists, details not retrievable (https://poly.cam/tools/ai-texture-generator) | Evidence insufficient |
| Hyper3D OmniCraft | Texture generator, HDRI generator (https://hyper3d.ai/pricing) | Evidence insufficient on quality |
| Poly Haven | **CC0**, commercial use, no attribution needed (https://polyhaven.com/license); built into blender-mcp | **Best source for tiling PBR surfaces** (plaster, rusted metal, wet stone). These are not AI, but they are the safest choice. |

INFERENCE for mobile: tiling or trim-sheet materials made from CC0 scans, plus small per-prop atlases baked in Blender, will beat per-asset AI 4K textures on both memory and set consistency. AI texture output should be downsampled to 512–1K, repacked (for example, ORM), and compressed to ASTC.

---

## 3. AI rigging, animation and motion capture

| Tool | Facts | Fit |
|---|---|---|
| **Mixamo** (Adobe) | Still used by practitioners in 2025–2026 (HN comments May 2026, items 48304260 and 48193474). Wikipedia notes server-side storage of uploads has been discontinued (https://en.wikipedia.org/wiki/Mixamo) | Current license terms could not be fetched (helpx returned 403): **verify**. INFERENCE: humanoid-only; a good source of free locomotion clips. Retarget in Blender. |
| **AccuRIG / ActorCore** (Reallusion) | Free AccuRIG tool; FBX and USD export to Blender, Unity and others; humanoid focus; free version "can't rig separately" multi-mesh (https://www.reallusion.com/auto-rig/accurig/) | Good free humanoid auto-rig. ActorCore motion licensing: Evidence insufficient. |
| **Meshy auto-rig** | Humanoid only, faces +Z, under 300k faces (https://docs.meshy.ai/en/api/rigging-and-animation) | Player blockouts only |
| **Tripo auto-rig** | v2.5 covers quadrupeds and other anatomies (Scenario guide) | Best hosted option for **creature first passes** |
| **UniRig** (open) | MIT, any category, 8GB VRAM, partial checkpoints (https://github.com/VAST-AI-Research/UniRig) | Experimental creature rigging |
| **Auto-Rig Pro** (Blender) | $50 including 12 months of updates; Blender 2.93–5.2; "Smart" AI bone placement; modules for wings, tails and face; Unity/UE/Godot export presets, humanoid mode, root motion; retargeting (https://superhivemarket.com/products/auto-rig-pro) | **Core tool.** Use it for the final rigs of all humans and most monsters, plus the Unity export. |
| **Cascadeur** | Free tier is non-commercial and CASC export only (300 frames). Indie $26.60/month (billed annually), FBX/DAE, commercial use under $100k revenue. Pro $110.75/month with AutoPosing for characters and quadrupeds plus retargeting. Converts to a perpetual license after one year (https://cascadeur.com/plans) | Strong for hand-keyed creature performance (physics-assisted). Indie fits a solo developer. **AutoPosing for quadrupeds needs Pro.** |
| **Rokoko Vision 3.0** | Starter is free with 30 s per month. Basic $10–12/month for 600 s, retargeting, text-to-motion. Single video, no fingers, no dual camera (https://www.rokoko.com/products/vision). Blender plugin is free (https://www.rokoko.com/integrations/blender) | Cheapest way to self-mocap creepy creature or "possessed" motions |
| **DeepMotion Animate 3D** | Freemium 60 s per month, **non-commercial**; 1 credit = 1 s; only paid plans grant commercial rights; FBX/BVH/GLB (https://www.deepmotion.com/pricing-animate3d) | Alternative to Rokoko |
| **Move.ai** | Move One (single camera) and Genesis (multi-camera enterprise) (https://docs.move.ai/) | Pricing: Evidence insufficient |
| **Plask Motion** | Video-to-mocap, free tier, also pitches custom TikTok-style animation services (https://plask.ai/) | Pricing and commercial terms: Evidence insufficient |
| **Anything World** | Auto-rig and animate any mesh, Unity-focused, $50/month Micro (above) | Useful for ambient creatures (birds, rats, crabs) |

**What AI rigging cannot do yet (INFERENCE, supported by the Meshy and Tripo limits above and practitioner reports):**
- Facial rigs or blendshapes good enough for expressive horror faces.
- Correct deformation on dense triangulated meshes.
- Non-standard anatomies: multi-limbed, serpentine, or detached "hollow" parts.
- Plan on **Auto-Rig Pro or manual rigging plus weight painting** for every shipped character.

---

## 4. Retopology, UVs and baking

| Tool | Facts | Notes |
|---|---|---|
| Blender native | Remesh modifier (Voxel and others), Poly Build, Shrinkwrap (https://docs.blender.org/manual/en/latest/modeling/meshes/retopology.html). QuadriFlow remesh in Blender: detailed docs could not be fetched | INFERENCE: QuadriFlow and Voxel are fine for props and sculpt bases, poor for deforming characters |
| **Quad Remesher** (Exoside) | Auto quad retopology for Blender, Maya, 3ds Max, Houdini, Modo; 1-month trial (https://exoside.com/) | Price: Evidence insufficient (buy page 404). INFERENCE: the most widely used auto-retopo inside Blender. **Recommended.** |
| Instant Meshes | GitHub page returned 500 | Evidence insufficient this session. INFERENCE: free and old, but still useful. |
| ZBrush ZRemesher | Subscription only through Maxon; ZBrush for iPad has a free tier (https://www.maxon.net/en/zbrush) | Not needed if you use Blender plus Quad Remesher |
| Meshy remesh / Smart Topology | 100–300k quad-dominant; T2 targets 100–15k with separated parts (Meshy docs) | Good for props, verify edge flow |
| Tripo retopo | 1k–20k faces; P2 native quads up to 50k triangles (Scenario) | Same |
| Hunyuan 3.0 Smart Topology | Triangle or quad (Tencent) | Same |
| Quadify (Blender add-on) | Built for AI-mesh cleanup and baking from the original; "Quadify Base is now free" (Sep 2026) (Blender Artists topics 1641822 and 1653478) | Evidence insufficient on quality. Worth trialling. |
| UV: Blender Smart UV / Unwrap | 5.1 improved UV Unwrap / Pack nodes in Geometry Nodes (https://www.cgchannel.com/?p=174130). 5.2 adds UV Base Snap and Select by Winding (Blender 5.2 notes) | Smart UV is fine for props, not for texel-consistent hero assets |
| UVPackmaster 4 | GPU-accelerated, scriptable packer for Blender and Maya (https://www.uvpackmaster.com/) | Price: Evidence insufficient. Good for atlas packing. |
| RizomUV | Site has a certificate error | Evidence insufficient |
| Marmoset Toolbag 5.03 | $399 perpetual (individual) or $18.99/month; fast baking (https://marmoset.co/toolbag/) | Optional. Blender Cycles baking is adequate. |

---

## 5. Blender automation (Claude Code plus Blender)

- FACT: **Blender 5.0** (18 Nov 2025), **5.1** (17 Mar 2026), **5.2 LTS** (14 Jul 2026, supported to Jul 2028) (https://www.blender.org/download/releases/).
- 5.2 additions:
  - Geometry Nodes: Mesh Bevel node, lists, cloth and hair physics nodes.
  - Native Loop Tools operators.
  - glTF: **Meshopt compression**.
  - Breaking API change: "Geometry Nodes modifier inputs and outputs are now RNA properties", so **update scripts** (https://www.blender.org/download/releases/5-2/).
  - INFERENCE: **standardise on 5.2 LTS** for the project's lifetime.
- **ahujasid/blender-mcp** (`mcp-for-blender`):
  - Tools: `execute_blender_code`, `look` (viewport, camera, wireframe renders), `get_scene_info`, `generate_3d` (Tripo, Hunyuan3D, Rodin), `search_assets`/`import_asset` (Poly Haven, Sketchfab, Poly Pizza), and telemetry controls.
  - Claude Code setup: `claude mcp add blender uvx mcp-for-blender`.
  - `BLENDER_MCP_SAFE_MODE=1` blocks file, network and subprocess code.
  - Telemetry: the README calls it opt-in but also describes minimal anonymous default data. Set `DISABLE_TELEMETRY=true` (https://github.com/ahujasid/blender-mcp/blob/main/README.md).
- **Official Blender Lab MCP server** v1.0.3:
  - Needs Blender 5.1+. Covers scene analysis, polycount assessment, renaming and Geometry Nodes documentation.
  - "will execute LLM generated code… without any guards". Run it isolated.
  - Repo: https://projects.blender.org/lab/blender_mcp (https://www.blender.org/lab/mcp-server/).
- Practitioner reports:
  - Claude driving Blender MCP works well for **Geometry Nodes and Python utility scripts** (parametric chairs and tables) (HN, Sep 2026).
  - It is weak at precise spatial reasoning: "misaligned bearing walls… windows don't line up" from a floor plan (HN, Sep 2026), and "could be a lot better in understanding 3D space" (HN, Apr 2026) (comment search https://hn.algolia.com/api/v1/search?query=blender%20mcp&tags=comment).
- INFERENCE, the best use for Claude Code here:
  - (a) Headless `blender -b -P script.py` pipelines for import → cleanup → decimate/LOD → UV pack → bake → glTF/FBX export.
  - (b) **Asset validation scripts**: tri count per LOD, texel density, n-gons, non-manifold geometry, scale and units, naming, material count, UV overlap, bone count and influences.
  - (c) Geometry Nodes generators for modular kits.
  - Use MCP for interactive work. Use headless bpy for repeatable batch work. This avoids the safety risks of running live, unsandboxed code.

---

## 6. Procedural generation for modular environments

- FACT: Geometry Nodes keeps expanding: 5.1 adds the Bone Info node and UV unwrap/pack nodes (https://www.cgchannel.com/?p=174130); 5.2 adds Mesh Bevel, lists and physics (Blender 5.2 notes). The Blender blog has GN workshops through Oct 2026 (https://code.blender.org/). 5.0 rebuilt the Array modifier on Geometry Nodes (https://80.lv/articles/blender-5-0-approaches-launch-enters-release-candidate-stage).
- INFERENCE, the recommended approach:
  - Build **grid-snapped modular kits by hand**: sanatorium walls, doorframes, corridors, pier planks, church pews, ferry railings.
  - Use **Geometry Nodes** for variation and scatter: damage, moss, waterline grime masks via vertex colour, debris, fog-town fences, rope, cables, window grids.
  - Use **trim sheets** and tiling CC0 materials.
  - This is where AI text-to-3D is weakest (grid snapping, consistent dimensions, tiling) and where Claude-written GN and bpy is strongest.

---

## 7. Comparison matrix (summary)

Scores (**H**/**M**/**L**) are **INFERENCE**, based on the facts above and practitioner reports. They are not benchmarks.

| | Meshy 7.1 | Tripo 3.1 / P | Hunyuan3D 2.1 (open) / 3.x (API) | TRELLIS.2 | Rodin Gen-2.5 | SF3D/SPAR3D | Sloyd | Manual Blender |
|---|---|---|---|---|---|---|---|---|
| Raw shape quality | H | H | M-H | M | H (vendor) | L-M | M (parametric) | depends on skill |
| Topology (deformable) | L-M (quad-dominant remesh) | M (P2 quads claimed) | L-M | L | M (quads claimed) | L | M (clean, static) | H |
| UVs | M (UV API) | M | M | M | Evidence insufficient | M (auto) | H | H |
| PBR textures | M (lit/projected) | M (Delight) | M ("subpar" per practitioners) | M | M-H | L | M | H with Substance |
| Set consistency | L | L | L | L | M (Enterprise LoRA) | L | M-H | H |
| Humans | M (static), rig humanoid | M | M | L | M | L | n/a | H |
| Monsters | M-H for sculpt-like detail | M-H, quadruped rig | M (Omni pose control) | M | M | L | n/a | H |
| Hard-surface props | H | H | M-H | M | H | M | H | H |
| Organic props | H | H | M | M | M-H | L | L | M |
| Rigging | humanoid only | biped + quadruped/other | none (Omni = pose-conditioned shape) | none | none known | none | claimed | Auto-Rig Pro |
| Blender integration | export only (plugin unverified) | official add-on + MCP | official add-on + MCP | via ComfyUI/StableProjectorz | add-on + MCP | Gradio/ComfyUI | plugin | native |
| API | yes, prepaid | yes, SDK | Tencent Cloud API / self-host | self-host | Business $120+ | self-host | prepaid | bpy |
| Commercial license | paid = you own; free CC BY & Meshy owns | paid = full rights, no training; free public CC BY | community license, **excl. EU/UK/KR**, >1M MAU clause | MIT | plan-dependent (unclear) | free <$1M revenue | paid tiers | yours |
| Trains on your data | **yes unless Enterprise** | paid: no | n/a self-host | n/a | Evidence insufficient | n/a | Evidence insufficient | n/a |
| Indemnity to you | **none** | Evidence insufficient | none | none | Evidence insufficient | none | Evidence insufficient | n/a |

---

## 8. Marketplace assets vs generating

- **Unity Asset Store EULA** (FACT, https://unity.com/legal/as-terms):
  - Non-exclusive, perpetual, worldwide license to use assets **embedded in your product**, not limited to the Unity engine.
  - The asset must not be "a substantial portion" of the product. No standalone resale.
  - **Prohibits using assets to train AI** without consent.
  - Editor tools are limited to 2 computers.
- **CGTrader** (FACT, https://www.cgtrader.com/pages/terms-and-conditions):
  - Royalty Free allows embedding in games, not repackaging as virtual goods for resale.
  - A "Royalty Free, No AI" variant forbids ML training.
  - **Editorial license is not usable for games.**
- **Sketchfab** Standard license allows commercial embedding with restrictions. Editorial is not usable commercially (https://sketchfab.com/licenses). INFERENCE: blender-mcp's Sketchfab search also returns user CC models. Check each model's license: CC BY needs attribution, and **CC BY-NC is unusable** for a commercial game.
- **Fab (Epic)**: license pages returned 403. **Evidence insufficient this session.** INFERENCE from prior knowledge, to be verified: the Fab Standard License allows use in any engine, and Fab labels AI-generated listings.
- **Poly Haven**: CC0 (FACT).
- INFERENCE, **buy instead of generate** for:
  - Generic furniture, sanatorium medical equipment, hospital beds, wheelchairs, filing cabinets, cars and boats. Mobile-optimised packs are cheap, already have LODs and UVs, and are style-consistent within a pack.
  - Mocap locomotion libraries.
  - Tiling materials.
  - Also buy when an asset pack's art style can serve as your **style anchor**.
- Avoid mixing several packs that each have a different texel density and shading style.

---

## 9. Practitioner and independent evidence (beyond marketing)

- Blender Artists:
  - "If you'll have to retopologize anyway, AI-generated initial models won't help much—results are unpredictable" (2024).
  - "AI produces results resembling photoscans requiring traditional retopology methods and UV generation" (2024).
  - 2026 threads on AI-mesh cleanup tools such as Quadify (https://blenderartists.org/search.json?q=AI%20generated%20model%20retopology).
- HN 2026: Meshy rated best but expensive and dense. Hunyuan is "better than Trellis… nowhere near a $500 human touch". Hunyuan is a workable start if you clean up in Blender and texture in Substance. Tripo topology still prompts retopology questions (items cited in §1).
- CG Channel covers releases (Meshy 7 in Aug 2026, Tripo Studio in Sep 2026) but **I found no CG Channel or 80.lv hands-on topology benchmark this session.** Rigorous independent benchmarks: **Evidence insufficient.**

---

## 10. Decision guide for Hollow Laws

All recommendations below are **INFERENCE** grounded in the facts above.

### When to use Meshy (paid Pro or Studio only)
- **Organic and sculpt-like props and set dressing:** ritual effigies, bone and coral growths, waterlogged statues, rotten food, roots, barnacled anchors, church ornaments.
- **Hard-surface hero-prop drafts:** tape recorder, lantern, reel-to-reel machine, ferry bell.
- **Monster concept-to-sculpt bases.** Meshy 7's detail fidelity is its strength.
- Then follow this order: Smart Topology T2 or remesh to a target, or better, Quad Remesher in Blender → bake normal and AO from the Meshy high-poly → re-texture or repaint.
- Use the Meshy humanoid auto-rig only for **prototype players and NPC stand-ins** during greybox.
- Do **not** use the free tier for anything that ships (CC BY, Meshy owns it). Remember that inputs and outputs train Meshy's models on non-Enterprise plans, so don't upload confidential key art.

### When to use Tripo (paid)
- **Creature first passes that need a quick rig:** quadruped or "other anatomy" rig v2.5 for previs and gameplay prototyping of monster locomotion.
- **Low-poly props straight out of generation:** smart low-poly at 1k–20k faces, P2 quads.
- Batch API work through the Python SDK from Claude Code.
- Paid plans exclude your data from training, which is a privacy advantage over Meshy.
- Its official Blender add-on and blender-mcp support let Claude call it in the loop.

### When to use other tools
- **Hunyuan3D:** the hosted 3.x API, or open 2.1/Omni **only if the owner and the operations are outside the EU, UK and South Korea**, and always with legal review. Omni's skeletal-pose control is useful for posed monster bases.
- **TRELLIS.2 or SF3D/SPAR3D:** free local blockouts, only with suitable GPUs (Linux 24GB for TRELLIS.2). SF3D/SPAR3D are free under $1M revenue.
- **Rodin:** only if style-locked fine-tuning (Enterprise) becomes affordable.
- **Sloyd:** volumes of clean parametric furniture and props.
- **StableProjectorz:** projection-texturing your own retopologised meshes, Windows only.
- **Rokoko Vision or DeepMotion (paid):** self-performed creature or "possession" mocap.
- **Cascadeur Indie:** hand-keyed monster attacks.
- **Auto-Rig Pro:** all final rigs and the Unity export.

### When to model manually (Blender)
- **All modular environment kits** (grid snap, consistent metrics, trim sheets).
- **Player character bodies and heads**, which need deformation-ready loops around eyes, mouth, shoulders, elbows and knees, plus outfit-swap compatibility on one shared body topology and skeleton.
- **LOD0–LOD2 game meshes** for anything heroic.
- Collision meshes.
- Anything with exact dimensions: doors, stairs, ladders, interactables.

### When to sculpt (Blender sculpt, or ZBrush if owned)
- Monster hero forms and faces.
- Unique "hollow" body features.
- Human faces with a stylised identity.
- Fixing AI meshes before retopology.
- Baking-source high-polys for props.
- AI output can serve as the sculpt base, with the artist making the expressive decisions. This also strengthens the human-authorship position for copyright (see below).

### When to use AI concept art
- Mood boards, silhouette exploration for monsters, colour scripts for fog-town lighting, and orthographic turnarounds used as image-to-3D input.
- Prefer tools with clear commercial terms: Adobe Firefly (trained on "licensed content, Adobe Stock, public domain", https://www.adobe.com/products/firefly/enterprise.html), or paid tiers of image models.
- Midjourney ToS could not be fetched this session (**Evidence insufficient**). Re-read its ownership and company-revenue clauses before use.
- **Copyright caveat (FACT):** the US Copyright Office says AI outputs are protected "only where a human author has determined sufficient expressive elements"; prompts alone are not enough; human modifications and arrangement are protectable (https://www.copyright.gov/newsnet/2025/1060.html; reports at https://www.copyright.gov/ai/).
  - INFERENCE: keep human-authored final assets and keep process records, so the game's visual IP is defensible.
  - Do not prompt with living artists' names or with other games' IP.
- Store disclosure policies (Steam and others) could not be fetched. **Evidence insufficient**, so check them before launch.

### When to use procedural Blender generation (Claude Code writing GN or bpy)
- Kit variation and scatter: debris, grime, kelp, broken tiles, fog-town fences, power lines, wave-worn pier pylons, books and papers, candles.
- Parametric furniture families (Claude and Blender MCP perform well here, per HN reports).
- LOD generation, UV packing, baking, export.
- **Validation gates.**

### When human cleanup is mandatory (always, for shipped assets)
1. Retopology to the budget, with deformation loops on anything skinned.
2. UVs at a consistent **texel density** with sensible seams, packed per atlas.
3. Delighting textures, then re-authoring and repacking them into the project's material model, compressed to ASTC.
4. Rigging and weight painting, plus facial blendshapes or bones.
5. Scale, pivots, naming and collision.
6. Style pass so the whole set matches (palette, roughness ranges, edge wear).
7. Licence and provenance logging per asset: tool, plan, date, terms version.

### What AI 3D still cannot do (as of Oct 2026)
- Production deformation topology for faces and joints. Tripo P2 quads and Meshy quad-dominant remesh are *claimed* cleaner, but nobody has verified them for animation. Evidence insufficient that either is production-grade.
- **Consistent style across a set** without fine-tuning (only Rodin Enterprise advertises LoRA).
- Clean, texel-density-controlled UVs and trim-sheet workflows.
- Exact dimensions and modular grid snapping.
- Non-humanoid rigs of production quality.
- Mobile-budget material packing.
- Legal certainty: no vendor examined offers user indemnity, and Meshy explicitly disclaims it.

---

## 11. Recommended solo stack (INFERENCE)

Prices to verify:
- Blender **5.2 LTS** (free).
- Auto-Rig Pro ($50).
- Quad Remesher (trial, then buy).
- UVPackmaster (optional).
- **Tripo Pro** ($19.90) **or** **Meshy Pro** ($20). Trial both for a month on 10 representative assets, then keep one.
- Rokoko Vision Basic ($10–12) or Cascadeur Indie (about $26.60) for animation.
- Poly Haven CC0, plus 1–2 style-matched mobile marketplace packs.
- Claude Code using headless bpy scripts for batch processing and validation, plus blender-mcp (safe mode, telemetry off) or the official Blender Lab MCP for interactive work.

---

## 12. Sources

**Meshy**
- https://docs.meshy.ai/en/api/changelog
- https://docs.meshy.ai/en/webapp/pricing
- https://docs.meshy.ai/en/api/pricing
- https://docs.meshy.ai/en/api/rigging-and-animation
- https://docs.meshy.ai/en/api/remesh
- https://www.meshy.ai/pricing
- https://www.meshy.ai/terms-of-use
- https://www.aiwiki.ai/wiki/meshy_6
- https://techbullion.com/meshy-launches-meshy-6-preview-the-worlds-first-sculpting-level-ai-3d-modeling-platform/
- https://costbench.com/software/ai-3d-generation/meshy/
- https://www.cgchannel.com/2026/08/new-cg-software-you-may-have-missed-23-august-2026/

**Tripo**
- https://help.scenario.com/articles/4692888910-tripo-family-the-complete-guide
- https://help.scenario.com/articles/1038299836-tripo-3-0-suite-the-essentials (search snippet only)
- https://www.newsfilecorp.com/release/289194?lang=fr
- https://pasqualepillitteri.it/en/news/7811/tripo-ai-review-3d-model-generator
- https://github.com/VAST-AI-Research/tripo-3d-for-blender
- https://github.com/VAST-AI-Research/tripo-python-sdk
- https://github.com/VAST-AI-Research/TripoSG
- https://github.com/VAST-AI-Research/UniRig
- https://costbench.com/software/ai-3d-generation/tripo-ai/
- https://costbench.com/changelog/tripo-ai-price-increase-2026-08/
- https://www.tripo3d.ai/terms (403 on fetch; summary via search)
- https://www.tripo3d.ai/help/privacy-policy/how-to-use-tripo-models-commercially (403)
- https://www.cgchannel.com/?s=tripo

**Hunyuan3D**
- https://github.com/Tencent-Hunyuan/Hunyuan3D-2
- https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1
- https://huggingface.co/tencent/Hunyuan3D-2.1
- https://huggingface.co/tencent/Hunyuan3D-2.1/blob/main/LICENSE
- https://huggingface.co/tencent/Hunyuan3D-2mv/blob/main/LICENSE
- https://huggingface.co/tencent/Hunyuan3D-Omni
- https://www.tencent.com/en-us/articles/2202235.html
- https://www.kucoin.com/news/flash/tencent-opens-source-huanyuan-3-0-with-apache-2-0-license-halves-hallucination-rate (LLM, not 3D)

**Other generators**
- https://github.com/microsoft/TRELLIS
- https://github.com/microsoft/TRELLIS.2
- https://hyper3d.ai/
- https://hyper3d.ai/pricing
- https://huggingface.co/stabilityai/stable-fast-3d
- https://github.com/Stability-AI/stable-point-aware-3d
- https://www.sloyd.ai/pricing
- https://www.kaedim3d.com/
- https://lumalabs.ai/genie
- csm.ai (DNS failure 2026-10-06)

**Texturing**
- https://stableprojectorz.com/
- https://github.com/carson-katri/dream-textures
- https://github.com/carson-katri/dream-textures/releases
- https://github.com/MrForExample/ComfyUI-3D-Pack
- https://poly.app/
- https://poly.cam/tools/ai-texture-generator
- https://www.adobe.com/products/substance3d/plans.html
- https://www.adobe.com/products/firefly/enterprise.html
- https://polyhaven.com/license

**Rigging and animation**
- https://www.reallusion.com/auto-rig/accurig/
- https://cascadeur.com/plans
- https://www.rokoko.com/products/vision
- https://www.rokoko.com/integrations/blender
- https://www.deepmotion.com/pricing-animate3d
- https://docs.move.ai/
- https://www.move.ai/
- https://plask.ai/
- https://everythinguniver.se/pricing
- https://en.wikipedia.org/wiki/Mixamo
- https://superhivemarket.com/products/auto-rig-pro

**Retopology, UV and baking**
- https://exoside.com/
- https://www.uvpackmaster.com/
- https://marmoset.co/toolbag/
- https://www.maxon.net/en/zbrush
- https://docs.blender.org/manual/en/latest/modeling/meshes/retopology.html

**Blender and MCP**
- https://www.blender.org/download/releases/
- https://www.blender.org/download/releases/5-2/
- https://www.cgchannel.com/?p=174130
- https://80.lv/articles/blender-5-0-approaches-launch-enters-release-candidate-stage
- https://osarch.org/2025/11/18/blender-5-0-released/
- https://code.blender.org/
- https://www.blender.org/lab/
- https://www.blender.org/lab/mcp-server/
- https://projects.blender.org/lab/blender_mcp
- https://github.com/ahujasid/blender-mcp
- https://github.com/ahujasid/blender-mcp/blob/main/README.md
- https://extensions.blender.org/search/?q=tripo
- https://extensions.blender.org/search/?q=meshy

**Marketplaces and legal**
- https://unity.com/legal/as-terms
- https://www.cgtrader.com/pages/terms-and-conditions
- https://sketchfab.com/licenses
- https://www.copyright.gov/ai/
- https://www.copyright.gov/newsnet/2025/1060.html
- Fab license pages (403, unverified)

**Practitioner opinion**
- HN items 47828896, 48150069, 49541458, 47400868, 49896586, 47157841, 47940964, 44436579, 48304260, 48193474 (via https://hn.algolia.com/api/v1/search)
- Blender Artists search: https://blenderartists.org/search.json?q=meshy%20topology and https://blenderartists.org/search.json?q=AI%20generated%20model%20retopology
- Blender Artists thread 1641822 (Quadify Ultra), topics 1634140 and 1653478
