"""Shared helpers for the golden assets (research/27 Days 44-45): the hand-detailed reference pieces that set the
quality bar for every later model (ward door and frame, iron ward bed, hand lantern, wall trim).

Geometry is built with bmesh from real-world dimensions (metres, kit axes: +Z up, origin at the floor contact). Every
face carries an integer zone (`hl_zone`) that the procedural shader reads to pick its material (paint, steel, glass...).
Textures are baked from that procedural shading (own work, no AI, no external images) into one unique atlas per asset:
  T_<Set>_A   albedo (sRGB, small-scale AO multiplied in)
  T_<Set>_N   tangent normals (OpenGL / Y+, Unity's convention): chips, dents, grain, scratches
  T_<Set>_MS  URP metallic (R) / smoothness (A)
  T_<Set>_E   emission (only where something glows)
The shader builder gives edge and cavity masks from Cycles' Bevel and AO nodes, so wear lands where real wear lands:
on the edges hands, feet and trolleys hit, and grime collects in the recesses.
"""
from __future__ import annotations

import math
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[4]
TEX = ROOT / "unity/Assets/Art/Environment/Textures"


def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


# ------------------------------------------------------------------ geometry

class Mesh:
    """A bmesh with per-face zones and material slots, written out as one object."""

    def __init__(self):
        self.bm = bmesh.new()
        self.zone = self.bm.faces.layers.int.new("hl_zone")
        self.slot = 0                       # material slot for new faces
        self.cur = 0                        # zone for new faces

    def _tag(self, faces):
        for f in faces:
            f[self.zone] = self.cur
            f.material_index = self.slot
        return faces

    def face(self, pts, normal=None):
        """A polygon; with `normal`, wound so it faces that way (open shells are never recalculated: that flips them)."""
        if normal is not None:
            n = Vector((0, 0, 0))
            for a, b in zip(pts, pts[1:] + pts[:1]):
                n.x += (a[1] - b[1]) * (a[2] + b[2])
                n.y += (a[2] - b[2]) * (a[0] + b[0])
                n.z += (a[0] - b[0]) * (a[1] + b[1])
            if n.dot(Vector(normal)) < 0:
                pts = list(reversed(pts))
        return self._tag([self.bm.faces.new([self.bm.verts.new(p) for p in pts])])[0]

    def quad_strip(self, rings, closed=False, cap0=False, cap1=False):
        """Faces between consecutive vertex rings (lists of points); closed: each ring is a loop."""
        vs = [[self.bm.verts.new(p) for p in r] for r in rings]
        out = []
        n = len(vs[0])
        for a, b in zip(vs, vs[1:]):
            for i in range(n if closed else n - 1):
                j = (i + 1) % n
                out.append(self.bm.faces.new((a[i], a[j], b[j], b[i])))
        if cap0 and closed:
            out.append(self.bm.faces.new(list(reversed(vs[0]))))
        if cap1 and closed:
            out.append(self.bm.faces.new(vs[-1]))
        return self._tag(out)

    def box(self, lo, hi, bevel=0.0, segments=1, skip=()):
        """Axis-aligned box; bevel rounds every edge (metres)."""
        (x0, y0, z0), (x1, y1, z1) = lo, hi
        v = [self.bm.verts.new(p) for p in [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                                            (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]]
        idx = {"-z": (0, 3, 2, 1), "+z": (4, 5, 6, 7), "-y": (0, 1, 5, 4), "+y": (2, 3, 7, 6),
               "-x": (3, 0, 4, 7), "+x": (1, 2, 6, 5)}
        faces = [self.bm.faces.new([v[i] for i in ix]) for k, ix in idx.items() if k not in skip]
        self._tag(faces)
        if bevel > 0:
            edges = list({e for f in faces for e in f.edges})
            res = bmesh.ops.bevel(self.bm, geom=edges + v, offset=bevel, segments=segments, affect="EDGES", profile=0.5,
                                  clamp_overlap=True)
            self._tag(res["faces"])
        return faces

    def lathe(self, profile, seg=24, centre=(0, 0, 0), cap0=False, cap1=False, phase=0.0):
        """Surface of revolution about +Z from (radius, z) pairs; caps close the first/last ring."""
        rings = []
        for r, z in profile:
            rings.append([(centre[0] + r * math.cos(2 * math.pi * (k + phase) / seg), centre[1] + r * math.sin(2 * math.pi * (k + phase) / seg),
                           centre[2] + z) for k in range(seg)])
        return self.quad_strip(rings, closed=True, cap0=cap0, cap1=cap1)

    def tube(self, path, radius, seg=10, cap0=True, cap1=True, closed_path=False):
        """A round tube along a polyline (parallel-transported frames, so it never twists)."""
        pts = [Vector(p) for p in path]
        rings = []
        t0 = (pts[1] - pts[0]).normalized()
        ref = Vector((0, 0, 1)) if abs(t0.z) < 0.9 else Vector((1, 0, 0))
        nrm = t0.cross(ref).normalized()
        prev_t = t0
        for i, p in enumerate(pts):
            if i == 0:
                t = t0
            elif i == len(pts) - 1:
                t = (pts[i] - pts[i - 1]).normalized()
            else:
                t = ((pts[i] - pts[i - 1]).normalized() + (pts[i + 1] - pts[i]).normalized()).normalized()
            # transport the normal from the previous tangent to this one
            axis = prev_t.cross(t)
            if axis.length > 1e-6:
                ang = math.asin(min(1.0, axis.length))
                if prev_t.dot(t) < 0:
                    ang = math.pi - ang
                nrm = Matrix.Rotation(ang, 3, axis.normalized()) @ nrm
            prev_t = t
            bi = t.cross(nrm).normalized()
            rings.append([tuple(p + (nrm * math.cos(2 * math.pi * k / seg) + bi * math.sin(2 * math.pi * k / seg)) * radius)
                          for k in range(seg)])
        return self.quad_strip(rings, closed=True, cap0=cap0, cap1=cap1)

    def extrude(self, profile, origin, u_axis, v_axis, l0, l1, caps=True):
        """A closed 2D profile (u, v points, counter-clockwise) swept straight along u x v from l0 to l1 (angle iron,
        flat bar). Faces wound outward; caps are triangulated later (they may be concave)."""
        o, U, V = Vector(origin), Vector(u_axis), Vector(v_axis)
        Lx = U.cross(V).normalized()
        P = lambda q, l: tuple(o + U * q[0] + V * q[1] + Lx * l)
        n = len(profile)
        for i in range(n):
            a, b = profile[i], profile[(i + 1) % n]
            d = (b[0] - a[0], b[1] - a[1])
            out = U * d[1] - V * d[0]                       # right of travel on a CCW loop: outward
            self.face([P(a, l0), P(b, l0), P(b, l1), P(a, l1)], normal=tuple(out))
        if caps:
            self.face([P(q, l0) for q in profile], normal=tuple(-Lx))
            self.face([P(q, l1) for q in profile], normal=tuple(Lx))

    def move(self, faces, matrix=None, offset=(0, 0, 0)):
        """Rotates (about the origin) then translates the vertices of the given faces."""
        verts = list({v for f in faces for v in f.verts})
        if matrix is not None:
            bmesh.ops.rotate(self.bm, verts=verts, cent=(0, 0, 0), matrix=matrix)
        bmesh.ops.translate(self.bm, verts=verts, vec=Vector(offset))

    def to_object(self, name, smooth_angle=35.0):
        # every primitive is wound outward by construction (box, lathe, tube, face(normal=...)): no recalculation
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=1e-6)
        ngons = [f for f in self.bm.faces if len(f.verts) > 4]
        if ngons:
            bmesh.ops.triangulate(self.bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")
        me = bpy.data.meshes.new(name)
        self.bm.to_mesh(me)
        self.bm.free()
        obj = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(obj)
        for p in me.polygons:
            p.use_smooth = True
        sharpen(obj, smooth_angle)
        return obj


def arc(centre, r, a0, a1, n, plane="xz"):
    """Points on a circular arc (degrees) in a plane through centre."""
    out = []
    for k in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * k / n)
        c, s = math.cos(a) * r, math.sin(a) * r
        if plane == "xz":
            out.append((centre[0] + c, centre[1], centre[2] + s))
        elif plane == "yz":
            out.append((centre[0], centre[1] + c, centre[2] + s))
        else:
            out.append((centre[0] + c, centre[1] + s, centre[2]))
    return out


