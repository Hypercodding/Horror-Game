"""Renders every spoken line of a case with the cast's ElevenLabs voices (tools/hl/voices_case1.json, chosen by the
owner from reports/voices/casting/) into unity/Assets/Resources/Voices/<line id>.mp3, and logs one provenance line per
clip. Resumable: a clip already on disk is skipped unless --force.

    tools/.venv/bin/python -m hl.voice_render            # every line with a cast voice
    tools/.venv/bin/python -m hl.voice_render --who irene --force

The line list and ids come from tools/voice_lines (one JSON object per line). Lines whose speaker has no voice yet
(the player) are listed at the end and left as text.
"""
from __future__ import annotations

import argparse
import json
import ssl
import subprocess
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SECRET = ROOT / "config" / "elevenlabs.secret.json"
VOICES = Path(__file__).with_name("voices_case1.json")
OUT = ROOT / "unity" / "Assets" / "Resources" / "Voices"
MODEL = "eleven_multilingual_v2"
SETTINGS = {"stability": 0.45, "similarity_boost": 0.8, "style": 0.15, "use_speaker_boost": True}

# person id / speaker -> cast key in voices_case1.json
WHO = {"person.irene_vale": "irene", "person.martin_vale": "martin", "person.dennis_harker": "harker",
       "person.ade_okafor": "ade", "person.dorothy_rook": "rook", "person.leonard_hurst": "hurst",
       "person.pryces": "gemma", "Your sister": "sister"}


def lines() -> list[dict]:
    out = subprocess.run([str(ROOT / "tools" / "voice_lines")], capture_output=True, text=True, check=True).stdout
    return [json.loads(l) for l in out.splitlines() if l.strip()]


def tts(voice_id: str, text: str, key: str) -> bytes:
    url = f"https://api.elevenlabs.io/v1/text-to-speech/{voice_id}?output_format=mp3_44100_128"
    body = json.dumps({"text": text, "model_id": MODEL, "voice_settings": SETTINGS}).encode()
    req = urllib.request.Request(url, data=body, method="POST",
                                 headers={"xi-api-key": key, "Content-Type": "application/json", "Accept": "audio/mpeg"})
    ctx = ssl.create_default_context(cafile="/etc/ssl/cert.pem")
    for attempt in range(4):
        try:
            with urllib.request.urlopen(req, timeout=120, context=ctx) as r:
                return r.read()
        except urllib.error.HTTPError as e:
            if e.code in (429, 500, 502, 503) and attempt < 3:
                time.sleep(4 * (attempt + 1))
                continue
            raise


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--who", default=None)
    ap.add_argument("--force", action="store_true")
    a = ap.parse_args()
    key = json.loads(SECRET.read_text())["api_key"].strip()
    cast = json.loads(VOICES.read_text())
    OUT.mkdir(parents=True, exist_ok=True)
    done = skipped = 0
    unvoiced: list[str] = []
    for l in lines():
        who = WHO.get(l["person"]) or WHO.get(l["speaker"])
        if who is None or who not in cast:
            unvoiced.append(f'{l["id"]} ({l["speaker"]})')
            continue
        if a.who and who != a.who:
            continue
        f = OUT / f'{l["id"]}.mp3'
        if f.exists() and not a.force:
            skipped += 1
            continue
        f.write_bytes(tts(cast[who]["voice_id"], l["text"], key))
        rel = f.relative_to(ROOT / "unity")
        subprocess.run([str(ROOT / "tools" / "provenance"), "add", "--asset", f.stem, "--path", str(rel),
                        "--tool", f"ElevenLabs {MODEL} (text to speech), voice '{cast[who]['name']}' designed by voice design",
                        "--plan", "ElevenLabs grant tier (owner's account)",
                        "--licence", "ElevenLabs paid-tier output, commercial use per the owner's plan",
                        "--prompt", l["text"][:300],
                        "--human-edits", "none (owner chose the voice from three designed previews)",
                        "--replace"], check=True, capture_output=True)
        done += 1
        print(f'{l["id"]}: {f.stat().st_size // 1024} KB')
    print(f"rendered {done}, kept {skipped}; no voice for {len(unvoiced)}: {', '.join(unvoiced)}")


if __name__ == "__main__":
    main()
