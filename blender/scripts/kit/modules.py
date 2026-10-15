"""Sanatorium kit: generates one .blend per module (research/27 Day 44, done by Claude per the owner's
"Blender-only for now" decision, 2026-10-13).

    blender -b --factory-startup -P blender/scripts/kit/modules.py -- --out blender/kit [--only SM_WallStraight2m ...]

All modules sit on a 0.5 m grid. The origin is at the floor contact, centred, and walls face +Y (the corridor side).
UVs are world-scale box projections divided by each material's texture size, so modules butt together with
continuous tiles. Material names match the baked texture sets in unity/Assets/Art/Environment/Textures
(bake_materials.py): TileWall, Plaster, FloorTerrazzo, Rust, PaintedWood.
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
TEX = ROOT / "unity/Assets/Art/Environment/Textures"
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--out", required=True)
ap.add_argument("--only", nargs="*")
a = ap.parse_args(argv)
OUT = Path(a.out)
OUT.mkdir(parents=True, exist_ok=True)

H = 3.5          # storey height
TILE_TOP = 1.5   # glazed tiles up to here
T = 0.2          # wall thickness
# metres covered by one repeat of each texture (u, v); must match bake_materials.py
# real-world size (metres) of each photoscan set (tools/hl/scans.py prints them); tiles are ~15 cm, so 1 m of scan
TEX_SIZE = {"TileWall": (1.0, 1.0), "Plaster": (1.8, 1.8), "FloorTerrazzo": (3.0, 3.0), "Ceiling": (2.0, 2.0),
            "Rust": (1.0, 1.0), "PaintedWood": (0.76, 0.76), "Skin": (1.0, 1.0), "Shroud": (1.0, 1.0),
            "Enamel": (0.45, 0.45), "Mattress": (1.0, 1.0), "Salt": (0.5, 0.5)}
PROVENANCE = json.dumps({"tool": f"Blender {bpy.app.version_string} (procedural, scripted by Claude: blender/scripts/kit)",
                         "plan": "n/a", "licence": "own work", "prompt": "none (no AI generation)", "human_edits": "none yet"})


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name):
    m = bpy.data.materials.get("M_" + name)
    if m:
        return m
    m = bpy.data.materials.new("M_" + name)
    m.use_nodes = True
    img_path = TEX / f"T_{name}_A.png"
    if img_path.exists():  # lets the validator measure texel density against the real texture size
        node = m.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(str(img_path), check_existing=True)
        m.node_tree.links.new(node.outputs["Color"], m.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    return m


class Builder:
    def __init__(self, name):
        reset()
        self.name = name
        self.bm = bmesh.new()
        self.mats: list[str] = []

    def mat(self, name) -> int:
        if name not in self.mats:
            self.mats.append(name)
        return self.mats.index(name)

    def box(self, lo, hi, mat, skip=()):
        """Axis-aligned box from lo to hi; skip: faces to omit ('-x','+x','-y','+y','-z','+z')."""
        (x0, y0, z0), (x1, y1, z1) = lo, hi
        v = [self.bm.verts.new(p) for p in [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                                            (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]]
        faces = {"-z": (0, 3, 2, 1), "+z": (4, 5, 6, 7), "-y": (0, 1, 5, 4), "+y": (2, 3, 7, 6),
                 "-x": (3, 0, 4, 7), "+x": (1, 2, 6, 5)}
        mi = self.mat(mat)
        for key, idx in faces.items():
            if key in skip:
                continue
            f = self.bm.faces.new([v[i] for i in idx])
            f.material_index = mi
        return v

    def cylinder(self, radius, length, centre, axis, mat, segments=16, caps=True):
        mi = self.mat(mat)
        res = bmesh.ops.create_cone(self.bm, cap_ends=caps, cap_tris=False, segments=segments,
                                    radius1=radius, radius2=radius, depth=length)
        verts = res["verts"]
        rot = {"x": ("Y", math.pi / 2), "y": ("X", math.pi / 2), "z": ("Z", 0)}[axis]
        from mathutils import Matrix
        bmesh.ops.rotate(self.bm, verts=verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rot[1], 3, rot[0]))
        bmesh.ops.translate(self.bm, verts=verts, vec=Vector(centre))
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = mi
        return verts

    def finish(self, bevel=0.0, smooth=False):
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=1e-5)
        # no recalc_face_normals: box() winds every face outward already, and recalculating open shells (walls are
        # tubes, reveals are single faces) can flip them inside out (owner saw the wall above a door "set inward")
        uv = self.bm.loops.layers.uv.new("UVMap")
        for f in self.bm.faces:
            su, sv = TEX_SIZE[self.mats[f.material_index]]
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            for loop in f.loops:
                p = loop.vert.co
                if ax == 0:
                    u, w = p.y * (1 if n.x > 0 else -1), p.z
                elif ax == 1:
                    u, w = p.x * (-1 if n.y > 0 else 1), p.z
                else:
                    u, w = p.x, p.y * (1 if n.z > 0 else -1)
                loop[uv].uv = (u / su, w / sv)
        me = bpy.data.meshes.new(self.name + "_LOD0")
        self.bm.to_mesh(me)
        self.bm.free()
        obj = bpy.data.objects.new(self.name + "_LOD0", me)
        bpy.context.scene.collection.objects.link(obj)
        for m in self.mats:
            me.materials.append(material(m))
        if bevel > 0:
            b = obj.modifiers.new("bevel", "BEVEL")
            b.width = bevel
            b.segments = 1
            b.limit_method = "ANGLE"
            b.harden_normals = True
            with bpy.context.temp_override(object=obj, active_object=obj):
                bpy.ops.object.modifier_apply(modifier="bevel")
        for p in me.polygons:
            p.use_smooth = smooth
        bpy.context.scene["hl_provenance"] = PROVENANCE
        path = OUT / f"{self.name}.blend"
        bpy.ops.wm.save_as_mainfile(filepath=str(path))
        print(f"[modules] {path.name}: {sum(len(p.vertices) - 2 for p in me.polygons)} tris, materials {self.mats}")
        return obj


# ------------------------------------------------------------------ walls

def wall_layers(b, x0, x1, z0=0.0, z1=H, with_rail=True):
    """Tile below 1.5 m, plaster above, both sides; a bullnose rail on the corridor (+Y) side."""
    y0, y1 = -T / 2, T / 2
    if z0 < TILE_TOP:
        b.box((x0, y0, z0), (x1, y1, min(z1, TILE_TOP)), "TileWall", skip=("-z", "+z", "-x", "+x"))
    if z1 > TILE_TOP:
        b.box((x0, y0, max(z0, TILE_TOP)), (x1, y1, z1), "Plaster", skip=("-z", "+z", "-x", "+x"))
    if with_rail and z0 < TILE_TOP < z1:
        b.box((x0, y1, TILE_TOP - 0.03), (x1, y1 + 0.025, TILE_TOP + 0.03), "TileWall", skip=("-x", "+x", "-y"))


def wall_straight(length):
    b = Builder(f"SM_WallStraight{int(length)}m")
    wall_layers(b, -length / 2, length / 2)
    return b.finish(bevel=0.004)


def wall_door():
    """2 m wall with a 1.0 x 2.2 m opening; the frame and leaf are separate modules."""
    b = Builder("SM_WallDoor2m")
    wall_layers(b, -1.0, -0.5)
    wall_layers(b, 0.5, 1.0)
    wall_layers(b, -0.5, 0.5, z0=2.2, with_rail=False)
    # reveals (the wall thickness inside the opening)
    b.box((-0.5, -T / 2, 0), (-0.5 + 0.001, T / 2, 2.2), "Plaster", skip=("-x", "-y", "+y", "-z", "+z"))
    b.box((0.5 - 0.001, -T / 2, 0), (0.5, T / 2, 2.2), "Plaster", skip=("+x", "-y", "+y", "-z", "+z"))
    b.box((-0.5, -T / 2, 2.2 - 0.001), (0.5, T / 2, 2.2), "Plaster", skip=("+z", "-y", "+y", "-x", "+x"))
    return b.finish(bevel=0.004)


def wall_window():
    """2 m end wall with a tall 1.0 x 1.7 m window opening from 0.9 m; bars are SM_WindowBars."""
    b = Builder("SM_WallWindow2m")
    wall_layers(b, -1.0, -0.5)
    wall_layers(b, 0.5, 1.0)
    wall_layers(b, -0.5, 0.5, z1=0.9, with_rail=False)
    wall_layers(b, -0.5, 0.5, z0=2.6, with_rail=False)
    b.box((-0.55, T / 2 - 0.02, 0.86), (0.55, T / 2 + 0.06, 0.9), "TileWall")   # sill
    return b.finish(bevel=0.004)


def door_frame():
    b = Builder("SM_DoorFrame")
    d0, d1 = -T / 2 - 0.03, T / 2 + 0.03
    # the frame lines the opening 6 mm proud of the wall's reveals: never coplanar with them (that flickered on phones)
    b.box((-0.6, d0, 0), (-0.494, d1, 2.3), "PaintedWood")
    b.box((0.494, d0, 0), (0.6, d1, 2.3), "PaintedWood")
    b.box((-0.6, d0, 2.194), (0.6, d1, 2.3), "PaintedWood")
    return b.finish(bevel=0.006)


def door_leaf():
    """Door leaf, hinge at x = 0 so it opens by rotating about Z; panels raised on both faces."""
    b = Builder("SM_DoorLeaf")
    b.box((0, -0.025, 0), (0.98, 0.025, 2.18), "PaintedWood")
    for z0, z1 in ((0.15, 0.95), (1.1, 2.0)):
        for s in (-1, 1):
            y = 0.025 * s
            b.box((0.12, min(y, y + 0.012 * s), z0), (0.86, max(y, y + 0.012 * s), z1), "PaintedWood", skip=("-y" if s > 0 else "+y",))
    b.cylinder(0.025, 0.06, (0.88, 0.055, 1.05), "y", "Rust", segments=10)   # knob
    b.cylinder(0.025, 0.06, (0.88, -0.055, 1.05), "y", "Rust", segments=10)
    return b.finish(bevel=0.004)


def window_bars():
    b = Builder("SM_WindowBars")
    for z in (0.9, 1.45, 2.05, 2.6):
        b.box((-0.5, -0.02, z - 0.02), (0.5, 0.02, z + 0.02), "Rust")
    for x in (-0.5, -0.17, 0.17, 0.5):
        b.box((x - 0.02, -0.02, 0.0), (x + 0.02, 0.02, 2.62), "Rust")
    return b.finish()


def floor2m():
    b = Builder("SM_Floor2m")
    b.box((-1, -1, 0), (1, 1, 0.1), "FloorTerrazzo", skip=("-x", "+x", "-y", "+y"))
    return b.finish()


def ceiling2m():
    b = Builder("SM_Ceiling2m")
    b.box((-1, -1, 0), (1, 1, 0.1), "Ceiling", skip=("-x", "+x", "-y", "+y"))
    return b.finish()


# ------------------------------------------------------------------ props

def pipe2m():
    b = Builder("SM_Pipe2m")
    b.cylinder(0.06, 2.0, (0, 0, 0.075), "x", "Rust", segments=14, caps=False)
    for x in (-0.95, 0.95):  # flanges at the joints
        b.cylinder(0.075, 0.03, (x, 0, 0.075), "x", "Rust", segments=14)
    return b.finish()


def lamp():
    """Enamel pendant shade on a cord; origin at the bottom of the shade (hangs from 0.75 m of cord)."""
    b = Builder("SM_LampPendant")
    mi = b.mat("Rust")
    res = bmesh.ops.create_cone(b.bm, cap_ends=False, segments=20, radius1=0.26, radius2=0.06, depth=0.2)
    bmesh.ops.translate(b.bm, verts=res["verts"], vec=Vector((0, 0, 0.1)))
    for f in {f for v in res["verts"] for f in v.link_faces}:
        f.material_index = mi
    b.cylinder(0.008, 0.75, (0, 0, 0.2 + 0.375), "z", "Rust", segments=6)
    return b.finish()


def radiator():
    """Cast-iron column radiator under a window: 10 sections on feet."""
    b = Builder("SM_Radiator")
    for i in range(10):
        x = -0.405 + i * 0.09
        b.box((x - 0.035, -0.06, 0.12), (x + 0.035, 0.06, 0.72), "Rust")
    b.box((-0.45, -0.025, 0.66), (0.45, 0.025, 0.7), "Rust")
    b.box((-0.45, -0.025, 0.14), (0.45, 0.025, 0.18), "Rust")
    for x in (-0.38, 0.38):
        b.box((x - 0.03, -0.07, 0), (x + 0.03, 0.07, 0.12), "Rust")
    return b.finish(bevel=0.006)


def gurney():
    b = Builder("SM_Gurney")
    b.box((-0.33, -0.95, 0.8), (0.33, 0.95, 0.83), "Rust")
    for dx in (-0.3, 0.3):
        for dy in (-0.9, 0.9):
            b.cylinder(0.018, 0.78, (dx, dy, 0.39 + 0.02), "z", "Rust", segments=8)
            b.cylinder(0.04, 0.03, (dx, dy, 0.04), "x", "Rust", segments=10)   # casters
    for dx in (-0.33, 0.33):
        b.cylinder(0.012, 1.9, (dx, 0, 0.9), "y", "Rust", segments=8)          # side rails
    b.box((-0.36, -0.75, 0.83), (0.36, 0.8, 0.9), "Mattress")                    # stained ticking (was wall paint: read as a green slab)
    return b.finish(bevel=0.004)


# ------------------------------------------------------------------ the Warden's office (home screen)

def desk():
    """A heavy 1970s office desk: top, two drawer pedestals with drawer fronts, a kick plate."""
    b = Builder("SM_Desk")
    b.box((-0.8, -0.38, 0.72), (0.8, 0.38, 0.76), "PaintedWood")                      # top
    for x0, x1 in ((-0.78, -0.36), (0.36, 0.78)):
        b.box((x0, -0.36, 0.0), (x1, 0.36, 0.72), "PaintedWood")                      # pedestals
        for k, (z0, z1) in enumerate(((0.06, 0.3), (0.32, 0.5), (0.52, 0.7))):
            b.box((x0 + 0.02, -0.38, z0), (x1 - 0.02, -0.36, z1), "PaintedWood")       # drawer fronts
            cx = (x0 + x1) / 2
            b.box((cx - 0.05, -0.395, (z0 + z1) / 2 - 0.008), (cx + 0.05, -0.38, (z0 + z1) / 2 + 0.008), "Rust")   # pulls
    b.box((-0.36, 0.3, 0.1), (0.36, 0.34, 0.66), "PaintedWood")                       # modesty panel
    return b.finish(bevel=0.004)


def desk_lamp():
    """A goose-neck desk lamp: weighted base, stem, shade; origin at the base."""
    b = Builder("SM_DeskLamp")
    b.cylinder(0.09, 0.025, (0, 0, 0.0125), "z", "Rust", segments=20)
    b.cylinder(0.008, 0.34, (0, 0, 0.19), "z", "Rust", segments=8)
    b.cylinder(0.008, 0.2, (0, -0.08, 0.36), "y", "Rust", segments=8)
    mi = b.mat("Rust")
    res = bmesh.ops.create_cone(b.bm, cap_ends=False, segments=20, radius1=0.08, radius2=0.03, depth=0.12)
    from mathutils import Matrix
    bmesh.ops.rotate(b.bm, verts=res["verts"], cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(-60), 3, "X"))
    bmesh.ops.translate(b.bm, verts=res["verts"], vec=Vector((0, -0.2, 0.33)))
    for f in {f for v in res["verts"] for f in v.link_faces}:
        f.material_index = mi
    return b.finish()


def cabinet():
    """A four-drawer steel archive cabinet (the case files)."""
    b = Builder("SM_Cabinet")
    b.box((-0.25, -0.3, 0), (0.25, 0.3, 1.32), "Rust")
    for k in range(4):
        z0 = 0.04 + k * 0.32
        b.box((-0.23, -0.32, z0), (0.23, -0.3, z0 + 0.29), "Rust")
        b.box((-0.06, -0.335, z0 + 0.2), (0.06, -0.32, z0 + 0.22), "Rust")            # handle
        b.box((-0.05, -0.322, z0 + 0.23), (0.05, -0.32, z0 + 0.27), "Plaster")       # label card
    return b.finish(bevel=0.004)


def case_board_frame():
    """The case board's wooden frame, 1.6 x 1.0 m (the cork itself is a textured quad in Unity)."""
    b = Builder("SM_CaseBoardFrame")
    for (x0, x1, z0, z1) in ((-0.82, 0.82, 0.0, 0.05), (-0.82, 0.82, 0.97, 1.02), (-0.82, -0.77, 0.0, 1.02), (0.77, 0.82, 0.0, 1.02)):
        b.box((x0, -0.04, z0), (x1, 0.0, z1), "PaintedWood")
    return b.finish(bevel=0.003)


