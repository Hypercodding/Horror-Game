"""Harrow Court stair core, first-floor landing: dog-leg concrete stair, painted steel balustrade with timber handrail,
the cage lift (mesh shaft, collapsible scissor gate) with its car stuck between floors 1 and 2, timer light switch.

    blender -b --factory-startup -P blender/scripts/tomorrow_refs/stairwell_lift.py -- [--preview] [--cctv]

--cctv renders the porter's CCTV view (high corner, looking down the flight) to gen/cctv.png for the lobby monitor.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import lib  # noqa: E402
from lib import box, cyl, plane, text  # noqa: E402

CCTV = "--cctv" in lib.ARGS
H = 2.88              # floor to floor
RISE, GOING, N = H / 18, 0.25, 9
SLAB = 0.2

sc = lib.setup(samples=256, exposure=1.6 if not CCTV else 1.2, world_rgb=(0.004, 0.0055, 0.008))
if CCTV:
    sc.render.resolution_x, sc.render.resolution_y = 640, 480
    sc.cycles.samples = 64

# ---------------------------------------------------------------- materials
M = {}
M["conc"] = lib.pbr("M_Concrete", "concrete_wall_008", size=2.5, tint=(0.82, 0.8, 0.76), grime=0.5)
M["landing"] = lib.pbr("M_LandingFloor", "terrazzo_tiles", size=2.0, tint=(0.75, 0.72, 0.68), rough_mul=0.7,
                       grime=0.7, sat=0.7)
M["tread"] = lib.pbr("M_Tread", "concrete_floor_02", size=1.5, tint=(0.62, 0.6, 0.57), rough_mul=0.9, grime=0.8)
M["nosing"] = lib.basic("M_Nosing", (0.03, 0.03, 0.03), rough=0.55, noise_bump=0.3, noise_scale=200)
M["cream"] = lib.pbr("M_WallCream", "painted_plaster_wall", size=2.0, tint=lib.hexc("#b9bba6"), rough_mul=0.9,
                     normal=0.6, grime=0.6)
M["dado"] = lib.pbr("M_WallDado", "painted_plaster_wall", size=2.0, tint=lib.hexc("#3b5546"), rough_mul=0.35,
                    rough_add=0.05, normal=0.5, grime=0.5, sat=0.3)
M["steel"] = lib.pbr("M_SteelGreen", "green_metal_rust", size=0.6, tint=(0.55, 0.62, 0.55), grime=0.3)
M["black"] = lib.pbr("M_SteelBlack", "rusty_painted_metal", size=0.5, tint=(0.16, 0.16, 0.15), sat=0.2,
                     rough_mul=0.8, grime=0.2)
M["wood"] = lib.pbr("M_Handrail", "wood_table_001", size=0.8, tint=(0.55, 0.36, 0.22), rough_mul=0.6, coat=0.3)
M["carwood"] = lib.pbr("M_CarPanel", "wood_table_001", size=1.2, sat=0.6, tint=(0.62, 0.5, 0.38), rough_mul=0.7, coat=0.2,
                       grime=0.5)
M["brass"] = lib.basic("M_Brass", lib.hexc("#b08d57"), rough=0.35, metal=1.0, rough_var=0.15, grime=0.6)
M["bakelite"] = lib.basic("M_Bakelite", (0.03, 0.022, 0.018), rough=0.25, coat=0.4, noise_bump=0.05)
M["mesh"] = lib.basic("M_Mesh", (0.04, 0.04, 0.04), rough=0.5, metal=0.6)
M["lino"] = lib.pbr("M_CarFloor", "linoleum_brown", size=1.0, rough_mul=0.8, grime=0.8)
M["glass"] = lib.glass("M_Glass", rough=0.05, dirt=0.4)

# wire-mesh panels: alpha from a square grid (25 mm pitch, 2.5 mm wire)
mesh_mat = M["mesh"]
nt = mesh_mat.node_tree
b = nt.nodes["Principled BSDF"]
tc = nt.nodes.new("ShaderNodeTexCoord")
sep = nt.nodes.new("ShaderNodeSeparateXYZ")
nt.links.new(tc.outputs["UV"], sep.inputs[0])


def grid_axis(sock, pitch_count):
    m = nt.nodes.new("ShaderNodeMath")
    m.operation = "MULTIPLY"
    m.inputs[1].default_value = pitch_count
    nt.links.new(sock, m.inputs[0])
    fr = nt.nodes.new("ShaderNodeMath")
    fr.operation = "FRACT"
    nt.links.new(m.outputs[0], fr.inputs[0])
    lt = nt.nodes.new("ShaderNodeMath")
    lt.operation = "LESS_THAN"
    lt.inputs[1].default_value = 0.07
    nt.links.new(fr.outputs[0], lt.inputs[0])
    return lt.outputs[0]


# UV of the panel planes is 0..1 over the panel; per-panel pitch set by the panel size below via uv scaling
gx = grid_axis(sep.outputs[0], 25)
gy = grid_axis(sep.outputs[1], 62.5)
mx = nt.nodes.new("ShaderNodeMath")
mx.operation = "MAXIMUM"
nt.links.new(gx, mx.inputs[0])
nt.links.new(gy, mx.inputs[1])
nt.links.new(mx.outputs[0], b.inputs["Alpha"])


def mesh_panel(name, w, h, loc, rot):
    """Plane with the wire-mesh alpha; UVs scaled so the pitch stays ~25 mm whatever the size."""
    p = plane(name, w, h, loc, rot, mesh_mat)
    for d in p.data.uv_layers.active.data:
        d.uv = (d.uv.x * w / 1.0, d.uv.y * h / 2.5)
    return p


# ---------------------------------------------------------------- the stair, repeated for floors -1..3

def flight(x0, x1, y_bot, d, z_bot, tag):
    """Concrete flight, 9 risers; bottom nosing line at y_bot, rising toward d (+1/-1) in y."""
    w = x1 - x0
    xc = (x0 + x1) / 2
    for i in range(N):
        y_near = y_bot + d * i * GOING
        yc = y_near + d * GOING / 2
        top = z_bot + (i + 1) * RISE
        box(f"Step_{tag}_{i}", (w, GOING, RISE + 0.08), (xc, yc, top - (RISE + 0.08) / 2), mat=M["tread"],
            bevel=0.006)
        box(f"Nosing_{tag}_{i}", (w - 0.12, 0.05, 0.008), (xc, y_near + d * 0.03, top + 0.003), mat=M["nosing"],
            bevel=0.002)
    # sloped waist (soffit) under the steps
    run = N * GOING
    ang = math.atan2(N * RISE, run)
    L = math.hypot(run, N * RISE) + 0.25
    yc = y_bot + d * run / 2
    zc = z_bot + N * RISE / 2 - 0.16
    box(f"Waist_{tag}", (w, L, 0.16), (xc, yc, zc), rot=(math.degrees(ang) * d, 0, 0), mat=M["conc"], bevel=0.01)


def balustrade(x, y_bot, d, z_bot, tag, flat=False, length=None):
    """Painted square balusters at 110 mm, flat-bar stringer, timber handrail 900 mm above the nosing line."""
    run = N * GOING if length is None else length
    slope = 0 if flat else RISE / GOING
    n = int(run / 0.11)
    for i in range(n + 1):
        t = i * 0.11 + 0.03
        y = y_bot + d * t
        z0 = z_bot + (0 if flat else t * slope) + (RISE if not flat else 0) - 0.02
        box(f"Bal_{tag}_{i}", (0.016, 0.016, 0.9), (x, y, z0 + 0.45), mat=M["steel"], bevel=0.002)
    ang = math.degrees(math.atan(slope)) * d
    L = math.hypot(run, run * slope) + 0.08
    yc = y_bot + d * run / 2
    zc = z_bot + run * slope / 2 + (RISE if not flat else 0)
    box(f"Stringer_{tag}", (0.012, L, 0.05), (x, yc, zc - 0.02), rot=(ang, 0, 0), mat=M["steel"], bevel=0.002)
    box(f"Cap_{tag}", (0.04, L, 0.012), (x, yc, zc + 0.9), rot=(ang, 0, 0), mat=M["steel"], bevel=0.002)
    box(f"Rail_{tag}", (0.065, L + 0.02, 0.045), (x, yc, zc + 0.93), rot=(ang, 0, 0), mat=M["wood"], bevel=0.012,
        segs=3)


X_UP = (-2.4, -1.32)
X_DN = (-1.18, -0.1)
Y0, Y1 = 0.6, 0.6 + N * GOING          # flight start / half-landing edge
for k in range(-1, 4):
    z = k * H
    flight(*X_UP, Y0, +1, z, f"up{k}")
    flight(*X_DN, Y1, -1, z + H / 2, f"rt{k}")
    balustrade(X_UP[1] + 0.03, Y0, +1, z, f"up{k}")
    balustrade(X_DN[0] - 0.03, Y1, -1, z + H / 2, f"rt{k}")
    balustrade(X_DN[1] + 0.05, Y1, -1, z + H / 2, f"ro{k}")
    # half landing
    box(f"HalfLanding_{k}", (2.4, 4.15 - Y1, SLAB), (-1.25, (Y1 + 4.15) / 2, z + H / 2 - SLAB / 2), mat=M["landing"],
        bevel=0.004)
    # floor landing pieces (around the descending flight hole and the lift shaft)
    box(f"Landing_{k}", (5.2, 3.2, SLAB), (0, -1.0, z - SLAB / 2), mat=M["landing"], bevel=0.004)
    box(f"LandingB_{k}", (0.6, 2.0, SLAB), (0.2, 1.6, z - SLAB / 2), mat=M["landing"], bevel=0.004)
    box(f"LandingC_{k}", (0.4, 3.5, SLAB), (2.3, 2.35, z - SLAB / 2), mat=M["landing"], bevel=0.004)
    box(f"Sill_{k}", (1.6, 0.4, SLAB), (1.3, 0.8, z - SLAB / 2), mat=M["landing"], bevel=0.004)
    box(f"LandingD_{k}", (2.6, 1.5, SLAB), (1.2, 3.4, z - SLAB / 2), mat=M["landing"], bevel=0.004)
    # landing-edge balustrade where the floor meets the descending flight's open side
    balustrade(X_DN[1] + 0.05, Y0 + 0.02, +1, z - RISE, f"le{k}", flat=True, length=2.0)
    # dado band: gloss-painted lower walls (per floor, horizontal on the landings)
    for (xa, ya, xb, yb) in ((-2.48, -2.6, -2.48, 4.1), (2.48, -2.6, 2.48, 0.98), (-2.5, -2.58, 2.5, -2.58)):
        L = math.hypot(xb - xa, yb - ya)
        rot = (0, 0, 90) if xa == xb else (0, 0, 0)
        box(f"Dado_{k}_{xa}_{ya}", (L, 0.01, 1.2), ((xa + xb) / 2, (ya + yb) / 2, z + 0.6), rot=rot,
            mat=M["dado"], bevel=0)
        box(f"DadoLine_{k}_{xa}_{ya}", (L, 0.014, 0.018), ((xa + xb) / 2, (ya + yb) / 2, z + 1.2), rot=rot,
            mat=M["black"], bevel=0)

# walls (cream emulsion over concrete)
box("WallL", (0.2, 7.0, 16), (-2.6, 0.75, 4.0), mat=M["cream"], bevel=0)
box("WallR", (0.2, 3.6, 16), (2.6, -0.8, 4.0), mat=M["cream"], bevel=0)
box("WallR2", (0.2, 3.3, 16), (2.6, 2.6, 4.0), mat=M["conc"], bevel=0)
box("WallFront", (5.4, 0.2, 16), (0, -2.7, 4.0), mat=M["cream"], bevel=0)
# back wall with two tall slit windows (the stair core's slits on the facade)
SLITS = (-1.85, -0.62)
xs = [-2.7] + [s for c in SLITS for s in (c - 0.17, c + 0.17)] + [2.7]
for i in range(0, len(xs), 2):
    box(f"WallBack_{i}", (xs[i + 1] - xs[i], 0.25, 16), ((xs[i] + xs[i + 1]) / 2, 4.27, 4.0), mat=M["cream"], bevel=0)
for c in SLITS:
    for k in range(-1, 4):
        z = k * H + H / 2
        box(f"SlitSill_{c}_{k}", (0.34, 0.25, 0.12), (c, 4.27, z - 0.06), mat=M["conc"], bevel=0.005)
        box(f"SlitGlass_{c}_{k}", (0.32, 0.006, H - 0.14), (c, 4.33, z + H / 2 - 0.04), mat=M["glass"], bevel=0)
        for zz in (0.9, 1.9):  # glazing bars
            box(f"SlitBar_{c}_{k}_{zz}", (0.32, 0.03, 0.025), (c, 4.32, z + zz), mat=M["black"], bevel=0.002)
# the night outside the slits: a dim sodium-washed sky card
sky = lib.emit("M_NightOutside", (0.35, 0.42, 0.55), 0.12)
plane("Outside", 4.0, 16.0, (-1.2, 6.0, 4.0), (0, 0, 180), sky)

# ---------------------------------------------------------------- the cage lift
SX0, SX1, SY0, SY1 = 0.5, 2.1, 1.0, 2.6
GATE_X0, GATE_X1 = 0.85, 1.75
for k in range(-1, 4):
    z = k * H
    # corner posts (steel angle) and floor/transom rails
    for x in (SX0, SX1):
        box(f"Post_{k}_{x}", (0.05, 0.05, H), (x, SY0, z + H / 2), mat=M["black"], bevel=0.003)
        box(f"PostB_{k}_{x}", (0.05, 0.05, H), (x, SY1, z + H / 2), mat=M["black"], bevel=0.003)
    for zz in (0.02, 2.05, H - 0.1):
        box(f"RailF_{k}_{zz}", (SX1 - SX0, 0.05, 0.05), ((SX0 + SX1) / 2, SY0, z + zz), mat=M["black"], bevel=0.003)
        for x in (SX0, SX1):
            box(f"RailS_{k}_{zz}_{x}", (0.05, SY1 - SY0, 0.05), (x, (SY0 + SY1) / 2, z + zz), mat=M["black"],
                bevel=0.003)
    for x in (GATE_X0, GATE_X1):
        box(f"GatePost_{k}_{x}", (0.06, 0.06, 2.05), (x, SY0, z + 1.025), mat=M["black"], bevel=0.003)
    # mesh infill: either side of the gate, transom above, both side faces
    mesh_panel(f"MeshFL_{k}", GATE_X0 - SX0, 2.0, ((SX0 + GATE_X0) / 2, SY0, z + 1.03), (0, 0, 0))
    mesh_panel(f"MeshFR_{k}", SX1 - GATE_X1, 2.0, ((SX1 + GATE_X1) / 2, SY0, z + 1.03), (0, 0, 0))
    mesh_panel(f"MeshFT_{k}", SX1 - SX0, H - 2.15, ((SX0 + SX1) / 2, SY0, z + (H + 2.05) / 2), (0, 0, 0))
    mesh_panel(f"MeshSL_{k}", SY1 - SY0, H - 0.1, (SX0, (SY0 + SY1) / 2, z + H / 2), (0, 0, 90))
    mesh_panel(f"MeshSR_{k}", SY1 - SY0, H - 0.1, (SX1, (SY0 + SY1) / 2, z + H / 2), (0, 0, 90))
    # collapsible scissor gate (closed): flat verticals + X lattice
    nb = 9
    xs_g = [GATE_X0 + 0.04 + i * (GATE_X1 - GATE_X0 - 0.08) / (nb - 1) for i in range(nb)]
    yg = SY0 - 0.04
    for x in xs_g:
        box(f"GateBar_{k}_{x:.2f}", (0.022, 0.008, 1.95), (x, yg, z + 1.0), mat=M["black"], bevel=0.0015)
    segs = 8
    for i in range(nb - 1):
        xa, xb = xs_g[i], xs_g[i + 1]
        for j in range(segs):
            za = z + 0.06 + j * 1.88 / segs
            zb = za + 1.88 / segs
            for (p, q, dy) in (((xa, za), (xb, zb), -0.006), ((xa, zb), (xb, za), -0.012)):
                L = math.hypot(q[0] - p[0], q[1] - p[1])
                ang = math.degrees(math.atan2(q[1] - p[1], q[0] - p[0]))
                box(f"Lat_{k}_{i}_{j}_{dy}", (L + 0.01, 0.003, 0.016), ((p[0] + q[0]) / 2, yg + dy, (p[1] + q[1]) / 2),
                    rot=(0, -ang, 0), mat=M["black"], bevel=0.001)
    box(f"GateTrack_{k}", (GATE_X1 - GATE_X0, 0.05, 0.04), ((GATE_X0 + GATE_X1) / 2, yg, z + 2.0), mat=M["black"],
        bevel=0.003)
    box(f"GateHandle_{k}", (0.03, 0.03, 0.16), (GATE_X1 - 0.08, yg - 0.03, z + 1.05), mat=M["brass"], bevel=0.008)
    # floor number stencilled on the pier beside the shaft
    if k >= 0:
        text(f"FloorNo_{k}", str(k + 1), 0.32, (2.32, 0.89, z + 1.85), (90, 0, 0), M["cream"], lib.FONT_SANS,
             extrude=0.002)
    # shaft back wall
    box(f"ShaftBack_{k}", (SX1 - SX0, 0.15, H), ((SX0 + SX1) / 2, SY1 + 0.1, z + H / 2), mat=M["conc"], bevel=0)
# pier right of the shaft (timer switch, floor number)
box("Pier", (0.42, 0.2, 16), (2.31, 0.9, 4.0), mat=M["cream"], bevel=0.004)
box("PierDado", (0.42, 0.01, 1.2), (2.31, 0.795, 0.6), mat=M["dado"], bevel=0)
# timer switch: round bakelite box with a brass push button
cyl("TimerBox", 0.045, 0.035, (2.22, 0.80, 1.35), (90, 0, 0), M["bakelite"], bevel_w=0.006)
cyl("TimerButton", 0.016, 0.02, (2.22, 0.77, 1.35), (90, 0, 0), M["brass"], bevel_w=0.004)
text("TimerLabel", "PRESS", 0.016, (2.22, 0.763, 1.31), (90, 0, 0), lib.basic("M_LabelInk", (0.6, 0.55, 0.45), 0.6),
     lib.FONT_SANS)
lib.tube_path("Conduit", [(2.22, 0.8, 1.37), (2.22, 0.8, 2.68)], 0.01, M["cream"])

# lift car, stuck with its floor 1.15 m above the landing
CZ = 1.15
CX0, CX1, CY0, CY1 = SX0 + 0.08, SX1 - 0.08, SY0 + 0.12, SY1 - 0.08
box("CarFloor", (CX1 - CX0, CY1 - CY0, 0.1), ((CX0 + CX1) / 2, (CY0 + CY1) / 2, CZ - 0.05), mat=M["lino"], bevel=0.004)
box("CarPlatform", (CX1 - CX0 + 0.04, CY1 - CY0 + 0.04, 0.16), ((CX0 + CX1) / 2, (CY0 + CY1) / 2, CZ - 0.18),
    mat=M["black"], bevel=0.004)
for x in (CX0 + 0.1, CX1 - 0.1):
    box(f"CarChannel_{x}", (0.08, CY1 - CY0, 0.18), (x, (CY0 + CY1) / 2, CZ - 0.34), mat=M["black"], bevel=0.003)
box("CarToe", (CX1 - CX0, 0.006, 0.45), ((CX0 + CX1) / 2, CY0, CZ - 0.45), mat=M["black"], bevel=0)
for nm_, dims, loc in (("CarBack", (CX1 - CX0, 0.03, 2.1), ((CX0 + CX1) / 2, CY1, CZ + 1.05)),
                       ("CarL", (0.03, CY1 - CY0, 2.1), (CX0, (CY0 + CY1) / 2, CZ + 1.05)),
                       ("CarR", (0.03, CY1 - CY0, 2.1), (CX1, (CY0 + CY1) / 2, CZ + 1.05))):
    box(nm_, dims, loc, mat=M["carwood"], bevel=0.004)
box("CarRoof", (CX1 - CX0, CY1 - CY0, 0.04), ((CX0 + CX1) / 2, (CY0 + CY1) / 2, CZ + 2.12), mat=M["cream"])
for nm_, dims, loc in (("CarBackUp", (CX1 - CX0 - 0.04, 0.01, 1.0), ((CX0 + CX1) / 2, CY1 - 0.02, CZ + 1.6)),
                       ("CarLUp", (0.01, CY1 - CY0 - 0.04, 1.0), (CX0 + 0.02, (CY0 + CY1) / 2, CZ + 1.6)),
                       ("CarRUp", (0.01, CY1 - CY0 - 0.04, 1.0), (CX1 - 0.02, (CY0 + CY1) / 2, CZ + 1.6))):
    box(nm_, dims, loc, mat=M["cream"], bevel=0)
box("CarHandrail", (0.03, CY1 - CY0 - 0.2, 0.03), (CX1 - 0.04, (CY0 + CY1) / 2, CZ + 0.95), mat=M["brass"],
    bevel=0.01)
plate = lib.basic("M_Plate", lib.hexc("#9a8a6a"), rough=0.4, metal=1.0)
box("CarPlate", (0.18, 0.004, 0.08), (CX0 + 0.5, CY1 - 0.02, CZ + 1.6), mat=plate, bevel=0.002)
text("CarPlateTxt", "6 PERSONS", 0.022, (CX0 + 0.5, CY1 - 0.025, CZ + 1.61), (90, 0, 0),
     lib.basic("M_PlateInk", (0.02, 0.02, 0.02), 0.5), lib.FONT_SANS)
# car's own scissor gate, half folded to the left
for i in range(5):
    x = CX0 + 0.05 + i * 0.06
    box(f"CarGateBar_{i}", (0.02, 0.008, 2.0), (x, CY0 - 0.01, CZ + 1.0), mat=M["brass"], bevel=0.001)
# car lamp: small bulb under a glass dish (still lit - the only life in the shaft)
cyl("CarLampDish", 0.09, 0.05, ((CX0 + CX1) / 2, (CY0 + CY1) / 2, CZ + 2.05), mat=lib.glass("M_Dish", (0.95, 0.9, 0.8), 0.3))
cyl("CarBulb", 0.025, 0.04, ((CX0 + CX1) / 2, (CY0 + CY1) / 2, CZ + 2.06), mat=lib.emit("M_CarBulb", lib.TUNGSTEN, 12))
lib.point("CarLight", ((CX0 + CX1) / 2, (CY0 + CY1) / 2, CZ + 1.98), energy=26.0, color=lib.kelvin(2900), radius=0.03)
# hoist ropes vanishing up into the dark
for dx in (-0.06, 0, 0.06):
    lib.tube_path(f"Rope_{dx}", [((CX0 + CX1) / 2 + dx, (CY0 + CY1) / 2, CZ + 2.15), ((CX0 + CX1) / 2 + dx,
                  (CY0 + CY1) / 2 + 0.01, 14)], 0.006, M["black"])
for x in (SX0 + 0.04, SX1 - 0.04):
    box(f"GuideRail_{x}", (0.03, 0.05, 18), (x, (SY0 + SY1) / 2, 4), mat=M["black"], bevel=0.002)

# ---------------------------------------------------------------- the landing light (bulkhead over the flight)
lamp = lib.gltf("industrial_wall_lamp", (-2.47, 1.6, 2.15), rot_z=-90, floor=False, scale=0.8)
lib.point("Bulkhead", (-2.32, 1.6, 2.13), energy=30.0, color=lib.kelvin(3400), radius=0.06)
# the bulkhead one floor down still on (a faint glow up the well)
lib.point("BulkheadBelow", (-2.32, 1.6, 2.15 - H), energy=6.0, color=lib.kelvin(2600), radius=0.06)
# landing ceiling bulkhead (on its timer) between the stair and the lift
lamp2 = lib.gltf("industrial_wall_lamp", (0.75, -0.9, H - SLAB - 0.02), rot=(-90, 0, 0), floor=False, scale=0.8)
lib.point("LandingLight", (0.75, -0.9, H - SLAB - 0.16), energy=22.0, color=lib.kelvin(4300), radius=0.07)
# OUT OF ORDER card wired to the gate lattice
card = lib.basic("M_Card", lib.hexc("#d9cfb4"), rough=0.85, noise_bump=0.2, noise_scale=30)
box("OOOCard", (0.26, 0.004, 0.17), (1.25, SY0 - 0.065, 1.32), rot=(0, 3, 0), mat=card, bevel=0.001)
text("OOOText", "OUT OF\nORDER", 0.05, (1.25, SY0 - 0.069, 1.32), (90, 3, 0),
     lib.basic("M_Marker", (0.02, 0.02, 0.025), 0.4), lib.FONT_SANS)
lib.tube_path("CardWire", [(1.14, SY0 - 0.06, 1.41), (1.2, SY0 - 0.05, 1.5), (1.3, SY0 - 0.05, 1.5),
              (1.36, SY0 - 0.06, 1.41)], 0.0012, M["brass"])

# a crumpled sweet wrapper and grit on the landing (lived-in)
for i in range(30):
    box(f"Grit_{i}", (0.006, 0.005, 0.003), (lib.jitter(0.6, 1.2), lib.jitter(-0.8, 1.0), 0.0015),
        rot=(0, 0, lib.RNG.uniform(0, 90)), mat=M["nosing"], bevel=0)
box("Wrapper", (0.07, 0.04, 0.004), (0.9, -0.3, 0.003), rot=(4, 0, 33), mat=lib.basic("M_Wrapper", (0.5, 0.06, 0.05), 0.3,
    noise_bump=0.6, noise_scale=60))

# haze (dust in the stair air)
lib.fog((5.2, 7.0, 6.0), (0, 0.7, 1.5), density=0.012, color=(0.9, 0.9, 0.9), anisotropy=0.4)

if CCTV:
    lib.camera((2.25, -2.45, 2.55), (-1.3, 1.6, 0.4), lens=18)
    sc.view_settings.look = "AgX - High Contrast"
    lib.SCRATCH.mkdir(parents=True, exist_ok=True)
    out = lib.SCRATCH / "cctv_src.png"
    sc.render.filepath = str(out)
    import bpy
    bpy.ops.render.render(write_still=True)
    import subprocess
    subprocess.run([str(lib.VENV_PY), str(Path(__file__).with_name("textures_gen.py")), "cctv", str(out)], check=True)
else:
    lib.camera((2.05, -1.95, 1.65), (0.1, 1.9, 1.3), lens=26, fstop=4.0, focus=3.2)
    lib.finish("stairwell_lift")
