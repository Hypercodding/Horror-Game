# Tomorrow's Files people — round 2 notes (realism pass, 2026-10-17)

The six Harrow Court people (Irene, Martin, Dennis, Ade, Dorothy, Leonard) are built by `blender/scripts/people/`
through `scripts/people_game.sh <id>` from `data/people/<id>.yaml`. Base: Blender Studio Human Base Meshes v1.4.1
(CC0); everything else is procedural own work. No MakeHuman/MPFB in the pipeline, no downloaded textures, no AI output.

## What changed in round 2

| Problem the owner saw | Cause | Fix |
|---|---|---|
| Jagged white/black patches at the neck | The outfit was baked selected-to-active in one go with a 2 cm cage: rays from the shell under the collar hit the collar's leaf (white blotches on the cardigan), rays from the collar's stand hit its leaf (wrong normals) | `game_bake.py` bakes the outfit **group by group** (`hl_pid` face attribute from `game_mesh.py`): shell+feet+accessories, the collar alone with a 3 mm cage, the legs, camera+watch; each only against its own sources, composited by UV coverage (`bakeutil.py`) |
| Oversized collars | `warden/clothes.collar`: a closed ring whose leaf flared 17 mm out into the air; one surface whose visible leaf faced the neck (URP lights a two-sided face by its own normal, so it went dark) | New `garments.collar()`: its own piece, stand hugs the neck (5 mm), leaf lies **on** the garment (projected onto the shell, 3.5 mm off), open at the front with collar points (`COLLARS` table per style), faces turned so the leaf faces out |
| Blouse/shirt closed at the throat like a ring | — | Open-neck V for the blouse (Irene) and Leonard's shirt (`VNECK`): the shell is cut and the skin shows (game_mesh keeps the body there) |
| Plastic, too-even, shiny skin | Roughness 0.38–0.52 (URP smoothness up to 0.62), one flat tone | `materials.skin()`: tones at three scales, melanin blotches, capillary speckle, colour zones (sallow forehead, red cheeks/nose/ears, grey ring round the mouth, blue-grey shaved beard area on men, paler jaw underside), stronger lips; roughness 0.5–0.75; second pore scale; baked AO (skin only) for creases, nostrils, ears. In Unity a shared tiling **pore detail normal** (`T_People_SkinDetail_N`, `skin_detail.py`) masked by `T_<Tag>_Body_Mask` |
| The mouth barely moves | Jaw weights blurred over 13 mm across the lips, so opening only stretched skin; no mouth interior colour | `faceshapes.py`: the lower face is split **sharply at the slit** between the lips (the base mesh has separate lips and a mouth bag); new **Talk** shape (jaw 4.5°, lips part ~1 cm); Worried and Afraid much stronger (corners, pressed lips, wide stretched open mouth). `game_bake.py` paints the mouth bag dark red to near black with a hint of teeth |
| Dark silhouette (Ade) | Navy/black fabrics at sRGB 14–35 (below the PBR floor), deep skin at the dark end | Soft **albedo floor** on all clothes (no fabric darker than ~sRGB 33); Ade's skin and uniform colours lifted a little in data; Martin's jacket too |
| Eye corners black holes | Socket cup only behind the eyeball and dark red; AO in the socket | Cup reaches further forward (behind the lid corners) and is a wet pink; lid margins snap onto the eyeball from 5.5 mm; no AO on eyes/cups; eyeball shaded under the upper lid |
| Irene's bare parting | Locks next to the part lifted 6–12 mm off the scalp on both sides | Locks near the part lie flat (1.8 mm), part roots 1.8 mm either side; fringe swept higher off the brow; less gloss |
| Leonard's hair a cap | Dense shingled crop cards and a full shell | `receding` = thin old hair: ~45 % fewer cards on top, longer and flatter, combed back, shell at 55 % density, scalp colour showing through |
| Dorothy's curlers a heap | Overlapping rollers of one pink, coarse net | Tidy rows (centre panel rolled back, side columns rolled down), none overlapping, hair wound round each roller's middle with pink ends, a fine net |
| Irene's LOD0 26.4k | Hair 7.8k | Fewer card segments: hair LOD0 ~6.0k; top 4150 + collar 700 |

## How to rebuild

`scripts/people_game.sh <id> --from garments` (the `person_dressed/game/baked` intermediates are deleted after each
build to save disk; `person_body.blend` is kept). Contact row: `blender -b blender/people/<tag>/person_mocap.blend -P
blender/scripts/people/studio.py -- --out reports/people/<tag>_row.png --row` (HL_CHAR / HL_PERSON_SPEC set as the
pipeline does), then `tools/.venv/bin/python blender/scripts/people/contact_sheet.py reports/screens/people_round2.jpg
reports/people/*_row.png`. The skin detail tile: `tools/.venv/bin/python blender/scripts/people/skin_detail.py`.

## Unity

`PeopleSetup` copies the new `T_<Tag>_Body_Mask` and the shared `T_People_SkinDetail_N`, puts the detail normal on
each body material (`_DETAIL_MULX2`, tiling 26, scale 0.45). `PersonView` drives **Talk** in syllables while
`SetTalking(true)` (zero allocations); `PeopleCapture` adds a `portrait_talk_*` shot.
