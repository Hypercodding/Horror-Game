"""CLAUDE.md rule 6 / research/27 Day 45: every shipped art asset has a provenance line, and nothing in the log
came from a banned source (free-tier AI output, Hunyuan3D)."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "unity/Assets/Art"
LOG = ROOT / "provenance/assets.jsonl"
SHIPPED = {".fbx", ".png", ".tga", ".jpg", ".psd", ".wav", ".ogg", ".ttf"}


def entries():
    return [json.loads(l) for l in LOG.read_text().splitlines() if l.strip()] if LOG.exists() else []


def test_every_art_asset_has_a_provenance_line():
    listed = {e["asset"] for e in entries()}
    missing = [str(p.relative_to(ROOT)) for p in ART.rglob("*") if p.suffix.lower() in SHIPPED and p.stem not in listed]
    assert not missing, f"no provenance line for: {missing}"


def test_no_banned_sources():
    for e in entries():
        text = json.dumps(e).lower()
        assert "hunyuan" not in text, e["asset"]
        assert e.get("plan", "").lower() not in {"free", "free tier", "free-tier"}, e["asset"]
        assert e.get("licence"), f"{e['asset']}: no licence"
