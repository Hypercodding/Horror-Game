"""Realistic single footsteps for Harrow Court from ElevenLabs sound effects (owner's grant plan, approved 2026-10-21),
one clean step cut from each take, loudness set per surface so carpet is softest (owner QA 2026-10-21: "walking sound
is not normal and very loud; on carpet it should be even more faded; on wood it's not like a walking sound at all").

    tools/.venv/bin/python -m hl.sfx_steps                 # every surface, 6 steps each
    tools/.venv/bin/python -m hl.sfx_steps --only carpet

Writes unity/Assets/Resources/HarrowAudio/step_<surface>_<n>.wav (mono 44.1 kHz) and one provenance line per clip.
"""
from __future__ import annotations

import argparse
import json
import ssl
import subprocess
import tempfile
import urllib.request
from pathlib import Path

import numpy as np
import soundfile as sf

ROOT = Path(__file__).resolve().parents[2]
SECRET = ROOT / "config" / "elevenlabs.secret.json"
OUT = ROOT / "unity" / "Assets" / "Resources" / "HarrowAudio"
API = "https://api.elevenlabs.io/v1/sound-generation"
SR = 44100
N = 6

# surface -> (prompt, peak dBFS of the step, step length s). An adult in ordinary leather-soled shoes, walking pace,
# heard from their own ears: close, dry (the rooms add their own space), one footfall per take.
SURFACES = {
    "carpet":   ("A single soft footstep on thick old carpet indoors, leather shoe, muffled, gentle thud, close, dry, "
                 "no reverb, one step only, no music", -27.0, 0.32),
    "parquet":  ("A single footstep on an old wooden parquet floor in a flat, leather shoe heel then sole, "
                 "natural wooden knock, faint board creak, close, dry, one step only, no music", -20.0, 0.38),
    "lino":     ("A single footstep on linoleum over concrete in a kitchen, leather shoe, soft flat slap, close, dry, "
                 "one step only, no music", -21.0, 0.32),
    "terrazzo": ("A single footstep on a hard stone terrazzo stair in a stairwell, leather shoe heel, clean tap, close, "
                 "dry, one step only, no music", -19.0, 0.36),
    "concrete": ("A single footstep on a gritty concrete basement floor, leather shoe, slight grit scuff, close, dry, "
                 "one step only, no music", -19.0, 0.36),
}


def generate(text: str, key: str) -> bytes:
    body = json.dumps({"text": text, "duration_seconds": 1.0, "prompt_influence": 0.6}).encode()
    req = urllib.request.Request(API, data=body, method="POST",
                                 headers={"xi-api-key": key, "Content-Type": "application/json"})
    ctx = ssl.create_default_context(cafile="/etc/ssl/cert.pem")
    with urllib.request.urlopen(req, timeout=120, context=ctx) as r:
        return r.read()


def decode(mp3: bytes) -> np.ndarray:
    with tempfile.TemporaryDirectory() as d:
        src, dst = Path(d) / "a.mp3", Path(d) / "a.wav"
        src.write_bytes(mp3)
        subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", str(src), "-ac", "1", "-ar", str(SR), str(dst)],
                       check=True)
        x, _ = sf.read(dst, dtype="float32")
    return x


def one_step(x: np.ndarray, length_s: float, peak_db: float) -> np.ndarray:
    """The loudest footfall: from 8 ms before its onset, `length_s` long, faded out, at `peak_db`."""
    env = np.convolve(np.abs(x), np.ones(64) / 64, mode="same")
    hit = int(np.argmax(env))
    thr = env[hit] * 0.15
    onset = hit
    while onset > 0 and env[onset] > thr and hit - onset < int(0.08 * SR):
        onset -= 1
    a = max(0, onset - int(0.008 * SR))
    y = x[a:a + int(length_s * SR)].copy()
    if len(y) < int(length_s * SR):
        y = np.pad(y, (0, int(length_s * SR) - len(y)))
    fade_in = int(0.003 * SR)
    y[:fade_in] *= np.linspace(0, 1, fade_in)
    tail = int(len(y) * 0.45)
    y[-tail:] *= np.linspace(1, 0, tail) ** 2
    y -= y.mean()
    return y * (10 ** (peak_db / 20) / max(1e-6, np.abs(y).max()))


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default=None)
    a = ap.parse_args()
    key = json.loads(SECRET.read_text())["api_key"].strip()
    for surface, (prompt, peak, length) in SURFACES.items():
        if a.only and surface != a.only:
            continue
        for i in range(N):
            y = one_step(decode(generate(prompt, key)), length, peak)
            f = OUT / f"step_{surface}_{i}.wav"
            sf.write(f, y, SR, subtype="PCM_16")
            subprocess.run([str(ROOT / "tools" / "provenance"), "add", "--asset", f.stem,
                            "--path", str(f.relative_to(ROOT / "unity")),
                            "--tool", "ElevenLabs sound effects (sound-generation API) + tools/hl/sfx_steps.py (one step cut, "
                                      "fades, peak level per surface)",
                            "--plan", "ElevenLabs grant tier (owner's account; owner approved 2026-10-21)",
                            "--licence", "ElevenLabs paid-tier output, commercial use per the owner's plan",
                            "--prompt", prompt, "--human-edits", "cut to one footfall, faded, levelled (script)",
                            "--replace"], check=True, capture_output=True)
        print(f"{surface}: {N} steps at {peak} dBFS")


if __name__ == "__main__":
    main()