def bathtub():
    """A cast-iron roll-top tub on four feet (hydrotherapy): squircle rings for the outside, the rolled rim and the inside,
    chipped white enamel over rust; length along Y (front faces -Y is not relevant: it is symmetric)."""
    b = Builder("SM_Bathtub")
    mi = b.mat("Enamel")
    A, B, N, SEG = 0.8, 0.38, 4.0, 40

    def ring(scale, z):
        pts = []
        for i in range(SEG):
            t = 2 * math.pi * i / SEG
            c, s_ = math.cos(t), math.sin(t)
            x = B * scale * math.copysign(abs(c) ** (2 / N), c)
            y = A * scale * math.copysign(abs(s_) ** (2 / N), s_)
            pts.append(b.bm.verts.new((x, y, z)))
        return pts

    profile = [(0.86, 0.16), (0.95, 0.32), (1.0, 0.56), (1.02, 0.61), (0.99, 0.645), (0.93, 0.64), (0.9, 0.52), (0.85, 0.32), (0.78, 0.2)]
    rings = [ring(s_, z) for s_, z in profile]
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(SEG):
            f = b.bm.faces.new((r0[i], r0[(i + 1) % SEG], r1[(i + 1) % SEG], r1[i]))
            f.material_index = mi
    for cap, flip in ((rings[0], True), (rings[-1], False)):
        f = b.bm.faces.new(list(reversed(cap)) if flip else cap)
        f.material_index = mi
    bmesh.ops.recalc_face_normals(b.bm, faces=b.bm.faces)       # a closed shell: safe to make every face point out
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.cylinder(0.035, 0.16, (sx * 0.26, sy * 0.58, 0.08), "z", "Rust", segments=10)
    return b.finish(smooth=True)


