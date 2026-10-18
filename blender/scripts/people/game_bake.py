"""A person for the game, step 3: bake the sources into atlases (Cycles, selected-to-active), one part per run.

  --part body   : head, neck, hands (and legs under a skirt), eyes -> T_<Tag>_Body_A / _N / _MS  (2048: the face is met
                  up close; Unity's Low/Mid tiers read it at 1024 through the mip limit) + T_<Tag>_Body_Mask (where the
                  shared pore detail normal applies in Unity: skin 1, lips half, eyes and the mouth 0)
  --part outfit : garments + accessories                         -> T_<Tag>_Outfit_A / _N / _MS (1024)
_MS is URP's metallic (R) / smoothness (A): smoothness = 1 - the baked roughness (wet eyes, lips, polished shoes,
brass); metal from each material's `hl_metallic` value, baked through the emission. Baked at 2x and downsampled. The
outfit run also removes the *_high sources and wires the game materials (M_<Tag>_Body, M_<Tag>_Outfit, M_<Tag>_Lens).

Round 2:
  - the outfit is baked GROUP BY GROUP (game_mesh's `hl_pid`): each group's low faces only against that group's own
    sources, then composited by the groups' UV coverage. The collar has its own group and a 3 mm cage, so the shell
    under its leaf never takes the collar's colour (the old jagged white patches at the neck) and the collar's stand
    never takes the leaf's normals.
  - ambient occlusion (Cycles AO from the sources, 2.5 cm) multiplied into the skin albedo: creases, nostrils, ears,
    the eye corners read in a game light that has no small shadows. (Not on the clothes: there the low shell sits
    over the folded sources and its own occlusion came out as dark blotches.)
  - a soft albedo floor on the clothes (no fabric darker than about sRGB 33: a navy uniform is not a black hole).
  - the mouth's inside (the base mesh's mouth bag: seen when Talk/Afraid open the jaw) painted after the bake: dark
    red going to near black inside, a band of teeth under each lip; wet.

    blender -b blender/people/<tag>/person_game.blend -P blender/scripts/people/game_bake.py -- --part body \
        --out blender/people/<tag>/person_game.blend --tex blender/people/out/textures --size 2048 --samples 4
"""
import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pcommon as P  # noqa: E402
import common as C  # noqa: E402
import masks as K  # noqa: E402
import bakeutil as BU  # noqa: E402

OUT = Path(C.arg("--out"))
TEX = Path(C.arg("--tex"))
SIZE = int(C.arg("--size", 1024))
SAMPLES = int(C.arg("--samples", 4))
PART = C.arg("--part", "body")
TEX.mkdir(parents=True, exist_ok=True)

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.device = "GPU"
try:
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = "METAL"
    prefs.get_devices()
    for d in prefs.devices:
        d.use = True
except Exception:
    scene.cycles.device = "CPU"
scene.cycles.samples = SAMPLES
scene.render.bake.margin = 16
if scene.world is None:
    scene.world = bpy.data.worlds.new("bake")
scene.world.light_settings.distance = 0.025
O = bpy.data.objects
T = P.TAG
BIG = SIZE * 2
# outfit bake groups by game_mesh PIECE_ID: (piece ids, source pieces, cage extrusion m)
GROUPS = [((1, 4, 5, 6, 9, 11), ("top", "feet", "cap", "glasses", "curlers"), 0.012),
          ((2,), ("collar",), 0.003),
          ((3,), ("legs", "skirt"), 0.012),
          ((7, 8), ("camera", "watch"), 0.008)]


def select(active, sources):
    bpy.ops.object.select_all(action="DESELECT")
    for s in sources:
        s.hide_render = False
        s.hide_set(False)
        s.select_set(True)
    active.select_set(True)
    bpy.context.view_layer.objects.active = active


def target_material(low):
    if not low.data.materials or low.data.materials[0] is None:
        m = bpy.data.materials.new(f"bake_{low.name}")
        m.use_nodes = True
        low.data.materials.clear()
        low.data.materials.append(m)
    return low.data.materials[0]


