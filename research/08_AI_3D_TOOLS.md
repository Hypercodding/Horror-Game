# 08 — AI 3D Tools (Meshy, Tripo, and the wider ecosystem)

**Stage:** 8 · **Date:** 2026-10-06 · **Gate:** 🟢 (information) / 🔴 for subscribing to tools (spending) and for the pipeline (D-11)
**Full evidence:** `raw/stage8_ai3d_tools.md` (about 90 sources). **Prices change often. Re-check them at the vendor's site before paying.**

## 1. Corrections to common assumptions
- **"Blender's AI" does not exist as a built-in feature** (FACT: Blender Lab says its official MCP server "does not generate 3D models"). AI reaches Blender in three ways:
  1. Add-ons: Tripo's official add-on, Hunyuan3D's add-on, Rodin.
  2. MCP servers that let Claude control Blender:
     - **community `mcp-for-blender`** (about 30k stars): integrates Rodin, Hunyuan3D, Tripo, Poly Haven, Sketchfab and Poly Pizza
     - **official Blender Lab MCP** (v1.0.3, Blender 5.1+): scene analysis and editing only
     - Both run AI-generated Python **with little or no sandboxing**.
  3. Imported files from web tools such as Meshy.
- **Current Blender is 5.2 LTS** (July 2026, supported until July 2028). Standardise on it.
- **The Hunyuan3D licence still excludes the EU, UK and South Korea** and needs a separate licence above 1M monthly users. The widely reported switch to Apache-2.0 applied to Tencent's *language model*, not Hunyuan3D (FACT).

## 2. Tool comparison

Quality ratings are INFERENCE based on vendor documentation and practitioner reports. **No rigorous independent benchmark exists** (Evidence insufficient).

| Tool | Current | Strength | Topology for animation | Rigging | Blender | Commercial terms (FACT) | Trains on your data |
|---|---|---|---|---|---|---|---|
| **Meshy** | 7.1 | Best raw detail (practitioner consensus); organic and sculpt-like shapes | Mostly-quad remesh plus "Smart Topology" (100–15k polygons). Edge flow not proven for animation | **Humanoid only** | Export only (plugin unverified) | **Paid:** you own the output. **Free:** CC BY and *Meshy owns it*. **No indemnity** | **Yes, unless Enterprise** |
| **Tripo** | 3.1 / P1 / P2 preview | Strong shapes; smart low-poly (1k–20k); P2 claims native quads up to 50k triangles | Medium (claimed) | **Bipeds plus quadrupeds and other body shapes (v2.5)** | **Official add-on (MIT)** plus MCP | **Paid:** full rights. **Free:** public, CC BY, Tripo keeps rights | **Paid: no** |
| **Hunyuan3D** | 2.1 / Omni (open weights); 3.x hosted | Omni can generate shapes in a given **skeletal pose** | Low–medium | none | Add-on plus MCP | Community licence **excluding EU/UK/KR**; >1M monthly users needs a licence | self-hosted: n/a |
| **Rodin (Hyper3D)** | Gen-2.5 | Quads claimed; **custom style fine-tuning on Enterprise only** | Medium (claimed) | none | Add-on plus MCP | Terms depend on plan (unclear) | Evidence insufficient |
| **TRELLIS.2** | 4B | MIT licence, PBR | Low | none | via ComfyUI | MIT | n/a |
| **Stable Fast 3D / SPAR3D** | — | Fast, low detail | Low | none | ComfyUI | Free under $1M revenue | n/a |
| **Sloyd** | — | **Clean, consistent parametric props** | Clean but rigid | claimed | Plugin | Paid tier needed for commercial use | Evidence insufficient |
| Dropped | CSM (domain dead), Luma Genie (deprioritised), Withpoly (pivoted), Dream Textures (stale, Blender ≤4.1) | — | — | — | — | — | — |

**Supporting tools that matter more than the generators:**
- **Auto-Rig Pro** ($50; Blender 5.2; Unity export presets): the core rigging tool.
- **Quad Remesher**: automatic quad retopology.
- **Poly Haven** (CC0): materials.
- **Cascadeur Indie** (~$26.60/mo; commercial use under $100k revenue): physics-assisted animation.
- **Rokoko Vision** ($10–12/mo): motion capture from a single video.
- **AccuRIG** (free): humanoid auto-rigging.
- **Mixamo**: humanoid animation clips. Its licence terms couldn't be fetched, so verify them.

## 3. What AI 3D still cannot do (October 2026)

INFERENCE from vendor limits plus practitioners ("triangle soup", "texturing still subpar"):
- topology for faces and joints that deforms correctly in animation
- **a consistent style across a whole set of assets** (only Rodin Enterprise offers fine-tuning)
- clean UVs at a set texel density, and trim-sheet workflows
- exact dimensions and snapping to a modular grid
- production-quality rigs for non-human bodies
- material packing that fits mobile budgets
- **legal certainty** (no vendor offers indemnity; Meshy explicitly disclaims it)

## 4. When to use what

| Situation | Use | Why |
|---|---|---|
| Organic or sculpt-like props (effigies, barnacled anchors, coral and bone growths, rotting objects) | **Meshy (paid)**, then retopology and bake | Best detail; organic props tolerate imperfect topology |
| Hard-surface hero-prop drafts (tape recorder, lantern, ferry bell) | **Meshy or Tripo (paid)**, then a manual low-poly pass and bake | Fast starting shapes |
| Monster first passes that need a quick rig for gameplay prototyping | **Tripo (paid)** with quadruped/other rigging | The only hosted tool that rigs non-humanoids |
| Final monster forms and faces | **Sculpt in Blender**, using AI output as the base | You make the expressive choices; this also strengthens your copyright position |
| Player bodies and heads, shared outfit skeleton | **Model by hand** | Must deform correctly and share one topology for outfit swaps |
| Modular environment kits (walls, corridors, piers, pews) | **Model by hand**, with Geometry Nodes for variation | AI is weakest at grid snapping, metrics and tiling |
| Scatter, debris, grime, cables, fences, parametric furniture | **Claude-written Geometry Nodes or bpy scripts** | Practitioners report Claude does well at Geometry Nodes and parametric work |
| Generic furniture, medical equipment, vehicles | **Buy a style-matched mobile asset pack** | Already have LODs and UVs and share one style; cheapest option |
| Tiling surfaces (plaster, rust, wet stone) | **Poly Haven CC0** plus trim sheets | Safest licence; consistent; memory-efficient |
| Mood boards, monster silhouettes, colour scripts, orthographic turnarounds | **AI concept art (tools with clear commercial terms, e.g. Adobe Firefly)** | Exploration only; never ship AI concept art as-is |
| LODs, UV packing, baking, export, validation | **Headless Blender scripts written by Claude** | Repeatable and testable |
| Prototype placeholder humans | Meshy auto-rig or AccuRIG | Throwaway placeholders |

**Never use free tiers for anything that ships.**

## 5. Recommended starting toolkit (needs your approval, since it involves spending)
- Blender 5.2 LTS (free)
- Auto-Rig Pro ($50)
- Quad Remesher (trial first)
- **One** of Tripo Pro (~$19.90/mo) or Meshy Pro (~$20/mo). Trial both on 10 representative assets, then keep one.
- Rokoko Vision Basic or Cascadeur Indie
- Poly Haven
- 1–2 mobile asset packs in a matching style
- Claude Code with headless bpy scripts, and Blender MCP (safe mode on, telemetry off) for interactive work

**Approximate monthly cost: about $30–60/mo plus about $100–250 one-off** (INFERENCE; verify).
