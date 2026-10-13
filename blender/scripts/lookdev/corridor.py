"""Look-development scene: a sanatorium corridor at night (D-12 reference images, owner request 2026-10-13).

    blender -b --factory-startup -P blender/scripts/lookdev/corridor.py -- --out reports/lookdev/corridor_base.png [--samples 96] [--res 1600x900]

Everything is procedural (own work, no external textures), so the renders are safe to use as references.
The render is neutral; tools/lookdev applies the three candidate grades (A realism, B painterly, C analog film).
"""
from __future__ import annotations

import argparse
import math
import sys

import bpy
from mathutils import Vector

# ---------------------------------------------------------------- args

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--out", required=True)
ap.add_argument("--samples", type=int, default=96)
ap.add_argument("--res", default="1600x900")
ap.add_argument("--save-blend")
ap.add_argument("--matron", help="a Matron .blend (blender/scripts/matron) to place instead of the stand-in")
ap.add_argument("--matron-at", default="0.3,14.0", help="x,y floor position of the Matron")
ap.add_argument("--camera", default="", help="x,y,z camera position override")
ap.add_argument("--torch", type=float, default=650.0, help="flashlight power (W)")
ap.add_argument("--fog", type=float, default=0.035, help="fog density")
ap.add_argument("--target", default="", help="x,y,z look-at override")
a = ap.parse_args(argv)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# ---------------------------------------------------------------- helpers


