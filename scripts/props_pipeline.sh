#!/usr/bin/env bash
# Poly Haven CC0 props for the sanatorium (owner 2026-10-13: "ultra realistic, every object real").
# SM_BedFrame (old_bed_frame) was superseded 2026-10-15 by the golden kit bed (blender/scripts/kit/golden/bed.py).
#   scripts/props_pipeline.sh                 # every prop
#   scripts/props_pipeline.sh SM_OfficeDesk   # one prop
# Needs the downloads in vendor_downloads/polyhaven/<id>/ (git-ignored; fetched from https://api.polyhaven.com/files/<id>,
# gltf 2k, plus _files.json and _info.json). Per prop: blender/scripts/props/import_polyhaven.py -> blender/props/<Name>.blend
# -> scripts/asset_pipeline.sh --no-unity (validate, LODs, FBX) -> sha256 on the FBX provenance line.
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
BLENDER="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
py="$here/tools/.venv/bin/python"
mkdir -p "$here/logs"

# name | poly haven id | class | max texture px | object filter (regex, - = all) | placement | description
PROPS=$(cat <<'EOF'
SM_OfficeDesk|metal_office_desk|prop|2048|-|floor|Heavy grey steel double-pedestal office desk, six drawers; drawer side faces -Z
SM_Wheelchair|wheelchair_01|prop|1024|-|floor|Worn vintage steel-and-leather wheelchair
SM_TrashCan|metal_trash_can|prop|1024|^metal_trash_can(?!_rust)|floor|Galvanised metal dustbin with its lid leaning against it
SM_TrashCanRusty|metal_trash_can|prop|1024|rust|floor|Rusted galvanised dustbin with its lid leaning against it
SM_WallClock|wall_clock|prop|1024|-|wall|Round institutional wall clock with glass cover; back at +Z, face toward -Z
SM_Clipboard|clipboard|prop|1024|-|surface|Hardboard clipboard with metal clip and a sheet of paper
SM_OfficePapers|office_notepads|prop|1024|-|surface|Flat scatter of loose A4 sheets, a yellow legal pad, notes and sticky notes (about 1.1 x 0.65 m)
SM_MedicalBox|medical_box|prop|1024|-|surface|Metal first-aid / medical case with latches and handle
SM_SchoolChair|SchoolChair_01|prop|1024|-|floor|Old tubular steel chair with wooden seat and back
SM_FluorescentTwin|mounted_fluorescent_lights|prop|1024|_d$|ceiling|Surface-mounted twin-tube fluorescent batten; mounting face is the top (y max), tubes face down
SM_MetalStool|metal_stool_01|prop|1024|-|floor|Round steel lab/clinic stool
SM_Suitcase01|vintage_suitcase|hero_prop|1024|vintage_suitcase_01|floor|Vintage leather suitcase standing upright (variant 1)
SM_Suitcase02|vintage_suitcase|hero_prop|1024|vintage_suitcase_02|floor|Vintage leather suitcase standing upright (variant 2)
SM_PaintedCabinet|painted_wooden_cabinet|prop|2048|-|floor|Low painted wooden cabinet, two doors and two drawers, worn paint
SM_BinderOpen|binder_notebook|prop|1024|^binder_notebook$|surface|Open ring-binder notebook lying flat
SM_BinderClosed|binder_notebook|prop|1024|closed|surface|Closed ring-binder notebook lying flat
SM_Nightstand|painted_wooden_nightstand|prop|1024|-|floor|Small painted wooden bedside nightstand with one drawer and an open shelf, worn paint
SM_SteelShelves|steel_frame_shelves_01|prop|2048|-|floor|Tall grey steel-frame storage shelving unit, open shelves (stores, basement)
SM_WoodShelves|painted_wooden_shelves|prop|1024|-|floor|Narrow painted wooden open shelf unit, chipped paint
SM_WoodTable|painted_wooden_table|prop|1024|-|floor|Long painted wooden refectory/work table (about 2.4 m), worn paint
SM_WoodChair|painted_wooden_chair_02|prop|1024|-|floor|Painted wooden kitchen/ward chair with spindle back, worn paint
SM_WoodBench|painted_wooden_bench|prop|1024|-|floor|Painted wooden bench with backrest, worn paint
SM_Crate|wooden_crate_01|prop|1024|-|floor|Wooden storage crate with lid and latch
SM_CardboardBox|cardboard_box_01|prop|1024|-|floor|Worn closed cardboard storage box
SM_BleachBottle|bleach_bottle|prop|1024|-|surface|Plastic bleach bottle with handle
SM_CleanerBottle|multi_cleaner_bottle|prop|1024|-|surface|Plastic trigger-spray cleaner bottle with label
SM_RustedCan|can_rusted|prop|1024|-|surface|Rusted open tin can
SM_TrashBag|trashbag|prop|1024|-|floor|Full black plastic rubbish bag, tied
SM_Bucket|wooden_bucket_01|prop|1024|-|floor|Old wooden bucket with metal bands and a wire handle
SM_MetalJug|metal_jug|prop|1024|-|surface|Dented metal water jug with handle
SM_CassettePlayer|cassette_player|prop|1024|-|surface|Portable cassette tape recorder standing upright, speaker grille and tape door toward -Z, carry handle on top; tape window is opaque
SM_Chalkboard|standing_chalkboard_01|prop|1024|-|floor|Free-standing A-frame wooden chalkboard
SM_DayBed|vintage_day_bed|prop|2048|-|floor|Vintage upholstered day bed / chaise with mattress
SM_Toolbox|metal_toolbox|prop|1024|-|floor|Closed metal cantilever toolbox with handle
SM_PropaneTank|propane_tank|prop|1024|-|floor|Upright steel propane gas cylinder
SM_FuseBox|utility_box_01|prop|1024|-|floor|Free-standing grey steel electrical / fuse cabinet on a vented plinth (1.12 m); door toward -Z, flat back at +Z so it can stand against a wall
SM_CagedSconce|industrial_caged_sconce|prop|1024|sconce_a$|wall|Industrial caged wall light (variant a of three), emissive bulb; back plate at +Z, lamp sticks out toward -Z
SM_Mirror|ornate_mirror_01|prop|1024|-|wall|Ornate framed wall mirror; back at +Z, mirror face toward -Z
SM_GrandfatherClock|vintage_grandfather_clock_01|prop|2048|-|floor|Vintage wooden grandfather (longcase) clock with glass door, dial and hands
SM_RubberBoots|rubber_boots|prop|1024|dirt|floor|Pair of muddy rubber boots standing side by side (dirty variant)
SM_Spectacles|round_spectacles|prop|1024|-|surface|Round wire-frame spectacles with glass lenses, temples open
SM_Bookshelf|wooden_bookshelf_worn|prop|2048|-|floor|Worn wooden bookshelf, empty open shelves
SM_MetalRack|worn_metal_rack|prop|2048|-|floor|Worn painted metal rack / shelving
SM_OilLamp|vintage_oil_lamp|prop|1024|^vintage_oil_lamp(_glass)?$|surface|Vintage brass oil lamp with glass chimney, unlit (flame mesh dropped)
# Harrow Court flats (Tomorrow's Files P6): a 1964 council block lived in until 1979
SM_KitchenChair|painted_wooden_chair_01|prop|1024|-|floor|White painted wooden kitchen chair
SM_Kettle|vintage_electric_kettle|prop|1024|-|surface|Vintage chrome electric kettle with a thermometer dial
SM_TeaSet|tea_set_01|prop|1024|-|surface|Porcelain tea service: pot, jug, sugar bowl, cups and saucers
SM_EnamelPot|pot_enamel_01|prop|512|-|surface|Brown enamel cooking pot with lid
SM_Sofa|sofa_02|prop|2048|-|floor|Buttoned leather two-seat sofa
SM_Armchair|GreenChair_01|prop|1024|-|floor|Upholstered armchair, green fabric, carved wooden frame
SM_MantelClock|mantel_clock_01|prop|1024|-|surface|Wooden mantel clock with a white dial
SM_IronBed|old_bed_frame|hero_prop|2048|-|floor|Old painted iron bedstead with a wire spring
SM_SideTable|side_table_01|prop|1024|-|floor|Small wooden side table with a shelf
EOF
)

