"""Adds a provenance line (provenance/assets.jsonl, CLAUDE.md rule 6) for every baked kit texture that has none.
Plain Python (no Blender):  tools/.venv/bin/python blender/scripts/kit/texture_provenance.py"""
import datetime
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
TEX = ROOT / "unity/Assets/Art/Environment/Textures"
LOG = ROOT / "provenance/assets.jsonl"
listed = {json.loads(l)["asset"] for l in LOG.read_text().splitlines() if l.strip()} if LOG.exists() else set()
added = 0
with LOG.open("a") as f:
    for png in sorted(TEX.glob("T_*.png")):
        if png.stem in listed:
            continue
        f.write(json.dumps({"asset": png.stem, "path": str(png.relative_to(ROOT / "unity")), "date": datetime.date.today().isoformat(),
                            "tool": "Blender Cycles bake of procedural shaders (blender/scripts/kit/bake_materials.py)",
                            "plan": "n/a", "licence": "own work", "prompt": "none (no AI generation)", "human_edits": "none yet",
                            "sha256": hashlib.sha256(png.read_bytes()).hexdigest()}) + "\n")
        added += 1
print(f"texture provenance: {added} added, {len(listed)} already listed")