def mattress():
    """A thin ward mattress, stained ticking (sits on SM_BedFrame's springs)."""
    b = Builder("SM_Mattress")
    b.box((-0.43, -0.95, 0.0), (0.43, 0.95, 0.14), "Mattress")
    return b.finish(bevel=0.025)


def wardrobe():
    """A tall staff wardrobe you can hide in: hollow inside (you stand in it), a door with slatted vents you look out
    through. Front faces -Y (kit convention); origin at the floor, centred. Open at the back is never seen (against a wall)."""
    b = Builder("SM_Wardrobe")
    W, D, H, T = 0.5, 0.32, 2.0, 0.025
    b.box((-W, -D, 0), (W, D, T), "PaintedWood")                                   # floor
    b.box((-W, -D, H - T), (W, D, H), "PaintedWood")                               # top
    b.box((-W, -D, 0), (-W + T, D, H), "PaintedWood")                              # sides
    b.box((W - T, -D, 0), (W, D, H), "PaintedWood")
    b.box((-W, D - T, 0), (W, D, H), "PaintedWood")                                # back
    # the door: solid panels with three horizontal vent slots at eye height (you see out through them)
    y0, y1 = -D, -D + T
    for z0, z1 in ((0.0, 1.38), (1.42, 1.5), (1.54, 1.62), (1.66, H)):
        b.box((-W + T, y0, z0), (W - T, y1, z1), "PaintedWood")
    b.box((0.36, y0 - 0.02, 1.0), (0.4, y0, 1.1), "Rust")                          # handle
    return b.finish(bevel=0.004)


