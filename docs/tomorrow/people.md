# Tomorrow's Files people — round 4 notes (specific faces, sharper cloth, 2026-10-19)

Owner verdict after round 3: the six still read as smooth game mannequins (the CC0 base has no features of its own,
round 3's face morphs were +-3 mm), and round 3's wider atlas padding made the cloth ~20 % blurrier.

| Problem | Fix (all in `blender/scripts/people/` unless named) |
|---|---|
| Everyone has the base mesh's face | `body.py`: per-person facial STRUCTURE as displacement fields on the base (male-equivalent coords, so every later stage still finds its landmarks): nose bridge height and narrowness, tip bulb, droop/upturn, a sideways bend, wing width; brow ridge and glabella; cheekbones (forward and out) and the soft cheek under them; jaw width at the angle; chin projection, height and width; lip fullness, upper-lip share, mouth protrusion and width; upper-lid hooding; canthal tilt; ear size and stick-out. 3-7 mm at 1 (round 3: 3 mm). Eyes keep their sockets (fields fade within 13 mm of each eyeball; game_mesh still snaps the lids). New keys in `schemas/person_look.schema.json` `face`, values per person in `data/people/*.yaml` |
| Mirror-symmetric faces | `body.py`: seeded (crc32 of the tag) asymmetry, `face.asym` 0..1: one brow up to 1.8 mm higher, one mouth corner 1.2 mm, one half of the face up to 2 % wider, the nose tip 1.2 mm off centre, one ear 2.5 mm lower, the jaw. ~1-3 % |
| No sculpted detail (wrinkles were per-vertex darkening + a weak bump) | New `facedetail.py`: a height field (own procedural work, no scans/AI) for philtrum columns, upper-lid crease, lower-lid crease, alar crease, mentolabial groove, fine lip lines (everyone); by `skin.wrinkles`: nasolabial folds with the cheek rolling over them, marionette lines, broken wavering forehead lines, the frown's two lines and a procerus line, crow's feet (5 per eye), tear troughs with bags, smoker's lines, neck bands, crêpe lines on the very old. Left/right depth differs ±12 % (seeded). `game_mesh.py` subdivides the FACE of the bake source once more (multires level 3 = 0.65 mm -> ~0.33 mm) and displaces it along the normals, so the body normal map and baked AO carry real folds. `materials.py`: the old wrinkle bump cut to 0.35 and its darkening to 0.15 (the AO now does it) |
| Cloth ~20 % blurrier than round 2 | New `uvpack.py`: Smart UV Project islands become seams; islands under 24 faces or 0.4 % of their piece merge into their longest-bordering neighbour (same bake group only), angle-based unwrap of the merged islands (an island the unwrap folds over itself goes back to its Smart UV pieces), average scale, per-piece weights (legs 0.85, shoes 0.75, camera/watch 0.8: texels go to the top and collar seen in dialogue), pack with SCALED margin 0.012 (round 3: 0.010) so the padding guarantee holds. Outfit atlas kept at 1024 (2048 would cost 4x memory: see below) |

Before/after (same camera, `studio.py --tq`): `reports/screens/people_round4_faces.jpg`; full sheet
`reports/screens/people_round4.jpg` (same layout as round 3).

STATUS (2026-10-19): **four of six rebuilt** (Dennis, Irene, Martin, Ade). Dorothy and Leonard are NOT rebuilt: the
Mac swapped (~15-17 GB of swap on the system disk) during Dorothy's 4096 px body bake and free disk fell to 2.1 GB, so
the build was stopped; their staged outputs are still round 3. `game_bake.py` now reads bakes with `foreach_get`
(round 3's `pixels[:]` built a ~2 GB Python list per pass), which helps, but a 4096 px body bake still needs the RAM
other apps (emulator, browsers) hold. Build one at a time with them closed.

Data vs assets: after looking at the first round-4 renders the face values were raised for Irene, Martin and Ade (the
change read too weakly) and `uvpack` gained the adaptive >= 7 px margin; the staged Irene/Martin/Ade were built with the
FIRST values and the fixed 0.012 margin. Rebuild those three (and build Dorothy, Leonard) to match `data/`.

MEASURED (round 3 -> round 4, as staged)

| | LOD0 body+outfit | hair LOD0 | total (<= 25k) | outfit coverage | linear texels top/collar | own padding min / 5th pct |
|---|---|---|---|---|---|---|
| Dennis | 20 822 | 4 110 | 24 932 | 0.360 -> 0.480 | +15 % (all pieces) | 7.0 / 8.9 px |
| Irene | 18 810 | 5 841 | 24 651 | 0.537 -> 0.544 | +8 % (legs -8, slippers -19) | 6.7 / 8.0 px (r3 6.7 / 8.0) |
| Martin | 19 806 | 1 455 | 21 261 | 0.458 -> 0.491 | +13 % (boots -16) | **6.0** / 7.8 px (fixed margin; rebuild) |
| Ade | 20 027 | 1 916 | 21 943 | 0.386 -> 0.456 | +18 % (shoes -11) | 6.7 / 8.2 px (rebuild) |
| Dorothy (game stage only) | - | - | - | 0.396 -> 0.425 (margin 0.016) | ~+3.5 % | >= 7 px by construction |

No misses inside islands in any rebuilt atlas (atlas_check: 0 near-black). Face relief from facedetail: Irene
-0.8..+0.7 mm, Martin -1.1..+1.3, Dennis -1.2..+1.4, Ade -1.1..+1.3, Dorothy -1.8..+2.7. Body bakes: 0 missed rays.

Texture memory (ASTC on phones, mips +33 %): outfit atlas per person at 1024 = A 6x6 0.62 MB + N 5x5 0.89 MB + MS 6x6
0.62 MB = 2.1 MB, 12.8 MB for six on screen. At 2048 it would be 8.5 MB per person, 51 MB for six (LOW-tier phones: too
much for a background cast), so round 4 buys texels by packing instead. Body atlases unchanged (2048, Mid/Low read 1024).

## Round 3 notes (fix what's weak, 2026-10-18)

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
