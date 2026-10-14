"""Night views for the sanatorium windows, and a dirty-glass overlay (owner 2026-10-14: the light-blue window panels look fake).

Backdrops are cut from CC0 Poly Haven night HDRIs (8K, unclipped) with a pinhole projection, the distant town lights
painted out (a tidal marsh has no neighbours), then tone-mapped like a night photo through old glass: dark,
desaturated blue-grey, a soft glow round the moon, dithered so the dark gradients do not band.
    T_NightMarsh_A.png       ground floor, low cloud lit from below the horizon, open marsh (kloppenheim_07)
    T_NightMarsh_Upper_A.png first floor, another bearing of the same sky, looking down on more marsh (kloppenheim_07)
    T_NightMarshFog_A.png    ground floor, sea fog rolling in (kloppenheim_04)
The glass overlay is procedural, own work (no source image):
    T_WindowGrime_A.png         RGBA, straight alpha: grime film, edge build-up, run streaks, dried condensation
    T_WindowGrime_Cracked_A.png the same with a crack from the lower-left corner

    tools/.venv/bin/python -m tools.hl.night_window --out blender/textures_staging
The HDRIs are read with Blender's bundled OpenImageIO once and cached as float16 .npy in vendor_downloads/scans/hdri/.
"""
from __future__ import annotations

import argparse
import datetime
import hashlib
import json
import math
import subprocess
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
CACHE = ROOT / "vendor_downloads/scans/hdri"
PROV = ROOT / "provenance/assets.jsonl"
BLENDER = "/Applications/Blender.app/Contents/MacOS/Blender"
PH_LICENCE = "CC0 1.0, Poly Haven (https://polyhaven.com/license; provenance/terms/PolyHaven_CC0.txt)"

# name -> (hdri, yaw deg (0 = left edge of the equirect, increasing to the right), pitch deg, horizontal fov deg, seed)
VIEWS = {
    "NightMarsh": ("kloppenheim_07", 245.0, 6.0, 72.0, 1),
    "NightMarsh_Upper": ("kloppenheim_07", 300.0, -9.0, 72.0, 2),
    "NightMarshFog": ("kloppenheim_04", 40.0, 3.0, 72.0, 3),
}
W, H = 2048, 1024


def hdri(asset: str) -> tuple[np.ndarray, list[str]]:
    hdr = CACHE / f"{asset}_8k.hdr"
    npy = CACHE / f"{asset}_8k.npy"
    url = f"https://dl.polyhaven.org/file/ph-assets/HDRIs/hdr/8k/{asset}_8k.hdr"
    if not hdr.exists():
        CACHE.mkdir(parents=True, exist_ok=True)
        subprocess.run(["curl", "-sSfL", "--retry", "4", "-o", str(hdr), url], check=True)
    if not npy.exists():
        code = (f"import OpenImageIO as oiio, numpy as np; p = oiio.ImageBuf({str(hdr)!r}).get_pixels(oiio.FLOAT); "
                f"np.save({str(npy)!r}, np.minimum(p[..., :3], 60000).astype(np.float16))")
        subprocess.run([BLENDER, "-b", "--python-expr", code], check=True, capture_output=True)
    return np.load(npy).astype(np.float32), [url]


def paint_out_lights(eq: np.ndarray) -> np.ndarray:
    """Distant street/farm lights sit in a thin band at the horizon: replace anything far brighter than its row
    neighbourhood (and its halo) with the neighbourhood's median."""
    h = eq.shape[0]
    y0, y1 = h // 2 - 90, h // 2 + 40
    band = eq[y0:y1]
    lum = band.mean(-1)
    bg = ndimage.median_filter(lum, size=(9, 151), mode="wrap")
    mask = lum > bg * 2.2 + 0.02
    mask = ndimage.binary_dilation(mask, iterations=6)
    soft = ndimage.gaussian_filter(mask.astype(np.float32), 3)[..., None]
    smooth = np.stack([ndimage.median_filter(band[..., c], size=(9, 151), mode="wrap") for c in range(3)], -1)
    out = eq.copy()
    out[y0:y1] = band * (1 - soft) + np.minimum(band, smooth) * soft
    return out


def project(eq: np.ndarray, yaw: float, pitch: float, hfov: float) -> np.ndarray:
    eh, ew, _ = eq.shape
    tx = math.tan(math.radians(hfov) / 2)
    ty = tx * H / W
    u, v = np.meshgrid((np.arange(W) + 0.5) / W * 2 - 1, 1 - (np.arange(H) + 0.5) / H * 2)
    x, y, z = u * tx, v * ty, np.ones_like(u)
    p = math.radians(pitch)
    y, z = y * math.cos(p) + z * math.sin(p), -y * math.sin(p) + z * math.cos(p)
    az = (np.degrees(np.arctan2(x, z)) + yaw) % 360
    el = np.degrees(np.arctan2(y, np.hypot(x, z)))
    cx = az / 360 * ew - 0.5
    cy = (90 - el) / 180 * eh - 0.5
    return np.stack([ndimage.map_coordinates(eq[..., c], [cy, cx], order=1, mode="grid-wrap") for c in range(3)], -1)


