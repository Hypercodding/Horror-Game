"""Cross-reference checks for a case's Today notebook (data/scenarios/<case>_leads.yaml, schema story_leads.schema.json).
Called by tools/hl/validate.py after the schema check. The sim's own guard is Story/LeadBook.Check (the same rules,
thrown as one message); this gives `file:line` messages for authors.

Rules: the case exists; every clue of the case is in at least one lead (every clue becomes a lead); a lead's clues
are the case's and each has a note; people are the case's; rooms are the map's; windows are in order, inside the
living session and never outside the linked intervention's window (a lead never promises a time the sim refuses);
a lead with hints has exactly one per source (near, phone) and level (1, 2); hint ids are unique.
"""
from __future__ import annotations

SOURCES = ("near", "phone")


def _minute(t: str) -> int:
    h, m = str(t).split(":")
    return int(h) * 60 + int(m)


def check(docs, report) -> None:
    cases = {d.data.get("id"): d for d in docs["scenarios"]}
    maps = {d.data.get("id"): d for d in docs["maps"]}
    hint_ids: dict[str, str] = {}
    for d in docs.get("scenario_leads", []):
        _check(d, report, cases, maps, hint_ids)


def _check(d, report, cases, maps, hint_ids) -> None:
    s = d.data
    uid = str(s.get("id", ""))
    name = uid.split(".", 1)[-1]
    case_id = s.get("case")
    if case_id != "scenario." + name:
        report.add(d, ["case"], f"case {case_id} does not match the id {uid} (expected scenario.{name})")
    case = cases.get(case_id)
    if case is None:
        report.add(d, ["case"], f"unknown case {case_id} (not in data/scenarios/)")
        return
    c = case.data
    m = maps.get(c.get("map"))
    rooms = {r.get("id") for r in (m.data.get("rooms", []) if m else [])}
    clues = [x.get("id") for x in c.get("clues", []) or [] if isinstance(x, dict)]
    people = {p.get("id") for p in c.get("people", []) or [] if isinstance(p, dict)}
    ivs = {i.get("id"): i for i in c.get("interventions", []) or [] if isinstance(i, dict)}
    stages = c.get("stages") or {}
    t0 = _minute((stages.get("today") or {}).get("from", "00:00"))
    end = _minute((stages.get("deadline") or {}).get("to", "23:59"))

    stuck = s.get("stuck") or {}
    if stuck.get("person") not in people:
        report.add(d, ["stuck", "person"], f"{stuck.get('person')} is not one of the case's people")
    if "desk_room" in stuck and stuck["desk_room"] not in rooms:
        report.add(d, ["stuck", "desk_room"], f"room {stuck['desk_room']} is not in {c.get('map')}")

    covered = set()
    seen = set()
    for li, lead in enumerate(s.get("leads", []) or []):
        if not isinstance(lead, dict):
            continue
        lid = lead.get("id")
        if lid in seen:
            report.add(d, ["leads", li, "id"], f"duplicate lead {lid}")
        seen.add(lid)
        lclues = lead.get("clues", []) or []
        noted = {n.get("clue") for n in lead.get("notes", []) or [] if isinstance(n, dict)}
        for ci, cl in enumerate(lclues):
            covered.add(cl)
            if cl not in clues:
                report.add(d, ["leads", li, "clues", ci], f"unknown clue {cl} (not in {case_id})")
            if cl not in noted:
                report.add(d, ["leads", li, "clues", ci], f"no note says what {cl} means for {lid}")
        for ni, n in enumerate(lead.get("notes", []) or []):
            if isinstance(n, dict) and n.get("clue") not in lclues:
                report.add(d, ["leads", li, "notes", ni], f"a note for {n.get('clue')}, which is not one of {lid}'s clues")
        for pi, p in enumerate(lead.get("people", []) or []):
            if p.get("person") not in people:
                report.add(d, ["leads", li, "people", pi], f"unknown person {p.get('person')}")
            for x in p.get("if_clue_any", []) or []:
                if x not in lclues:
                    report.add(d, ["leads", li, "people", pi], f"if_clue_any {x} is not one of {lid}'s clues")
        for si, st in enumerate(lead.get("steps", []) or []):
            path = ["leads", li, "steps", si]
            if st.get("room") not in rooms:
                report.add(d, path + ["room"], f"room {st.get('room')} is not in {c.get('map')}")
            iv = None
            if "intervention" in st:
                iv = ivs.get(st["intervention"])
                if iv is None:
                    report.add(d, path + ["intervention"], f"unknown intervention {st['intervention']}")
            done = st.get("done") or {}
            if "intervention" in done and done["intervention"] not in ivs:
                report.add(d, path + ["done", "intervention"], f"unknown intervention {done['intervention']}")
            for who in (done.get("trust_at_least") or {}):
                if who not in people:
                    report.add(d, path + ["done", "trust_at_least"], f"unknown person {who}")
            prev = -1
            for wi, w in enumerate(st.get("windows", []) or []):
                wp = path + ["windows", wi]
                a = _minute(w["from"]) if "from" in w else t0
                b = _minute(w.get("by", "00:00"))
                if b <= a:
                    report.add(d, wp, f"window {w.get('from')}..{w.get('by')} is empty")
                if a < prev:
                    report.add(d, wp, "windows are out of order")
                prev = b
                if a < t0 or b > end:
                    report.add(d, wp, f"window {w.get('from')}..{w.get('by')} is outside the living session")
                if "room" in w and w["room"] not in rooms:
                    report.add(d, wp + ["room"], f"room {w['room']} is not in {c.get('map')}")
                if iv is not None and (b > _minute(iv.get("to", "23:59")) or a < _minute(iv.get("from", "00:00"))):
                    report.add(d, wp, f"window {w.get('from', '(today)')}..{w.get('by')} is outside {iv.get('id')}'s "
                                      f"{iv.get('from')}..{iv.get('to')}: never promise a time the sim refuses")
        hints = lead.get("hints", []) or []
        if hints:
            for src in SOURCES:
                for lv in (1, 2):
                    n = sum(1 for h in hints if h.get("source") == src and h.get("level") == lv)
                    if n != 1:
                        report.add(d, ["leads", li, "hints"], f"{lid} needs exactly one {src} hint at level {lv} (has {n})")
        for hi, h in enumerate(hints):
            hid = h.get("id")
            if hid in hint_ids:
                report.add(d, ["leads", li, "hints", hi, "id"], f"duplicate hint id {hid} (also in {hint_ids[hid]})")
            hint_ids[hid] = lid
    for cl in clues:
        if cl not in covered:
            report.add(d, ["leads"], f"clue {cl} is in no lead (every clue read in Tomorrow must become a lead)")