def bake_np(low, highs, kind, extrusion, colour=True):
    """One Cycles bake at 2x into a fresh image; returns the (BIG, BIG, 4) float array (row 0 at the bottom)."""
    img = bpy.data.images.new("hl_bake_tmp", BIG, BIG, alpha=False, float_buffer=kind in ("ROUGHNESS", "EMIT", "AO", "NORMAL"))
    img.colorspace_settings.name = "sRGB" if colour else "Non-Color"
    img.generated_color = (0.5, 0.5, 1.0, 1.0) if kind == "NORMAL" else (0, 0, 0, 1)
    for m in low.data.materials:
        nt = m.node_tree
        n = nt.nodes.get("hl_target") or nt.nodes.new("ShaderNodeTexImage")
        n.name = "hl_target"
        n.image = img
        nt.nodes.active = n
    select(low, highs)
    kw = dict(type=kind, use_selected_to_active=True, cage_extrusion=extrusion, max_ray_distance=extrusion * 2.5, margin=4)
    if kind == "DIFFUSE":
        kw["pass_filter"] = {"COLOR"}
    if kind == "NORMAL":
        kw.update(normal_space="TANGENT", normal_r="POS_X", normal_g="POS_Y", normal_b="POS_Z")
    keep = scene.cycles.samples
    if kind == "AO":
        scene.cycles.samples = 24
    bpy.ops.object.bake(**kw)
    scene.cycles.samples = keep
    a = np.array(img.pixels[:], dtype=np.float32).reshape(BIG, BIG, 4)
    for m in low.data.materials:
        m.node_tree.nodes.remove(m.node_tree.nodes["hl_target"])
    bpy.data.images.remove(img)
    P.log("game_bake", f"{low.name} {kind} {BIG}px")
    return a


def down(a):
    """2x -> 1x (box)."""
    return a.reshape(SIZE, 2, SIZE, 2, -1).mean(axis=(1, 3))


def uv_tris(o, faces=None):
    me = o.data
    uv = me.uv_layers.active.data
    out, idx = [], []
    for p in me.polygons:
        if faces is not None and not faces[p.index]:
            continue
        li = list(p.loop_indices)
        for k in range(1, len(li) - 1):
            out.append([uv[li[0]].uv[:], uv[li[k]].uv[:], uv[li[k + 1]].uv[:]])
            idx.append((p.vertices[0], p.vertices[k], p.vertices[k + 1]))
    return np.array(out).reshape(-1, 3, 2), np.array(idx, dtype=np.int64).reshape(-1, 3)


def save_np(a, name, colour=True, alpha=False):
    h, w = a.shape[:2]
    img = bpy.data.images.new(name, w, h, alpha=alpha, float_buffer=False)
    img.colorspace_settings.name = "sRGB" if colour else "Non-Color"
    if alpha:
        img.alpha_mode = "CHANNEL_PACKED"
    px = np.ones((h, w, 4), np.float32)
    px[..., :a.shape[2]] = a[..., :4]
    img.pixels = px.ravel()
    img.filepath_raw = str(TEX / f"{name}.png")
    img.file_format = "PNG"
    img.save()
    return img


def metal_through_emission(highs, on):
    """Route each source material's hl_metallic value into its emission (strength 1) for an EMIT bake."""
    seen = set()
    for h in highs:
        for m in h.data.materials:
            if m is None or m.name in seen:
                continue
            seen.add(m.name)
            nt = m.node_tree
            b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
            src = nt.nodes.get("hl_metallic")
            ec = b.inputs.get("Emission Color") or b.inputs["Emission"]
            es = b.inputs.get("Emission Strength")
            if on:
                if src is not None:
                    nt.links.new(src.outputs[0], ec)
                if es is not None:
                    es.default_value = 1.0
            else:
                for l in list(ec.links):
                    nt.links.remove(l)
                ec.default_value = (0, 0, 0, 1)
                if es is not None:
                    es.default_value = 0.0


