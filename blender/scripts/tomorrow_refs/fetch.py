"""Fetch the CC0 sources used by the Harrow Court reference renders (docs/tomorrow/refs/).

    python3 blender/scripts/tomorrow_refs/fetch.py

Everything comes from Poly Haven (CC0 1.0, https://polyhaven.com/license) and lands in the git-ignored
vendor_downloads/tomorrow_refs/{tex,models,hdri}/<id>/. Poly Haven serves single files (no archives), so nothing
has to be extracted or deleted. A manifest (sources.json) records every asset id and URL for the README.
Only the maps the renders use are fetched: diffuse, OpenGL normal, roughness (textures); glTF 1k (models).
"""
from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "vendor_downloads/tomorrow_refs"
API = "https://api.polyhaven.com/files/"

# id -> resolution. Hero surfaces at 2k, everything else 1k.
TEXTURES = {
    "red_brick_03": "2k", "cobblestone_01": "2k", "concrete_pavement": "1k",
    "terrazzo_tiles": "2k", "linoleum_brown": "2k", "old_linoleum_flooring_01": "1k",
    "painted_plaster_wall": "2k", "concrete_wall_008": "2k", "concrete_floor_02": "1k",
    "green_metal_rust": "1k", "rusty_painted_metal": "1k", "wood_table_001": "1k", "rough_linen": "1k",
}
MODELS = [
    "tea_set_01", "painted_wooden_chair_01", "dining_table", "vintage_electric_kettle", "television_02",
    "industrial_wall_lamp", "covered_car", "metal_trash_can", "Camera_01", "plastic_bottle_gallon",
]
HDRIS = {"kloppenheim_07_puresky": "2k"}

MAPS = {"Diffuse": "diff", "nor_gl": "nor_gl", "Rough": "rough"}


def get(url: str, dest: Path) -> None:
    if dest.exists() and dest.stat().st_size > 0:
        return
    dest.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["curl", "-sfL", "-m", "300", "-A", "hollow-laws-refs/1.0", "-o", str(dest), url], check=True)
    print("  ", dest.relative_to(ROOT))


def files(asset: str) -> dict:
    out = subprocess.run(["curl", "-sfL", "-m", "60", "-A", "hollow-laws-refs/1.0", API + asset],
                         check=True, capture_output=True).stdout
    return json.loads(out)


def main() -> int:
    manifest = {"licence": "CC0 1.0 (Poly Haven, https://polyhaven.com/license)", "textures": {}, "models": {},
                "hdris": {}}
    for tid, res in TEXTURES.items():
        f = files(tid)
        manifest["textures"][tid] = {"page": f"https://polyhaven.com/a/{tid}", "files": []}
        for key, short in MAPS.items():
            if key not in f:
                continue
            url = f[key][res]["jpg"]["url"]
            get(url, OUT / "tex" / tid / f"{tid}_{short}.jpg")
            manifest["textures"][tid]["files"].append(url)
    for mid in MODELS:
        f = files(mid)["gltf"]["1k"]["gltf"]
        d = OUT / "models" / mid
        get(f["url"], d / f"{mid}.gltf")
        for rel, inc in f.get("include", {}).items():
            get(inc["url"], d / rel)
        manifest["models"][mid] = {"page": f"https://polyhaven.com/a/{mid}", "files": [f["url"]]}
    for hid, res in HDRIS.items():
        url = files(hid)["hdri"][res]["hdr"]["url"]
        get(url, OUT / "hdri" / f"{hid}.hdr")
        manifest["hdris"][hid] = {"page": f"https://polyhaven.com/a/{hid}", "files": [url]}
    (OUT / "sources.json").write_text(json.dumps(manifest, indent=1))
    return 0


if __name__ == "__main__":
    sys.exit(main())
