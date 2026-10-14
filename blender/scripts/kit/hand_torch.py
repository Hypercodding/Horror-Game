"""SM_HandTorch: a 1960s-70s hospital night-watch torch, the hero prop in the player's fist (and the teammates').

Lathe-turned steel: a chromed tail cap with a lanyard ring, an enamelled barrel (bottle green, worn to steel on the
edges, grime in the grooves), a diamond-knurled grip band, a slide switch on top where the thumb lies, a flared
head, a chromed bezel, and a glass lens over a faceted reflector and the bulb. Dimensions from hand_torch_dims.py
(shared with the first-person grip solver). Kit axes: beam -Y, top (switch) +Z, origin at the lowest point (the
bezel's edge, 0.034 below the axis), which is what the game's 0.034 offset expects.

One material, HandTorch, baked from procedural shading (own work, no AI) into a 1024 atlas:
  T_HandTorch_A (albedo), _N (tangent normals: knurl, ridges, chips, scratches), _MS (metallic R / smoothness A),
  _E (the lens glowing warm: the bulb is on).

    build only (modules.py does this for the kit):  import hand_torch; hand_torch.build()
    bake the textures:  blender -b --factory-startup -P blender/scripts/kit/hand_torch.py -- --tex <dir> [--size 1024]
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import hand_torch_dims as TD  # noqa: E402

SEG = 32
SWITCH_Y = -0.051        # under the first-person thumb pad (fp_grip.py measured -0.06..-0.04)
ZONES = {"paint": 0, "chrome": 1, "knurl": 2, "glass": 3, "bakelite": 4, "slider": 5}


def _zone(y):
    if y >= 0.0945 or y <= TD.Y_BEZEL[0] + 0.0003:
        return "chrome"
    if TD.Y_KNURL[0] <= y <= TD.Y_KNURL[1]:
        return "knurl"
    return "paint"


def build(name="SM_HandTorch_LOD0"):
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    zl = bm.faces.layers.int.new("hl_zone")
    pj = bm.faces.layers.int.new("hl_proj")          # 1: unwrap by projection (switch, lanyard ring)
    prof = TD.PROFILE
    rings = []
    for y, r in prof:
        if r == 0:
            rings.append([bm.verts.new((0.0, y, 0.0))])
            continue
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * i / SEG), y, r * math.sin(2 * math.pi * i / SEG)))
                      for i in range(SEG)])
    # the lathe strip: u round (arc length), v along the profile (arc length); islands placed later by packing
    vpos = [0.0]
    for (y0, r0), (y1, r1) in zip(prof, prof[1:]):
        vpos.append(vpos[-1] + math.hypot(y1 - y0, r1 - r0))
    circ = 2 * math.pi * TD.R_BARREL
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        zone = _zone(0.5 * (prof[k][0] + prof[k + 1][0]))
        for i in range(SEG):
            j = (i + 1) % SEG
            if len(a) == 1:
                vs = [a[0], b[j], b[i]]
                uvs = [((i + 0.5) / SEG * circ, vpos[k]), ((i + 1) / SEG * circ, vpos[k + 1]), (i / SEG * circ, vpos[k + 1])]
            else:
                vs = [a[i], a[j], b[j], b[i]]
                uvs = [(i / SEG * circ, vpos[k]), ((i + 1) / SEG * circ, vpos[k]), ((i + 1) / SEG * circ, vpos[k + 1]),
                       (i / SEG * circ, vpos[k + 1])]
            f = bm.faces.new(vs[::-1])
            for loop, t in zip(f.loops, uvs[::-1]):
                loop[uv].uv = t
            f[zl] = ZONES[zone]
    # the lens: a shallow dome inside the bezel's lip
    last = rings[-1]
    centre = bm.verts.new((0.0, TD.Y_LENS - 0.0012, 0.0))
    for i in range(SEG):
        j = (i + 1) % SEG
        f = bm.faces.new((last[i], last[j], centre))
        for loop in f.loops:
            p = loop.vert.co
            loop[uv].uv = (p.x * 1.0 + 0.5, p.z * 1.0 + 0.5)
        f[zl] = ZONES["glass"]
    # the slide switch: a low bakelite housing on top, a ridged slider on it
    for (sx, sy, sz, cz, zone) in ((0.0068, 0.0145, 0.0026, TD.R_BARREL + 0.0006, "bakelite"),
                                   (0.0042, 0.0050, 0.0018, TD.R_BARREL + 0.0006 + 0.0026 + 0.0006, "slider")):
        res = bmesh.ops.create_cube(bm, size=1.0)
        cv = res["verts"]
        bmesh.ops.scale(bm, verts=cv, vec=(2 * sx, 2 * sy, 2 * sz))
        bmesh.ops.translate(bm, verts=cv, vec=(0.0, SWITCH_Y + (0.002 if zone == "slider" else 0.0), cz))
        faces = list({f for v in cv for f in v.link_faces})
        edges = list({e for f in faces for e in f.edges})
        bmesh.ops.bevel(bm, geom=edges + cv, offset=min(sx, sz) * 0.45, segments=2, affect="EDGES",
                        profile=0.6)
        for f in bm.faces:
            if not f.loops[0][uv].uv.length and all(abs(l.vert.co.y - SWITCH_Y) < 0.02 for l in f.loops) and \
                    min(l.vert.co.z for l in f.loops) > TD.R_BARREL - 0.002:
                f[zl] = ZONES[zone]
                f[pj] = 1
                for loop in f.loops:
                    loop[uv].uv = (0.001, 0.001)
    # the lanyard ring through the tail cap
    ring = bmesh.ops.create_circle(bm, cap_ends=False, segments=12, radius=0.0062)
    torus_axis_pts = [v.co.copy() for v in ring["verts"]]
    for v in ring["verts"]:
        bm.verts.remove(v)
    tube = []
    for p in torus_axis_pts:
        c = Vector((p.x, TD.Y_TAIL + 0.0055 + p.y, 0.0))
        out = Vector((p.x, p.y, 0)).normalized()
        tube.append([bm.verts.new(c + (out * math.cos(2 * math.pi * k / 6) + Vector((0, 0, 1)) * math.sin(2 * math.pi * k / 6)) * 0.0011)
                     for k in range(6)])
    for i in range(len(tube)):
        a, b = tube[i], tube[(i + 1) % len(tube)]
        for k in range(6):
            f = bm.faces.new((a[k], a[(k + 1) % 6], b[(k + 1) % 6], b[k]))
            f[zl] = ZONES["chrome"]
            n = len(tube)
            for loop, (ii, kk) in zip(f.loops, ((i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k))):
                loop[uv].uv = (ii / n * 0.039, kk / 6 * 0.007)          # ring: 39 mm round, 7 mm across
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    # every part is a closed shell: point the faces outward (the lathe was wound inward; Unity culls back faces, so the
    # barrel vanished and only the inside of the far bezel showed)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    # crisp profile corners, smooth curvature elsewhere (split normals at > 38 degrees)
    sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(38)]
    bmesh.ops.split_edges(bm, edges=sharp)
    # origin at the lowest point (the kit's floor rule; the grip axis is R_HEAD above it)
    zmin = min(v.co.z for v in bm.verts)
    bmesh.ops.translate(bm, verts=list(bm.verts), vec=Vector((0, 0, -zmin)))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    _pack(obj)
    print(f"[hand_torch] {name}: {sum(len(p.vertices) - 2 for p in me.polygons)} tris, origin moved {-zmin:+.3f} m")
    return obj


def _pack(obj):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    me = obj.data
    proj = np.zeros(len(me.polygons), dtype=np.int32)
    me.attributes["hl_proj"].data.foreach_get("value", proj)
    for p in me.polygons:
        p.select = bool(proj[p.index])
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(50), island_margin=0.01)
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(rotate=True, margin=0.006)
    bpy.ops.object.mode_set(mode="OBJECT")


# ------------------------------------------------------------------ baked look

def material(tex_dir=None):
    m = bpy.data.materials.get("M_HandTorch") or bpy.data.materials.new("M_HandTorch")
    m.use_nodes = True
    if tex_dir and (Path(tex_dir) / "T_HandTorch_A.png").exists():
        nt = m.node_tree
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(str(Path(tex_dir) / "T_HandTorch_A.png"), check_existing=True)
        nt.links.new(t.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
    return m


def _srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def bake(obj, tex_dir, size=1024):
    """Albedo, normal, metallic/smoothness and emission from per-face zones and object-space procedural detail."""
    import torch_shader as NB  # noqa: E402
    tex_dir = Path(tex_dir)
    tex_dir.mkdir(parents=True, exist_ok=True)
    me = obj.data
    # zone as a point attribute the shader can read (faces -> corners -> points is fine: zones meet at split edges)
    zf = np.zeros(len(me.polygons), dtype=np.int32)
    me.attributes["hl_zone"].data.foreach_get("value", zf)
    zp = np.zeros(len(me.vertices), dtype=np.float32)
    for p in me.polygons:
        for v in p.vertices:
            zp[v] = zf[p.index]
    a = me.attributes.new("hl_z", "FLOAT", "POINT")
    a.data.foreach_set("value", zp)
    mat = bpy.data.materials.new("bake_torch")
    me.materials.clear()
    me.materials.append(mat)
    s = NB.NT(mat)
    out = NB.torch_shader(s, _srgb)
    s.nt.nodes.active = s.img
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "GPU"
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences
        pr.compute_device_type = "METAL"
        pr.get_devices()
        for dv in pr.devices:
            dv.use = True
    except Exception:
        scene.cycles.device = "CPU"
    scene.cycles.samples = 8
    res = {}
    for kind in ("A", "N", "MS", "E", "AO"):
        img = bpy.data.images.new(f"bake_{kind}", size, size, alpha=False, float_buffer=True)
        img.colorspace_settings.name = "Non-Color"
        s.img.image = img
        s.route(kind, out)
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        if kind == "N":
            bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", margin=8)
        elif kind == "AO":
            scene.world = scene.world or bpy.data.worlds.new("w")
            scene.world.light_settings.distance = 0.01
            scene.cycles.samples = 64
            bpy.ops.object.bake(type="AO", margin=8)
        else:
            bpy.ops.object.bake(type="EMIT", margin=8)
        res[kind] = np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)
        print(f"[hand_torch] baked {kind}")

    def to_srgb(x):
        x = np.clip(x, 0, 1)
        return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)

    def save(name, rgba, srgb):
        img = bpy.data.images.new(name, size, size, alpha=True)
        img.colorspace_settings.name = "sRGB" if srgb else "Non-Color"
        img.pixels = rgba.astype(np.float32).ravel()
        img.filepath_raw = str(tex_dir / f"{name}.png")
        img.file_format = "PNG"
        img.save()

    one = np.ones((size, size))
    ao = res["AO"][..., :1]
    save("T_HandTorch_A", np.dstack([to_srgb(res["A"][..., :3] * (0.45 + 0.55 * ao)), one]), True)
    save("T_HandTorch_N", np.dstack([res["N"][..., :3], one]), False)
    save("T_HandTorch_MS", np.dstack([res["MS"][..., 0], 0 * one, 0 * one, res["MS"][..., 1]]), False)
    save("T_HandTorch_E", np.dstack([to_srgb(res["E"][..., :3]), one]), True)
    print(f"[hand_torch] textures -> {tex_dir}")


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    tex = argv[argv.index("--tex") + 1]
    size = int(argv[argv.index("--size") + 1]) if "--size" in argv else 1024
    bpy.ops.wm.read_factory_settings(use_empty=True)
    o = build()
    bake(o, tex, size)
