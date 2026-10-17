"""Cross-reference checks for soundscapes (data/audio/, schema soundscape.schema.json).

Called by tools/hl/validate.py after the schema check: the map, its floors, states and rooms exist; every floor of the
map has a bed in every state; every clip is a file in the Unity project; every sound cue a case on that map names
(timeline `presentation`, office lines' `cue`) has a sound; the Low tier stays small.
"""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RESOURCES = ROOT / "unity/Assets/Resources"
LOW_TIER_MAX_VOICES = 8         # beds + emitters + one-shots on a Low phone (the Echo and the clocks come on top)


def clip_path(folder: str, clip: str) -> Path:
    return RESOURCES / ((clip if "/" in clip else f"{folder}/{clip}") + ".wav")


def check(docs, report, ids) -> None:
    maps = ids("maps")
    cases = [d for d in docs.get("scenarios", [])]
    texts = {d.data.get("id", "").replace("scenario_text.", "scenario."): d for d in docs.get("scenario_texts", [])}
    for d in docs.get("audio", []):
        _check_one(d, report, maps, cases, texts)


def _check_one(d, report, maps, cases, texts) -> None:
    s = d.data
    m = maps.get(s.get("map"))
    if m is None:
        report.add(d, ["map"], f"no map {s.get('map')} in data/maps/")
        return
    rooms = {r.get("id"): r for r in m.data.get("rooms", []) or [] if isinstance(r, dict)}
    floors = sorted({r.get("floor", 0) for r in rooms.values()})
    states = [x.get("id") for x in m.data.get("states", []) or [] if isinstance(x, dict)]
    folder = s.get("clips", "")

    def clip_ok(path, clip):
        if isinstance(clip, str) and not clip_path(folder, clip).is_file():
            report.add(d, path, f"clip {clip} has no file {clip_path(folder, clip).relative_to(ROOT)} (tools/hl/sfx_harrow.py)")

    def room_ok(path, rid):
        if rid not in rooms:
            report.add(d, path, f"no room {rid} in {m.data.get('id')}")

    def states_ok(path, xs):
        for i, st in enumerate(xs or []):
            if st not in states:
                report.add(d, path + [i], f"no state {st} in {m.data.get('id')} (it has {', '.join(states)})")

    def oneshots_ok(path, xs):
        for i, o in enumerate(xs or []):
            for j, c in enumerate(o.get("clips", []) or []):
                clip_ok(path + [i, "clips", j], c)
            for key in ("every_s", "distance_m"):
                v = o.get(key)
                if isinstance(v, list) and len(v) == 2 and v[0] > v[1]:
                    report.add(d, path + [i, key], f"{key} {v}: the first must not exceed the second")

    # budgets: every tier once, Low small
    tiers = [b.get("tier") for b in s.get("budgets", []) or []]
    for t in range(4):
        if tiers.count(t) != 1:
            report.add(d, ["budgets"], f"tier {t} needs exactly one budget (has {tiers.count(t)})")
    for i, b in enumerate(s.get("budgets", []) or []):
        if b.get("tier") == 0 and b.get("beds", 0) + b.get("emitters", 0) + b.get("oneshots", 0) > LOW_TIER_MAX_VOICES:
            report.add(d, ["budgets", i], f"the Low tier plays at most {LOW_TIER_MAX_VOICES} ambience voices")

    # beds: ids unique, floors and states real, every floor x state covered
    seen = set()
    covered = set()
    for i, b in enumerate(s.get("beds", []) or []):
        if b.get("id") in seen:
            report.add(d, ["beds", i, "id"], f"duplicate bed id {b.get('id')}")
        seen.add(b.get("id"))
        for j, f in enumerate(b.get("floors", []) or []):
            if f not in floors:
                report.add(d, ["beds", i, "floors", j], f"floor {f} is not in {m.data.get('id')} (floors {floors})")
        states_ok(["beds", i, "states"], b.get("states"))
        for j, layer in enumerate(b.get("layers", []) or []):
            clip_ok(["beds", i, "layers", j, "clip"], layer.get("clip"))
        oneshots_ok(["beds", i, "oneshots"], b.get("oneshots"))
        if not b.get("stages"):
            covered |= {(f, st) for f in b.get("floors", []) or [] for st in b.get("states", []) or []}
    for f in floors:
        for st in states:
            if (f, st) not in covered:
                report.add(d, ["beds"], f"no bed for floor {f} in {st} (every floor needs one in every state)")

    for i, z in enumerate(s.get("zones", []) or []):
        if z.get("id") in seen:
            report.add(d, ["zones", i, "id"], f"duplicate id {z.get('id')}")
        seen.add(z.get("id"))
        for j, rid in enumerate(z.get("rooms", []) or []):
            room_ok(["zones", i, "rooms", j], rid)
        states_ok(["zones", i, "states"], z.get("states"))
        for j, layer in enumerate(z.get("layers", []) or []):
            clip_ok(["zones", i, "layers", j, "clip"], layer.get("clip"))
        oneshots_ok(["zones", i, "oneshots"], z.get("oneshots"))

    for i, e in enumerate(s.get("emitters", []) or []):
        if e.get("id") in seen:
            report.add(d, ["emitters", i, "id"], f"duplicate id {e.get('id')}")
        seen.add(e.get("id"))
        room_ok(["emitters", i, "room"], e.get("room"))
        states_ok(["emitters", i, "states"], e.get("states"))
        clip_ok(["emitters", i, "clip"], e.get("clip"))
        r, p = rooms.get(e.get("room")), e.get("pos")
        if r is not None and isinstance(p, list) and len(p) == 2:
            x, y, w, h = r.get("rect", [0, 0, 0, 0])
            if not (x - 0.05 <= p[0] <= x + w + 0.05 and y - 0.05 <= p[1] <= y + h + 0.05):
                report.add(d, ["emitters", i, "pos"], f"{p} is outside {e.get('room')} {r.get('rect')}")

    # surfaces: rooms and patterns name real rooms; steps exist
    surf = s.get("surfaces", {}) or {}
    for i, rule in enumerate(surf.get("rules", []) or []):
        for j, rid in enumerate(rule.get("rooms", []) or []):
            if rid.endswith("*") or "*" in rid:
                pre, post = rid.split("*", 1)
                if not any(k.startswith(pre) and k.endswith(post) for k in rooms):
                    report.add(d, ["surfaces", "rules", i, "rooms", j], f"pattern {rid} matches no room")
            else:
                room_ok(["surfaces", "rules", i, "rooms", j], rid)
        for j, f in enumerate(rule.get("floors", []) or []):
            if f not in floors:
                report.add(d, ["surfaces", "rules", i, "floors", j], f"floor {f} is not in {m.data.get('id')}")
    for name, clips in (surf.get("steps", {}) or {}).items():
        for j, c in enumerate(clips or []):
            clip_ok(["surfaces", "steps", name, j], c)

    # cues: every sound a case on this map plays in the building has one; rooms real; no duplicates
    keys = set()
    for i, c in enumerate(s.get("cues", []) or []):
        if c.get("key") in keys:
            report.add(d, ["cues", i, "key"], f"duplicate cue {c.get('key')}")
        keys.add(c.get("key"))
        clip_ok(["cues", i, "clip"], c.get("clip"))
        if c.get("room"):
            room_ok(["cues", i, "room"], c.get("room"))
    on_map = [c for c in cases if c.data.get("map") == s.get("map")]
    for c in on_map:
        for e in c.data.get("events", []) or []:
            key = e.get("presentation") if isinstance(e, dict) else None
            if isinstance(key, str) and key.startswith("sound.") and key not in keys:
                report.add(d, ["cues"], f"{c.data.get('id')} {e.get('id')} plays {key}: no cue here")

    for i, st in enumerate(s.get("stingers", []) or []):
        clip_ok(["stingers", i, "clip"], st.get("clip"))
    if len({st.get("stage") for st in s.get("stingers", []) or []}) != len(s.get("stingers", []) or []):
        report.add(d, ["stingers"], "one stinger per stage")

    # the office phone: every sound line of these cases' office text has a sound
    ph = s.get("phone")
    if ph:
        for key in ("ring", "call_bed", "voicemail_bed"):
            if ph.get(key):
                clip_ok(["phone", key], ph.get(key))
        for i, v in enumerate(ph.get("voices", []) or []):
            for j, c in enumerate(v.get("clips", []) or []):
                clip_ok(["phone", "voices", i, "clips", j], c)
        if not any(v.get("who") == "default" for v in ph.get("voices", []) or []):
            report.add(d, ["phone", "voices"], "a `default` voice is needed for speakers not listed")
        pkeys = set()
        for i, c in enumerate(ph.get("cues", []) or []):
            if c.get("key") in pkeys:
                report.add(d, ["phone", "cues", i, "key"], f"duplicate phone cue {c.get('key')}")
            pkeys.add(c.get("key"))
            clip_ok(["phone", "cues", i, "clip"], c.get("clip"))
        for c in on_map:
            t = texts.get(c.data.get("id"))
            if t is None:
                continue
            for call in t.data.get("calls", []) or []:
                for line in call.get("lines", []) or []:
                    key = line.get("cue") if isinstance(line, dict) else None
                    if isinstance(key, str) and key.startswith("sound.") and key not in pkeys:
                        report.add(d, ["phone", "cues"], f"{call.get('id')} plays {key}: no phone cue here")
