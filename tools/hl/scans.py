"""Photoscanned surfaces for the sanatorium kit (owner 2026-10-13: "ultra realistic, everything feels real").

Replaces the procedural kit textures with CC0 photoscans from Poly Haven and ambientCG (licences in provenance/terms/).
Downloads land in vendor_downloads/scans/ (git-ignored). Each set is written as the kit expects:
    T_<Set>_A.png   albedo, with the scan's ambient occlusion multiplied in (one texture fewer on phones)
    T_<Set>_N.png   OpenGL normal map (Unity's convention)
    T_<Set>_MS.png  URP metallic (R) / smoothness (A = 1 - roughness)
The real-world size of each scan (metres) is printed; blender/scripts/kit/modules.py TEX_SIZE must match it.

    tools/.venv/bin/python -m tools.hl.scans            # fetch (cached) + convert + provenance
"""
from __future__ import annotations

import colorsys
import datetime
import hashlib
import io
import json
import subprocess
import zipfile
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CACHE = ROOT / "vendor_downloads/scans"
OUT = ROOT / "unity/Assets/Art/Environment/Textures"
PROV = ROOT / "provenance/assets.jsonl"

PH_LICENCE = "CC0 1.0, Poly Haven (https://polyhaven.com/license; provenance/terms/PolyHaven_CC0.txt)"
ACG_LICENCE = "CC0 1.0, ambientCG (https://docs.ambientcg.com/license/; provenance/terms/ambientCG_CC0.txt)"

# set -> (source, id, size px, real size metres (w, h), recolour)
SETS = {
    "TileWall": ("acg", "Tiles133C", 1024, None, None),                       # dirty, chipped white wall tiles
    "Plaster": ("ph", "peeling_painted_wall", 2048, None, (0.27, 0.16, 0.66)),  # red paint -> sickly institutional green
    "FloorTerrazzo": ("ph", "floor_tiles_06", 2048, None, None),               # worn checkered floor
    "Ceiling": ("ph", "ceiling_interior", 2048, None, None),                   # stained, flaking ceiling plaster
    "Rust": ("ph", "green_metal_rust", 1024, None, None),                      # green enamel over rust
    "PaintedWood": ("ph", "wood_peeling_paint_weathered", 1024, None, None),   # doors, desk
    "Fabric": ("acg", "Fabric019", 512, None, None),
    "Enamel": ("acg", "PaintedMetal012", 512, None, None),                     # chipped white enamel over rust (bathtubs)
    "Mattress": ("acg", "Fabric019", 1024, None, None),                        # ticking, then stained (see STAINED)                             # the Matron's uniform weave (detail map)
}


STAINED = {"Mattress"}


def curl(url: str, dest: Path) -> Path:
    dest.parent.mkdir(parents=True, exist_ok=True)
    if not dest.exists() or dest.stat().st_size == 0:
        subprocess.run(["curl", "-sSfL", "--retry", "4", "-o", str(dest), url], check=True)
    return dest


def fetch_ph(asset: str) -> tuple[dict, dict]:
    info = json.loads(subprocess.run(["curl", "-sSf", f"https://api.polyhaven.com/info/{asset}"], capture_output=True, check=True).stdout)
    files = json.loads(subprocess.run(["curl", "-sSf", f"https://api.polyhaven.com/files/{asset}"], capture_output=True, check=True).stdout)
    maps = {}
    for key, name in (("Diffuse", "diff"), ("nor_gl", "nor"), ("Rough", "rough"), ("AO", "ao")):
        entry = files[key]["2k"]["jpg"]
        maps[name] = (curl(entry["url"], CACHE / asset / Path(entry["url"]).name), entry["url"])
    w, h = info["dimensions"]
    return maps, {"size_m": (w / 1000.0, h / 1000.0), "authors": info.get("authors", {}), "page": f"https://polyhaven.com/a/{asset}"}


def fetch_acg(asset: str) -> tuple[dict, dict]:
    url = f"https://ambientcg.com/get?file={asset}_2K-JPG.zip"
    z = curl(url, CACHE / f"{asset}_2K-JPG.zip")
    folder = CACHE / asset
    folder.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(z) as zf:
        zf.extractall(folder)
    def find(suffix):
        hits = [p for p in folder.iterdir() if p.stem.endswith(suffix)]
        return (hits[0], url) if hits else None
    maps = {"diff": find("_Color"), "nor": find("_NormalGL"), "rough": find("_Roughness"), "ao": find("_AmbientOcclusion")}
    maps = {k: v for k, v in maps.items() if v}
    meta = json.loads(subprocess.run(["curl", "-sSf", f"https://ambientcg.com/api/v2/full_json?id={asset}&include=dimensionsData"],
                                     capture_output=True, check=True).stdout)["foundAssets"][0]
    w, h = meta.get("dimensionX") or 0, meta.get("dimensionY") or 0
    size = (w / 100.0, h / 100.0) if w and h else (1.0, 1.0)   # ambientCG's default when no size is published
    return maps, {"size_m": size, "authors": {"ambientCG (Lennart Demes)": "All"}, "page": f"https://ambientcg.com/a/{asset}"}


