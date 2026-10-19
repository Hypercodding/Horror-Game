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
import eyelids as EL  # noqa: E402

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
_ED = EL.load(scene)
# round 5: the eyeballs' measured centres (game_mesh.py); C.EYES sat 3 mm toward the temples
EYE_C = [np.array(e["c"]) for e in _ED] if _ED else [np.array(C.place(e)) for e in EL.EYES]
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
    a = np.empty(BIG * BIG * 4, np.float32)           # round 4: foreach_get (pixels[:] built a 67M-float Python list
    img.pixels.foreach_get(a)                          # at 4096: ~2 GB per pass, the Mac swapped hard)
    a = a.reshape(BIG, BIG, 4)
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
    img.pixels.foreach_set(px.ravel())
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


def hit_through_emission(highs, on):
    """Every source emits white (strength 1) for an EMIT bake: a texel that stays black is a ray that missed."""
    seen = set()
    for h in highs:
        for m in h.data.materials:
            if m is None or m.name in seen:
                continue
            seen.add(m.name)
            b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            ec = b.inputs.get("Emission Color") or b.inputs["Emission"]
            es = b.inputs.get("Emission Strength")
            for l in list(ec.links):
                m.node_tree.links.remove(l)
            ec.default_value = (1, 1, 1, 1) if on else (0, 0, 0, 1)
            if es is not None:
                es.default_value = 1.0 if on else 0.0


def bake_hits(low, highs, extrusion):
    """(BIG, BIG) bool: where the low's rays found a source (round 3: a miss is a black texel in every pass)."""
    vis = (low.visible_diffuse, low.visible_glossy, low.visible_shadow)
    low.visible_diffuse = low.visible_glossy = low.visible_shadow = False
    hit_through_emission(highs, True)
    a = bake_np(low, highs, "EMIT", extrusion, colour=False)[..., 0]
    hit_through_emission(highs, False)
    low.visible_diffuse, low.visible_glossy, low.visible_shadow = vis
    return a > 0.5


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


