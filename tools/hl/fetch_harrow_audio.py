"""Downloads the few Sonniss #GameAudioGDC 2023 recordings Harrow Court's sound is built from (research/31 §10, P7) into
audio_incoming/sonniss_gdc2023/<pack>/ (git-ignored raw library, beside the ones tools/hl/fetch_sonniss.py fetched).
Licence: provenance/terms/Sonniss_GDC2023_License.pdf (royalty-free, commercial, no attribution, editing allowed).
Only the FLAC of each file is fetched, and only the files named below (the packs are much bigger). tools/hl/sfx_harrow.py
cuts, filters and loops them into the game's clips, with a provenance line each.

    tools/.venv/bin/python -m tools.hl.fetch_harrow_audio
"""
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

# (pack, start of the file name): what each is for in Harrow Court
FILES = [
    ("344 Audio - UK Residential Room Tones", "AMBRoom_Bedroom, Groundfloor"),          # the flats' room tone
    ("344 Audio - UK Residential Room Tones", "AMBRoom_Groundfloor, Downstairs"),       # the lobby / ground floor tone
    ("West Wolf - Quiet Hotels At Night Vol.2", "AMBRoom_Hotel Corridor - Room Tone - HC16"),    # the corridors
    ("West Wolf - Quiet Hotels At Night Vol.2", "AMBRoom_Hotel Staircase - Room Tone - HS03"),   # the stair core
    ("West Wolf - Quiet Hotels At Night Vol.2", "AMBRoom_Hotel Staircase - Room Tone - HS07"),   # the stair core with a lift
    ("Ivo Vicic - Industrial gas boiler room", "23 Industrial Gas"),                    # the boiler room
    ("Ivo Vicic - Industrial gas boiler room", "29 Industrial Gas"),                    # pipes
    ("Ivo Vicic - Industrial gas boiler room", "20 Industrial Gas"),                    # the boiler stopping (Tomorrow)
    ("Ivo Vicic - Northern Mediterranean soundscapes - Adriatic sea", "157 Urban_island"),   # the harbour wall
    ("West Wolf - Distant Cities And Morning Parks", "AMBUrbn_Distant Town - Ambience - DT03"),  # the city and a distant ship
    ("West Wolf - Distant Cities And Morning Parks", "AMBInd_Industrial Town - Ambience - IT02"),  # the port at night
    ("CB Sound Design - Defect – Hum, Noise And Glitches", "DEFECT_Noise_Hum_Buzz_21"),  # the basement tubes
    ("CB Sound Design - Defect – Hum, Noise And Glitches", "DEFECT_Noise_Hum_Buzz_4"),
    ("Joshua Reinhardt - The Ultimate Phone Bundle", "Wall_Phone_Rotary_Dial_5"),       # a rotary dial
    ("Justsoundeffects - Clocks and Mechanics", "CLOCKMech_Antique Pocket Watch Winding"),   # winding
    ("Justsoundeffects - Clocks and Mechanics", "CLOCKMisc_Wall Clock Handling Gearwheel"),  # a movement running down
    ("InspectorJ - Essentials 06 Rain", "RAINConc_InsJ_Ambience_Rain_Moderate_03"),     # rain on the street
    ("West Wolf - Quiet School Ambiences", "MECHSwtch_School  Classroom - Lights"),      # the stair timer switch
    ("West Wolf - Quiet School Ambiences", "DOORWood_School Classroom-Door"),           # a flat door through the wall
    ("SmartSoundFX - Everyday Life 01", "TOILET Flush 01"),                             # plumbing upstairs
    ("SmartSoundFX - Everyday Life 01", "BOTTLE Glass Open Scratch 01"),                # the milk bottles
    ("SmartSoundFX - Everyday Life 01", "LADDER Metal Small Rattle"),                   # the lift gate rattling
    ("Badlands Sound - Retro Vacuum", "Retro Vacuum Cleaner Activity Carpet Distant"),  # a neighbour hoovering
    # Today's afternoon (docs/tomorrow/audio.md): a dry residential street by day, children out of school far off
    ("344 Audio - UK Residential & Industrial", "AMBSubn_Residential Area, Street, Light Distant Traffic"),   # the day street
    ("344 Audio - UK Big City Exteriors", "AMBSchl_EXT Children Playing, Teachers, School"),               # a playground far off
]


def main() -> int:
    meta = json.loads(subprocess.run(["curl", "-sfL", f"https://archive.org/metadata/{ITEM}"], capture_output=True,
                                     check=True).stdout)
    flacs = [f for f in meta["files"] if f["name"].startswith(BUNDLE + "/") and f["name"].lower().endswith(".flac")]
    todo, missing = [], []
    for pack, start in FILES:
        hit = [f for f in flacs if f["name"].split("/")[1] == pack and f["name"].split("/")[-1].startswith(start)]
        (todo.append(hit[0]) if hit else missing.append(f"{pack} / {start}"))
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

    with ThreadPoolExecutor(6) as ex:
        done = sum(ex.map(get, todo))
    print(f"downloaded {done} new files -> {DEST}")
    for m in missing:
        print("NOT IN THE BUNDLE:", m)
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())
