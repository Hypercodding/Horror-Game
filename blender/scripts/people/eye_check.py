"""Round 5: measure a person's eyes on the game asset (LOD0 of person_final/person_mocap.blend) and write
reports/people/<tag>_eyes.json:
  - per eye: the eyeball's sphere, the upper/lower lid margins over its centre and the iris' radius (mm)
  - per expression (rest, Blink, Worried, Afraid at weight 1): the eyeball area still seen from the front (mm^2,
    rays every 0.5 mm) and the margins: Blink must show 0
  - slide: over every Person_* clip (every 6th frame), how far each eyeball's centre is from where the lid ring's rigid motion
    (Kabsch) would carry it (mm): round 4's eyes were weighted differently from their lids and slid up to several mm

    blender -b blender/people/<tag>/person_mocap.blend -P blender/scripts/people/eye_check.py -- --out reports/people/<tag>_eyes.json
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
import common as C  # noqa: E402
import eyelids as EL  # noqa: E402

out = Path(C.arg("--out"))
scene = bpy.context.scene
body = next(o for o in scene.objects if o.type == "MESH" and o.name.endswith("_LOD0") and "Hair" not in o.name)
rig = next(o for o in scene.objects if o.type == "ARMATURE")
me = body.data
n = len(me.vertices)
Mw = np.array(body.matrix_world)


def wco(a):
    return a @ Mw[:3, :3].T + Mw[:3, 3]


co = np.empty(n * 3)
me.vertices.foreach_get("co", co)
co = wco(co.reshape(-1, 3))
mb = [i for i, m in enumerate(me.materials) if m and m.name.endswith("_Body")][0]
faces = [list(p.vertices) for p in me.polygons if p.material_index == mb]
par = list(range(n))


def find(i):
    while par[i] != i:
        par[i] = par[par[i]]
        i = par[i]
    return i


for e in me.edges:
    a, b = find(e.vertices[0]), find(e.vertices[1])
    if a != b:
        par[a] = b
roots = np.array([find(i) for i in range(n)])
EYES = []
eyemask = np.zeros(n, bool)
ballmask = np.zeros(n, bool)
for e in EL.EYES:
    ce = np.array(C.place(e))
    near = np.linalg.norm(co - ce, axis=1) < 0.022
    parts = [roots == r for r in np.unique(roots[near]) if near[roots == r].all()]
    parts.sort(key=lambda p: co[p][:, 1].min())                # the eyeball reaches furthest forward; then its cup
    ball = parts[0]
    pts = co[ball]
    c0 = pts.mean(0)
    dd = np.linalg.norm(pts - c0, axis=1)
    c, R = EL.fit_sphere(pts[dd <= np.median(dd) * 1.002])
    rmax = float(dd.max())
    lid = (~np.any(parts, axis=0)) & (np.linalg.norm(co - c, axis=1) < R + 0.007) & (co[:, 1] < c[1])
    EYES.append({"c": c, "R": R, "rmax": rmax, "ball": ball, "lid": lid})
    for p in parts:
        eyemask |= p
    ballmask |= ball
sk = me.shape_keys


def keyco(name):
    if name is None:
        return co
    a = np.empty(n * 3)
    sk.key_blocks[name].data.foreach_get("co", a)
    return wco(a.reshape(-1, 3))


rep = {"tag": P.TAG, "eyes": [], "expressions": {}, "slide_mm": {}}
for E in EYES:
    rep["eyes"].append({"x_mm": round(float(E["c"][0]) * 1000, 1), "R_mm": round(E["R"] * 1000, 2),
                        "iris_r_mm": round(EL.IRIS * E["rmax"] * 1000, 2)})
for kname in (None, "Blink", "Worried", "Afraid"):
    if kname and (sk is None or kname not in sk.key_blocks):
        continue
    cc = keyco(kname)
    skinT = BVHTree.FromPolygons([Vector(p) for p in cc], [f for f in faces if not eyemask[f[0]]])
    res = []
    for E in EYES:
        c, R = E["c"], E["R"]
        cnt = 0
        col = []
        at = []
        for dx in np.arange(-0.016, 0.01601, 0.0005):
            for dz in np.arange(-0.010, 0.01001, 0.0005):
                rr = R * R - dx * dx - dz * dz
                if rr <= 0:
                    continue
                y_eye = c[1] - np.sqrt(rr)
                hit = skinT.ray_cast(Vector((c[0] + dx, c[1] - 0.08, c[2] + dz)), Vector((0, 1, 0)), 0.2)
                seen = hit[0] is None or hit[0].y > y_eye
                cnt += seen
                if seen:
                    at.append((round(dx * 1000, 1), round(dz * 1000, 1)))
                if abs(dx) < 1e-6:
                    col.append((dz, seen))
        zs = [dz for dz, v in col if v]
        res.append({"seen_mm2": cnt * 0.25, "upper_mm": round(max(zs) * 1000, 1) if zs else None,
                    "lower_mm": round(min(zs) * 1000, 1) if zs else None})
        if kname == "Blink" and at:                     # where a blink leaves the eye showing (mm from the centre)
            res[-1]["seen_at_mm"] = at[:40]
    rep["expressions"][kname or "rest"] = res
# slide over the clips
deps = bpy.context.evaluated_depsgraph_get()
rest = co
for act in [a for a in bpy.data.actions if a.name.startswith("Person_")]:
    if rig.animation_data is None:
        break
    rig.animation_data.action = act
    f0, f1 = (int(x) for x in act.frame_range)
    worst = 0.0
    for f in range(f0, f1 + 1, 6):
        scene.frame_set(f)
        deps = bpy.context.evaluated_depsgraph_get()
        ev = body.evaluated_get(deps)
        m = ev.to_mesh()
        a = np.empty(len(m.vertices) * 3)
        m.vertices.foreach_get("co", a)
        ev.to_mesh_clear()
        a = wco(a.reshape(-1, 3))
        for E in EYES:
            # the lid ring's rigid motion (Kabsch), applied to the eyeball's rest centre, against where it went
            A_, B_ = rest[E["lid"]], a[E["lid"]]
            ca, cb = A_.mean(0), B_.mean(0)
            U, _, Vt = np.linalg.svd((A_ - ca).T @ (B_ - cb))
            D = np.diag([1.0, 1.0, np.sign(np.linalg.det(Vt.T @ U.T))])
            Rm = Vt.T @ D @ U.T
            want = Rm @ (rest[E["ball"]].mean(0) - ca) + cb
            worst = max(worst, float(np.linalg.norm(a[E["ball"]].mean(0) - want)))
    rep["slide_mm"][act.name] = round(worst * 1000, 2)
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(json.dumps(rep, indent=1) + "\n")
P.log("eye_check", json.dumps({"expressions": rep["expressions"], "slide_max_mm": max(rep["slide_mm"].values()) if rep["slide_mm"] else None}))
