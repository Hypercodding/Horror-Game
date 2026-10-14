"""The Matron for the game, step 2: hair cards from the hero hair (phones cannot draw 6,000 strands).

Three layers of strand-clump cards and a 2048 strand atlas (own work), built by hair_build.py; LOD1/LOD2 keep the
inner mass and fewer locks. Skinning: roots follow the head, tips blend towards the neck and chest.

    blender -b blender/matron/matron_game.blend -P blender/scripts/matron/hair_cards.py -- --out blender/matron/matron_game.blend --tex unity/Assets/Art/Monsters/Textures
"""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import hair_build as HB  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(argv[argv.index("--out") + 1])
TEX = Path(argv[argv.index("--tex") + 1])
TEX.mkdir(parents=True, exist_ok=True)

hair = bpy.data.objects["HAIR-Matron"]
rig = bpy.data.objects["RIG-Matron"]
for obj, _ in HB.build_all(hair, rig, "head", body=bpy.data.objects.get("GEO-Matron_body")):
    mat = bpy.data.materials.get("M_MatronHairCards") or bpy.data.materials.new("M_MatronHairCards")
    obj.data.materials.append(mat)
HB.save_textures(TEX)
bpy.data.objects.remove(hair)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
print(f"[matron/hair_cards] -> {OUT}")