def privacy_screen():
    """A three-panel hospital privacy screen: tube frames with stained fabric, folded in a shallow zig-zag."""
    b = Builder("SM_Screen")
    for i, (x0, x1) in enumerate(((-0.95, -0.33), (-0.31, 0.31), (0.33, 0.95))):
        off = 0.08 if i != 1 else 0.0
        b.box((x0, off - 0.012, 0.25), (x1, off + 0.012, 1.75), "Mattress")         # fabric panel
        for x in (x0, x1):
            b.cylinder(0.014, 1.8, (x, off, 0.9), "z", "Rust", segments=8)
        b.cylinder(0.012, x1 - x0, ((x0 + x1) / 2, off, 1.78), "x", "Rust", segments=8)
    return b.finish()


# ------------------------------------------------------------------ a Warden's counters (owner 2026-10-14: "there is no salt
# and I can't spread it"): things in the building you can use to test a hunch

def lathe(b, profile, mat, segments=24, centre=(0, 0, 0)):
    """A surface of revolution about +Z from (radius, z) pairs (open at both ends)."""
    mi = b.mat(mat)
    rings = []
    for r, z in profile:
        rings.append([b.bm.verts.new((centre[0] + r * math.cos(2 * math.pi * k / segments),
                                      centre[1] + r * math.sin(2 * math.pi * k / segments), centre[2] + z)) for k in range(segments)])
    for lo, hi in zip(rings, rings[1:]):
        for k in range(segments):
            f = b.bm.faces.new((lo[k], lo[(k + 1) % segments], hi[(k + 1) % segments], hi[k]))
            f.material_index = mi
    return rings


