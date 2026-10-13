"""Shared helpers for the headless Blender scripts (research/27 Days 42-43).

Runs inside Blender's Python (bpy). Written for Blender 5.2 LTS (CLAUDE.md); kept to API that also exists in 4.2 LTS.
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
CONFIG = ROOT / "blender/config/asset_budgets.json"
LOD_RE = re.compile(r"^(?P<base>.+?)_LOD(?P<n>[0-9])$")


def script_args() -> list[str]:
    """Arguments after `--` on the Blender command line."""
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def load_config() -> dict:
    return json.loads(CONFIG.read_text())


def lod_of(name: str) -> tuple[str, int]:
    """'SM_Crate_LOD1' -> ('SM_Crate', 1); names without a suffix are LOD0."""
    m = LOD_RE.match(name)
    return (m.group("base"), int(m.group("n"))) if m else (name, 0)


def asset_meshes() -> list:
    """Render meshes of the asset: every mesh object except collision (COL_) and bake sources (*_high)."""
    return [o for o in bpy.context.scene.objects
            if o.type == "MESH" and not o.name.startswith("COL_") and not o.name.lower().endswith("_high")]


def triangles(obj) -> int:
    """Triangles after modifiers (what the engine will get)."""
    deps = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(deps)
    mesh = ev.to_mesh()
    try:
        mesh.calc_loop_triangles()
        return len(mesh.loop_triangles)
    finally:
        ev.to_mesh_clear()


def is_skinned(obj) -> bool:
    return any(m.type == "ARMATURE" for m in obj.modifiers) or (obj.parent is not None and obj.parent.type == "ARMATURE")


def armature_of(obj):
    for m in obj.modifiers:
        if m.type == "ARMATURE" and m.object is not None:
            return m.object
    return obj.parent if obj.parent is not None and obj.parent.type == "ARMATURE" else None


def asset_base(objs) -> str:
    bases = sorted({lod_of(o.name)[0] for o in objs})
    return bases[0] if bases else "Asset"
