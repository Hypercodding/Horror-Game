"""Cross-reference checks for Tomorrow's Files cases (data/scenarios/, schema story_scenario.schema.json).

Called by tools/hl/validate.py after the schema check. The sim's own loader (Story/ScenarioLoader.cs) repeats the
structural checks so a bad case fails loudly in tests too; this file gives `file:line` messages for authors.
"""
from __future__ import annotations


def minutes(t) -> int:
    h, m = str(t).split(":")
    return int(h) * 60 + int(m)


def check(docs, report, ids) -> None:
    laws, bodies, maps = ids("laws"), ids("bodies"), ids("maps")
    directors = ids("director")
    for d in docs["scenarios"]:
        _check_case(d, report, laws, bodies, maps, directors)
    cases = {d.data.get("id"): d for d in docs["scenarios"]}
    for d in docs.get("scenario_texts", []):
        _check_text(d, report, cases)


def _check_text(d, report, cases) -> None:
    """A case's office text (<case>_text.yaml): it names its case, its ids are unique, its outcomes are the case's."""
    s = d.data
    tid = str(s.get("id", ""))
    case_id = "scenario." + tid[len("scenario_text."):] if tid.startswith("scenario_text.") else None
    expected = d.path.name[: -len("_text.yaml")]
    if case_id is None or case_id not in cases:
        report.add(d, ["id"], f"{tid} names no case (expected scenario_text.<case> beside data/scenarios/<case>.yaml)")
        return
    if case_id != "scenario." + expected:
        report.add(d, ["id"], f"id {tid} must match the file name ({expected}_text.yaml)")
    outcomes = {o.get("id"): o for o in cases[case_id].data.get("outcomes", []) or [] if isinstance(o, dict)}
    seen = set()
    for i, c in enumerate(s.get("calls", []) or []):
        cid = c.get("id") if isinstance(c, dict) else None
        if cid in seen:
            report.add(d, ["calls", i, "id"], f"duplicate call id {cid}")
        seen.add(cid)
        if isinstance(c, dict) and c.get("kind") == "voicemail" and not any(o.get("voicemail") == cid for o in outcomes.values()):
            report.add(d, ["calls", i, "id"], f"voicemail {cid} is not any outcome's voicemail in {case_id}")
        if isinstance(c, dict) and c.get("kind") == "voicemail":
            for key in ("when", "if_clue", "unless_clue"):
                if key in c:
                    report.add(d, ["calls", i, key], f"{key} is for calls (kind call); a voicemail is left by its outcome")
        clue_ids = {x.get("id") for x in cases[case_id].data.get("clues", []) or [] if isinstance(x, dict)}
        for key in ("if_clue", "unless_clue"):
            if isinstance(c, dict) and c.get(key) and c[key] not in clue_ids:
                report.add(d, ["calls", i, key], f"unknown clue {c[key]} (not in {case_id})")
    for key in ("papers", "photos"):
        done = set()
        for i, x in enumerate(s.get(key, []) or []):
            oid = x.get("outcome") if isinstance(x, dict) else None
            if oid not in outcomes:
                report.add(d, [key, i, "outcome"], f"unknown outcome {oid} (not in {case_id})")
            if oid in done:
                report.add(d, [key, i, "outcome"], f"two {key} for {oid}")
            done.add(oid)


