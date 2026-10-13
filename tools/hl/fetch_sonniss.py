"""Downloads selected packs of the Sonniss #GameAudioGDC 2023 bundle from its Internet Archive mirror into
audio_incoming/ (git-ignored raw library). Licence: provenance/terms/Sonniss_GDC2023_License.pdf (commercial, no
attribution, editing allowed for our production). Only the clips we pick are copied into the game by tools/hl/sfx_pick.py.
    tools/.venv/bin/python -m tools.hl.fetch_sonniss"""
from __future__ import annotations

import json
import subprocess
import sys
import urllib.parse
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DEST = ROOT / "audio_incoming/sonniss_gdc2023"
ITEM = "gdc-2023-game-audio-bundle"
BUNDLE = "Sonniss.com - GDC 2023 - Game Audio Bundle"
PACKS = [
    "344 Audio - Jump Scares", "344 Audio - Screaming", "344 Audio - Screaming Vol. 2", "344 Audio - Zombie Specimens Vol. 2",
    "344 Audio - Flesh, Bones & Gore", "Justsoundeffects - Doors", "Justsoundeffects - Horror Jumpscares",
    "Marek Klemczak - Horror Stingers From Hell", "Federico Soler Fernandez - Complex Cinematic Tension Sounds",
    "Federico Soler Fernandez - Complex CInematic Mystery Sounds", "RYK-Sounds - Footstep", "Sonic Bat - Videogame Foley Essentials Vol. I",
    "InspectorJ - Essentials 02 Clocks", "Justsoundeffects - Metal Movements", "InspectorJ - Essentials 04 Chains",
    "David Dumais Audio - Monster Sound FX Pack 2", "TheWorkRoom Audio Post - Human Presence In Quiet Rooms",
]
# big packs: only files whose names match these words
PARTIAL = {
    "344 Audio - Haunting Ambiences Vol. 2": None,
    "Systematic Sound - Tonal Elements Atrox – Horror & Tension Elements": None,
    "toneglowlibraries - Wind and Rain Interior": ["wind", "window"],
}
MAX_PARTIAL_MB = 260


def main():
    # curl uses the system's certificate store (Python's own store fails on this Mac); TLS stays verified
    meta = json.loads(subprocess.run(["curl", "-sfL", f"https://archive.org/metadata/{ITEM}"], capture_output=True, check=True).stdout)
    files = [f for f in meta["files"] if f["name"].startswith(BUNDLE + "/") and f["name"].lower().endswith((".wav", ".flac"))]
    todo = []
    for f in files:
        pack = f["name"].split("/")[1]
        if pack in PACKS:
            todo.append(f)
    for pack, words in PARTIAL.items():
        chosen, total = [], 0
        for f in sorted((f for f in files if f["name"].split("/")[1] == pack), key=lambda f: int(f.get("size", 0))):
            if words and not any(w in f["name"].lower() for w in words):
                continue
            size = int(f.get("size", 0))
            if total + size > MAX_PARTIAL_MB * 1e6:
                break
            chosen.append(f)
            total += size
        todo += chosen
    print(f"{len(todo)} files, {sum(int(f.get('size', 0)) for f in todo) / 1e6:.0f} MB")

    def get(f):
        out = DEST / f["name"][len(BUNDLE) + 1:]
        if out.exists() and out.stat().st_size == int(f.get("size", -1)):
            return 0
        out.parent.mkdir(parents=True, exist_ok=True)
        url = f"https://archive.org/download/{ITEM}/" + urllib.parse.quote(f["name"])
        for _ in range(3):
            if subprocess.run(["curl", "-sfL", "--retry", "3", "-C", "-", "-o", str(out), url]).returncode == 0:
                return 1
        print(f"FAILED {f['name']}")
        return 0

    with ThreadPoolExecutor(8) as ex:
        done = sum(ex.map(get, todo))
    print(f"downloaded {done} new files -> {DEST}")


if __name__ == "__main__":
    sys.exit(main())
