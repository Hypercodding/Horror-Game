"""data/people/<id>.yaml -> blender/people/<tag>/spec.json: what the Blender stages read (Blender's Python has no YAML).

`char` is what blender/scripts/warden/common.py needs to treat the person like one of the Wardens (base body, height,
warp, hairline style, work/output folders, sole height); `look` is the whole data file for the people stages.

    tools/.venv/bin/python blender/scripts/people/make_spec.py data/people/irene_vale.yaml
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parents[3]
BASES = {   # Human Base Meshes v1.4.1 (CC0): realistic bodies, bare feet to crown (measured, blender/scripts/warden)
    "male": dict(base="GEO-body_male_realistic", base_height=1.684, joint_warp=False),
    "female": dict(base="GEO-body_female_realistic", base_height=1.641, joint_warp=True),
}
SOLE = {"work_boots": 0.025, "shoes": 0.018, "slippers": 0.012}


def spec(path: Path) -> dict:
    look = yaml.safe_load(path.read_text())
    tag = look["tag"]
    work = ROOT / "blender/people" / tag.lower()
    b = BASES[look["sex"]]
    char = dict(tag=tag, base=b["base"], base_height=b["base_height"], bare=float(look["height_m"]), work="",
                work_dir=str(work), out_dir=str(ROOT / "blender/people/out"), warp=True, joint_warp=b["joint_warp"],
                hair=look["hair"]["style"], beard=None, sculpt=None, sole=SOLE[look["outfit"]["feet"]["style"]],
                person=look["person"], female=look["sex"] == "female")
    return {"char": char, "look": look, "source": str(path.relative_to(ROOT))}


def main():
    src = Path(sys.argv[1]).resolve()
    s = spec(src)
    out = Path(s["char"]["work_dir"]) / "spec.json"
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(s, indent=1) + "\n")
    print(out)


if __name__ == "__main__":
    main()
