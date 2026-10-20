"""Voice casting for Tomorrow's Files: designs original ElevenLabs voices from each resident's casting note and
renders a few previews of one of their own lines, so the owner can pick. Nothing here ships: the previews go to
reports/voices/casting/ and the chosen voice ids to data/people/voices.yaml (by hand, after the owner picks).

    tools/.venv/bin/python -m hl.voice_cast                 # 3 previews per resident
    tools/.venv/bin/python -m hl.voice_cast --only irene    # one resident

The API key is read from config/elevenlabs.secret.json (git-ignored) and never printed or written anywhere else.
"""
from __future__ import annotations

import argparse
import base64
import json
import ssl
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SECRET = ROOT / "config" / "elevenlabs.secret.json"
OUT = ROOT / "reports" / "voices" / "casting"
API = "https://api.elevenlabs.io/v1/text-to-voice/create-previews"

# who -> (voice description for the designer, a line of their own from the case). Accents are London, 1970s,
# working and lower-middle class, unless the note says otherwise. No real person is imitated.
CAST: dict[str, tuple[str, str]] = {
    "irene": ("A 41-year-old London woman, a primary school teacher, 1970s. Dry, quick, tired, kind underneath; "
              "a clear mid-range voice with a light South London accent. Natural, not theatrical.",
              "I've had thirty eight-year-olds all day. You're not from this building. Who are you looking for? Martin's on a late shift, if it's him you want."),
    "martin": ("A 44-year-old East London dock worker, 1970s. Loud, blunt, rough working-class Cockney voice, "
               "frightened underneath, talks fast and over people.",
               "Who are you? What are you doing outside my door? Irene hasn't got friends I don't know about. Don't tell me what to do on my own landing."),
    "harker": ("A 53-year-old English man, an amateur photographer. Soft, warm, unhurried, very polite, quietly "
               "unsettling; a gentle London voice that is always offering to help.",
               "You're looking for something. I can always tell. Let me help. I know every flat in this building, and everyone in them. Most of them, anyway."),
    "ade": ("A 58-year-old Nigerian-born building porter who has lived in London for twenty years, 1970s. Formal, "
            "warm, proud, deep and measured; a Nigerian English accent softened by London.",
            "Thank you. This is not a hotel, but it is not a doss-house either. Sign the book, please. Everybody who comes into this building signs the book."),
    "rook": ("An 81-year-old London widow. Sharp, precise, dry, never raises her voice; an old woman's thin but "
             "steady voice, every sentence a verdict.",
             "Him from 3D just went down. Gloves on. Who wears gloves in his own building? I write it all down, you know. Somebody has to."),
    "hurst": ("A 74-year-old retired English music teacher, a widower. Soft, careful, apologetic, slightly frail; "
              "an educated older London voice that hesitates and fills silences.",
              "Well. You hear things in these walls. A hatch, some nights. Somebody going up and down. I'm sure it's nothing. Well. I'm sure it's nothing."),
    "sister": ("A 19-year-old English girl who vanished seven years ago, heard on an old telephone line. Warm, quiet, "
               "very close to the microphone, never hurried; intimate and slightly breathy, gently uncanny. Light London accent.",
               "Don't say anything. Just listen. There's a new drawer in the cabinet. It wasn't there this morning. "
               "Harrow Court. Flat 2B. Her name is Irene. She dies tomorrow night."),
    "gemma": ("A 26-year-old London woman, a young mother, 1970s. Fast, funny, worn out; a lively Cockney accent.",
              "What? If it's about the noise, he started it. Then what? Be quick, he's listening. Him from 3D. Smiles at you like he's counting your teeth."),
}


def key() -> str:
    k = json.loads(SECRET.read_text())["api_key"].strip()
    if not k or "PASTE" in k:
        raise SystemExit(f"no ElevenLabs key in {SECRET}")
    return k


def previews(who: str, desc: str, text: str, k: str) -> list[dict]:
    body = json.dumps({"voice_description": desc, "text": text}).encode()
    req = urllib.request.Request(API, data=body, method="POST",
                                 headers={"xi-api-key": k, "Content-Type": "application/json"})
    ctx = ssl.create_default_context(cafile="/etc/ssl/cert.pem")      # the venv's Python has no CA bundle
    with urllib.request.urlopen(req, timeout=120, context=ctx) as r:
        return json.load(r).get("previews", [])


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default=None)
    a = ap.parse_args()
    k = key()
    OUT.mkdir(parents=True, exist_ok=True)
    index = json.loads((OUT / "index.json").read_text()) if (OUT / "index.json").exists() else {}
    for who, (desc, text) in CAST.items():
        if a.only and who != a.only:
            continue
        got = previews(who, desc, text, k)
        index[who] = []
        for i, p in enumerate(got, 1):
            f = OUT / f"{who}_{i}.mp3"
            f.write_bytes(base64.b64decode(p["audio_base_64"]))
            index[who].append({"file": f.name, "generated_voice_id": p.get("generated_voice_id"), "description": desc})
        print(f"{who}: {len(got)} previews")
    (OUT / "index.json").write_text(json.dumps(index, indent=2))


if __name__ == "__main__":
    main()