def bake_set(low, highs, extrusion, metal, ao=True):
    """Albedo, normal, roughness, metal, AO for one low/high set: {pass: (BIG, BIG, c)}."""
    vis = (low.visible_camera, low.visible_diffuse, low.visible_glossy, low.visible_shadow)
    low.visible_diffuse = low.visible_glossy = low.visible_shadow = False      # the low never occludes its own AO
    r = {"A": bake_np(low, highs, "DIFFUSE", extrusion)[..., :3],
         "N": bake_np(low, highs, "NORMAL", extrusion, colour=False)[..., :3],
         "R": bake_np(low, highs, "ROUGHNESS", extrusion, colour=False)[..., :1],
         "AO": bake_np(low, highs, "AO", extrusion, colour=False)[..., :1] if ao else None}
    if r["AO"] is None:
        r["AO"] = np.ones_like(r["R"])
    if metal:
        metal_through_emission(highs, True)
        r["M"] = bake_np(low, highs, "EMIT", extrusion, colour=False)[..., :1]
        metal_through_emission(highs, False)
    else:
        r["M"] = np.zeros_like(r["R"])
    low.visible_camera, low.visible_diffuse, low.visible_glossy, low.visible_shadow = vis
    return r


def finish(r, cover, name, ao_k, floor, ao_min=0.25):
    """Composite arrays (BIG) -> AO, floor, margins, downsample, save A / N / MS. Returns the 1x arrays."""
    ao = BU.box_blur(r["AO"][..., 0], 2)[..., None]
    ao = ao_min + (1 - ao_min) * np.clip(ao, 0, 1)          # never fully black: the game's lights still shade
    a = r["A"] * (1 - ao_k + ao_k * ao)
    if floor:
        a = BU.albedo_floor(a)
    out = {}
    for k, v in (("A", a), ("N", r["N"]), ("R", r["R"]), ("M", r["M"])):
        v2, _ = BU.dilate(v, cover, 16)
        out[k] = down(v2)
    n = out["N"]
    n = n * 2 - 1
    n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-8
    out["N"] = n * 0.5 + 0.5
    save_np(out["A"], f"{name}_A")
    save_np(out["N"], f"{name}_N", colour=False)
    ms = np.zeros((SIZE, SIZE, 4), np.float32)
    ms[..., 0] = np.clip(out["M"][..., 0], 0, 1)
    ms[..., 3] = np.clip(1.0 - out["R"][..., 0], 0, 1)
    save_np(ms, f"{name}_MS", colour=False, alpha=True)
    return out