def tonemap(img: np.ndarray, seed: int) -> np.ndarray:
    lum = img @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    sky = np.median(lum[: H // 3])
    x = img * (0.055 / max(sky, 1e-4))                         # sky lands at a dim grey, ground far below it
    # moon / cloud glow scattered by the glass: bloom of the highlights only
    hi = np.clip(x - 0.06, 0, None)
    x = x + 0.9 * ndimage.gaussian_filter(hi, (40, 40, 0)) + 0.5 * ndimage.gaussian_filter(hi, (8, 8, 0))
    # scotopic vision: mostly colourless, cold
    l = (x @ np.array([0.2126, 0.7152, 0.0722], np.float32))[..., None]
    x = l * 0.8 + x * 0.2
    x = x * np.array([0.80, 0.90, 1.05], np.float32)
    x = x / (1 + x / 0.6)                                      # soft shoulder (no hard white moon disc)
    x = x + 0.004                                              # glass/air haze lifts the blacks a touch
    x = ndimage.gaussian_filter(x, (1.1, 1.1, 0))              # old float glass is never perfectly sharp
    srgb = np.where(x <= 0.0031308, 12.92 * x, 1.055 * np.power(np.clip(x, 0, None), 1 / 2.4) - 0.055)
    rng = np.random.default_rng(seed)
    srgb = srgb + rng.normal(0, 1.2 / 255, srgb.shape[:2])[..., None]   # luminance dither + faint film grain
    return np.clip(srgb, 0, 1)


def grime(seed: int, px: int = 2048, cracked: bool = False) -> np.ndarray:
    rng = np.random.default_rng(seed)

    def noise(scale, aniso=(1.0, 1.0), s=0):
        r = np.random.default_rng(seed * 101 + s)
        fy, fx = np.meshgrid(np.fft.fftfreq(px) * px, np.fft.fftfreq(px) * px, indexing="ij")
        f = np.sqrt((fx * aniso[0]) ** 2 + (fy * aniso[1]) ** 2) + 1e-6
        n = np.real(np.fft.ifft2(np.fft.fft2(r.standard_normal((px, px))) * np.exp(-(f * scale) ** 2) / f ** 0.6))
        return (n - n.mean()) / (n.std() + 1e-9)

    yy, xx = np.mgrid[0:px, 0:px] / (px - 1)
    edge = np.minimum.reduce([xx, 1 - xx, yy * 1.4, (1 - yy) * 0.7])   # dirt builds up most at the sill (bottom)
    edge = edge + noise(0.08, s=1) * 0.018
    a_edge = np.clip(1 - edge / 0.07, 0, 1) ** 1.8 * 0.6
    film = np.clip(0.12 + noise(0.25, s=2) * 0.06 + noise(0.04, s=3) * 0.025, 0.03, 0.24)
    runs = np.clip(noise(0.004, aniso=(1.0, 30.0), s=4) - 1.3, 0, None) * 0.18
    runs = runs * np.clip(yy * 1.3, 0, 1)                         # streaks gather lower down the pane
    tide = np.exp(-((yy - (0.88 + noise(0.2, s=5) * 0.012)) / 0.008) ** 2) * 0.16   # dried condensation line
    alpha = np.clip(film + a_edge + runs + tide, 0, 0.92)
    dirt = np.array([0.17, 0.165, 0.15], np.float32)   # dark: dirt on glass blocks the night more than it glows
    rgb = np.broadcast_to(dirt, (px, px, 3)).copy() * (1 + noise(0.05, s=6)[..., None] * 0.08)

    # dried water spots: tiny rings, more of them low on the pane
    spots = Image.new("L", (px, px), 0)
    d = ImageDraw.Draw(spots)
    for _ in range(3000):
        x, y = rng.random() * px, (1 - rng.random() ** 1.8) * px
        r = rng.lognormal(0.6, 0.5)
        d.ellipse((x - r, y - r, x + r, y + r), outline=int(110 + rng.random() * 90), width=1)
    sp = ndimage.gaussian_filter(np.asarray(spots, np.float32) / 255, 0.6)
    alpha = np.clip(alpha + sp * 0.3, 0, 0.95)
    rgb = rgb * (1 - sp[..., None] * 0.5) + np.array([0.45, 0.45, 0.44], np.float32) * sp[..., None] * 0.5

    if cracked:
        big = px * 2
        cr = Image.new("L", (big, big), 0)
        d = ImageDraw.Draw(cr)

        def branch(x, y, ang, length, width, depth):
            pts = [(x, y)]
            for _ in range(int(length / 40)):
                ang += rng.normal(0, 0.05)                   # glass cracks run nearly straight, with small kinks
                x, y = x + math.cos(ang) * 40, y + math.sin(ang) * 40
                pts.append((x, y))
                if depth < 2 and rng.random() < 0.05:
                    branch(x, y, ang + rng.choice([-1, 1]) * rng.uniform(0.4, 1.0), length * rng.uniform(0.25, 0.5), max(1, width - 1), depth + 1)
            d.line(pts, fill=255, width=max(1, width - 1))

        ox, oy = big * 0.03, big * 0.97                            # impact near the lower-left corner
        for k in range(6):
            branch(ox, oy, -math.pi / 2 * (k + rng.random()) / 6, big * rng.uniform(0.25, 0.6), 3, 0)
        for r in (big * 0.035, big * 0.07):                       # concentric arcs round the impact
            d.arc((ox - r, oy - r, ox + r, oy + r), 270, 360, fill=200, width=2)
        c = np.asarray(cr.resize((px, px), Image.LANCZOS), np.float32) / 255
        glint = ndimage.gaussian_filter(c, 1.5)
        alpha = np.clip(alpha + c * 0.55 + glint * 0.08, 0, 0.97)
        rgb = rgb * (1 - c[..., None]) + np.array([0.6, 0.62, 0.64], np.float32) * c[..., None]
    return np.dstack([np.clip(rgb, 0, 1), alpha]).astype(np.float32)


def save(arr: np.ndarray, path: Path, mode: str):
    path.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8), mode).save(path, optimize=True)