def floor_origin(b):
    """Moves the mesh up so its lowest point sits on the origin (wall-mounted parts: mount height = origin height)."""
    zmin = min(v.co.z for v in b.bm.verts)
    bmesh.ops.translate(b.bm, verts=list(b.bm.verts), vec=Vector((0, 0, -zmin)))
    print(f"[modules] {b.name}: origin moved {-zmin:+.3f} m to the bottom")


def torus(b, R, r, centre, mat, seg=28, sides=8):
    """A ring of radius R and tube radius r in the XZ plane (axis along Y)."""
    mi = b.mat(mat)
    rings = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        ring = []
        for j in range(sides):
            t = 2 * math.pi * j / sides
            d = R + r * math.cos(t)
            ring.append(b.bm.verts.new((centre[0] + d * math.cos(a), centre[1] + r * math.sin(t), centre[2] + d * math.sin(a))))
        rings.append(ring)
    for i in range(seg):
        A, B = rings[i], rings[(i + 1) % seg]
        for j in range(sides):
            f = b.bm.faces.new((A[j], A[(j + 1) % sides], B[(j + 1) % sides], B[j]))
            f.material_index = mi


def call_bell():
    """The nurses' call bell: a cast-iron bell on a wall bracket with a pull rope. Back plate on the wall (+Y), the bell
    hangs 0.32 m out (-Y, the kit front); origin at the wall, at the bell's crown height (mount it about 2.2 m up)."""
    b = Builder("SM_CallBell")
    b.box((-0.09, -0.02, -0.16), (0.09, 0.0, 0.12), "Rust")                       # wall plate
    b.box((-0.025, -0.36, 0.02), (0.025, -0.02, 0.07), "Rust")                    # bracket arm
    b.box((-0.02, -0.12, -0.12), (0.02, -0.02, 0.02), "Rust")                     # brace
    # bell: flared rim, waisted body, crown (open mouth faces down; inside surface too, it is seen from below)
    out = [(0.155, -0.24), (0.15, -0.22), (0.12, -0.17), (0.1, -0.1), (0.095, -0.04), (0.085, -0.01), (0.05, 0.015), (0.0, 0.02)]
    lathe(b, out[::-1], "Rust", centre=(0, -0.32, 0))
    inner = [(0.145, -0.24), (0.09, -0.1), (0.075, -0.03), (0.0, -0.005)]
    lathe(b, inner, "Rust", centre=(0, -0.32, 0))
    b.cylinder(0.012, 0.2, (0, -0.32, -0.12), "z", "Rust", segments=8)          # clapper rod
    b.cylinder(0.028, 0.05, (0, -0.32, -0.22), "z", "Rust", segments=10)        # clapper ball
    b.cylinder(0.006, 0.95, (0.0, -0.32, -0.7), "z", "Mattress", segments=6)    # pull rope down to hand height
    floor_origin(b)                                                              # kit rule: origin at the bottom (the rope's end)
    return b.finish(smooth=True)


