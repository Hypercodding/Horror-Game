"""The recorded voices: every spoken line tools/voice_lines lists has its clip in unity/Assets/Resources/Voices
(<line id>.mp3), except the player's own lines, which stay text; and no clip is left over with no line to say it.
Unity's VoiceTests checks the same from the bundled case data."""
from pathlib import Path

from tools.hl.voice_lines import lines

ROOT = Path(__file__).resolve().parents[2]
VOICES = ROOT / "unity" / "Assets" / "Resources" / "Voices"


def _clips() -> set[str]:
    return {p.name[: -len(".mp3")] for p in VOICES.glob("*.mp3")}


def test_every_spoken_line_has_a_clip_except_the_players_own():
    rows = lines()
    clips = _clips()
    player = [r["id"] for r in rows if r["person"] == "player"]
    missing = sorted(r["id"] for r in rows if r["person"] != "player" and r["id"] not in clips)
    assert missing == [], missing
    assert len(player) == 2, player
    assert not set(player) & clips, "the player's own lines are never voiced"


def test_no_clip_without_a_line():
    ids = {r["id"] for r in lines()}
    assert sorted(_clips() - ids) == []


def test_the_clips_are_small():
    for p in VOICES.glob("*.mp3"):
        assert p.stat().st_size < 400_000, p.name
    assert sum(p.stat().st_size for p in VOICES.glob("*.mp3")) < 16_000_000
