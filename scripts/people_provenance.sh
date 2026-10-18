#!/usr/bin/env bash
# Provenance lines for the Tomorrow's Files people in Unity (after PeopleSetup copied them into
# Assets/Art/Characters/People): one line per FBX and texture, replacing older lines.
#   scripts/people_provenance.sh            # every person with an FBX in Unity
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
prov="$here/tools/provenance"
dir="$here/unity/Assets/Art/Characters/People"
cmu="CMU Graphics Lab Motion Capture Database (free for all uses, may be included in commercially sold products, not resold as data; provenance/terms/CMU_mocap_terms.txt)"
for fbx in "$dir"/SK_*.fbx; do
  [ -f "$fbx" ] || continue
  tag="$(basename "$fbx" .fbx)"; tag="${tag#SK_}"
  look="$(grep -l "^tag: $tag\$" "$here"/data/people/*.yaml | head -1)"
  base="$(grep -q '^sex: female' "$look" && echo GEO-body_female_realistic || echo GEO-body_male_realistic)"
  takes="$(python3 -c "import json;d=json.load(open('$here/blender/people/out/SK_$tag.json'));print(', '.join(sorted({c.get('source','').replace('CMU mocap ','') for c in d.get('clips',{}).values() if c.get('source')})))")"
  "$prov" add --replace --asset "SK_$tag" --path "Assets/Art/Characters/People/SK_$tag.fbx" \
    --tool "Blender 4.2 (blender/scripts/people: body, garments, game_mesh, materials, game_bake, animate, faceshapes, hair, mocap; scripts/people_game.sh $(basename "$look" .yaml))" \
    --licence "own work on a CC0 base (Blender Studio Human Base Meshes v1.4.1, $base + eyes); animation: $cmu" \
    --sources "data/people/$(basename "$look"); CMU takes $takes" \
    --human-edits "procedural by script from the look data: age/build/face morphs, rig and weights, period clothes and accessories, LODs, face blend shapes (Blink/Worried/Afraid), hair cards, brows and lashes, motion-capture clips retargeted with the look's gait" >/dev/null
  for png in "$dir"/Textures/T_"$tag"_*.png; do
    n="$(basename "$png" .png)"
    case "$n" in *_Hair_*) what="strand atlas (hair_build.py generator, look palette), drawn 2048 shipped 1024";;
                 *_Body_Mask*) what="skin-detail mask (where the shared pore tile shows: face and hands, not lips/eyes), baked by game_bake.py";;
                 *_Body_*) what="skin/eyes baked from procedural materials (people/materials.py: face pass, age lines, pores, iris) at 2048";;
                 *) what="clothes and accessories baked from procedural fabric materials (people/materials.py) at 1024";; esac
    "$prov" add --replace --asset "$n" --path "Assets/Art/Characters/People/Textures/$n.png" \
      --tool "Blender 4.2 (blender/scripts/people, Cycles bake; scripts/people_game.sh)" \
      --licence "own work (procedural, no photo sources; base mesh CC0)" \
      --human-edits "$what" >/dev/null
  done
  echo "provenance: $tag"
done
