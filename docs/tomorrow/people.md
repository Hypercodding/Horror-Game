# Tomorrow's Files people — round 3 notes (fix what's weak, 2026-10-18)

Problems the owner saw IN UNITY after round 2, and what changed (all in `blender/scripts/people/` unless named):

| Problem | Cause | Fix |
|---|---|---|
| Dark/black torn holes and flat white blobs on collars and shirt fronts | (a) the collar was ONE surface folded over: with the leaf facing out, the stand faced the neck, and URP (outfit two-sided, Lit by the face's own normal) drew the stand's outside dark at the open front and between the points; (b) Cycles misses bake black and were composited into the islands; (c) 2-3 px gaps between UV islands, dilated with the MEAN of neighbouring islands | (a) `garments.collar()`: the stand is its own strip, both stand and leaf face out; leaf 5 mm off the shell (was 3.5: the decimated shell poked through). (b) `game_bake.py`: a hit pass per bake group (all sources emit white; a black texel = a miss), misses re-baked with a 2.5x cage, what still misses is filled from its own island; the body bake gets the same miss fill. (c) `game_mesh.py` packs the outfit with margin 0.010 (SCALED; at least 7 px, 95 % 9+ px each island owns), `bakeutil.island_fill_map` grows every island with its own texels only (no averages across islands, no background). Check: `atlas_check.py` |
| Dennis's collar covered his jacket | The shell's neckline was a level cut that ran 15 cm out along the sloping trapezius (a 30 cm boat neck); the collar was built on that ring, and the stand's neck radius took the trapezius (max) | `garments.NECK_SIDE_LIFT` raises the neckline 26 mm at the sides of the neck (same in `game_mesh.visible_body` and the `gmasks` neck ring); the stand hugs the neck (innermost skin, `min`); shirt-and-tie collar closed at the front (`open` 0.05). The build log prints each collar's size |
| Talk mouth: dentures (pale bands, dark stripes) | Painted teeth rows; the hair mask's angle round the head counted the mouth bag as "side of the head": a scalp hair SHELL grew inside the mouth (the pale striped band); the lips' inner faces kept the lip skin with its lip lines | No teeth rows: only a dim, soft hint of the upper teeth's edge; `hair.py` keeps the mouth interior out of the scalp/beard masks; the inner lip faces are blended to a wet dark red; mouth smoothness 0.42 |
| Dorothy's lenses like mirrored chrome | Lens Lit smoothness 0.96, environment reflections on, preserve-specular (and refracting IOR 1.5 glass in Cycles) | `PeopleSetup`: alpha 0.06, smoothness 0.55, environment reflections off, preserve specular off (the highlight fades with alpha). Blender lens/studio: alpha 0.06, no transmission |
| Ade's moustache a grey scrubbing brush hiding the lip | Mask from z 1.5035 (over the upper lip's red, which runs to ~1.510), 4 mm cards every 2.2 mm standing up to 0.9 mm off, the light tip half of the atlas, a grey paint | `gmasks.moustache`: from above the lip line, following the lip's arc; `hair.py`: 2.2-2.9 mm cards every 2.9 mm, 0.1-0.4 mm off the skin, 3.5-5.5 mm long, tips must stay on the mask, the darker root half of the atlas; the paint under them grey-black with grey flecks |
| Eyes bulge/glassy, dark wedges at the outer corners | Lids snapped to a sphere of the cornea's PEAK radius (stood off the white at the corners); socket cups ended before the corners; the cups' inward faces baked black | `game_mesh.seat_eye`: eyeballs 0.7 mm deeper, cornea bulge cut to 45 %; lids snap to the eyeball's median radius (reach 6.5 mm); cups reach further forward at the corners and are painted flesh-in-shade after the bake (`hl_cup` faces) |
| Martin's flat cap a stiff military cap | Tall flat-topped crown bulging 3 cm sideways over a peak hanging below it | `garments.cap("flat_cap")`: hugs the skull (6 mm), slight side fullness, the front panel a straight slope from the crown down onto the peak (attached 26 mm out); peak 36 mm (was 42), flatter |

Not changed: collar pieces as their own bake group, open necks, skin zones, expressions (round 2).

Check an atlas: `blender -b blender/people/<tag>/person_final.blend -P blender/scripts/people/atlas_check.py -- --dump /tmp/uv.npz`
then `tools/.venv/bin/python blender/scripts/people/atlas_check.py /tmp/uv.npz blender/people/out/textures/T_<Tag>_Outfit_A.png`.
The outfit bake writes `reports/people/<tag>_outfit_bake.json` (missed texels per group, before/after the wide cage).

Measured (round 2 -> round 3): padding each island owns, 5th percentile 3.0-3.6 px -> 8.0-8.6 px (min 2 -> 7 px; island
borders owning < 8 px 73-80 % -> 0.3-3 %); rays that missed inside the islands are now detected and filled from their
own island (0-139 texels per person at 2048, collars 0-9) instead of baking black. Cost: outfit atlas coverage
0.56-0.63 -> 0.36-0.54 (lower cloth texel density). Collars 30-34 cm wide -> 21-31 cm (Dennis 34 -> 23.8). LOD0 incl.
hair: Irene 24 832, Dennis 24 813, Ade 21 901, Dorothy 21 943, Martin 21 286, Leonard 21 063. Sheet:
`reports/screens/people_round3.jpg`; atlas before/after: `reports/screens/people_round3_atlas_dennis.jpg`.

## Round 2 notes (realism pass, 2026-10-17)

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
