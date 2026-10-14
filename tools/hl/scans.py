"""Photoscanned surfaces for the sanatorium kit (owner 2026-10-13: "ultra realistic, everything feels real").

Replaces the procedural kit textures with CC0 photoscans from Poly Haven and ambientCG (licences in provenance/terms/).
Downloads land in vendor_downloads/scans/ (git-ignored). Each set is written as the kit expects:
    T_<Set>_A.png   albedo, with the scan's ambient occlusion multiplied in (one texture fewer on phones)
    T_<Set>_N.png   OpenGL normal map (Unity's convention)
    T_<Set>_MS.png  URP metallic (R) / smoothness (A = 1 - roughness)
The real-world size of each scan (metres) is printed; blender/scripts/kit/modules.py TEX_SIZE must match it.

    tools/.venv/bin/python -m tools.hl.scans            # fetch (cached) + convert + provenance
    tools/.venv/bin/python -m tools.hl.scans --out blender/textures_staging --sets FloorLino FloorWood --also-4k
        # write to a staging folder instead (and, only there, T_<Set>_A_4k etc. for a future ULTRA tier)
"""
from __future__ import annotations

import colorsys
import argparse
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
    # per-room floors (owner 2026-10-14: "floor tiles large/repetitive, rooms look the same"); aged by AGE below
    "FloorLino": ("ph", "old_linoleum_flooring_01", 2048, None, None),         # 1970s octagon sheet vinyl: wards, corridors, rotunda
    "FloorSmallTile": ("ph", "floor_tiles_09", 2048, None, None),              # ~12 cm grey ceramic, grimy grout: baths, morgue
    "FloorConcrete": ("ph", "concrete_floor_02", 2048, None, None),            # stained screed: boiler room, ambulance bay
    "FloorWood": ("ph", "old_wooden_floor_02", 2048, None, None),              # worn dark strip boards: matron's office, solarium
    "WallTileSmall": ("ph", "long_white_tiles", 2048, None, None),             # small white glazed wall tiles: baths, morgue walls
}


STAINED = {"Mattress"}


def periodic_noise(px: int, scale: float, seed: int, aniso=(1.0, 1.0), base: int = 1024) -> np.ndarray:
    """Tileable (FFT-periodic) fractal noise in 0..1; scale ~ feature size as a fraction of the tile (0.1 = 10 blobs across).
    Built on a fixed 1024 spectrum and zero-padded, so the 2K and 4K versions of a set carry the same grime."""
    rng = np.random.default_rng(seed)
    fy, fx = np.meshgrid(np.fft.fftfreq(base) * base, np.fft.fftfreq(base) * base, indexing="ij")
    f = np.sqrt((fx * aniso[0]) ** 2 + (fy * aniso[1]) ** 2) + 1e-6
    spec = np.fft.fftshift(np.fft.fft2(rng.standard_normal((base, base))) * np.exp(-(f * scale) ** 2) / f ** 0.6)
    if px != base:
        big = np.zeros((px, px), complex)
        o = (px - base) // 2
        big[o:o + base, o:o + base] = spec
        spec = big
    n = np.real(np.fft.ifft2(np.fft.ifftshift(spec)))
    n = (n - n.mean()) / (n.std() + 1e-9)
    return np.clip(0.5 + n * 0.22, 0, 1).astype(np.float32)


def tint(rgb: np.ndarray, target, amount: float, sat_gain: float = 2.2) -> np.ndarray:
    """Coloured (saturated) pixels take the target colour at their own luminance; greys stay put. Vectorised, keeps detail."""
    lum = (rgb @ np.array([0.2126, 0.7152, 0.0722], np.float32))[..., None]
    sat = (rgb.max(-1, keepdims=True) - rgb.min(-1, keepdims=True)) / np.maximum(rgb.max(-1, keepdims=True), 1e-3)
    t = np.asarray(target, np.float32)
    t = t / (t @ np.array([0.2126, 0.7152, 0.0722], np.float32))
    w = np.clip(sat * sat_gain, 0, 1) * amount
    return np.clip(rgb * (1 - w) + lum * t * w, 0, 1)


def desaturate(rgb: np.ndarray, amount: float) -> np.ndarray:
    lum = (rgb @ np.array([0.2126, 0.7152, 0.0722], np.float32))[..., None]
    return rgb * (1 - amount) + lum * amount


GRIME = np.array([0.30, 0.27, 0.20], np.float32)   # brown-olive dirt, matches the green-and-grime palette