def sharpen(obj, angle_deg):
    """Split normals at hard edges (> angle): crisp corners, smooth curves (no auto-smooth needed in Unity)."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(angle_deg)]
    for e in sharp:
        e.smooth = False
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def unwrap(objs, margin=0.004, angle=40.0, scale_by=None, slot=0):
    """Unique UVs for all objects into one atlas: smart-project islands, scaled to real size (equal texel density),
    packed together. Only faces of material `slot` are unwrapped (glass and cut-outs map their own textures).
    scale_by: {object name: factor} to spend more texels on some parts."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
        for p in o.data.polygons:
            p.select = p.material_index == slot
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(angle), island_margin=margin, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")
    if scale_by:
        for o in objs:
            f = scale_by.get(o.name)
            if f:
                uv = o.data.uv_layers.active.data
                for p in o.data.polygons:
                    if p.material_index == slot:
                        for li in p.loop_indices:
                            uv[li].uv = uv[li].uv * f
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, margin=margin)
    bpy.ops.object.mode_set(mode="OBJECT")


def planar_uv(obj, faces_zone, axis_u, axis_v, origin, size_u, size_v, rect):
    """Overwrite the UVs of one zone with a planar projection into rect (u0, v0, u1, v1) of the atlas (glass panes,
    labels: where a texture must sit square)."""
    me = obj.data
    zones = np.zeros(len(me.polygons), dtype=np.int32)
    me.attributes["hl_zone"].data.foreach_get("value", zones)
    uv = me.uv_layers.active.data
    u0, v0, u1, v1 = rect
    for p in me.polygons:
        if zones[p.index] != faces_zone:
            continue
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co - Vector(origin)
            s = co.dot(Vector(axis_u)) / size_u
            t = co.dot(Vector(axis_v)) / size_v
            uv[li].uv = (u0 + (u1 - u0) * s, v0 + (v1 - v0) * t)


