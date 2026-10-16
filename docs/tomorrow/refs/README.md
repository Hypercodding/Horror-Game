# Harrow Court reference renders

Concept images for the design document `research/31_TOMORROWS_FILES.md` (§3 the building, §4 case 1, §10 realism).
They are **reference renders, not shipped game assets**. Nothing here is AI-generated.

Every image was rendered in Blender 4.2 LTS (Cycles) by the scripts in `blender/scripts/tomorrow_refs/`. To rebuild them all, run
`blender/scripts/tomorrow_refs/render_all.sh`.

- **Render settings:** 1920×1080, Cycles on the Metal GPU plus CPU, 256 samples with adaptive sampling at a 0.01 threshold, and the OpenImageDenoise denoiser (albedo and normal passes).
- **Colour:** the AgX view transform with the "Medium High Contrast" look. The game's chosen film grade is then applied: `grade_ac` from `tools/hl/lookdev.py`, which adds a light split tone, halation, a small black lift, fine grain and a vignette. Images are saved as JPG at quality 85.
- **Camera:** eye height about 1.65 m, real-world scale, and a 28–32 mm lens on a 36 mm sensor.

## Licence of everything used

- **CC0 1.0 sources from Poly Haven** (https://polyhaven.com/license). Only the maps that are actually used (diffuse, OpenGL normal, roughness, or glTF 1k) are downloaded, into the git-ignored `vendor_downloads/tomorrow_refs/` by `fetch.py`. Poly Haven serves loose files, so there were no archives to delete.
- **The game's own kit textures and props** (`unity/Assets/Art/Environment/Textures`, `blender/kit`, `blender/props`). Their CC0 origins are already in `provenance/assets.jsonl`.
- **Own work:** everything else. All the architecture and all the hero props are modelled in the scripts. This includes the cage lift and scissor gate, the stair, flat doors, letterboxes, porter's desk, rotary telephone, fluorescent battens, enlarger, dishes, filing cabinet, street lamps, cranes, rain and the cloth simulation of the sheet.
- **Own-work printed matter:** all printed matter is drawn procedurally by `textures_gen.py` with PIL. This covers the notices, the police tape, the contact sheets, negatives and chemical labels, the drawer label, the case folder and stamp, the calendar, the newspaper, the porter's log, and the street seen through the door.
  - Its fonts are Special Elite (Apache 2.0), Caveat and Barlow Semi Condensed (OFL), all from `unity/Assets/Art/UI/Fonts`.
  - The CCTV still and the crime-scene print are re-renders of the stair and kitchen scenes, made with `stairwell_lift.py --cctv` and `kitchen_tomorrow.py --photo`.
- **Nothing else:** there are no photographs, no AI output, no GPL code and no SCP or Weeping Angel material.

### Poly Haven textures (CC0)
| Asset | Page | Used in |
|---|---|---|
| red_brick_03 | https://polyhaven.com/a/red_brick_03 | exterior (facade, core, terraces) |
| cobblestone_01 | https://polyhaven.com/a/cobblestone_01 | exterior (setts, wet) |
| concrete_pavement | https://polyhaven.com/a/concrete_pavement | exterior (flags) |
| concrete_wall_008 | https://polyhaven.com/a/concrete_wall_008 | exterior (floor bands, kerbs, lamp columns), stair (soffits, shaft) |
| concrete_floor_02 | https://polyhaven.com/a/concrete_floor_02 | stair treads, lobby porch |
| terrazzo_tiles | https://polyhaven.com/a/terrazzo_tiles | lobby floor, stair landings |
| linoleum_brown | https://polyhaven.com/a/linoleum_brown | corridor lino, lift car floor |
| old_linoleum_flooring_01 | https://polyhaven.com/a/old_linoleum_flooring_01 | kitchen floor |
| painted_plaster_wall | https://polyhaven.com/a/painted_plaster_wall | painted walls, gloss dados, doors, units (all scenes) |
| green_metal_rust | https://polyhaven.com/a/green_metal_rust | stair balustrade |
| rusty_painted_metal | https://polyhaven.com/a/rusty_painted_metal | lift steelwork, shop shutter |
| wood_table_001 | https://polyhaven.com/a/wood_table_001 | handrail, lift car panels, desk veneer, doors, pegs, knife block |
| rough_linen | https://polyhaven.com/a/rough_linen | the sheet, curtains, towel |

### Poly Haven models (CC0, glTF 1k)
| Asset | Page | Used in |
|---|---|---|
| tea_set_01 | https://polyhaven.com/a/tea_set_01 | kitchen |
| dining_table | https://polyhaven.com/a/dining_table | kitchen |
| painted_wooden_chair_01 | https://polyhaven.com/a/painted_wooden_chair_01 | kitchen |
| vintage_electric_kettle | https://polyhaven.com/a/vintage_electric_kettle | kitchen, lobby desk |
| television_02 | https://polyhaven.com/a/television_02 | lobby CCTV monitor (the screen image is our own render) |
| industrial_wall_lamp | https://polyhaven.com/a/industrial_wall_lamp | stair bulkhead lights |
| covered_car | https://polyhaven.com/a/covered_car | exterior |
| metal_trash_can | https://polyhaven.com/a/metal_trash_can | exterior |
| Camera_01 | https://polyhaven.com/a/Camera_01 | darkroom |
| plastic_bottle_gallon | https://polyhaven.com/a/plastic_bottle_gallon | darkroom |

### Poly Haven HDRI (CC0)
| Asset | Page | Used in |
|---|---|---|
| kloppenheim_07_puresky (2k) | https://polyhaven.com/a/kloppenheim_07_puresky | exterior night sky, tinted to a sodium-lit overcast |

### The game's own assets reused (already in `provenance/assets.jsonl`)
- **Textures:**
  - T_WallTileSmall: from Poly Haven long_white_tiles. Used for the lobby dado.
  - T_TileWall: from ambientCG Tiles133C. Used for the kitchen splashback, darkroom tiles and office wainscot.
  - T_Plaster: from Poly Haven peeling_painted_wall. Used for the office's green plaster.
  - T_FloorConcrete: from Poly Haven concrete_floor_02.
  - T_Ceiling: from Poly Haven ceiling_interior.
  - T_Rust: from Poly Haven green_metal_rust. Used for the case cabinet's enamel.
  - T_FloorSmallTile: from Poly Haven floor_tiles_09. Used for the darkroom floor.
  - T_CaseBoard: own work.
- **Props:**
  - From Poly Haven CC0 models: SM_OfficeDesk (metal_office_desk), SM_SchoolChair (SchoolChair_01), SM_WallClock (wall_clock), SM_TrashCanRusty and SM_TrashCan (metal_trash_can), SM_BinderClosed (binder_notebook), SM_Clipboard (clipboard), SM_WoodChair (painted_wooden_chair_02), SM_Bucket (wooden_bucket_01) and SM_CardboardBox (cardboard_box_01).
  - Own work: SM_DeskLamp, SM_Radiator, SM_CaseBoardFrame and SM_LampPendant.

## The images and what each uses

| File | What it shows | Sources beyond own work |
|---|---|---|
| `exterior_night.jpg` | Harrow Court seen from the side street opposite. It shows the brick block with exposed concrete floor bands, the projecting stair core with its two slit windows lit on some floors, a few lit flats, low-pressure sodium lamps, wet setts and puddles, the lit entrance, and dock cranes and estuary lights faint in the sea fret down the hill. | red_brick_03, cobblestone_01, concrete_pavement, concrete_wall_008, rough_linen, rusty_painted_metal; covered_car, metal_trash_can; kloppenheim_07_puresky |
| `lobby.jpg` | The ground-floor lobby: terrazzo floor, porter's desk with the CCTV monitor showing the stair camera at 23:31, and the wall of brass letterboxes (2B VALE has a letter in it). There is a notice board with "lift out of service" and coffee-morning notices, the wired-glass street door with a buzzer panel, and two fluorescent battens, one of them dead. Wet footprints lead in from a wet mat. | terrazzo_tiles, painted_plaster_wall, wood_table_001, concrete_floor_02; television_02, vintage_electric_kettle; game: T_WallTileSmall, SM_Radiator, SM_WoodChair, SM_Bucket, SM_CardboardBox, SM_TrashCan |
| `stairwell_lift.jpg` | The stair core at the first-floor landing. It shows the dog-leg concrete stair, painted square balusters with a timber handrail, and the cage lift in its mesh shaft with a scissor gate and an OUT OF ORDER card. The car is stuck with its floor 1.15 m above the landing and its bulb still on. A timer switch, a gloss dado and bulkhead lights complete the scene. | concrete_wall_008, terrazzo_tiles, concrete_floor_02, painted_plaster_wall, green_metal_rust, rusty_painted_metal, wood_table_001, linoleum_brown; industrial_wall_lamp |
| `corridor.jpg` | The second-floor corridor: polished brown lino, flat doors with brass numbers, peepholes and letter plates. 2A is open on its chain with a lamp deep inside, and a TV's light shows under 2C. There is a mat and a pint of milk at 2B, the fire hose reel in its recess, and two of the four opal lights are dead. | linoleum_brown, painted_plaster_wall, wood_table_001 |
| `kitchen_tomorrow.jpg` | Flat 2B's kitchen tomorrow, seen from the hall by torchlight through an X of police tape. A chair is pushed back and tipped, and the tea service has one cup on its side with a stain. The knife block is one knife short, and the dumbwaiter hatch beside the window is unlatched and ajar. A white sheet (cloth simulation) lies over a shape on the lino. There is no body, no blood and no gore. | old_linoleum_flooring_01, painted_plaster_wall, wood_table_001, rough_linen; tea_set_01, dining_table, painted_wooden_chair_01, vintage_electric_kettle; game: T_TileWall |
| `darkroom.jpg` | Flat 3D's bathroom used as a darkroom. Contact sheets and negatives are pegged on a line, and three dishes sit on a board across the bath. There are brown chemical bottles (developer, stop, fixer, and one labelled poison), the enlarger with its lamp on, and a red safelight. | painted_plaster_wall, wood_table_001, rough_linen; Camera_01, plastic_bottle_gallon; game: T_TileWall, T_FloorSmallTile |
| `office_drawer.jpg` | The Warden's office, the game's home screen, with the case cabinet's bottom drawer pulled open and labelled TOMORROW'S FILES. Inside is a manila folder stamped DATED THU 18 OCT 1979 with the crime-scene print paper-clipped to it. The 1960s rotary desk phone and the warm desk lamp are in view. | game: T_Plaster, T_TileWall, T_FloorConcrete, T_Ceiling, T_Rust, T_CaseBoard, SM_OfficeDesk, SM_DeskLamp, SM_SchoolChair, SM_CaseBoardFrame, SM_WallClock, SM_TrashCanRusty, SM_BinderClosed, SM_Clipboard, SM_Radiator, SM_LampPendant |

Note: in this reference the case cabinet is turned to face the room, so the open drawer is not hidden behind the desk.
The game's `OfficeBuilder` has it facing −x.