def age(set_name: str, albedo: np.ndarray, rough: np.ndarray, seed: int) -> tuple[np.ndarray, np.ndarray]:
    """Own edits over the CC0 scans: recolour to the palette and add tileable grime / damp (roughness follows)."""
    px = albedo.shape[0]
    big = periodic_noise(px, 0.14, seed)[..., None]            # blotches ~30 cm
    mid = periodic_noise(px, 0.035, seed + 1)[..., None]       # scuffs ~7 cm
    if set_name == "FloorLino":
        # orange octagon vinyl -> faded hospital sage/grey, yellowed by wax and traffic
        albedo = tint(albedo, (0.60, 0.66, 0.55), 0.92) * 0.9
        albedo = desaturate(albedo, 0.25)
        dirt = np.clip((big - 0.5) * 1.6, 0, 1) * 0.4 + np.clip((mid - 0.6) * 2.0, 0, 1) * 0.15
        albedo = albedo * (1 - dirt) + GRIME * albedo.mean() * 1.4 * dirt
        rough = np.clip(rough + dirt[..., 0] * 0.15, 0, 1)
    elif set_name == "FloorSmallTile":
        albedo = desaturate(albedo, 0.55) * 1.05
        dirt = np.clip((big - 0.5) * 1.6, 0, 1) * 0.35
        albedo = albedo * (1 - dirt) + GRIME * albedo.mean() * 1.2 * dirt
        wet = np.clip((periodic_noise(px, 0.2, seed + 2) - 0.62) * 4, 0, 1)
        albedo = albedo * (1 - 0.25 * wet[..., None])
        rough = np.clip(rough * (1 - 0.55 * wet), 0.05, 1)
    elif set_name == "FloorConcrete":
        albedo = desaturate(albedo, 0.2) * 0.9
        wet = np.clip((periodic_noise(px, 0.2, seed + 2) - 0.6) * 3.5, 0, 1)
        oil = np.clip((periodic_noise(px, 0.16, seed + 3) - 0.66) * 2.5, 0, 1)
        albedo = albedo * (1 - 0.3 * wet[..., None]) * (1 - 0.22 * oil[..., None])
        rough = np.clip(rough * (1 - 0.5 * wet - 0.2 * oil), 0.05, 1)
    elif set_name == "FloorWood":
        # varnish gone grey with dust; dust settles in big patches, varnish worn in the traffic blotches
        albedo = desaturate(albedo, 0.35) * 0.9
        dust = np.clip((big - 0.45) * 1.5, 0, 1) * 0.3
        albedo = albedo * (1 - dust) + np.array([0.36, 0.34, 0.30], np.float32) * dust
        rough = np.clip(rough + dust[..., 0] * 0.3, 0, 1)
    elif set_name == "WallTileSmall":
        # yellowed glaze, tea-coloured run-down streaks (stretched noise: long in v), grime in the low half
        albedo = desaturate(albedo, 0.3)
        albedo = albedo * np.array([0.95, 0.94, 0.88], np.float32)
        streak = np.clip((periodic_noise(px, 0.012, seed + 4, aniso=(1.0, 12.0)) - 0.57) * 2.5, 0, 1)[..., None] * 0.28
        dirt = np.clip((big - 0.5) * 1.6, 0, 1) * 0.2
        g = np.clip(streak + dirt, 0, 0.7)
        albedo = albedo * (1 - g) + np.array([0.45, 0.38, 0.24], np.float32) * albedo.mean() * 1.1 * g
        rough = np.clip(rough + g[..., 0] * 0.35, 0, 1)
    return np.clip(albedo, 0, 1), rough


AGE = {"FloorLino", "FloorSmallTile", "FloorConcrete", "FloorWood", "WallTileSmall"}


def curl(url: str, dest: Path) -> Path:
    dest.parent.mkdir(parents=True, exist_ok=True)
    if not dest.exists() or dest.stat().st_size == 0:
        subprocess.run(["curl", "-sSfL", "--retry", "4", "-o", str(dest), url], check=True)
    return dest


def fetch_ph(asset: str, res: str = "2k") -> tuple[dict, dict]:
    info = json.loads(subprocess.run(["curl", "-sSf", f"https://api.polyhaven.com/info/{asset}"], capture_output=True, check=True).stdout)
    files = json.loads(subprocess.run(["curl", "-sSf", f"https://api.polyhaven.com/files/{asset}"], capture_output=True, check=True).stdout)
    maps = {}
    for key, name in (("Diffuse", "diff"), ("nor_gl", "nor"), ("Rough", "rough"), ("AO", "ao")):
        entry = files[key][res]["jpg"]
        maps[name] = (curl(entry["url"], CACHE / asset / Path(entry["url"]).name), entry["url"])
    w, h = info["dimensions"]
    return maps, {"size_m": (w / 1000.0, h / 1000.0), "authors": info.get("authors", {}), "page": f"https://polyhaven.com/a/{asset}"}