def wire(m, albedo, normal, ms, rough):
    nt = m.node_tree
    nt.nodes.clear()
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(b.outputs[0], out.inputs[0])
    a = nt.nodes.new("ShaderNodeTexImage")
    a.image = albedo
    nt.links.new(a.outputs["Color"], b.inputs["Base Color"])
    nimg = nt.nodes.new("ShaderNodeTexImage")
    nimg.image = normal
    nimg.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(nimg.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    if ms is not None:
        mimg = nt.nodes.new("ShaderNodeTexImage")
        mimg.image = ms
        mimg.image.colorspace_settings.name = "Non-Color"
        sep = nt.nodes.new("ShaderNodeSeparateColor")
        nt.links.new(mimg.outputs["Color"], sep.inputs[0])
        inv = nt.nodes.new("ShaderNodeMath")
        inv.operation = "SUBTRACT"
        inv.inputs[0].default_value = 1.0
        nt.links.new(mimg.outputs["Alpha"], inv.inputs[1])
        nt.links.new(inv.outputs[0], b.inputs["Roughness"])
        nt.links.new(sep.outputs[0], b.inputs["Metallic"])
    else:
        b.inputs["Roughness"].default_value = rough
    if "Specular IOR Level" in b.inputs:
        b.inputs["Specular IOR Level"].default_value = 0.5      # URP's fixed F0 0.04


def reload(img, name):
    img.filepath = str(TEX / f"{name}.png")
    img.source = "FILE"
    img.reload()
    return img


def armature_render(objs, on):
    for o in objs:
        for m in o.modifiers:
            if m.type == "ARMATURE":
                m.show_render = on


def co_np(me):
    a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", a)
    return a.reshape(-1, 3)


def mouth_and_detail(body, out):
    """Paint the inside of the mouth (after the bake: rays from outside only ever see the lips) and write the detail
    mask. Interior = a vertex of the mouth region with skin straight in front of it (a ray forward hits the lips)."""
    me = body.data
    co = co_np(me)
    o = C.unplace_np(co)
    x, y, z = o[:, 0], o[:, 1], o[:, 2]
    ax = np.abs(x)
    bvh = BVHTree.FromPolygons([Vector(p) for p in co], [list(p.vertices) for p in me.polygons])
    region = (ax < 0.032) & (z > 1.462) & (z < 1.523) & (y < -0.03) & (y > -0.152)
    depth = np.full(len(co), -1.0)
    for i in np.nonzero(region)[0]:
        hit = bvh.ray_cast(Vector(co[i]) + Vector((0, -0.0012, 0)), Vector((0, -1, 0)), 0.05)
        if hit[0] is not None:
            depth[i] = hit[3] / C.SCALE
    inner = depth > 0
    slit = 1.5005
    # colour by depth behind the lips: a dark wet red, near black deeper in; teeth under each lip
    col = np.zeros((len(co), 3))
    d = np.clip(depth, 0, 1)
    lipdark, red, deep = np.array([0.30, 0.12, 0.11]), np.array([0.14, 0.05, 0.05]), np.array([0.04, 0.015, 0.015])
    f1 = np.clip((d - 0.001) / 0.005, 0, 1)[:, None]
    f2 = np.clip((d - 0.010) / 0.012, 0, 1)[:, None]
    col = lipdark * (1 - f1) + red * f1
    col = col * (1 - f2) + deep * f2
    teeth = inner & (d > 0.009) & (d < 0.017) & (np.abs(z - slit) < 0.006) & (ax < 0.019)
    tk = 0.8 * (1 - np.clip((ax - 0.012) / 0.007, 0, 1)) * np.clip(1 - np.abs(d - 0.013) / 0.005, 0, 1)
    ivory = np.array([0.62, 0.57, 0.48]) * (0.5 + 0.5 * np.clip(1 - np.abs(z - slit) / 0.006, 0, 1))[:, None]
    col = np.where(teeth[:, None], col * (1 - tk[:, None]) + ivory * tk[:, None], col)
    faces = np.zeros(len(me.polygons), bool)
    for p in me.polygons:
        faces[p.index] = all(inner[v] for v in p.vertices)
    tris, idx = uv_tris(body, faces)
    n_in = int(faces.sum())
    if n_in:
        buf = np.zeros((SIZE, SIZE, 3))
        cov = BU.raster(tris, SIZE, col[idx], buf)
        cov2 = np.zeros_like(cov)
        BU.raster(tris, SIZE, cover=cov2)
        a = out["A"].copy()
        a[cov] = buf[cov]
        save_np(a, f"T_{T}_Body_A")
        nflat = out["N"].copy()
        nflat[cov] = (0.5, 0.5, 1.0)
        save_np(nflat, f"T_{T}_Body_N", colour=False)
        ms = np.zeros((SIZE, SIZE, 4), np.float32)
        ms[..., 0] = np.clip(out["M"][..., 0], 0, 1)
        ms[..., 3] = np.clip(1.0 - out["R"][..., 0], 0, 1)
        ms[cov, 3] = 0.62                                     # wet
        save_np(ms, f"T_{T}_Body_MS", colour=False, alpha=True)
    P.log("game_bake", f"mouth: {int(inner.sum())} inside vertices, {n_in} faces painted")
    # detail mask (512): skin 1, lips 0.4, eyes / socket cups / the mouth's inside 0
    lips = K.skin_masks(o)["hl_lips"]
    eye = np.zeros(len(co), bool)
    for e in C.EYES:
        eye |= np.linalg.norm(co - np.array(C.place(e)), axis=1) < 0.0135
    val = np.clip(1.0 - 0.6 * lips, 0, 1)
    val[eye | inner] = 0.0
    S = 512
    tris, idx = uv_tris(body)
    buf = np.zeros((S, S, 1))
    cov = BU.raster(tris, S, val[idx][..., None], buf)
    buf, _ = BU.dilate(buf, cov, 6)
    dm = np.concatenate([np.repeat(buf, 3, axis=2), buf], axis=2)
    save_np(dm, f"T_{T}_Body_Mask", colour=False, alpha=True)


if PART == "body":
    body = O["GEO-Warden_body"]
    m = target_material(body)
    m.name = f"M_{T}_Body"
    highs = [o for o in O if o.name.endswith("_high") and o.get("hl_mat") in ("skin", "eye")]
    armature_render([body], False)
    r = bake_set(body, highs, 0.012, metal=False)
    tris, _ = uv_tris(body)
    cover = BU.raster(tris, BIG)
    # no AO on the eyeballs and the socket cups behind them (their corners would go black)
    co_ = co_np(body.data)
    near_eye = np.zeros(len(co_), bool)
    for e in C.EYES:
        near_eye |= np.linalg.norm(co_ - np.array(C.place(e)), axis=1) < 0.0135
    efaces = np.array([all(near_eye[v] for v in p.vertices) for p in body.data.polygons])
    if efaces.any():
        et, _ = uv_tris(body, efaces)
        r["AO"][BU.raster(et, BIG)] = 1.0
    out = finish(r, cover, f"T_{T}_Body", 0.6, floor=False)
    mouth_and_detail(body, out)
    armature_render([body], True)
    for o in highs:
        bpy.data.objects.remove(o)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
else:
    outfit = O["GEO-Warden_outfit"]
    body = O["GEO-Warden_body"]
    mo = target_material(outfit)
    mo.name = f"M_{T}_Outfit"
    allhighs = [o for o in O if o.name.endswith("_high") and o.get("hl_mat") not in ("skin", "eye")]
    armature_render([outfit], False)
    me = outfit.data
    pid = np.zeros(len(me.polygons), np.int64)
    if "hl_pid" in me.attributes:
        me.attributes["hl_pid"].data.foreach_get("value", pid)
    comp = {k: np.zeros((BIG, BIG, c), np.float32) for k, c in (("A", 3), ("N", 3), ("R", 1), ("M", 1), ("AO", 1))}
    comp["N"][:] = (0.5, 0.5, 1.0)
    comp["AO"][:] = 1.0
    cover = np.zeros((BIG, BIG), bool)
    for ids, pieces, ext in GROUPS:
        faces = np.isin(pid, ids)
        hs = [h for h in allhighs if h.get("hl_piece") in pieces]
        if not faces.any() or not hs:
            continue
        part = bpy.data.objects.new("hl_bake_group", outfit.data.copy())
        scene.collection.objects.link(part)
        part.matrix_world = outfit.matrix_world.copy()
        for mm in list(part.modifiers):
            part.modifiers.remove(mm)
        bm = bmesh.new()
        bm.from_mesh(part.data)
        bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if not faces[f.index]], context="FACES")
        bm.to_mesh(part.data)
        bm.free()
        r = bake_set(part, hs, ext, metal=True, ao=False)     # no AO on cloth: the low shell itself occludes the
        # folded sources under it (a camouflage of dark blotches); the folds live in the normal map
        tris, _ = uv_tris(outfit, faces)
        g = BU.raster(tris, BIG)
        for k in comp:
            comp[k][g] = r[k][g]
        cover |= g
        P.log("game_bake", f"group {pieces}: {int(faces.sum())} faces, cage {ext * 1000:.0f} mm")
        mesh = part.data
        bpy.data.objects.remove(part)
        bpy.data.meshes.remove(mesh)
    finish(comp, cover, f"T_{T}_Outfit", 0.3, floor=True, ao_min=0.45)
    armature_render([outfit], True)
    for o in [o for o in O if o.name.endswith("_high")]:
        bpy.data.objects.remove(o)
    # game materials from the images on disk
    imgs = {}
    for part in ("Body", "Outfit"):
        for k in ("A", "N", "MS"):
            name = f"T_{T}_{part}_{k}"
            img = bpy.data.images.get(name) or bpy.data.images.load(str(TEX / f"{name}.png"), check_existing=True)
            imgs[(part, k)] = reload(img, name)
    wire(target_material(body), imgs[("Body", "A")], imgs[("Body", "N")], imgs[("Body", "MS")], 0.5)
    wire(mo, imgs[("Outfit", "A")], imgs[("Outfit", "N")], imgs[("Outfit", "MS")], 0.8)
    lens = O.get("GEO-Warden_lens")
    if lens is not None:
        ml = target_material(lens)
        ml.name = f"M_{T}_Lens"
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
P.log("game_bake", f"{PART} -> {OUT}")
