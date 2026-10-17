# Harrow Court golden art (Tomorrow's Files P6), first pass

What P6 (research/31 §11) changed in the 14 Harrow Court scenes, how to rebuild and check it, and what is still to do.
Pictures: `reports/screens/harrow_golden/` — `before_*` are the greybox editor views, `after_*` the same views (and
closer ones of 2B, the flat doors and the darkroom) through the game's grade, both states.

## Pipeline (all by script; no scene, prefab or meta was edited by hand)

```
tools/hl/harrow_scans.py   CC0 Poly Haven scans -> 12 painted and aged surfaces   unity/Assets/Art/Environment/Harrow/T_Harrow*
tools/hl/harrow_print.py   own-work print: police tape, brass door numerals         .../Harrow/Props/T_HarrowTape, T_HarrowNumbers
blender/scripts/harrow/props.py  own-work 1960s props (gold.py helpers, baked atlases) -> blender/harrow/*.blend
   -> scripts/asset_pipeline.sh <blend> --class harrow_prop --no-unity   (validate, LODs, FBX -> .../Harrow/Models)
scripts/props_pipeline.sh  Poly Haven CC0 furniture (kettle, tea set, chair, sofa, armchair, iron bed, mantel clock...)
unity/Assets/Editor/Harrow/HarrowBuilder  (+ HarrowArt, HarrowProps, HarrowScene)  -> 14 scenes, baked
```

Rebuild: `scripts/unity.sh HollowLaws.EditorTools.Harrow.HarrowBuilder.BuildFromCommandLine`, then pictures with
`scripts/unity_graphics.sh HollowLaws.EditorTools.Harrow.HarrowBuilder.CaptureGoldenFromCommandLine`.

## Surfaces (tools/hl/harrow_scans.py)

| Set | Source (CC0) | Where | Own edits |
|---|---|---|---|
| HarrowWallHall | plastered_wall_04 | corridors, stair, lobby | magnolia over a green gloss dado with a brown line, chips, kick scuffs, rising damp, soot under the ceiling |
| HarrowWallFlat | decrepit_wallpaper | flats' halls, living rooms, bedrooms | cream ground, lifting seams, water blooms with tide lines |
| HarrowWallWet | plastered_wall_04 | kitchens, bathrooms, darkroom | eau-de-nil gloss, grease toward the ceiling, mould spotting |
| HarrowWallBare | concrete_wall_008 | basement, roof rooms, shafts | limewash, damp |
| HarrowLino / Terrazzo / Parquet / KitchenLino | linoleum_brown, terrazzo_tiles, herringbone_parquet, old_linoleum_flooring_01 | per room | recolour, traffic wear, heel marks, wax haze, water rings |
| HarrowStair / Rail / Gloss / Brick | concrete_floor_worn_001, green_metal_rust, wood_peeling_paint_weathered, red_brick_03 | treads, handrails, skirting/frames, outside | repaint, wear, soot |

Wall sets tile once per storey in V (3 m): HarrowMesh projects walls with V = world height / 3, so the dado, the damp
line and the ceiling stains are at the same real height on every floor. Each face of a wall takes the surface of the
room it faces. Budgets (research/07): ASTC 6x6 (normals 5x5), 2048 max, Low halves by the mip limit; the 12 sets are
about 85 MB at High, ~21 MB at Low.

## Props

Own work (Blender 4.2, `blender/scripts/harrow/props.py`, class `harrow_prop`: 6000/3000/1500 tris): sink unit,
base and wall units, gas cooker, kitchen table, knife block (one short), kitchen clock stopped at 11:20, darkroom
safelight (lit and dark materials), dumbwaiter hatch frame and panel, opal ceiling light (lit/dead), council front
door (letter plate, peephole, Yale latch) and cream inside door, curtains, rug, photo frame, teak wardrobe and chest,
bedding. Poly Haven CC0: kettle, tea set, enamel pot, kitchen chair, sofa,
armchair, mantel clock, iron bed, side table.

Placement keeps the greybox footprints (`data/obstacles/harrow_court.yaml` is unchanged): each block becomes its
models, backs to the same wall. Story dressing (HarrowScene): 2B's kettle and knife block where their sounds come from,
the pot on the cold cooker, the tea service, the hatch frame; the case's clocks, mirrors and safelight at their data
positions as `FixtureArt_<id>`, which EchoFixtures now uses instead of its stand-ins.

## Light

Baked per scene at 8 texels/m (greybox 5), lamps inside real fittings (named Bulb, so the Echo's flicker still works),
dead fittings where tomorrow's lamps are off, a light probe grid in every open room (knee, head and ceiling height).
Realtime lights stay the torches only: `LightBudgetCheckTests` (every scene, every tier) passes.

## Not done yet

- The lobby letterbox bank and the pedestal basin are written in props.py (`SM_HwMailboxes`, `SM_HwBasin`) but not
  baked or exported yet (Blender was busy); the builder falls back to blocks until they exist.

- One bake for all tiers (no separate Low/Mid/High lightmap sets); exterior, harbour backdrop and the roof's water
  tanks and motor room are still greybox; basement plant (boiler, mangles, cages) still blocks.
- Living rooms need a TV-less 1979 look decided (no unbranded CC0 set found), a fireplace or heater, more clutter.
- The ticking clock's hands do not turn (the scanned wall clock's hands are part of its mesh).
- No device (emulator) pass yet: frame time, draw calls and memory of the golden scenes are unmeasured.
