"""Shared helpers for the Tomorrow's Files people (blender/scripts/people). The person's look is the JSON written by
make_spec.py from data/people/<id>.yaml (HL_PERSON_SPEC); everything the Warden pipeline already knows (rig, joints,
warp to male-equivalent base coordinates, hairlines) comes from blender/scripts/warden/common.py, which reads the same
file when HL_CHAR is person.<tag>.
"""
from __future__ import annotations

import json
import os
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
WARDEN = HERE.parent / "warden"
for p in (str(HERE), str(WARDEN), str(HERE.parent / "matron")):     # in this order: people, warden, matron
    if p in sys.path:
        sys.path.remove(p)
for i, p in enumerate((str(HERE), str(WARDEN), str(HERE.parent / "matron"))):
    sys.path.insert(i, p)

import common as C  # noqa: E402  (warden/common.py, person-aware)

SPEC = json.loads(Path(os.environ["HL_PERSON_SPEC"]).read_text())
LOOK = SPEC["look"]
TAG = C.TAG
FEMALE = LOOK["sex"] == "female"
BUILD = {"weight": 0.0, "thin": 0.0, "muscle": 0.0, "age": 0.0, "hump": 0.0, **LOOK.get("build", {})}
FACE = {k: 0.0 for k in ("nose_width", "nose_length", "nose_bridge", "nose_tip", "nose_droop", "nose_crooked", "lips",
                         "lip_upper", "lip_protrusion", "mouth_width", "jaw", "chin", "chin_height", "chin_width", "brow",
                         "cheekbones", "cheeks", "eye_hood", "eye_tilt", "ears", "ears_out")}
FACE = {**FACE, "asym": 0.6, **LOOK.get("face", {})}
SKIN = LOOK["skin"]
HAIR = LOOK["hair"]
OUTFIT = LOOK["outfit"]
ACC = {a["kind"]: a for a in LOOK.get("accessories", [])}
GAIT = {"stoop_deg": 0.0, "arm_swing": 1.0, "head_tilt": 4.0, "extra_clips": [], **LOOK["gait"]}
TOP, LEGS, FEET = OUTFIT["top"]["style"], OUTFIT["legs"]["style"], OUTFIT["feet"]["style"]


def srgb(h: str):
    """'#RRGGBB' (sRGB) -> linear RGB tuple."""
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def log(stage: str, msg: str):
    print(f"[people/{stage}] {TAG}: {msg}", flush=True)


def warden_module(name: str):
    """A Warden stage module by file (people/ has stages of the same names: body, hair, ...)."""
    import importlib.util
    key = "warden_" + name
    if key in sys.modules:
        return sys.modules[key]
    spec = importlib.util.spec_from_file_location(key, WARDEN / f"{name}.py")
    mod = importlib.util.module_from_spec(spec)
    sys.modules[key] = mod
    spec.loader.exec_module(mod)
    return mod