def valve_wheel():
    """A cast-iron gate valve on the wall: the pipe stub, the bonnet, a five-spoke handwheel (front -Y). Origin at the
    wall, at the wheel's centre height (mount it about 1.1 m up)."""
    b = Builder("SM_ValveWheel")
    b.cylinder(0.05, 0.6, (0, -0.07, 0), "z", "Rust", segments=14)               # vertical supply pipe
    for z in (-0.3, 0.3):
        b.cylinder(0.065, 0.03, (0, -0.07, z), "z", "Rust", segments=14)          # flanges
    b.cylinder(0.075, 0.12, (0, -0.12, 0), "y", "Rust", segments=14)            # valve body
    b.cylinder(0.022, 0.16, (0, -0.24, 0), "y", "Rust", segments=8)             # stem
    from mathutils import Matrix
    torus(b, 0.16, 0.016, (0, -0.32, 0), "Rust")                                 # rim (in the XZ plane, facing -Y)
    for k in range(5):                                                           # spokes
        a0 = 2 * math.pi * k / 5
        c = Vector((0.08 * math.cos(a0), -0.32, 0.08 * math.sin(a0)))
        v = b.cylinder(0.01, 0.16, tuple(c), "x", "Rust", segments=6)
        bmesh.ops.rotate(b.bm, verts=v, cent=c, matrix=Matrix.Rotation(-a0, 3, "Y"))
    b.cylinder(0.03, 0.05, (0, -0.32, 0), "y", "Rust", segments=10)             # hub
    floor_origin(b)
    return b.finish(smooth=True)