def provenance(path: Path, licence: str, edits: str, source: str | None, sources: list[str], authors: dict | None, tool: str):
    lines = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()]
    lines = [l for l in lines if l.get("asset") != path.stem]
    rel = path.relative_to(ROOT / "unity") if path.is_relative_to(ROOT / "unity") else path.relative_to(ROOT)
    e = {"asset": path.stem, "path": str(rel), "date": datetime.date.today().isoformat(), "tool": tool, "plan": "n/a",
         "licence": licence, "prompt": "none (no AI generation)", "human_edits": edits}
    if source:
        e.update({"source_asset": source, "source_authors": authors or {}, "sources": sources})
    e["sha256"] = hashlib.sha256(path.read_bytes()).hexdigest()
    lines.append(e)
    PROV.write_text("".join(json.dumps(l) + "\n" for l in lines))


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default="blender/textures_staging")
    a = ap.parse_args(argv)
    out = Path(a.out) if Path(a.out).is_absolute() else ROOT / a.out
    tool = "tools/hl/night_window.py (pinhole projection of an equirect HDRI, horizon lights painted out, night tone-map, bloom, dither)"
    loaded = {}
    for name, (asset, yaw, pitch, fov, seed) in VIEWS.items():
        if asset not in loaded:
            eq, urls = hdri(asset)
            loaded[asset] = (paint_out_lights(eq), urls)
        eq, urls = loaded[asset]
        img = tonemap(project(eq, yaw, pitch, fov), seed)
        p = out / f"T_{name}_A.png"
        save(img, p, "RGB")
        info = json.loads(subprocess.run(["curl", "-sSf", f"https://api.polyhaven.com/info/{asset}"], capture_output=True, check=True).stdout)
        provenance(p, PH_LICENCE, f"from HDRI {asset} (8K): view yaw {yaw} deg, pitch {pitch} deg, {fov} deg fov, {W}x{H}; "
                   "distant artificial lights painted out; night tone-map (desaturated blue-grey), highlight bloom, 1 px glass blur, dither",
                   f"https://polyhaven.com/a/{asset}", urls, info.get("authors", {}), tool)
        print(f"[night] {p.name:28s} <- ph:{asset} yaw {yaw} pitch {pitch} fov {fov}")
    for name, cracked in (("WindowGrime", False), ("WindowGrime_Cracked", True)):
        p = out / f"T_{name}_A.png"
        save(grime(7, cracked=cracked), p, "RGBA")
        provenance(p, "own work", "procedural by script (FFT noise film, edge/sill build-up, run streaks, condensation tide line, "
                   "dried water-spot rings" + (", branching crack" if cracked else "") + "); no source image", None, [], None,
                   "tools/hl/night_window.py (procedural, scripted by Claude)")
        print(f"[night] {p.name:28s} <- procedural (own work)")


if __name__ == "__main__":
    main()