fail=0
while IFS='|' read -r name id cls tex sel place desc; do
  [ -z "$name" ] && continue
  [ $# -gt 0 ] && [[ " $* " != *" $name "* ]] && continue
  log="$here/logs/props_$name.log"
  args=(--id "$id" --name "$name" --class "$cls" --max-tex "$tex" --placement "$place" --desc "$desc")
  [ "$sel" != "-" ] && args+=(--select "$sel")
  # the shared pipeline only appends a provenance line when none exists: drop the old one so it is rewritten
  "$py" - "$here/provenance/assets.jsonl" "$name" <<'PY'
import json, sys
p, name = sys.argv[1], sys.argv[2]
lines = [l for l in open(p).read().splitlines() if l.strip()]
open(p, "w").write("".join(l + "\n" for l in lines if json.loads(l).get("asset") != name))
PY
  rm -f "$here/reports/assets/${name}"*.json
  if "$BLENDER" -b --factory-startup -P "$here/blender/scripts/props/import_polyhaven.py" -- "${args[@]}" > "$log" 2>&1 \
     && "$here/scripts/asset_pipeline.sh" "$here/blender/props/$name.blend" --class "$cls" --no-unity >> "$log" 2>&1; then
    "$py" - "$here/provenance/assets.jsonl" "$name" "$here/unity/Assets/Art/Props/$name.fbx" <<'PY'
import hashlib, json, sys
p, name, fbx = sys.argv[1:]
lines = [json.loads(l) for l in open(p).read().splitlines() if l.strip()]
for l in lines:
    if l.get("asset") == name:
        l["sha256"] = hashlib.sha256(open(fbx, "rb").read()).hexdigest()
open(p, "w").write("".join(json.dumps(l) + "\n" for l in lines))
PY
    echo "ok   $name ($cls): $(grep -h '^\[import_polyhaven\]' "$log" | sed 's/.*<- //')"
  else
    echo "FAIL $name ($cls): see logs/props_$name.log"; grep -E "ERROR|Traceback|Error" "$log" | head -5 || true; fail=1
  fi
done <<< "$PROPS"
exit $fail