def salt_bin():
    """A wooden bin of rock salt for the laundry coppers, lid propped open, a heap of grey-white salt inside and an iron
    scoop (wood: two materials). Front -Y; origin at the floor, centred."""
    b = Builder("SM_SaltBin")
    W, D, H, T = 0.45, 0.3, 0.7, 0.025
    b.box((-W, -D, 0.04), (W, D, 0.04 + T), "PaintedWood")                        # floor
    b.box((-W, -D, 0.04), (-W + T, D, H), "PaintedWood")                          # sides
    b.box((W - T, -D, 0.04), (W, D, H), "PaintedWood")
    b.box((-W, D - T, 0.04), (W, D, H + 0.1), "PaintedWood")                      # back (taller)
    b.box((-W, -D, 0.04), (W, -D + T, H - 0.06), "PaintedWood")                   # front (lower lip)
    for x in (-W + 0.04, W - 0.04):
        b.box((x - 0.03, -D + 0.03, 0), (x + 0.03, D - 0.03, 0.04), "PaintedWood")   # skids
    # the lid, hinged at the back and leaning against the wall
    b.box((-W, D, H + 0.05), (W, D + 0.03, H + 0.05 + 0.62), "PaintedWood")
    # the salt: a low mound filling the bin (grid displaced into a dome)
    mi = b.mat("Salt")
    n = 10
    grid = [[b.bm.verts.new((-W + T + (2 * (W - T)) * i / n, -D + T + (2 * (D - T)) * j / n,
                             H - 0.14 + 0.1 * (1 - ((2 * i / n - 1) ** 2)) * (1 - ((2 * j / n - 1) ** 2)) + 0.012 * math.sin(i * 2.1 + j * 1.3)))
             for j in range(n + 1)] for i in range(n + 1)]
    for i in range(n):
        for j in range(n):
            f = b.bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
            f.material_index = mi
    b.cylinder(0.06, 0.09, (0.18, -0.05, H - 0.06), "z", "PaintedWood", segments=12, caps=False)   # wooden scoop, half sunk
    b.box((0.17, -0.17, H - 0.03), (0.19, -0.1, H - 0.01), "PaintedWood")        # its handle
    return b.finish(bevel=0.003)



