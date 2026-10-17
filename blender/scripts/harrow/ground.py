"""Moves a prop's LOD0 mesh so its lowest point sits on the origin (the validator's pivot rule) without touching its UVs
(the baked atlas stays valid).  blender -b SM_X.blend -P blender/scripts/harrow/ground.py"""
import bpy
for o in bpy.data.objects:
    if o.type == "MESH" and o.name.endswith("_LOD0"):
        z = min(v.co.z for v in o.data.vertices)
        for v in o.data.vertices:
            v.co.z -= z
        o.data.update()
        print(f"[ground] {o.name}: raised {-z:+.3f} m")
bpy.ops.wm.save_mainfile()