def fetch_acg(asset: str, res: str = "2k") -> tuple[dict, dict]:
    url = f"https://ambientcg.com/get?file={asset}_{res.upper()}-JPG.zip"
    z = curl(url, CACHE / f"{asset}_{res.upper()}-JPG.zip")
    folder = CACHE / (asset if res == "2k" else f"{asset}_{res}")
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
    rel = path.relative_to(ROOT / "unity") if path.is_relative_to(ROOT / "unity") else path.relative_to(ROOT)
    lines.append({"asset": stem, "path": str(rel), "date": datetime.date.today().isoformat(),
                  "tool": "tools/hl/scans.py (resize, AO multiply, roughness->smoothness" + (", recolour/ageing" if "recolour" in note or "aged" in note else "") + ")",
                  "plan": "n/a", "licence": PH_LICENCE if src == "ph" else ACG_LICENCE, "prompt": "none (no AI generation; photoscan)",
                  "human_edits": note, "source_asset": meta["page"], "source_authors": meta["authors"], "sources": urls,
                  "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    PROV.write_text("".join(json.dumps(l) + "\n" for l in lines))


def build(set_name: str, out: Path, res: str, px: int, suffix: str = ""):
    src, asset, _, _, tint_hls = SETS[set_name]
    maps, meta = fetch_ph(asset, res) if src == "ph" else fetch_acg(asset, res)
    urls = sorted({u for _, u in maps.values()})
    albedo = load(maps["diff"][0], px)
    if tint_hls:
        small = load(maps["diff"][0], 256)
        # recolour at low res, then transfer the colour shift onto the full-res albedo (keeps all the detail)
        shift = np.asarray(Image.fromarray((np.clip(recolour(small, tint_hls) / np.maximum(small, 1e-3), 0, 4) * 63).astype(np.uint8)).resize((px, px), Image.BILINEAR), dtype=np.float32) / 63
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
    rough = load(maps["rough"][0], px, "L")
    if set_name in AGE:
        albedo, rough = age(set_name, albedo, rough, seed=sum(map(ord, set_name)))
    if "ao" in maps:
        ao = load(maps["ao"][0], px, "L")[..., None]
        albedo = albedo * (0.35 + 0.65 * ao)
    out.mkdir(parents=True, exist_ok=True)
    save(albedo, out / f"T_{set_name}_A{suffix}.png")
    save(load(maps["nor"][0], px), out / f"T_{set_name}_N{suffix}.png")
    ms = np.zeros((px, px, 4), np.float32)
    ms[..., 3] = 1.0 - rough
    save(ms, out / f"T_{set_name}_MS{suffix}.png", "RGBA")
    note = (f"from {asset}: resized to {px}, AO multiplied into albedo" + (", paint recoloured to institutional green" if tint_hls else "")
            + (", stains painted" if set_name in STAINED else "")
            + (", aged by script (recolour to palette, tileable grime/dust/damp; roughness follows)" if set_name in AGE else ""))
    for m in ("A", "N", "MS"):
        p = out / f"T_{set_name}_{m}{suffix}.png"
        provenance(p.stem, p, src, asset, meta, urls, note)
    print(f"[scans] {set_name + suffix:18s} <- {src}:{asset:30s} {px}px  real size {meta['size_m'][0]:.2f} x {meta['size_m'][1]:.2f} m")


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=str(OUT), help="output folder (default: the Unity textures folder)")
    ap.add_argument("--sets", nargs="*", help="only these sets (default: all)")
    ap.add_argument("--also-4k", action="store_true", help="also write T_<Set>_*_4k from 4K sources (staging folders only)")
    a = ap.parse_args(argv)
    out = (ROOT / a.out).resolve() if not Path(a.out).is_absolute() else Path(a.out)
    if a.also_4k and out == OUT.resolve():
        ap.error("--also-4k writes ULTRA-tier textures; only into a staging --out, never the Unity folder")
    names = a.sets or list(SETS)
    for n in names:
        if n not in SETS:
            ap.error(f"unknown set {n}; known: {', '.join(SETS)}")
        build(n, out, "2k", SETS[n][2])
        if a.also_4k:
            build(n, out, "4k", 4096, "_4k")


if __name__ == "__main__":
    main()