# ------------------------------------------------------------------ procedural shading

class Shader:
    """Node-graph helper for the bake shaders (object-space position, zone attribute, edge/cavity masks)."""

    def __init__(self, mat):
        mat.use_nodes = True
        self.nt = mat.node_tree
        self.nt.nodes.clear()
        self.out = self.nt.nodes.new("ShaderNodeOutputMaterial")
        self.bsdf = self.nt.nodes.new("ShaderNodeBsdfPrincipled")
        self.emit = self.nt.nodes.new("ShaderNodeEmission")
        self.img = self.nt.nodes.new("ShaderNodeTexImage")
        self.geo = self.nt.nodes.new("ShaderNodeNewGeometry")
        tc = self.nt.nodes.new("ShaderNodeTexCoord")
        self.pos = tc.outputs["Object"]
        self.uv = tc.outputs["UV"]
        att = self.nt.nodes.new("ShaderNodeAttribute")
        att.attribute_name = "hl_zf"
        self.zone = att.outputs["Fac"]
        self.x, self.y, self.z = self.xyz(self.pos)

    def L(self, a, b):
        self.nt.links.new(a, b)

    def m(self, op, a, b=None, clamp=False):
        n = self.nt.nodes.new("ShaderNodeMath")
        n.operation = op
        n.use_clamp = clamp
        for i, x in enumerate((a, b)):
            if x is None:
                continue
            if isinstance(x, (int, float)):
                n.inputs[i].default_value = x
            else:
                self.L(x, n.inputs[i])
        return n.outputs[0]

    def add(self, *xs):
        acc = xs[0]
        for x in xs[1:]:
            acc = self.m("ADD", acc, x)
        return acc

    def mul(self, *xs):
        acc = xs[0]
        for x in xs[1:]:
            acc = self.m("MULTIPLY", acc, x)
        return acc

    def inv(self, a):
        return self.m("SUBTRACT", 1.0, a)

    def clamp(self, a):
        return self.m("MINIMUM", self.m("MAXIMUM", a, 0.0), 1.0)

    def mix(self, a, b, f):
        n = self.nt.nodes.new("ShaderNodeMix")
        n.data_type = "RGBA"
        for sock, x in ((n.inputs["Factor"], f), (n.inputs[6], a), (n.inputs[7], b)):
            if isinstance(x, (int, float)):
                sock.default_value = x
            elif isinstance(x, tuple):
                sock.default_value = (*x, 1)
            else:
                self.L(x, sock)
        return n.outputs[2]

    def noise(self, scale, coord=None, detail=4.0, rough=0.55, distort=0.0):
        n = self.nt.nodes.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough
        n.inputs["Distortion"].default_value = distort
        self.L(coord if coord is not None else self.pos, n.inputs["Vector"])
        return n.outputs["Fac"]

    def voronoi(self, scale, coord=None, feature="F1", out="Distance"):
        n = self.nt.nodes.new("ShaderNodeTexVoronoi")
        n.feature = feature
        n.inputs["Scale"].default_value = scale
        self.L(coord if coord is not None else self.pos, n.inputs["Vector"])
        return n.outputs[out]

    def xyz(self, v):
        n = self.nt.nodes.new("ShaderNodeSeparateXYZ")
        self.L(v, n.inputs[0])
        return n.outputs[0], n.outputs[1], n.outputs[2]

    def vec(self, x, y, z):
        n = self.nt.nodes.new("ShaderNodeCombineXYZ")
        for sock, v in zip(n.inputs, (x, y, z)):
            if isinstance(v, (int, float)):
                sock.default_value = v
            else:
                self.L(v, sock)
        return n.outputs[0]

    def scale3(self, sx, sy, sz, coord=None):
        """Anisotropic coordinates (stretched noise: brush strokes, grain, streaks)."""
        x, y, z = (self.x, self.y, self.z) if coord is None else self.xyz(coord)
        return self.vec(self.m("MULTIPLY", x, sx), self.m("MULTIPLY", y, sy), self.m("MULTIPLY", z, sz))

    def ss(self, e0, e1, x):
        n = self.nt.nodes.new("ShaderNodeMapRange")
        n.interpolation_type = "SMOOTHSTEP"
        n.inputs["From Min"].default_value = e0
        n.inputs["From Max"].default_value = e1
        self.L(x, n.inputs["Value"])
        return n.outputs["Result"]

    def zm(self, k):
        """1 on faces of zone k, else 0."""
        return self.m("SUBTRACT", 1.0, self.m("MINIMUM", 1.0, self.m("MULTIPLY", self.m("ABSOLUTE", self.m("SUBTRACT", self.zone, k)), 2.0)))

    def edge(self, radius):
        """Convex-edge mask from the Bevel node: 0 on flat faces, toward 1 on rounded-over edges."""
        b = self.nt.nodes.new("ShaderNodeBevel")
        b.samples = 6
        b.inputs["Radius"].default_value = radius
        d = self.nt.nodes.new("ShaderNodeVectorMath")
        d.operation = "DOT_PRODUCT"
        self.L(b.outputs[0], d.inputs[0])
        self.L(self.geo.outputs["Normal"], d.inputs[1])
        return self.clamp(self.m("MULTIPLY", self.m("SUBTRACT", 1.0, d.outputs["Value"]), 6.0))

    def cavity(self, distance):
        """Occlusion within `distance`: 1 in corners and recesses, 0 in the open."""
        ao = self.nt.nodes.new("ShaderNodeAmbientOcclusion")
        ao.samples = 8
        ao.only_local = False
        ao.inputs["Distance"].default_value = distance
        return self.m("SUBTRACT", 1.0, ao.outputs["AO"])

    def route(self, kind, out):
        for l in list(self.out.inputs[0].links):
            self.nt.links.remove(l)
        if kind in ("N", "AO"):
            self.L(self.bsdf.outputs[0], self.out.inputs[0])
            return
        self.L(out[kind], self.emit.inputs["Color"])
        self.L(self.emit.outputs[0], self.out.inputs[0])

    def finish(self, color, rough, metal, height, bump_distance, emit=None, alpha=None):
        bump = self.nt.nodes.new("ShaderNodeBump")
        bump.inputs["Distance"].default_value = bump_distance
        self.L(height, bump.inputs["Height"])
        self.L(bump.outputs["Normal"], self.bsdf.inputs["Normal"])
        self.L(color, self.bsdf.inputs["Base Color"])
        smooth = self.m("SUBTRACT", 1.0, rough)
        out = {"A": color, "MS": self.vec(self.clamp(metal), self.clamp(smooth), 0.0),
               "E": emit if emit is not None else self.vec(0.0, 0.0, 0.0)}
        if alpha is not None:
            out["ALPHA"] = self.vec(alpha, alpha, alpha)
        return out


