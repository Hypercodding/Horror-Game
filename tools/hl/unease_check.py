"""Cross-reference checks for a case's Tomorrow incidents (data/scenarios/<case>_unease.yaml, schema
story_unease.schema.json). Called by tools/hl/validate.py after the schema check; the sim's own guard is
Story/UneaseScheduler.Check (the same rules, thrown as one message), this gives `file:line` messages for authors.
"""
from __future__ import annotations

# What unity/Assets/Game/Story/Unease/UneasePresenter.cs can stage (keep in step with its switch).
PRESENTATIONS = {
    "unease.lamp_dies", "unease.steps_above", "unease.clock_one_tick", "unease.radio_on", "unease.lift_bell",
    "unease.shadow_under_door", "unease.door_slams", "unease.breath_close",
}
NEEDS = {                     # what each place rule needs from the incident
    "room": ("room",),
    "here_lamp": ("kinds",),
    "room_near": ("kinds",),
}


def check(docs, report) -> None:
    cases = {d.data.get("id"): d for d in docs["scenarios"]}
    maps = {d.data.get("id"): d for d in docs["maps"]}
    for d in docs.get("scenario_unease", []):
        _check(d, report, cases, maps)


def _range_ok(d, report, path, r) -> bool:
    if isinstance(r, list) and len(r) == 2 and r[0] > r[1]:
        report.add(d, path, f"range {r} runs backwards (min, max)")
        return False
    return True


def _check(d, report, cases, maps) -> None:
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
    tom = (case.data.get("stages") or {}).get("tomorrow") or {}
    length = float(tom.get("length_s", 720))
    m = maps.get(case.data.get("map"))
    rooms = {r.get("id") for r in (m.data.get("rooms", []) if m else [])}
    clues = {c.get("id") for c in case.data.get("clues", []) or [] if isinstance(c, dict)}
    clocks = {f.get("id"): f for f in tom.get("fixtures", []) or [] if isinstance(f, dict) and f.get("kind") == "clock"}

    curve = s.get("curve") or {}
    for key in ("gap_s", "after_shock_s"):
        if key in curve:
            _range_ok(d, report, ["curve", key], curve[key])
    if float(curve.get("quiet_start_s", 0)) >= length:
        report.add(d, ["curve", "quiet_start_s"], f"quiet_start_s {curve.get('quiet_start_s')} is not inside the {length:g} s scene")
    incidents = s.get("incidents", []) or []
    if int(curve.get("max_total", len(incidents))) > len(incidents):
        report.add(d, ["curve", "max_total"], f"max_total {curve.get('max_total')} is more than the {len(incidents)} incidents (each plays once)")

    seen = set()
    for i, inc in enumerate(incidents):
        if not isinstance(inc, dict):
            continue
        iid = inc.get("id")
        if iid in seen:
            report.add(d, ["incidents", i, "id"], f"duplicate incident {iid}")
        seen.add(iid)
        if inc.get("presentation") not in PRESENTATIONS:
            report.add(d, ["incidents", i, "presentation"],
                       f"{inc.get('presentation')} is not one Unity stages ({', '.join(sorted(PRESENTATIONS))})")
        rnd = inc.get("random")
        if isinstance(rnd, dict) and "window_s" in rnd and _range_ok(d, report, ["incidents", i, "random", "window_s"], rnd["window_s"]):
            if rnd["window_s"][0] >= length:
                report.add(d, ["incidents", i, "random", "window_s"], f"window opens after the {length:g} s scene ends")
        beat = inc.get("beat")
        if isinstance(beat, dict):
            _range_ok(d, report, ["incidents", i, "beat", "delay_s"], beat.get("delay_s"))
            want, known = ("room.", rooms) if beat.get("when") == "enter_room" else ("clue.", clues)
            for j, x in enumerate(beat.get("ids", []) or []):
                if not str(x).startswith(want) or x not in known:
                    report.add(d, ["incidents", i, "beat", "ids", j],
                               f"{x}: {beat.get('on')} names {want}* ids of {case_id}" + (f" on {case.data.get('map')}" if want == "room." else ""))
            for j, x in enumerate(beat.get("within", []) or []):
                if x not in rooms:
                    report.add(d, ["incidents", i, "beat", "within", j], f"room {x} not in {case.data.get('map')}")
        place = inc.get("place") or {}
        rule = place.get("rule")
        for key in NEEDS.get(rule, ()):
            if not place.get(key):
                report.add(d, ["incidents", i, "place"], f"place rule {rule} needs {key}")
        if place.get("room") and place["room"] not in rooms:
            report.add(d, ["incidents", i, "place", "room"], f"room {place['room']} not in {case.data.get('map')}")
        if "min_m" in place and "max_m" in place and place["min_m"] >= place["max_m"]:
            report.add(d, ["incidents", i, "place"], f"min_m {place['min_m']} is not below max_m {place['max_m']}")
        clock = place.get("clock_stopped")
        if clock:
            if clock not in clocks:
                report.add(d, ["incidents", i, "place", "clock_stopped"], f"{clock} is not a clock fixture of {case_id}'s Tomorrow")
            elif clocks[clock].get("ticking"):
                report.add(d, ["incidents", i, "place", "clock_stopped"], f"{clock} starts ticking: a stopped-clock incident would mislead the clock Law")
