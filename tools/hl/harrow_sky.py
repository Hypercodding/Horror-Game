"""Harrow Court's skies (owner audit 2026-10-17: "no outside world / sky"): two CC0 Poly Haven pure-sky HDRIs, tone-mapped
to sRGB equirectangular PNGs (2048 x 1024) for a Skybox/Panoramic material or a sky-dome backdrop seen through the
windows.

    T_HarrowSkyDay.png    kloppenheim_03_puresky (broken cumulus, midday-afternoon, medium contrast): the March afternoon
    T_HarrowSkyNight.png  kloppenheim_07_puresky (overcast night lit from below by artificial light): the port city's
                          night, warmed toward low-pressure sodium near the horizon

    tools/.venv/bin/python -m tools.hl.harrow_sky          # downloads cached in vendor_downloads/polyhaven_hdri
Tone mapping: exposure (the sky's median set to a target brightness), then a filmic (ACES fitted) curve, then sRGB. Edits are own work (scripted).
"""
from __future__ import annotations

import argparse
import datetime
import hashlib
import json
import subprocess
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CACHE = ROOT / "vendor_downloads/polyhaven_hdri"
OUT = ROOT / "unity/Assets/Art/Environment/Harrow/Sky"
PROV = ROOT / "provenance/assets.jsonl"
LICENCE = "CC0 1.0, Poly Haven (https://polyhaven.com/license; provenance/terms/PolyHaven_CC0.txt)"

SKIES = {
    "T_HarrowSkyDay": ("kloppenheim_03_puresky", 0.32, None),
    "T_HarrowSkyNight": ("kloppenheim_07_puresky", 0.035, (1.0, 0.62, 0.32)),
}


def fetch(asset: str) -> Path:
    CACHE.mkdir(parents=True, exist_ok=True)
    f = CACHE / f"{asset}_2k.hdr"
    if not f.exists():
        files = json.loads(subprocess.run(["curl", "-sSfL", f"https://api.polyhaven.com/files/{asset}"], capture_output=True, check=True).stdout)
        url = files["hdri"]["2k"]["hdr"]["url"]
        subprocess.run(["curl", "-sSfL", url, "-o", str(f)], check=True)
    return f


def read_hdr(path: Path) -> np.ndarray:
    """Radiance RGBE (new run-length scanlines) -> float32 (h, w, 3)."""
    data = path.read_bytes()
    i = data.index(b"\n\n") + 2
    j = data.index(b"\n", i)
    dims = data[i:j].split()
    h, w = int(dims[1]), int(dims[3])
    pos = j + 1
    img = np.zeros((h, w, 4), np.uint8)
    for y in range(h):
        if data[pos] != 2 or data[pos + 1] != 2:
            raise ValueError("only run-length encoded HDR scanlines are supported")
        pos += 4
        for c in range(4):
            x = 0
            row = img[y, :, c]
            while x < w:
                n = data[pos]
                pos += 1
                if n > 128:
                    n -= 128
                    row[x:x + n] = data[pos]
                    pos += 1
                else:
                    row[x:x + n] = np.frombuffer(data, np.uint8, n, pos)
                    pos += n
                x += n
    e = img[..., 3].astype(np.int32)
    scale = np.where(e > 0, np.ldexp(1.0, e - 136), 0.0).astype(np.float32)
    return img[..., :3].astype(np.float32) * scale[..., None]


def aces(x: np.ndarray) -> np.ndarray:
    a, b, c, d, e = 2.51, 0.03, 2.43, 0.59, 0.14
    return np.clip((x * (a * x + b)) / (x * (c * x + d) + e), 0, 1)


def to_srgb(x: np.ndarray) -> np.ndarray:
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)


def build(name: str, out: Path) -> Path:
    asset, exposure, glow = SKIES[name]
    hdr = read_hdr(fetch(asset))
    h, w = hdr.shape[:2]
    # exposure: the upper hemisphere's median luminance lands on the target (day ~0.32, night ~0.035 before the curve)
    lum0 = hdr[: h // 2].mean(axis=2)
    lin = hdr * (exposure / max(float(np.median(lum0)), 1e-6))
    if glow is not None:
        # sodium light pooled under the cloud base toward the horizon (the port's streets)
        v = (np.arange(h, dtype=np.float32) + 0.5) / h                  # 0 top .. 1 bottom
        band = np.clip(1 - np.abs(v - 0.5) / 0.22, 0, 1) ** 2
        lum = lin.mean(axis=2, keepdims=True)
        lin = lin * (1 - band[:, None, None] * 0.5) + lum * np.array(glow, np.float32) * band[:, None, None] * 0.9
    rgb = to_srgb(aces(lin))
    img = Image.fromarray((rgb * 255 + 0.5).astype(np.uint8))
    if img.size != (2048, 1024):
        img = img.resize((2048, 1024), Image.LANCZOS)
    out.mkdir(parents=True, exist_ok=True)
    p = out / f"{name}.png"
    img.save(p)
    print(f"[harrow_sky] {name} <- ph:{asset} {w}x{h} -> 2048x1024 (median to {exposure})")
    return p


def provenance(p: Path, asset: str):
    rel = str(p.relative_to(ROOT / "unity"))
    rows = [json.loads(l) for l in PROV.read_text().splitlines() if l.strip()]
    rows = [r for r in rows if r.get("path") != rel]
    info = json.loads((CACHE / f"{asset}_info.json").read_text()) if (CACHE / f"{asset}_info.json").exists() else {}
    rows.append({"asset": p.stem, "path": rel, "date": datetime.date.today().isoformat(),
                 "tool": "tools/hl/harrow_sky.py (numpy tone mapping)", "plan": "n/a", "licence": LICENCE,
                 "prompt": "none (no AI generation)", "source": f"https://polyhaven.com/a/{asset}",
                 "authors": ", ".join(info.get("authors", {}).keys()) if info else "",
                 "human_edits": "2k HDRI tone-mapped (exposure, ACES fit, sRGB) to an LDR equirect; night: sodium glow toward the horizon",
                 "sha256": hashlib.sha256(p.read_bytes()).hexdigest()})
    PROV.write_text("".join(json.dumps(r) + "\n" for r in rows))


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=str(OUT))
    a = ap.parse_args(argv)
    out = Path(a.out)
    for name, (asset, _, _) in SKIES.items():
        p = build(name, out)
        if out.resolve() == OUT.resolve():
            provenance(p, asset)


if __name__ == "__main__":
    main()