def _gpu():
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


def zones_to_points(obj):
    """Copies the face zone to a float face attribute the shader's Attribute node can read."""
    me = obj.data
    zf = np.zeros(len(me.polygons), dtype=np.int32)
    me.attributes["hl_zone"].data.foreach_get("value", zf)
    a = me.attributes.get("hl_zf") or me.attributes.new("hl_zf", "FLOAT", "FACE")
    a.data.foreach_set("value", zf.astype(np.float32))


def bake(objs, shader_fn, set_name, size, tex_dir=TEX, kinds=("A", "N", "MS", "AO"), ao_mix=0.45, samples=6):
    """Bakes the procedural shading of objs (all sharing UV space) into T_<set_name>_* PNGs."""
    tex_dir = Path(tex_dir)
    tex_dir.mkdir(parents=True, exist_ok=True)
    mat = bpy.data.materials.new("bake_" + set_name)
    s = Shader(mat)
    out = shader_fn(s)
    saved = {}
    # faces of other slots (glass, cut-outs) bake into a throwaway image, never into the atlas
    dummy = bpy.data.materials.new("bake_dummy")
    dummy.use_nodes = True
    dn = dummy.node_tree.nodes.new("ShaderNodeTexImage")
    dn.image = bpy.data.images.new("bake_dummy", 16, 16)
    dummy.node_tree.nodes.active = dn
    mi = {}
    for o in objs:
        zones_to_points(o)
        mi[o.name] = np.zeros(len(o.data.polygons), dtype=np.int32)
        o.data.polygons.foreach_get("material_index", mi[o.name])
        saved[o.name] = [sl.material for sl in o.material_slots]
        n_slots = max(1, len(saved[o.name]))
        o.data.materials.clear()
        o.data.materials.append(mat)
        for _ in range(n_slots - 1):
            o.data.materials.append(dummy)
        o.data.polygons.foreach_set("material_index", mi[o.name])     # clear() drops the per-face slots
    s.nt.nodes.active = s.img
    _gpu()
    scene = bpy.context.scene
    scene.render.bake.margin = 6
    res = {}
    for kind in kinds:
        img = bpy.data.images.new(f"bake_{set_name}_{kind}", size, size, alpha=False, float_buffer=True)
        img.colorspace_settings.name = "Non-Color"
        s.img.image = img
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        if kind == "N":
            s.route("N", out)
            scene.cycles.samples = 4
            bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", margin=6)
        elif kind == "AO":
            s.route("AO", out)
            scene.world = scene.world or bpy.data.worlds.new("w")
            scene.world.light_settings.distance = 0.08
            scene.cycles.samples = 24
            bpy.ops.object.bake(type="AO", margin=6)
        else:
            s.route(kind, out)
            scene.cycles.samples = samples
            bpy.ops.object.bake(type="EMIT", margin=6)
        res[kind] = np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)
        print(f"[gold] {set_name}: baked {kind}")
    for o in objs:
        o.data.materials.clear()
        for m in saved[o.name]:
            o.data.materials.append(m)
        o.data.polygons.foreach_set("material_index", mi[o.name])
        o.data.update()

    def to_srgb(x):
        x = np.clip(x, 0, 1)
        return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)

    one = np.ones((size, size))
    ao = res["AO"][..., :1] if "AO" in res else np.ones((size, size, 1))
    files = []
    if "A" in res:
        a = res["A"][..., :3] * ((1 - ao_mix) + ao_mix * ao)
        alpha = res["ALPHA"][..., 0] if "ALPHA" in res else one
        files.append(save_png(tex_dir / f"T_{set_name}_A.png", np.dstack([to_srgb(a), alpha]), True))
    if "N" in res:
        files.append(save_png(tex_dir / f"T_{set_name}_N.png", np.dstack([res["N"][..., :3], one]), False))
    if "MS" in res:
        ms = res["MS"]
        files.append(save_png(tex_dir / f"T_{set_name}_MS.png", np.dstack([ms[..., 0], ms[..., 0], ms[..., 0], ms[..., 1]]), False))
    if "E" in res:
        files.append(save_png(tex_dir / f"T_{set_name}_E.png", np.dstack([to_srgb(res["E"][..., :3]), one]), True))
    return files


def save_png(path, rgba, srgb_space):
    h, w = rgba.shape[:2]
    img = bpy.data.images.new(path.stem, w, h, alpha=True)
    img.colorspace_settings.name = "sRGB" if srgb_space else "Non-Color"
    img.pixels = rgba.astype(np.float32).ravel()
    img.filepath_raw = str(path)
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    print(f"[gold] wrote {path.name} {w}x{h}")
    return path


def material(name, tex_dir=TEX):
    """The asset's material, with the baked albedo attached (the validator measures texel density from it)."""
    m = bpy.data.materials.get("M_" + name) or bpy.data.materials.new("M_" + name)
    m.use_nodes = True
    p = Path(tex_dir) / f"T_{name}_A.png"
    if p.exists() and not any(n.type == "TEX_IMAGE" for n in m.node_tree.nodes):
        t = m.node_tree.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(str(p), check_existing=True)
        m.node_tree.links.new(t.outputs["Color"], m.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    return m


def tris(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)
