"""Render-only stand-in for SM_HandTorch (blender/scripts/kit/modules.py: hand_torch) riding on torch_socket.R:
the same barrel (3.8 cm), reflector head, bezel, lens and thumb switch, laid out in the socket's frame
(+Z = beam, +Y = top of the torch, origin = grip centre = the kit torch's own origin before floor_origin).
Not exported; the game parents its own SM_HandTorch to the socket at local (0, -0.034, 0)."""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector


def _cyl(bm, r0, r1, z0, z1, seg=16):
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r0, radius2=r1, depth=z1 - z0)
    bmesh.ops.translate(bm, verts=res["verts"], vec=Vector((0, 0, (z0 + z1) / 2)))


def build(rig, bone="torch_socket.R", light=False, name="TorchProp"):
    bm = bmesh.new()
    _cyl(bm, 0.019, 0.019, -0.105, 0.065, 14)          # barrel (kit y -0.065..0.105, beam is kit -y)
    for y in (0.07, 0.04, 0.01, -0.02):                  # grip ribs
        _cyl(bm, 0.0205, 0.0205, -y - 0.003, -y + 0.003, 14)
    _cyl(bm, 0.021, 0.021, -0.116, -0.104, 14)          # tail cap
    _cyl(bm, 0.020, 0.033, 0.065, 0.11, 16)             # reflector head
    _cyl(bm, 0.034, 0.034, 0.108, 0.12, 16)             # bezel
    res = bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, verts=res["verts"], vec=(0.012, 0.007, 0.03))
    bmesh.ops.translate(bm, verts=res["verts"], vec=(0, 0.0205, -0.015))   # thumb switch on top
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    m = bpy.data.materials.new(name + "_mat")
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.05, 0.045, 0.04, 1)
    b.inputs["Metallic"].default_value = 0.6
    b.inputs["Roughness"].default_value = 0.45
    me.materials.append(m)
    c = o.constraints.new("CHILD_OF")
    c.target, c.subtarget = rig, bone
    c.inverse_matrix = Matrix.Identity(4)
    c.set_inverse_pending = False
    lens = None
    if light:
        ld = bpy.data.lights.new(name + "_beam", "SPOT")
        ld.energy = 400
        ld.spot_size = math.radians(42)
        ld.spot_blend = 0.5
        ld.shadow_soft_size = 0.01
        ld.color = (1.0, 0.93, 0.8)
        lens = bpy.data.objects.new(name + "_beam", ld)
        bpy.context.scene.collection.objects.link(lens)
        cl = lens.constraints.new("CHILD_OF")
        cl.target, cl.subtarget = rig, bone
        # a spot shines down its local -Z: turn it round to shine along +Z (the beam), at the lens
        cl.inverse_matrix = (Matrix.Translation((0, 0, 0.125)) @ Matrix.Rotation(math.pi, 4, "X")).inverted() @ Matrix.Identity(4)
        lens.matrix_basis = Matrix.Translation((0, 0, 0.125)) @ Matrix.Rotation(math.pi, 4, "X")
        cl.inverse_matrix = Matrix.Identity(4)
    return o, lens