def _check_case(d, report, laws, bodies, maps, directors) -> None:
    s = d.data
    people = {p.get("id"): p for p in s.get("people", []) if isinstance(p, dict)}
    clues = {c.get("id"): c for c in s.get("clues", []) if isinstance(c, dict)}
    truths = {t.get("id") for t in s.get("truths", []) if isinstance(t, dict)}
    stages = s.get("stages", {}) or {}
    tom, today, dead = stages.get("tomorrow", {}) or {}, stages.get("today", {}) or {}, stages.get("deadline", {}) or {}

    # unique ids within the case
    seen: dict[str, list] = {}
    for key in ("truths", "clues", "people", "events", "interventions", "outcomes"):
        for i, x in enumerate(s.get(key, []) or []):
            xid = x.get("id") if isinstance(x, dict) else None
            if xid in seen:
                report.add(d, [key, i, "id"], f"duplicate id {xid}")
            seen[xid] = [key, i]
    for pi, p in enumerate(s.get("people", []) or []):
        for di, dl in enumerate(p.get("dialogue", []) or []):
            if dl.get("id") in seen:
                report.add(d, ["people", pi, "dialogue", di, "id"], f"duplicate id {dl.get('id')}")
            seen[dl.get("id")] = ["people", pi]
            choice_ids = [c.get("id") for c in dl.get("choices", [])]
            if len(set(choice_ids)) != len(choice_ids):
                report.add(d, ["people", pi, "dialogue", di, "choices"], "choice ids must be unique within a line")

    # content the Tomorrow stage uses
    if tom.get("body") and tom["body"] not in bodies:
        report.add(d, ["stages", "tomorrow", "body"], f"unknown body {tom['body']} (data/bodies/)")
    for i, law in enumerate(tom.get("laws", []) or []):
        if law not in laws:
            report.add(d, ["stages", "tomorrow", "laws", i], f"unknown law {law}")
    if tom.get("director") and tom["director"] not in directors:
        report.add(d, ["stages", "tomorrow", "director"], f"unknown director {tom['director']}")
    if s.get("victim") not in people:
        report.add(d, ["victim"], f"victim {s.get('victim')} is not one of the people")

    # stage clock: Today runs into the Deadline, or ends before it and the clock jumps (today.to < deadline.from: the
    # hours between are not played, D-24)
    try:
        t0, t1, d0, d1 = (minutes(x) for x in (today.get("from"), today.get("to"), dead.get("from"), dead.get("to")))
    except (ValueError, AttributeError):
        return
    if not t0 < t1 <= d0 < d1:
        report.add(d, ["stages"], "today.from < today.to <= deadline.from < deadline.to must hold")
    lo, hi = t0, d1

    def in_story(path, t):
        if t is not None and not lo <= minutes(t) <= hi:
            report.add(d, path, f"time {t} is outside the story ({today.get('from')}..{dead.get('to')})")

    def window(path, a, b):
        in_story(path + ["from"], a)
        in_story(path + ["to"], b)
        if a is not None and b is not None and minutes(a) >= minutes(b):
            report.add(d, path, f"window {a}..{b} is empty")

    def not_in_jump(path, a, b):
        """An event, intervention or line wholly inside the time jump could never happen (schedules may sit there)."""
        if t1 >= d0 or a is None:
            return
        x = minutes(a)
        y = minutes(b) if b is not None else x + 1
        if x >= t1 and y <= d0:
            report.add(d, path, f"{a}..{b or a} lies inside the time jump {today.get('to')}..{dead.get('from')} and can never happen")

    # every flag tested somewhere must be set somewhere (catches typos that would silently never fire)
    set_flags: set[str] = set()
    tested: list[tuple[list, str]] = []

    def tests(path, x):
        for k in ("requires", "blocked_by"):
            for j, f in enumerate(x.get(k, []) or []):
                tested.append((path + [k, j], f))

    for pi, p in enumerate(s.get("people", []) or []):
        for k in ("home",):
            _room(d, report, maps, s, ["people", pi, k], p.get(k))
        if p.get("start_room") != "offsite":
            _room(d, report, maps, s, ["people", pi, "start_room"], p.get("start_room"))
        aw = p.get("awareness") or {}
        if aw.get("peephole"):
            _room(d, report, maps, s, ["people", pi, "awareness", "peephole"], aw["peephole"])
        prev_to = None
        for si, e in enumerate(p.get("schedule", []) or []):
            window(["people", pi, "schedule", si], e.get("from"), e.get("to"))
            if prev_to is not None and minutes(e.get("from")) < prev_to:
                report.add(d, ["people", pi, "schedule", si], "schedule entries overlap or are out of order")
            prev_to = minutes(e.get("to"))
            if e.get("room") and e["room"] != "offsite":
                _room(d, report, maps, s, ["people", pi, "schedule", si, "room"], e["room"])
            for ri, r in enumerate(e.get("route", []) or []):
                _room(d, report, maps, s, ["people", pi, "schedule", si, "route", ri], r)
        h = p.get("hunt")
        if h:
            tested.append((["people", pi, "hunt", "while"], h.get("while")))
            set_flags.update(h.get("on_catch_sets", []) or [])
            set_flags.update(h.get("on_recover_sets", []) or [])
            for ri, r in enumerate(h.get("route", []) or []):
                _room(d, report, maps, s, ["people", pi, "hunt", "route", ri], r)
        for ni, n in enumerate(p.get("on_notice", []) or []):
            set_flags.update(n.get("sets", []) or [])
            if "(" in (n.get("says") or ""):
                report.add(d, ["people", pi, "on_notice", ni, "says"], "a stage direction in brackets in a spoken line: put it in `action`")
            for ri, r in enumerate(n.get("rooms", []) or []):
                _room(d, report, maps, s, ["people", pi, "on_notice", ni, "rooms", ri], r)
        for ri, pr in enumerate(p.get("props", []) or []):                 # what they hold (presentation)
            for key in ("rooms", "hide_in"):
                for k, r in enumerate(pr.get(key, []) or []):
                    _room(d, report, maps, s, ["people", pi, "props", ri, key, k], r)
            if pr.get("from") and pr.get("to") and minutes(pr["to"]) <= minutes(pr["from"]):
                report.add(d, ["people", pi, "props", ri], f"props window {pr['from']}..{pr['to']} is empty")
        for di, dl in enumerate(p.get("dialogue", []) or []):
            window(["people", pi, "dialogue", di], dl.get("from"), dl.get("to"))
            if "(" in dl.get("line", "") or any("(" in (c.get("reply") or "") for c in dl.get("choices", []) or []):
                report.add(d, ["people", pi, "dialogue", di], "a stage direction in brackets in a spoken line: put it in `action`")
            if dl.get("from") and dl.get("to"):
                not_in_jump(["people", pi, "dialogue", di], dl["from"], dl["to"])
            tests(["people", pi, "dialogue", di], dl)
            for c in dl.get("choices", []) or []:
                set_flags.update(c.get("sets", []) or [])

    for i, c in enumerate(s.get("clues", []) or []):
        _room(d, report, maps, s, ["clues", i, "room"], c.get("room"))
        for j, t in enumerate(c.get("reveals", []) or []):
            if t not in truths:
                report.add(d, ["clues", i, "reveals", j], f"unknown truth {t}")
    # research/31 risk table: every truth must be reachable by at least two clues
    for t in sorted(truths):
        n = sum(1 for c in clues.values() if t in (c.get("reveals") or []))
        if n < 2:
            report.add(d, ["truths"], f"{t} is revealed by {n} clue(s); a fair case needs at least 2")
    keys = sum(1 for c in clues.values() if c.get("key"))
    if tom.get("understood_after_key_clues", 0) > keys:
        report.add(d, ["stages", "tomorrow", "understood_after_key_clues"], f"only {keys} key clues exist")
    _room(d, report, maps, s, ["stages", "tomorrow", "exit_room"], tom.get("exit_room"))
    for i, e in enumerate(tom.get("echoes", []) or []):
        _room(d, report, maps, s, ["stages", "tomorrow", "echoes", i, "room"], e.get("room"))
        if e.get("at_s", 0) >= tom.get("length_s", 0):
            report.add(d, ["stages", "tomorrow", "echoes", i, "at_s"], "echo after the stage ends")
        if e.get("pos") is not None:
            _inside(d, report, maps, s, ["stages", "tomorrow", "echoes", i, "pos"], e.get("room"), e["pos"])
    _check_echo(d, report, laws, maps, s, tom)

    def person(path, pid):
        if pid is not None and pid not in people:
            report.add(d, path, f"unknown person {pid}")

    for i, e in enumerate(s.get("events", []) or []):
        in_story(["events", i, "at"], e.get("at"))
        if e.get("until"):
            window(["events", i], e.get("at"), e.get("until"))
        not_in_jump(["events", i], e.get("at"), e.get("until"))
        person(["events", i, "actor"], e.get("actor"))
        person(["events", i, "witness"], e.get("witness"))
        if e.get("room"):
            _room(d, report, maps, s, ["events", i, "room"], e["room"])
            if not e.get("actor"):
                report.add(d, ["events", i, "room"], "room needs an actor (the event waits for that person there)")
        for j, mv in enumerate(e.get("moves", []) or []):
            person(["events", i, "moves", j, "person"], mv.get("person"))
            for k in ("from", "to"):
                if mv.get(k):
                    _room(d, report, maps, s, ["events", i, "moves", j, k], mv[k])
        tests(["events", i], e)
        set_flags.update(e.get("sets", []) or [])

    for i, iv in enumerate(s.get("interventions", []) or []):
        window(["interventions", i], iv.get("from"), iv.get("to"))
        if iv.get("from") and iv.get("to"):
            not_in_jump(["interventions", i], iv["from"], iv["to"])
        person(["interventions", i, "person"], iv.get("person"))
        for k in ("requires_present", "blocked_if_present"):
            for j, pid in enumerate(iv.get(k, []) or []):
                person(["interventions", i, k, j], pid)
        for pid in (iv.get("seen_trust") or {}):
            person(["interventions", i, "seen_trust"], pid)
        for j, r in enumerate(iv.get("rooms", []) or []):
            _room(d, report, maps, s, ["interventions", i, "rooms", j], r)
        if iv.get("bot_after_room"):
            _room(d, report, maps, s, ["interventions", i, "bot_after_room"], iv["bot_after_room"])
        for j, c in enumerate(iv.get("needs_clues_any", []) or []):
            if c not in clues:
                report.add(d, ["interventions", i, "needs_clues_any", j], f"unknown clue {c}")
        if iv.get("kind") == "engage":
            if not iv.get("person"):
                report.add(d, ["interventions", i], "an engage intervention needs a person")
            if not iv.get("sets_while"):
                report.add(d, ["interventions", i], "an engage intervention needs sets_while")
        elif not iv.get("rooms"):
            report.add(d, ["interventions", i], "an act intervention needs rooms")
        tests(["interventions", i], iv)
        set_flags.update(iv.get("sets", []) or [])
        set_flags.update(iv.get("sets_while", []) or [])

    outs = s.get("outcomes", []) or []
    for i, o in enumerate(outs):
        tests(["outcomes", i], o)
    if outs and (outs[-1].get("requires") or outs[-1].get("blocked_by")):
        report.add(d, ["outcomes", len(outs) - 1], "the last outcome is the fallback: it must have no conditions")
    if outs and not any(o.get("best") for o in outs):
        report.add(d, ["outcomes"], "no outcome is marked best")

    for path, f in tested:
        if f not in set_flags:
            report.add(d, path, f"flag {f} is never set by any event, intervention, dialogue or notice")


