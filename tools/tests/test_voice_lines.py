"""tools/voice_lines: every spoken line of the cases has a stable voice id, and no id is used twice."""
from collections import Counter

from tools.hl.voice_lines import cast, lines


def test_every_spoken_line_has_a_unique_id():
    rows = lines()
    assert len(rows) > 100
    missing = [r for r in rows if not r["id"]]
    assert missing == [], missing[:5]
    dup = [i for i, n in Counter(r["id"] for r in rows).items() if n > 1]
    assert dup == []


def test_the_kinds_are_all_there():
    kinds = {r["kind"] for r in lines()}
    assert {"line", "reply", "notice", "hunt", "intervention", "hint_near", "hint_phone", "call", "voicemail"} <= kinds


def test_no_spoken_line_holds_a_stage_direction():
    for r in lines():
        if r["kind"] in ("line", "reply", "notice", "hunt", "hint_near", "hint_phone"):
            assert "(" not in r["text"], r["id"]


def test_the_cast_has_a_voice_note_each():
    assert all(c["voice"] for c in cast())