def node_mat(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    return m, nt, bsdf


def link(nt, a_, b_):
    nt.links.new(a_, b_)


def tex_coord(nt):
    return nt.nodes.new("ShaderNodeTexCoord")


def noise(nt, scale, detail=6.0, rough=0.6, coord=None):
    n = nt.nodes.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail
    n.inputs["Roughness"].default_value = rough
    if coord is not None:
        link(nt, coord, n.inputs["Vector"])
    return n


def ramp(nt, src, stops):
    r = nt.nodes.new("ShaderNodeValToRGB")
    els = r.color_ramp.elements
    els[0].position, els[0].color = stops[0][0], (*stops[0][1], 1)
    els[1].position, els[1].color = stops[-1][0], (*stops[-1][1], 1)
    for pos, col in stops[1:-1]:
        e = els.new(pos)
        e.color = (*col, 1)
    link(nt, src, r.inputs["Fac"])
    return r


def srgb(h):
    """'#RRGGBB' -> linear RGB tuple."""
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def bump(nt, height_out, strength, distance=0.02):
    b = nt.nodes.new("ShaderNodeBump")
    b.inputs["Strength"].default_value = strength
    b.inputs["Distance"].default_value = distance
    link(nt, height_out, b.inputs["Height"])
    return b


def box(name, size, loc, mat=None, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if mat:
        o.data.materials.append(mat)
    return o


def cyl(name, r, depth, loc, mat=None, rot=(0, 0, 0), verts=24):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, location=loc, rotation=rot, vertices=verts)
    o = bpy.context.active_object
    o.name = name
    if mat:
        o.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return o


# ---------------------------------------------------------------- materials (palette from docs/art-bible.md)

def tile_wall():
    """Glazed sanatorium tile, sea-green and bone, with grime rising from the floor and crazed glaze."""
    m, nt, bsdf = node_mat("M_TileWall")
    tc = tex_coord(nt)
    brick = nt.nodes.new("ShaderNodeTexBrick")
    brick.offset = 0.0
    brick.inputs["Scale"].default_value = 1.0
    brick.inputs["Mortar Size"].default_value = 0.006
    brick.inputs["Brick Width"].default_value = 0.15
    brick.inputs["Row Height"].default_value = 0.15
    brick.inputs["Color1"].default_value = (*srgb("#9FB3A5"), 1)
    brick.inputs["Color2"].default_value = (*srgb("#8FA597"), 1)
    brick.inputs["Mortar"].default_value = (*srgb("#4A4A42"), 1)
    link(nt, tc.outputs["Object"], brick.inputs["Vector"])
    # grime: darker towards the floor, broken up by noise
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    link(nt, tc.outputs["Object"], sep.inputs["Vector"])
    n = noise(nt, 3.0, 8, 0.65, tc.outputs["Object"])
    add = nt.nodes.new("ShaderNodeMath")
    add.operation = "ADD"
    link(nt, sep.outputs["Z"], add.inputs[0])
    link(nt, n.outputs["Fac"], add.inputs[1])
    g = ramp(nt, add.outputs[0], [(0.45, (0.12, 0.10, 0.07)), (1.1, (1, 1, 1))])
    mul = nt.nodes.new("ShaderNodeMix")
    mul.data_type = "RGBA"
    mul.blend_type = "MULTIPLY"
    mul.inputs["Factor"].default_value = 0.85
    link(nt, brick.outputs["Color"], mul.inputs[6])
    link(nt, g.outputs["Color"], mul.inputs[7])
    link(nt, mul.outputs[2], bsdf.inputs["Base Color"])
    # glaze: shiny tiles, rough mortar and grime
    rough = ramp(nt, brick.outputs["Fac"], [(0.0, (0.18, 0.18, 0.18)), (0.9, (0.18, 0.18, 0.18)), (1.0, (0.85, 0.85, 0.85))])
    link(nt, rough.outputs["Color"], bsdf.inputs["Roughness"])
    crack = nt.nodes.new("ShaderNodeTexVoronoi")
    crack.feature = "DISTANCE_TO_EDGE"
    crack.inputs["Scale"].default_value = 18
    link(nt, tc.outputs["Object"], crack.inputs["Vector"])
    mx = nt.nodes.new("ShaderNodeMath")
    mx.operation = "ADD"
    link(nt, brick.outputs["Fac"], mx.inputs[0])
    cr = nt.nodes.new("ShaderNodeMath")
    cr.operation = "MULTIPLY"
    cr.inputs[1].default_value = 0.15
    link(nt, crack.outputs["Distance"], cr.inputs[0])
    link(nt, cr.outputs[0], mx.inputs[1])
    b = bump(nt, mx.outputs[0], 0.35, 0.004)
    link(nt, b.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def plaster():
    """Peeling plaster, bone white with water stains, rough."""
    m, nt, bsdf = node_mat("M_Plaster")
    tc = tex_coord(nt)
    n = noise(nt, 1.2, 10, 0.7, tc.outputs["Object"])
    col = ramp(nt, n.outputs["Fac"], [(0.3, srgb("#6E6656")), (0.5, srgb("#B8AE98")), (0.62, srgb("#C9C0AA")), (0.75, srgb("#7D6F55"))])
    link(nt, col.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    peel = noise(nt, 6, 4, 0.5, tc.outputs["Object"])
    st = ramp(nt, peel.outputs["Fac"], [(0.55, (0, 0, 0)), (0.6, (1, 1, 1))])
    b = bump(nt, st.outputs["Color"], 0.5, 0.01)
    link(nt, b.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def wet_floor():
    """Checkerboard terrazzo tiles, worn, with standing water (low roughness) in the low spots."""
    m, nt, bsdf = node_mat("M_WetFloor")
    tc = tex_coord(nt)
    chk = nt.nodes.new("ShaderNodeTexChecker")
    chk.inputs["Scale"].default_value = 1.0
    chk.inputs["Color1"].default_value = (*srgb("#4B4F4A"), 1)
    chk.inputs["Color2"].default_value = (*srgb("#8C8676"), 1)
    mapping = nt.nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (3.3, 3.3, 3.3)
    link(nt, tc.outputs["Object"], mapping.inputs["Vector"])
    link(nt, mapping.outputs["Vector"], chk.inputs["Vector"])
    dirt = noise(nt, 2.5, 8, 0.6, tc.outputs["Object"])
    d = ramp(nt, dirt.outputs["Fac"], [(0.35, (0.25, 0.22, 0.18)), (0.7, (1, 1, 1))])
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    link(nt, chk.outputs["Color"], mix.inputs[6])
    link(nt, d.outputs["Color"], mix.inputs[7])
    link(nt, mix.outputs[2], bsdf.inputs["Base Color"])
    puddle = noise(nt, 0.9, 3, 0.5, tc.outputs["Object"])
    pr = ramp(nt, puddle.outputs["Fac"], [(0.48, (0.04, 0.04, 0.04)), (0.56, (0.55, 0.55, 0.55))])
    link(nt, pr.outputs["Color"], bsdf.inputs["Roughness"])
    return m


def rust():
    m, nt, bsdf = node_mat("M_Rust")
    tc = tex_coord(nt)
    n = noise(nt, 14, 10, 0.7, tc.outputs["Object"])
    c = ramp(nt, n.outputs["Fac"], [(0.35, srgb("#2B2622")), (0.5, srgb("#7A4A2E")), (0.65, srgb("#A0612F"))])
    link(nt, c.outputs["Color"], bsdf.inputs["Base Color"])
    met = ramp(nt, n.outputs["Fac"], [(0.38, (0.7, 0.7, 0.7)), (0.45, (0, 0, 0))])
    link(nt, met.outputs["Color"], bsdf.inputs["Metallic"])
    bsdf.inputs["Roughness"].default_value = 0.7
    b = bump(nt, n.outputs["Fac"], 0.6, 0.003)
    link(nt, b.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def painted_wood():
    m, nt, bsdf = node_mat("M_Door")
    tc = tex_coord(nt)
    wave = nt.nodes.new("ShaderNodeTexWave")
    wave.inputs["Scale"].default_value = 3
    wave.inputs["Distortion"].default_value = 6
    link(nt, tc.outputs["Object"], wave.inputs["Vector"])
    chip = noise(nt, 9, 6, 0.6, tc.outputs["Object"])
    paint = ramp(nt, chip.outputs["Fac"], [(0.58, srgb("#4E5A52")), (0.62, srgb("#5B4632"))])
    link(nt, paint.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.6
    b = bump(nt, wave.outputs["Fac"], 0.15, 0.005)
    link(nt, b.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def entity_skin():
    """The figure: pale, slightly too smooth (the material lie), with a faint cold sheen."""
    m, nt, bsdf = node_mat("M_Entity")
    bsdf.inputs["Base Color"].default_value = (*srgb("#8C918C"), 1)
    bsdf.inputs["Roughness"].default_value = 0.45
    sss = bsdf.inputs.get("Subsurface Weight") or bsdf.inputs.get("Subsurface")
    sss.default_value = 0.15
    return m


def cloth_dark():
    m, nt, bsdf = node_mat("M_Shroud")
    bsdf.inputs["Base Color"].default_value = (*srgb("#2A2C2B"), 1)
    bsdf.inputs["Roughness"].default_value = 0.95
    sheen = bsdf.inputs.get("Sheen Weight") or bsdf.inputs.get("Sheen")
    sheen.default_value = 0.4
    return m


def emissive(name, color, strength):
    m, nt, bsdf = node_mat(name)
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Emission Color"].default_value = (*color, 1)
    bsdf.inputs["Emission Strength"].default_value = strength
    return m


M = dict(tile=tile_wall(), plaster=plaster(), floor=wet_floor(), rust=rust(), door=painted_wood(),
         entity=entity_skin(), cloth=cloth_dark())

# ---------------------------------------------------------------- geometry

L, W, H = 26.0, 3.0, 3.3          # corridor length (+Y), width, height
TILE_H = 1.6                      # tiles up to here, plaster above

def corridor():
    box("Floor", (W + 0.4, L, 0.2), (0, L / 2, -0.1), M["floor"])
    box("Ceiling", (W + 0.4, L, 0.2), (0, L / 2, H + 0.1), M["plaster"])
    for side in (-1, 1):
        x = side * (W / 2 + 0.1)
        box(f"WallTile{side}", (0.2, L, TILE_H), (x, L / 2, TILE_H / 2), M["tile"])
        box(f"WallPlaster{side}", (0.2, L, H - TILE_H), (x, L / 2, TILE_H + (H - TILE_H) / 2), M["plaster"])
        # door bays every 5 m, alternating
        for i, y in enumerate([4.0, 9.0, 14.0, 19.0]):
            if (i + (side > 0)) % 2:
                continue
            frame_x = side * (W / 2 + 0.02)
            box(f"DoorFrame{side}{i}", (0.12, 1.25, 2.3), (frame_x, y, 1.15), M["door"])
            door = box(f"Door{side}{i}", (0.06, 1.0, 2.1), (frame_x - side * 0.05, y, 1.05), M["door"])
            if side > 0 and i == 2:      # one door ajar, a sliver of warm light behind it
                door.rotation_euler.z = math.radians(-24)
                door.location.x -= 0.35
                door.location.y -= 0.2
                bpy.ops.object.light_add(type="POINT", location=(W / 2 + 1.2, y, 1.6))
                l = bpy.context.active_object
                l.data.energy = 120
                l.data.color = srgb("#E8A33D")
                l.data.shadow_soft_size = 0.3
    # end wall with a tall window
    box("EndWallL", (1.0, 0.2, H), (-1.0, L, H / 2), M["plaster"])
    box("EndWallR", (1.0, 0.2, H), (1.0, L, H / 2), M["plaster"])
    box("EndWallTop", (1.0, 0.2, 0.7), (0, L, H - 0.35), M["plaster"])
    box("EndWallLow", (1.0, 0.2, 0.9), (0, L, 0.45), M["plaster"])
    for z in (1.35, 1.95):
        box(f"WindowBar{z}", (1.0, 0.05, 0.04), (0, L - 0.05, z), M["rust"])
    box("WindowMullion", (0.04, 0.05, 1.7), (0, L - 0.05, 1.75), M["rust"])
    # ceiling pipes and brackets
    for i, (x, r) in enumerate([(-1.15, 0.07), (-0.92, 0.045), (1.2, 0.05)]):
        cyl(f"Pipe{i}", r, L, (x, L / 2, H - 0.18 - i * 0.02), M["rust"], rot=(math.radians(90), 0, 0), verts=20)
    for y in range(1, int(L), 3):
        box(f"Bracket{y}", (2.6, 0.05, 0.04), (0, y, H - 0.1), M["rust"])
    # hanging lamp shades, all dead but one sodium lamp flickering low
    for y in (6.5, 13.0, 19.5):
        cyl(f"LampCord{y}", 0.008, 0.6, (0, y, H - 0.3), M["rust"])
        bpy.ops.mesh.primitive_cone_add(radius1=0.25, radius2=0.06, depth=0.2, location=(0, y, H - 0.65))
        shade = bpy.context.active_object
        shade.data.materials.append(M["rust"])
    bulb = cyl("SodiumBulb", 0.05, 0.08, (0, 13.0, H - 0.75), emissive("M_Sodium", srgb("#C97F2A"), 25))
    bpy.ops.object.light_add(type="POINT", location=(0, 13.0, H - 0.85))
    l = bpy.context.active_object
    l.data.energy = 45
    l.data.color = srgb("#C97F2A")
    l.data.shadow_soft_size = 0.05
    # an overturned wheelchair-ish frame and a gurney near the ajar door: set dressing silhouettes
    g = 11.4
    box("GurneyTop", (0.7, 1.9, 0.05), (-0.95, g, 0.85), M["rust"])
    for dx in (-0.3, 0.3):
        for dy in (-0.85, 0.85):
            cyl(f"GurneyLeg{dx}{dy}", 0.02, 0.85, (-0.95 + dx, g + dy, 0.42), M["rust"])
    box("GurneySheet", (0.75, 1.5, 0.08), (-0.95, g + 0.2, 0.9), M["cloth"])
    # papers on the floor
    for i in range(14):
        import random
        random.seed(i)
        box(f"Paper{i}", (0.21, 0.29, 0.002), (random.uniform(-1.2, 1.2), random.uniform(2, 20), 0.002), emissive("M_Paper", srgb("#CFC6B4"), 0.0),
            rot=(0, 0, random.uniform(0, 3.14)))


def entity(loc):
    """Human-but-wrong: too tall, neck too long, head tilted too far, arms to the knees. Faceless under hair/veil."""
    x, y, _ = loc
    parts = []
    def add(o):
        parts.append(o)
        return o
    # legs (mostly hidden by the shroud)
    for dx in (-0.12, 0.12):
        add(cyl("EntLeg", 0.07, 1.1, (x + dx, y, 0.55), M["entity"]))
    # shroud / gown: a tapered cone, hem ragged by a displace
    bpy.ops.mesh.primitive_cone_add(radius1=0.42, radius2=0.2, depth=1.5, vertices=48, location=(x, y, 1.15))
    gown = add(bpy.context.active_object)
    gown.data.materials.append(M["cloth"])
    bpy.ops.object.shade_smooth()
    tex = bpy.data.textures.new("rag", "CLOUDS")
    tex.noise_scale = 0.12
    d = gown.modifiers.new("rag", "DISPLACE")
    d.texture = tex
    d.strength = 0.06
    gown.modifiers.new("sub", "SUBSURF").levels = 2
    # torso and shoulders, slightly too narrow
    add(cyl("EntChest", 0.17, 0.5, (x, y, 2.05), M["cloth"]))
    # the wrong neck: 0.45 m
    neck = add(cyl("EntNeck", 0.045, 0.45, (x + 0.03, y, 2.5), M["entity"], rot=(0, math.radians(8), 0)))
    # head tilted 70 degrees, face hidden by long hair
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.11, location=(x + 0.14, y, 2.72))
    head = add(bpy.context.active_object)
    head.scale = (1.0, 0.85, 1.25)
    head.rotation_euler = (0, math.radians(70), 0)
    head.data.materials.append(M["entity"])
    bpy.ops.object.shade_smooth()
    for i in range(9):  # hair strands hanging down past the tilted head
        add(cyl("EntHair", 0.012, 0.75, (x + 0.2 + (i - 4) * 0.02, y + ((i % 3) - 1) * 0.03, 2.35), M["cloth"], rot=(0, math.radians(4 * (i - 4)), 0), verts=8))
    # arms hanging to the knees, fingers too long
    for side in (-1, 1):
        add(cyl("EntArm", 0.035, 1.25, (x + side * 0.22, y, 1.55), M["entity"], rot=(0, math.radians(side * 4), 0)))
        for f in range(4):
            add(cyl("EntFinger", 0.008, 0.22, (x + side * 0.27 + f * 0.012 * side, y + (f - 1.5) * 0.015, 0.83), M["entity"], verts=6))
    return parts


def fog(density):
    m = bpy.data.materials.new("M_Fog")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.remove(nt.nodes["Principled BSDF"])
    vol = nt.nodes.new("ShaderNodeVolumePrincipled")
    vol.inputs["Density"].default_value = density
    vol.inputs["Anisotropy"].default_value = 0.45
    vol.inputs["Color"].default_value = (0.8, 0.85, 0.88, 1)
    # uneven fog: denser near the floor and in drifting banks
    tc = tex_coord(nt)
    n = noise(nt, 0.35, 3, 0.5, tc.outputs["Object"])
    r = ramp(nt, n.outputs["Fac"], [(0.35, (0.4, 0.4, 0.4)), (0.7, (1.6, 1.6, 1.6))])
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    link(nt, tc.outputs["Object"], sep.inputs["Vector"])
    low = ramp(nt, sep.outputs["Z"], [(0.0, (1.0, 1.0, 1.0)), (0.6, (0.55, 0.55, 0.55))])
    mul = nt.nodes.new("ShaderNodeMath")
    mul.operation = "MULTIPLY"
    link(nt, r.outputs["Color"], mul.inputs[0])
    link(nt, low.outputs["Color"], mul.inputs[1])
    mul2 = nt.nodes.new("ShaderNodeMath")
    mul2.operation = "MULTIPLY"
    mul2.inputs[1].default_value = density
    link(nt, mul.outputs[0], mul2.inputs[0])
    link(nt, mul2.outputs[0], vol.inputs["Density"])
    link(nt, vol.outputs["Volume"], nt.nodes["Material Output"].inputs["Volume"])
    box("FogVolume", (W + 6, L + 8, H + 0.4), (0, L / 2, H / 2), m)


# ---------------------------------------------------------------- shot

corridor()
def place_matron(path, at):
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if not n.startswith(("COL-", "tmp_"))]
    rig = None
    for o in dst.objects:
        if o is None:
            continue
        scene.collection.objects.link(o)
        if o.type == "ARMATURE":
            rig = o
    shift = Vector((at[0], at[1], 0))
    for o in dst.objects:
        if o is not None and o.parent is None:
            o.location += shift


if a.matron:
    place_matron(a.matron, [float(v) for v in a.matron_at.split(",")])
else:
    entity((0.3, 15.2, 0))
fog(a.fog)

# moonlight through the end window: cold sea-glass, the figure is backlit
bpy.ops.object.light_add(type="AREA", location=(0, L + 1.2, 1.9), rotation=(math.radians(-90), 0, 0))
moon = bpy.context.active_object
moon.data.shape = "RECTANGLE"
moon.data.size, moon.data.size_y = 1.0, 1.7
moon.data.energy = 900
moon.data.color = srgb("#7FB8B0")
box("NightSky", (3, 0.1, 3), (0, L + 1.6, 1.8), emissive("M_Night", srgb("#4E8C87"), 0.6))

# camera: player eye height, slight dutch, 28 mm on a phone-like 16:9
cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 24
cam_data.dof.use_dof = False
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
cam.location = Vector([float(v) for v in a.camera.split(",")]) if a.camera else Vector((-0.45, 0.6, 1.62))
target = Vector([float(v) for v in a.target.split(",")]) if a.target else Vector((0.15, 15.0, 1.75))
cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
cam.rotation_euler.y += math.radians(1.5)
scene.camera = cam

# the player's flashlight: warm, narrow, slightly off-axis like a hand-held torch
bpy.ops.object.light_add(type="SPOT", location=cam.location + Vector((0.18, 0.1, -0.22)))
torch = bpy.context.active_object
torch.data.energy = a.torch
torch.data.color = (1.0, 0.86, 0.66)
torch.data.spot_size = math.radians(32)
torch.data.spot_blend = 0.55
torch.data.shadow_soft_size = 0.02
aim = target + Vector((0.05, -0.5, -0.35))
torch.rotation_euler = (aim - torch.location).to_track_quat("-Z", "Y").to_euler()

# ---------------------------------------------------------------- render

world = bpy.data.worlds.new("Night")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.0008, 0.0009, 0.0011, 1)
scene.world = world

scene.render.engine = "CYCLES"
prefs = bpy.context.preferences.addons["cycles"].preferences
try:
    prefs.compute_device_type = "METAL"
    prefs.get_devices()
    for d in prefs.devices:
        d.use = True
    scene.cycles.device = "GPU"
except Exception:
    scene.cycles.device = "CPU"
scene.cycles.samples = a.samples
scene.cycles.use_denoising = True
scene.cycles.volume_step_rate = 2.0
scene.cycles.volume_max_steps = 256
scene.cycles.max_bounces = 6
w, h = (int(v) for v in a.res.split("x"))
scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = w, h, 100
scene.view_settings.view_transform = "AgX"
scene.view_settings.look = "AgX - Base Contrast" if "AgX - Base Contrast" in [i.identifier for i in scene.view_settings.bl_rna.properties["look"].enum_items] else "None"
scene.view_settings.exposure = 0.6
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_depth = "16"
scene.render.filepath = a.out
if a.save_blend:
    bpy.ops.wm.save_as_mainfile(filepath=a.save_blend)
bpy.ops.render.render(write_still=True)
print(f"[lookdev] {a.out} ({w}x{h}, {a.samples} samples, device {scene.cycles.device})")