def _check_echo(d, report, laws, maps, s, tom) -> None:
    """The Echo's scene (docs/tomorrow/echo.md): fixtures in their rooms, every chosen Law's fixtures placed, the
    victim's echoes there for law.repeats_victims_route, the "understood too much" sounds in rooms with known cues."""
    cues = {c.get("key") for c in s.get("cues", []) or [] if isinstance(c, dict)}
    have: dict[str, int] = {}
    seen = set()
    for i, f in enumerate(tom.get("fixtures", []) or []):
        path = ["stages", "tomorrow", "fixtures", i]
        _room(d, report, maps, s, path + ["room"], f.get("room"))
        if f.get("pos") is not None:
            _inside(d, report, maps, s, path + ["pos"], f.get("room"), f["pos"])
        if f.get("id") in seen:
            report.add(d, path + ["id"], f"duplicate fixture id {f.get('id')}")
        seen.add(f.get("id"))
        if not str(f.get("id", "")).startswith(str(f.get("kind")) + "."):
            report.add(d, path + ["id"], f"fixture id {f.get('id')} must start with its kind ({f.get('kind')}.)")
        have[f.get("kind")] = have.get(f.get("kind"), 0) + 1
    for i, lid in enumerate(tom.get("laws", []) or []):
        law = laws.get(lid)
        if law is None:
            continue
        for kind, n in (law.data.get("fixtures_require") or {}).items():
            if have.get(kind, 0) < n:
                report.add(d, ["stages", "tomorrow", "laws", i], f"{lid} needs {n} {kind} fixture(s); the scene places {have.get(kind, 0)}")
        if law.data.get("module") == "repeats_victims_route" and not tom.get("echoes"):
            report.add(d, ["stages", "tomorrow", "laws", i], f"{lid} follows the victim's echoes; the scene has none")
    for i, u in enumerate(tom.get("understood_sounds", []) or []):
        _room(d, report, maps, s, ["stages", "tomorrow", "understood_sounds", i, "room"], u.get("room"))
        if u.get("cue") not in cues:
            report.add(d, ["stages", "tomorrow", "understood_sounds", i, "cue"], f"cue {u.get('cue')} is not in the cues table")


def _inside(d, report, maps, s, path, rid, pos) -> None:
    """A position must lie in (or on the walls of) its room on the case's map."""
    m = maps.get(s.get("map"))
    if m is None or rid is None:
        return
    for r in m.data.get("rooms", []):
        if r.get("id") == rid:
            x, y, w, dd = r["rect"]
            if not (x - 0.05 <= pos[0] <= x + w + 0.05 and y - 0.05 <= pos[1] <= y + dd + 0.05):
                report.add(d, path, f"{pos} is outside {rid} {r['rect']}")
            return


def _room(d, report, maps, s, path, rid) -> None:
    """A room must exist in the case's map, once that map is in data/maps/ (Harrow Court lands in P2)."""
    if rid is None:
        return
    m = maps.get(s.get("map"))
    if m is None:
        return
    if rid not in {r.get("id") for r in m.data.get("rooms", [])}:
        report.add(d, path, f"room {rid} is not in {s.get('map')}")