def load(path: Path, px: int, mode="RGB") -> np.ndarray:
    return np.asarray(Image.open(path).convert(mode).resize((px, px), Image.LANCZOS), dtype=np.float32) / 255.0


def recolour(rgb: np.ndarray, hls_target) -> np.ndarray:
    """Paint (saturated pixels) takes the target hue; bare plaster (unsaturated) keeps its colour."""
    h_t, l_scale, s_t = hls_target
    flat = rgb.reshape(-1, 3)
    out = np.empty_like(flat)
    for i, (r, g, b) in enumerate(flat):
        h, l, s = colorsys.rgb_to_hls(r, g, b)
        w = min(1.0, s * 2.2)
        nr, ng, nb = colorsys.hls_to_rgb(h_t, min(1.0, l * (1 - w) + (0.32 + l * l_scale) * w), s * (1 - w) + s_t * 0.35 * w)
        out[i] = (nr, ng, nb)
    return out.reshape(rgb.shape)


def save(arr: np.ndarray, path: Path, mode="RGB"):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8), mode).save(path, optimize=True)


def provenance(stem: str, path: Path, src: str, asset: str, meta: dict, urls: list[str], note: str):
    lines = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()]
    lines = [l for l in lines if l.get("asset") != stem]
    lines.append({"asset": stem, "path": str(path.relative_to(ROOT / "unity")), "date": datetime.date.today().isoformat(),
                  "tool": "tools/hl/scans.py (resize, AO multiply, roughness->smoothness" + (", recolour" if "recolour" in note else "") + ")",
                  "plan": "n/a", "licence": PH_LICENCE if src == "ph" else ACG_LICENCE, "prompt": "none (no AI generation; photoscan)",
                  "human_edits": note, "source_asset": meta["page"], "source_authors": meta["authors"], "sources": urls,
                  "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    PROV.write_text("".join(json.dumps(l) + "\n" for l in lines))


def main():
    for set_name, (src, asset, px, _, tint) in SETS.items():
        maps, meta = fetch_ph(asset) if src == "ph" else fetch_acg(asset)
        urls = sorted({u for _, u in maps.values()})
        albedo = load(maps["diff"][0], px)
        if tint:
            small = load(maps["diff"][0], 256)
            # recolour at low res, then transfer the colour shift onto the full-res albedo (keeps all the detail)
            shift = np.asarray(Image.fromarray((np.clip(recolour(small, tint) / np.maximum(small, 1e-3), 0, 4) * 63).astype(np.uint8)).resize((px, px), Image.BILINEAR), dtype=np.float32) / 63
            albedo = np.clip(albedo * shift, 0, 1)
        if set_name in STAINED:
            # old mattress ticking: tide-mark stains and a yellowed middle (own edit over the CC0 scan)
            rng = np.random.default_rng(1979)
            n = Image.fromarray((rng.random((px // 32, px // 32)) * 255).astype(np.uint8)).resize((px, px), Image.BICUBIC)
            n = np.asarray(n, np.float32)[..., None] / 255.0
            stain = np.clip((n - 0.55) * 3.5, 0, 1) * 0.55
            yy, xx = np.mgrid[0:px, 0:px] / px
            middle = np.exp(-(((xx - 0.5) / 0.3) ** 2 + ((yy - 0.5) / 0.35) ** 2))[..., None] * 0.25
            ticking = np.array([0.62, 0.52, 0.34], np.float32)
            albedo = albedo * (1 - stain - middle) + ticking * (stain + middle) * albedo.mean()
            albedo = albedo * 0.85
        if "ao" in maps:
            ao = load(maps["ao"][0], px, "L")[..., None]
            albedo = albedo * (0.35 + 0.65 * ao)
        save(albedo, OUT / f"T_{set_name}_A.png")
        save(load(maps["nor"][0], px), OUT / f"T_{set_name}_N.png")
        rough = load(maps["rough"][0], px, "L")
        ms = np.zeros((px, px, 4), np.float32)
        ms[..., 3] = 1.0 - rough
        save(ms, OUT / f"T_{set_name}_MS.png", "RGBA")
        note = f"from {asset}: resized to {px}, AO multiplied into albedo" + (", paint recoloured to institutional green" if tint else "") + (", stains painted" if set_name in STAINED else "")
        for suffix in ("A", "N", "MS"):
            p = OUT / f"T_{set_name}_{suffix}.png"
            provenance(p.stem, p, src, asset, meta, urls, note + " (recolour)" * bool(tint) * 0)
        print(f"[scans] {set_name:14s} <- {src}:{asset:30s} {px}px  real size {meta['size_m'][0]:.2f} x {meta['size_m'][1]:.2f} m")


if __name__ == "__main__":
    main()
