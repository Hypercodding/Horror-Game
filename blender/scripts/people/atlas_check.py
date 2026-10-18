"""Check a baked atlas against the mesh's UV triangles (numpy + Pillow; run with tools/.venv/bin/python).

    atlas_check.py <uv.npz> <T_<Tag>_Outfit_A.png> [<material name>]

<uv.npz> holds '<material>|tris' (n, 3, 2) and '<material>|pid' arrays (dump_uv mode of this script inside Blender:
    blender -b person_final.blend -P atlas_check.py -- --dump <uv.npz>).
Counts, per bake group (hl_pid), the texels inside the UV triangles that are the bake's background (a ray that missed:
black, which the clothes' albedo floor turns into neutral sRGB 33) and the padding: how far every island's own colour
reaches past its edge before another colour or the background starts (sampled on the island's outer ring).
"""
import sys

import numpy as np

sys.path.insert(0, __import__("os").path.dirname(__file__))
import bakeutil as BU  # noqa: E402

BG = 33.15


def dump(out):
    import bpy
    res = {}
    for o in bpy.data.objects:
        if o.type != "MESH" or not (o.name.endswith("_LOD0") or o.name.startswith("GEO-Warden_")):
            continue
        me = o.data
        if not me.uv_layers:
            continue
        uv = me.uv_layers.active.data
        pid = np.zeros(len(me.polygons), np.int64)
        if "hl_pid" in me.attributes:
            me.attributes["hl_pid"].data.foreach_get("value", pid)
        d = {}
        for p in me.polygons:
            mn = me.materials[p.material_index].name if me.materials and me.materials[p.material_index] else o.name
            li = list(p.loop_indices)
            t, pp = d.setdefault(mn, ([], []))
            for k in range(1, len(li) - 1):
                t.append([uv[li[0]].uv[:], uv[li[k]].uv[:], uv[li[k + 1]].uv[:]])
                pp.append(pid[p.index])
        for mn, (t, pp) in d.items():
            res[mn + "|tris"] = np.array(t)
            res[mn + "|pid"] = np.array(pp)
    np.savez(out, **res)


def check(npz, png, mat=None):
    from PIL import Image
    z = np.load(npz)
    if mat is None:
        mat = next(k.split("|")[0] for k in z.files if k.endswith("Outfit|tris"))
    tris, pid = z[mat + "|tris"], z[mat + "|pid"]
    img = np.asarray(Image.open(png).convert("RGB"), dtype=np.float32)[::-1]      # row 0 at the bottom
    S = img.shape[0]
    bg = (np.abs(img - BG).max(axis=2) < 6) & (img.std(axis=2) < 1.0)
    dark = img.max(axis=2) < 20
    total = {"texels": 0, "background": 0, "black": 0}
    rows = []
    for g in np.unique(pid):
        m = BU.raster(tris[pid == g], S)
        n_bg, n_dark = int((m & bg).sum()), int((m & dark).sum())
        rows.append((int(g), int(m.sum()), n_bg, n_dark))
        total["texels"] += int(m.sum())
        total["background"] += n_bg
        total["black"] += n_dark
    allm = BU.raster(tris, S)
    # padding: background-coloured texels within 8 px of an island (bilinear + 3 mips must stay clean)
    ring = allm.copy()
    for _ in range(8):
        ring = ring | np.roll(ring, 1, 0) | np.roll(ring, -1, 0) | np.roll(ring, 1, 1) | np.roll(ring, -1, 1)
    pad_bg = int((ring & ~allm & bg).sum())
    gap = None
    try:                                                    # the padding each island owns (half the gap to the next)
        from scipy import ndimage
        isl = BU.uv_islands(tris)
        lab = np.zeros((S, S, 1))
        BU.raster(tris, S, np.repeat(isl[:, None, None], 3, axis=1).astype(float), lab)
        lab = np.rint(lab[..., 0]).astype(int) * allm
        d, ind = ndimage.distance_transform_edt(lab == 0, return_indices=True)
        own = lab[ind[0], ind[1]]
        edge = ((own != np.roll(own, 1, 0)) | (own != np.roll(own, 1, 1))) & (lab == 0)
        hb = d[edge]
        gap = (int(isl.max()), float(hb.min()), float(np.percentile(hb, 5)), float((hb < 8).mean()), float(allm.mean()))
    except ImportError:
        pass
    return rows, total, pad_bg, gap


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if a and a[0] == "--dump":
        dump(a[1])
    else:
        rows, total, pad, gap = check(a[0], a[1], a[2] if len(a) > 2 else None)
        for g, n, b, d in rows:
            print(f"  group {g:2d}: {n:7d} texels, {b:5d} on the background colour, {d:5d} near-black")
        print(f"TOTAL {total['texels']} texels inside islands: {total['background']} background, {total['black']} near-black;"
              f" {pad} background texels in the 8 px padding ring")
        if gap:
            print(f"PADDING {gap[0]} islands covering {gap[4]:.3f} of the atlas; padding owned per island: min {gap[1]:.1f} px,"
                  f" 5th percentile {gap[2]:.1f} px; {gap[3] * 100:.1f} % of island borders own < 8 px")