def hand_torch():
    """A 1960s-70s hospital night-watch torch: chromed tail cap and bezel, enamelled barrel worn to steel, a knurled
    grip, a slide switch under the thumb, glass over a faceted reflector (blender/scripts/kit/hand_torch.py, its own
    baked atlas T_HandTorch_*; sizes shared with the first-person grip). Beam -Y; origin at its lowest point, the
    grip axis 0.034 m above it (the game's offset)."""
    reset()
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    import hand_torch as HT
    obj = HT.build("SM_HandTorch_LOD0")
    obj.data.materials.append(HT.material(TEX))
    bpy.context.scene["hl_provenance"] = PROVENANCE
    path = OUT / "SM_HandTorch.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(path))
    print(f"[modules] {path.name}: {sum(len(p.vertices) - 2 for p in obj.data.polygons)} tris, materials ['HandTorch']")
    return obj


MODULES = {
    "SM_WallStraight2m": lambda: wall_straight(2), "SM_WallStraight4m": lambda: wall_straight(4),
    "SM_WallDoor2m": wall_door, "SM_WallWindow2m": wall_window,
    "SM_WindowBars": window_bars, "SM_Floor2m": floor2m, "SM_Ceiling2m": ceiling2m,
    "SM_Pipe2m": pipe2m, "SM_LampPendant": lamp, "SM_Radiator": radiator, "SM_Gurney": gurney,
    "SM_Desk": desk, "SM_DeskLamp": desk_lamp, "SM_Bathtub": bathtub, "SM_Mattress": mattress, "SM_Wardrobe": wardrobe, "SM_Screen": privacy_screen, "SM_Cabinet": cabinet, "SM_CaseBoardFrame": case_board_frame,
    "SM_CallBell": call_bell, "SM_ValveWheel": valve_wheel, "SM_SaltBin": salt_bin, "SM_HandTorch": hand_torch,
}
# validation class per module (blender/config/asset_budgets.json)
CLASSES = {n: "kit_prop" for n in ("SM_Pipe2m", "SM_LampPendant", "SM_Radiator", "SM_Gurney", "SM_DoorLeaf", "SM_WindowBars",
                                    "SM_Desk", "SM_DeskLamp", "SM_Cabinet", "SM_CaseBoardFrame",
                                    "SM_Bathtub", "SM_Mattress", "SM_Wardrobe", "SM_Screen",
                                    "SM_CallBell", "SM_ValveWheel", "SM_SaltBin")}
CLASSES["SM_HandTorch"] = "kit_hero_prop"    # held in the player's fist: its own 1024 atlas
CLASSES["SM_EntityStandIn"] = "standin"   # made by entity_standin.py
# the golden assets (research/27 Days 44-45) are made by blender/scripts/kit/golden/*.py (scripts/kit_pipeline.sh runs them);
# door_frame() and door_leaf() above are the scripted stand-ins they replaced, kept for reference only
GOLDEN = {"SM_DoorFrame": "env_module", "SM_DoorLeaf": "kit_prop", "SM_BedFrame": "kit_golden", "SM_HandLantern": "kit_golden",
          "SM_HandLanternLit": "kit_golden", "SM_TrimSkirting2m": "env_module", "SM_TrimSkirting05m": "env_module",
          "SM_TrimCapRail2m": "env_module", "SM_TrimCapRail05m": "env_module", "SM_TrimCornerGuard": "env_module"}

if __name__ == "__main__":
    for name, make in MODULES.items():
        if a.only and name not in a.only:
            continue
        make()
    (OUT / "classes.json").write_text(json.dumps({**{n: CLASSES.get(n, "env_module") for n in MODULES}, "SM_EntityStandIn": "standin", **GOLDEN}, indent=2) + "\n")