def finish(r, cover, name, ao_k, floor, ao_min=0.25, fill=None):
    """Composite arrays (BIG) -> AO, floor, margins, downsample, save A / N / MS. Returns the 1x arrays.
    fill: an island_fill_map index map (round 3, the outfit): holes and padding take their own island's texels."""
    ao = BU.box_blur(r["AO"][..., 0], 2)[..., None]
    ao = ao_min + (1 - ao_min) * np.clip(ao, 0, 1)          # never fully black: the game's lights still shade
    a = r["A"] * (1 - ao_k + ao_k * ao)
    if floor:
        a = BU.albedo_floor(a)
    out = {}
    for k, v in (("A", a), ("N", r["N"]), ("R", r["R"]), ("M", r["M"])):
        if fill is not None:
            v2 = BU.apply_fill(v, fill)
        else:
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
    lipdark, red, deep = np.array([0.22, 0.08, 0.075]), np.array([0.10, 0.035, 0.035]), np.array([0.035, 0.013, 0.013])   # round 3: darker
    f1 = np.clip((d - 0.001) / 0.005, 0, 1)[:, None]
    f2 = np.clip((d - 0.010) / 0.012, 0, 1)[:, None]
    col = lipdark * (1 - f1) + red * f1
    col = col * (1 - f2) + deep * f2
    # round 3: no painted teeth rows (pale bands with dark gaps read as dentures). Only a soft, dim hint of the upper
    # teeth's edge just behind and under the upper lip, fading every way (gaussian in depth, height and width)
    up = np.exp(-((z - (slit + 0.0025)) / 0.0035) ** 2) * (z > slit - 0.003)
    tk = 0.32 * up * np.exp(-((d - 0.010) / 0.004) ** 2) * np.exp(-(ax / 0.013) ** 4) * inner
    hint = np.array([0.30, 0.26, 0.22])
    col = col * (1 - tk[:, None]) + hint * tk[:, None]
    # round 3: the inner face of the lips (the lower lip's top and the upper lip's underside, seen when Talk opens the
    # jaw) is wet dark red, not the lip's skin colour with its lines (the pale striped band that read as dentures)
    nrm = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("normal", nrm)
    nrm = nrm.reshape(-1, 3)
    # the lips' contact faces: a lip surface whose normal points up (down) with the other lip within 4 mm straight
    # above (below) it - found by rays, not by a fixed height (the people's morphs move the mouth)
    w_in = np.zeros(len(co))
    from mathutils import kdtree as _kd
    ins = np.nonzero(inner)[0]
    kdi = _kd.KDTree(max(1, len(ins)))
    for j, vi in enumerate(ins):
        kdi.insert(Vector(co[vi]), j)
    kdi.balance()
    for i in np.nonzero(region & ~inner)[0]:
        if len(ins) == 0 or kdi.find(Vector(co[i]))[2] > 0.006 * C.SCALE:
            continue                                         # only next to the mouth's inside (not the chin's crease)
        nz = nrm[i, 2]
        if abs(nz) < 0.3:
            continue
        d_ = Vector((0, 0, 1.0 if nz > 0 else -1.0))
        hit = bvh.ray_cast(Vector(co[i]) + d_ * 0.0003, d_, 0.004 * C.SCALE)
        if hit[0] is not None:
            w_in[i] = float(np.clip((abs(nz) - 0.3) / 0.3, 0, 1))
    lip_in = w_in > 0
    P.log("game_bake", f"mouth: {int(lip_in.sum())} lip contact vertices darkened")
    alpha = np.where(inner, 1.0, np.where(lip_in, w_in, 0.0))     # blended over the bake; outside: the bake
    col = np.where(lip_in[:, None], lipdark * 0.8, col)
    inner = inner | lip_in
    faces = np.zeros(len(me.polygons), bool)
    for p in me.polygons:
        faces[p.index] = any(inner[v] for v in p.vertices)     # round 3: the border faces too (they kept the baked
        # lip skin with its lip lines: the pale striped "teeth" when Talk opens the mouth); outer corners -> lip red
    tris, idx = uv_tris(body, faces)
    n_in = int(faces.sum())
    if n_in:
        buf = np.zeros((SIZE, SIZE, 4))
        cov = BU.raster(tris, SIZE, np.concatenate([col, alpha[:, None]], axis=1)[idx], buf)
        # soften: the decimated mouth bag's long thin triangles streaked the depth gradient
        wsum = BU.box_blur(cov.astype(np.float64), 3)
        for ch in range(4):
            bl = BU.box_blur(buf[..., ch] * cov, 3)
            buf[..., ch] = np.where(cov, bl / np.maximum(wsum, 1e-6), buf[..., ch])
        a = out["A"].copy()
        al = np.clip(buf[..., 3:4], 0, 1)
        a[cov] = (a * (1 - al) + buf[..., :3] * al)[cov]
        save_np(a, f"T_{T}_Body_A")
        nflat = out["N"].copy()
        nflat[cov] = (0.5, 0.5, 1.0)
        save_np(nflat, f"T_{T}_Body_N", colour=False)
        ms = np.zeros((SIZE, SIZE, 4), np.float32)
        ms[..., 0] = np.clip(out["M"][..., 0], 0, 1)
        ms[..., 3] = np.clip(1.0 - out["R"][..., 0], 0, 1)
        wet = cov & (al[..., 0] > 0.2)
        ms[wet, 3] = 0.30                                     # wet, but no bright bands of highlight inside
        # round 3: the socket cups (game_mesh's hl_cup faces) painted a wet pink conjunctiva, darker deeper in: their
        # faces point inward, so the bake's rays missed them and they came out black (the wedges at the eye corners)
        if "hl_cup" in me.attributes:
            cupf = np.zeros(len(me.polygons), np.int64)
            me.attributes["hl_cup"].data.foreach_get("value", cupf)
            if cupf.any():
                ct, cidx = uv_tris(body, cupf > 0)
                deep_ = np.zeros(len(co))
                for ce in EYE_C:
                    dd = co - ce
                    near = np.linalg.norm(dd, axis=1) < 0.02
                    deep_[near] = np.clip((dd[near, 1] + 0.001) / 0.014, 0, 1)      # 0 at the front, 1 at the back
                # flesh in shade from this person's own skin tone (a fixed pink was a bright fin on dark skin)
                skin_ = np.median(out["A"][BU.raster(uv_tris(body)[0], SIZE)], axis=0)
                pink, dark = skin_ * np.array([0.82, 0.70, 0.67]), skin_ * np.array([0.46, 0.36, 0.35])   # round 5: skin in shade (the outer corner's wedge in 3/4 read as a red hole)
                ccol = pink * (1 - deep_[:, None]) + dark * deep_[:, None]
                cbuf = np.zeros((SIZE, SIZE, 3))
                ccov = BU.raster(ct, SIZE, ccol[cidx], cbuf)
                ccov_d = ccov.copy()
                for _ in range(2):                                    # a little bleed past the cup's islands
                    ccov_d = ccov_d | np.roll(ccov_d, 1, 0) | np.roll(ccov_d, -1, 0) | np.roll(ccov_d, 1, 1) | np.roll(ccov_d, -1, 1)
                cbuf, _ = BU.dilate(cbuf, ccov, 2)
                a[ccov_d] = cbuf[ccov_d]
                nflat[ccov_d] = (0.5, 0.5, 1.0)
                ms[ccov_d, 3] = 0.5
                save_np(a, f"T_{T}_Body_A")
                save_np(nflat, f"T_{T}_Body_N", colour=False)
                P.log("game_bake", f"socket cups: {int(cupf.sum())} faces painted")
        save_np(ms, f"T_{T}_Body_MS", colour=False, alpha=True)
    P.log("game_bake", f"mouth: {int(inner.sum())} inside vertices, {n_in} faces painted")
    # detail mask (512): skin 1, lips 0.4, eyes / socket cups / the mouth's inside 0
    lips = K.skin_masks(o)["hl_lips"]
    eye = np.zeros(len(co), bool)
    for ce in EYE_C:
        eye |= np.linalg.norm(co - ce, axis=1) < 0.0145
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
    # round 5: two bake groups. The skin's faces only against the skin's source, the eyeballs' faces only against the
    # eyes' sources (4 mm cage, no AO). Round 4 baked everything against everything: the lid margins (which lie on the
    # eyeball) caught the eyeball's white and iris - bright flecks and a hard rim on the lids
    skin_h = [o for o in highs if o.get("hl_mat") == "skin"]
    eye_h = [o for o in highs if o.get("hl_mat") == "eye" and not o.name.endswith("_cup_high")]
    me_b = body.data
    nb = len(me_b.vertices)
    co_b = co_np(me_b)
    par_ = list(range(nb))

    def _f(i):
        while par_[i] != i:
            par_[i] = par_[par_[i]]
            i = par_[i]
        return i
    for e_ in me_b.edges:
        a_, b_ = _f(e_.vertices[0]), _f(e_.vertices[1])
        if a_ != b_:
            par_[a_] = b_
    roots_ = np.array([_f(i) for i in range(nb)])
    eye_v = np.zeros(nb, bool)
    for ce in EYE_C:
        near_ = np.linalg.norm(co_b - ce, axis=1) < 0.02
        for r_ in np.unique(roots_[near_]):
            part_ = roots_ == r_
            if near_[part_].all():
                eye_v |= part_
    cupf_ = np.zeros(len(me_b.polygons), np.int64)
    if "hl_cup" in me_b.attributes:
        me_b.attributes["hl_cup"].data.foreach_get("value", cupf_)
    fv = np.array([eye_v[p.vertices[0]] for p in me_b.polygons])
    eye_f = fv & (cupf_ == 0)
    skin_f = ~fv

    def group_part(faces):
        part = bpy.data.objects.new("hl_bake_group", body.data.copy())
        scene.collection.objects.link(part)
        part.matrix_world = body.matrix_world.copy()
        for mm in list(part.modifiers):
            part.modifiers.remove(mm)
        bm_ = bmesh.new()
        bm_.from_mesh(part.data)
        bm_.faces.ensure_lookup_table()
        bmesh.ops.delete(bm_, geom=[f for f in bm_.faces if not faces[f.index]], context="FACES")
        bm_.to_mesh(part.data)
        bm_.free()
        return part

    def drop(part):
        mesh_ = part.data
        bpy.data.objects.remove(part)
        bpy.data.meshes.remove(mesh_)

    tris, _ = uv_tris(body)
    cover = BU.raster(tris, BIG)
    # the body itself sits on the sources: hidden from every ray while its group copies bake (else it occludes the
    # AO: dark blotches wherever the low lies over the high)
    body_vis = (body.visible_camera, body.visible_diffuse, body.visible_glossy, body.visible_shadow, body.hide_render)
    body.visible_camera = body.visible_diffuse = body.visible_glossy = body.visible_shadow = False
    body.hide_render = True
    part = group_part(skin_f)
    r = bake_set(part, skin_h, 0.012, metal=False)
    # round 3: rays that missed bake black (and AO 0) - the socket cups' inward faces missed almost entirely (the
    # black wedges at the eyes' outer corners); misses are filled from their own UV island, the cups painted below
    hit = bake_hits(part, skin_h, 0.012) & BU.raster(uv_tris(body, skin_f)[0], BIG)
    drop(part)
    if eye_f.any() and eye_h:
        part = group_part(eye_f)
        r2 = bake_set(part, eye_h, 0.004, metal=False, ao=False)
        g_e = BU.raster(uv_tris(body, eye_f)[0], BIG)
        hit2 = bake_hits(part, eye_h, 0.004) & g_e
        drop(part)
        for k in ("A", "N", "R"):
            r[k][g_e] = r2[k][g_e]
        del r2
        hit = hit | hit2
        P.log("game_bake", f"eyes baked on their own: {int(eye_f.sum())} faces, {int(g_e.sum())} texels ({BIG}px), "
                           f"{int((g_e & ~hit2).sum())} missed")
    (body.visible_camera, body.visible_diffuse, body.visible_glossy, body.visible_shadow, body.hide_render) = body_vis
    if (cupf_ > 0).any():
        # the socket cups are in neither group (mouth_and_detail paints them): count them as known, or the island fill
        # grows the other islands across the whole atlas looking for them
        hit = hit | BU.raster(uv_tris(body, cupf_ > 0)[0], BIG)
    isl = BU.uv_islands(tris)
    labf = np.zeros((BIG, BIG, 1))
    BU.raster(tris, BIG, np.repeat(isl[:, None, None], 3, axis=1).astype(np.float64), labf)
    fill, _ = BU.island_fill_map(hit, np.where(cover, np.rint(labf[..., 0]).astype(np.int64), 0), pad=2 * 10)
    P.log("game_bake", f"body: rays missed {int((cover & ~hit).sum())} of {int(cover.sum())} texels ({BIG}px), filled from "
                       f"their islands ({int(isl.max())} islands)")
    for k in ("A", "N", "R", "AO"):
        r[k] = BU.apply_fill(r[k], fill)
    # no AO on the eyeballs and the socket cups behind them (their corners would go black)
    co_ = co_np(body.data)
    near_eye = np.zeros(len(co_), bool)
    for ce in EYE_C:
        near_eye |= np.linalg.norm(co_ - ce, axis=1) < 0.0145
    efaces = np.array([all(near_eye[v] for v in p.vertices) for p in body.data.polygons])
    if efaces.any():
        et, _ = uv_tris(body, efaces)
        r["AO"][BU.raster(et, BIG)] = 1.0
    out = finish(r, cover, f"T_{T}_Body", 0.6, floor=False, fill=np.arange(BIG * BIG).reshape(BIG, BIG))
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
    known = np.zeros((BIG, BIG), bool)
    misses = {}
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
        # round 3: only texels whose ray found a source are kept (a miss bakes black: the dark holes); the misses get
        # a second bake with a 2.5x cage, and what still misses is filled from its own island after
        hit = bake_hits(part, hs, ext) & g
        n0 = int((g & ~hit).sum())
        for k in comp:
            comp[k][hit] = r[k][hit]
        n1 = n0
        if n0:
            r2 = bake_set(part, hs, ext * 2.5, metal=True, ao=False)
            hit2 = bake_hits(part, hs, ext * 2.5) & g & ~hit
            for k in comp:
                comp[k][hit2] = r2[k][hit2]
            hit = hit | hit2
            n1 = int((g & ~hit).sum())
        known |= hit
        cover |= g
        misses[pieces[0]] = (int(g.sum()), n0, n1)
        P.log("game_bake", f"group {pieces}: {int(faces.sum())} faces, cage {ext * 1000:.0f} mm; rays missed "
                           f"{n0} of {int(g.sum())} texels ({BIG}px), {n1} after the wide cage (filled from the island)")
        mesh = part.data
        bpy.data.objects.remove(part)
        bpy.data.meshes.remove(mesh)
    tris_all, _ = uv_tris(outfit)
    isl = BU.uv_islands(tris_all)
    labf = np.zeros((BIG, BIG, 1))
    BU.raster(tris_all, BIG, np.repeat(isl[:, None, None], 3, axis=1).astype(np.float64), labf)
    labels = np.where(cover, np.rint(labf[..., 0]).astype(np.int64), 0)
    fill, _ = BU.island_fill_map(known, labels, pad=2 * 12)      # 12 px of each island's own colour at 1x
    P.log("game_bake", f"outfit: {int(isl.max())} UV islands; {int((cover & ~known).sum())} missed texels filled "
                       f"from their islands; {int((fill < 0).sum())} texels beyond the padding")
    bg = {"A": np.array([0.5, 0.5, 0.5]), "N": np.array([0.5, 0.5, 1.0]), "R": np.array([0.8]), "M": np.array([0.0])}
    for k in ("A", "N", "R", "M"):
        comp[k] = BU.apply_fill(comp[k], fill, background=bg[k])
    fill = np.arange(BIG * BIG).reshape(BIG, BIG)                 # already filled: finish copies as is
    finish(comp, cover, f"T_{T}_Outfit", 0.3, floor=True, ao_min=0.45, fill=fill)
    rep_dir = Path(__file__).resolve().parents[3] / "reports" / "people"
    rep_dir.mkdir(parents=True, exist_ok=True)
    (rep_dir / f"{T.lower()}_outfit_bake.json").write_text(__import__("json").dumps(
        {"groups": {k: {"texels": v[0], "missed": v[1], "missed_after_wide_cage": v[2]} for k, v in misses.items()},
         "islands": int(isl.max()), "big": BIG}, indent=1))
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
