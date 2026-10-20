"""Validate every YAML file under data/ against its JSON Schema, then check
cross-references between files. Prints errors as `file:line: message`.
Exit code 0 = valid, 1 = errors found."""
from __future__ import annotations

import json
import sys
from dataclasses import dataclass, field
from pathlib import Path

import yaml
from jsonschema import Draft202012Validator
from referencing import Registry, Resource

ROOT = Path(__file__).resolve().parents[2]
# Bots and the case board mark a Law at this summed clue strength (sim/HollowLaws.Sim/AI/Bots.cs).
MARK_THRESHOLD = 0.9
SCHEMAS = ROOT / "schemas"
FOLDER_SCHEMA = {
    "laws": "law.schema.json",
    "bodies": "body.schema.json",
    "items": "item.schema.json",
    "maps": "map_meta.schema.json",
    "director": "director_config.schema.json",
    "puzzles": "puzzle_template.schema.json",
    "controller": "controller.schema.json",
    "obstacles": "obstacles.schema.json",
    "scenarios": "story_scenario.schema.json",   # Tomorrow's Files cases (tools/hl/story_check.py)
    "scenario_texts": "story_text.schema.json",  # their office text: data/scenarios/<case>_text.yaml
    "scenario_unease": "story_unease.schema.json",  # their Tomorrow incidents: data/scenarios/<case>_unease.yaml (unease_check)
    "scenario_leads": "story_leads.schema.json",    # their Today notebook: data/scenarios/<case>_leads.yaml (leads_check)
    "people": "person_look.schema.json",         # how the story's people look (blender/scripts/people)
    "audio": "soundscape.schema.json",           # a map's ambience, footsteps and case cues (tools/hl/soundscape_check.py)
}
# docs kinds that live in another kind's folder, picked by file name suffix
SUFFIX_KIND = {"scenarios": (("_text.yaml", "scenario_texts"), ("_unease.yaml", "scenario_unease"), ("_leads.yaml", "scenario_leads"))}
FOLDER_OF = {"scenario_texts": None, "scenario_unease": None, "scenario_leads": None}


@dataclass
class Doc:
    path: Path
    data: dict
    node: yaml.Node

    def line(self, json_path) -> int:
        """1-based line of the node at json_path (list of keys/indexes)."""
        node = self.node
        for key in json_path:
            if isinstance(node, yaml.MappingNode):
                nxt = next((v for k, v in node.value if k.value == key), None)
            elif isinstance(node, yaml.SequenceNode) and isinstance(key, int) and key < len(node.value):
                nxt = node.value[key]
            else:
                nxt = None
            if nxt is None:
                break
            node = nxt
        return node.start_mark.line + 1


def rel(path: Path) -> str:
    """Path shown in messages: relative to the repo, or to the data folder's parent."""
    for base in (ROOT, _BASE[0]):
        try:
            return str(Path(path).resolve().relative_to(base.resolve()))
        except ValueError:
            continue
    return str(path)


_BASE = [ROOT]


@dataclass
class Report:
    errors: list[str] = field(default_factory=list)

    def add(self, doc: Doc | Path, json_path, msg: str):
        if isinstance(doc, Doc):
            self.errors.append(f"{rel(doc.path)}:{doc.line(list(json_path))}: {msg}")
        else:
            self.errors.append(f"{rel(doc)}:1: {msg}")


def _registry() -> Registry:
    reg = Registry()
    for p in SCHEMAS.glob("*.schema.json"):
        reg = reg.with_resource(p.name, Resource.from_contents(json.loads(p.read_text())))
    return reg


def load_docs(data_dir: Path, report: Report) -> dict[str, list[Doc]]:
    docs: dict[str, list[Doc]] = {k: [] for k in FOLDER_SCHEMA}
    for folder in FOLDER_SCHEMA:
        if folder in FOLDER_OF:
            continue
        for path in sorted((data_dir / folder).glob("*.yaml")):
            text = path.read_text()
            try:
                node = yaml.compose(text)
                data = yaml.safe_load(text)
            except yaml.YAMLError as e:
                mark = getattr(e, "problem_mark", None)
                line = mark.line + 1 if mark else 1
                report.errors.append(f"{rel(path)}:{line}: YAML syntax error: {e}")
                continue
            if not isinstance(data, dict):
                report.add(path, [], "file must contain a mapping (key: value pairs)")
                continue
            kind = folder
            for suffix, suffix_kind in SUFFIX_KIND.get(folder, ()):
                if path.name.endswith(suffix):
                    kind = suffix_kind
            docs[kind].append(Doc(path, data, node))
    return docs


def check_schemas(docs, report: Report):
    reg = _registry()
    for folder, schema_name in FOLDER_SCHEMA.items():
        schema = json.loads((SCHEMAS / schema_name).read_text())
        validator = Draft202012Validator(schema, registry=reg)
        for doc in docs[folder]:
            for err in sorted(validator.iter_errors(doc.data), key=lambda e: list(e.path)):
                where = "/".join(str(p) for p in err.path) or "(root)"
                report.add(doc, err.path, f"{where}: {err.message}")


def check_cross_refs(docs, report: Report):
    def ids(folder):
        return {d.data.get("id"): d for d in docs[folder] if isinstance(d.data.get("id"), str)}

    laws, items, bodies, maps = ids("laws"), ids("items"), ids("bodies"), ids("maps")
    # a look presents a person some case has, and only one look per person (or the prefab would be ambiguous)
    persons = {p.get("id") for d in docs["scenarios"] for p in d.data.get("people", []) or [] if isinstance(p, dict)}
    looked, tags = {}, {}
    for d in docs["people"]:
        who, tag = d.data.get("person"), d.data.get("tag")
        if who not in persons:
            report.add(d, ["person"], f"no case in data/scenarios/ has {who}")
        elif who in looked:
            report.add(d, ["person"], f"{who} already has a look ({rel(looked[who])})")
        looked.setdefault(who, d.path)
        if tag in tags:
            report.add(d, ["tag"], f"tag {tag} is used by {rel(tags[tag])} too")
        tags.setdefault(tag, d.path)
    from tools.hl import story_check
    story_check.check(docs, report, ids)
    from tools.hl import soundscape_check
    soundscape_check.check(docs, report, ids)
    from tools.hl import unease_check
    unease_check.check(docs, report)
    from tools.hl import leads_check
    leads_check.check(docs, report)

    # duplicate ids and file name convention
    for folder in FOLDER_SCHEMA:
        seen = {}
        for d in docs[folder]:
            i = d.data.get("id")
            if not isinstance(i, str):
                continue
            if i in seen:
                report.add(d, ["id"], f"duplicate id {i} (also in {rel(seen[i])})")
            seen[i] = d.path
            expected = i.split(".", 1)[-1] + ".yaml"
            if folder == "scenario_texts":
                expected = i.split(".", 1)[-1] + "_text.yaml"
                if d.path.name == expected:
                    continue
                expected = None                      # tools/hl/story_check.py says what the name must be
            if folder == "scenario_unease":
                expected = i.split(".", 1)[-1] + "_unease.yaml"
            if folder == "scenario_leads":
                expected = i.split(".", 1)[-1] + "_leads.yaml"
            if expected is not None and d.path.name != expected:
                report.add(d, ["id"], f"file should be named {expected} to match id {i}")

    clue_ids = {}
    for law_id, d in laws.items():
        for i, comp in enumerate(d.data.get("binding_components", [])):
            if comp not in items:
                report.add(d, ["binding_components", i], f"unknown item {comp} (add it to data/items/)")
        for i, c in enumerate(d.data.get("conflicts", [])):
            if c.get("law") not in laws:
                report.add(d, ["conflicts", i, "law"], f"conflict names unknown law {c.get('law')}")
            elif c.get("law") == law_id:
                report.add(d, ["conflicts", i, "law"], "a Law cannot conflict with itself")
        for i, c in enumerate(d.data.get("clues", [])):
            cid = c.get("id")
            if cid in clue_ids and clue_ids[cid] != law_id:
                report.add(d, ["clues", i, "id"], f"clue id {cid} already used by {clue_ids[cid]}")
            clue_ids[cid] = law_id
        # every Law must be solvable by searching; witnessing behaviour is the faster route, never the only one
        clues = d.data.get("clues", [])
        searchable = sum(c.get("strength", 0) for c in clues if c.get("type") != "behaviour")
        if clues and searchable < MARK_THRESHOLD - 1e-9:
            report.add(d, ["clues"], f"searchable clues sum to {searchable:.1f}; need {MARK_THRESHOLD} "
                                     "so the Law can be marked without witnessing it")
        # scenario rooms must exist in the scenario's map
        for i, t in enumerate(d.data.get("tests", [])):
            mid = t.get("map", "map.test_grid")
            m = maps.get(mid)
            if m is None:
                report.add(d, ["tests", i], f"test map {mid} not found in data/maps/")
                continue
            room_ids = {r["id"] for r in m.data.get("rooms", [])}
            door_ids = {x["id"] for x in m.data.get("doors", [])}
            setup = t.get("setup", {})
            refs = [("setup/entity/room", setup.get("entity", {}).get("room"))]
            refs.append(("setup/entity/goal_room", setup.get("entity", {}).get("goal_room")))
            refs += [(f"setup/players/{j}/room", p.get("room")) for j, p in enumerate(setup.get("players", []))]
            for key in ("candles_lit", "lights_off", "water_on"):
                refs += [(f"setup/features/{key}", r) for r in setup.get("features", {}).get(key, []) if r.startswith("room.")]
            for key in ("entity_in_room", "entity_not_in_room"):
                refs.append((f"expect/{key}", t.get("expect", {}).get(key)))
            for where, rid in refs:
                if rid and rid not in room_ids:
                    report.add(d, ["tests", i], f"{where}: room {rid} not in {mid}")
            for key in ("salt_lines", "water_on"):
                for door in setup.get("features", {}).get(key, []):
                    if door.startswith("door.") and door not in door_ids:
                        report.add(d, ["tests", i], f"setup/features/{key}: door {door} not in {mid}")

    for d in bodies.values():
        for i, law in enumerate(d.data.get("law_pool", [])):
            if law not in laws:
                report.add(d, ["law_pool", i], f"law_pool names unknown law {law}")

    for d in maps.values():
        rooms = {r["id"]: r for r in d.data.get("rooms", [])}
        for key in ("entry_room", "hub_room", "escape_room"):
            if d.data.get(key) not in rooms:
                report.add(d, [key], f"{key} {d.data.get(key)} is not a room in this map")
        valves = {v["id"]: v for v in d.data.get("valves", [])}
        for i, v in enumerate(d.data.get("valves", [])):
            if v["room"] not in rooms:
                report.add(d, ["valves", i, "room"], f"valve room {v['room']} not in map")
        for i, door in enumerate(d.data.get("doors", [])):
            for end in ("a", "b"):
                if door.get(end) not in rooms:
                    report.add(d, ["doors", i, end], f"door end {door.get(end)} is not a room in this map")
            # the door point must touch both rooms it joins (on its floor) and sit inside no third room; a door with a
            # pos_b (a dog-leg stair) has its own point on b's side
            pos = door.get("pos") or [0, 0]
            pos_b = door.get("pos_b") or pos
            def ok_rect(r):
                return isinstance(r.get("rect"), list) and len(r["rect"]) == 4
            def touches(r, p, tol=0.05):
                if not ok_rect(r):
                    return True
                x, y, w, dd = r["rect"]
                return x - tol <= p[0] <= x + w + tol and y - tol <= p[1] <= y + dd + tol
            def inside(r, p, tol=0.05):
                if not ok_rect(r):
                    return False
                x, y, w, dd = r["rect"]
                return x + tol < p[0] < x + w - tol and y + tol < p[1] < y + dd - tol
            ends = [rooms.get(door.get("a")), rooms.get(door.get("b"))]
            if door.get("kind") != "backstage" and all(ends):
                for end, p, key in ((ends[0], pos, "pos"), (ends[1], pos_b, "pos_b" if "pos_b" in door else "pos")):
                    if not touches(end, p):
                        report.add(d, ["doors", i, key], f"door point {p} does not touch {end['id']}")
                for other in rooms.values():
                    if other in ends:
                        continue
                    for end, p in ((ends[0], pos), (ends[1], pos_b)):
                        if other["floor"] == end["floor"] and inside(other, p):
                            report.add(d, ["doors", i, "pos"], f"door point {p} lies inside {other['id']} (floor {other['floor']})")
            wc = door.get("water_channel")
            if wc and wc not in valves:
                report.add(d, ["doors", i, "water_channel"], f"unknown valve {wc}")
        # solids (stair rails, a stair hole) lie in a room on their floor and leave every doorway and hiding place free
        floor_of = {rid: r.get("floor", 0) for rid, r in rooms.items()}
        for i, sd in enumerate(d.data.get("solids", [])):
            x0, y0, x1, y1 = sd["box"]
            if not (x0 < x1 and y0 < y1):
                report.add(d, ["solids", i, "box"], f"solid box {sd['box']} is not [x0, y0, x1, y1] with x0 < x1, y0 < y1")
                continue
            def overlaps(r):
                if not (isinstance(r.get("rect"), list) and len(r["rect"]) == 4):
                    return False
                x, y, w, dd = r["rect"]
                return r.get("floor", 0) == sd["floor"] and x0 < x + w and x1 > x and y0 < y + dd and y1 > y
            if not any(overlaps(r) for r in rooms.values()):
                report.add(d, ["solids", i], f"{sd['id']} lies in no room on floor {sd['floor']}")
            clear = 0.8   # a walker's radius plus the step in front of a doorway
            def near(p):
                return x0 - clear < p[0] < x1 + clear and y0 - clear < p[1] < y1 + clear
            for door in d.data.get("doors", []):
                if door.get("kind") == "backstage":
                    continue
                pa = door.get("pos") or [0, 0]
                for end, p in (("a", pa), ("b", door.get("pos_b") or pa)):
                    if sd["floor"] == floor_of.get(door.get(end)) and near(p):
                        report.add(d, ["solids", i], f"{sd['id']} blocks the way through {door['id']}")
                        break
            for r in rooms.values():
                if r.get("floor", 0) != sd["floor"]:
                    continue
                for h in r.get("hides", []) or []:
                    if x0 - 0.3 < h["pos"][0] < x1 + 0.3 and y0 - 0.3 < h["pos"][1] < y1 + 0.3:
                        report.add(d, ["solids", i], f"{sd['id']} covers hiding place {h['id']}")
        from tools.hl import map_links
        map_links.check(d, rooms, report)
        # every room reachable from the entry (players can walk it, ignoring backstage)
        adj = {r: set() for r in rooms}
        for door in d.data.get("doors", []):
            if door.get("kind") != "backstage" and door.get("a") in adj and door.get("b") in adj:
                adj[door["a"]].add(door["b"]); adj[door["b"]].add(door["a"])
        start = d.data.get("entry_room")
        if start in adj:
            seen, stack = {start}, [start]
            while stack:
                for n in adj[stack.pop()] - seen:
                    seen.add(n); stack.append(n)
            for rid in rooms:
                if rid not in seen:
                    report.add(d, ["rooms"], f"room {rid} cannot be reached from {start} on foot")

    # each Law in a body's pool must be playable on at least one real (non-test) map
    real_maps = [m for mid, m in maps.items() if not mid.startswith("map.test")]
    if real_maps:
        for law_id, d in laws.items():
            req = d.data.get("map_requires", {}) or {}
            if not req:
                continue
            def satisfied(m):
                totals = {}
                for r in m.data.get("rooms", []):
                    for f, n in (r.get("features") or {}).items():
                        totals[f] = totals.get(f, 0) + n
                totals["salt_socket"] = totals.get("salt_socket", 0) + sum(1 for x in m.data.get("doors", []) if x.get("salt_socket"))
                totals["water_valve"] = max(totals.get("water_valve", 0), len(m.data.get("valves", [])))
                return all(totals.get(f, 0) >= n for f, n in req.items())
            if not any(satisfied(m) for m in real_maps):
                report.add(d, ["map_requires"], f"no map in data/maps/ meets map_requires {req}")


def validate(data_dir: Path = ROOT / "data") -> list[str]:
    _BASE[0] = Path(data_dir).resolve().parent
    report = Report()
    docs = load_docs(data_dir, report)
    check_schemas(docs, report)
    check_cross_refs(docs, report)
    return report.errors


def main() -> int:
    data_dir = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else ROOT / "data"
    errors = validate(data_dir)
    if len(sys.argv) <= 1:                                   # the real repo: every shipped art file needs a provenance line
        from tools.hl import provenance
        problems, stale = provenance.check()
        errors = errors + [f"provenance: {p}" for p in problems]
        for w in stale:
            print(f"provenance warning: {w} (tools/provenance rehash after a deliberate change)")
    for e in errors:
        print(e)
    counts = {f: len(list((data_dir / f).glob("*.yaml"))) for f in FOLDER_SCHEMA if f not in FOLDER_OF}
    summary = ", ".join(f"{n} {f}" for f, n in counts.items() if n)
    if errors:
        print(f"tools/validate: {len(errors)} error(s) in {summary or 'no files'}")
        return 1
    print(f"tools/validate: OK ({summary or 'no data yet'})")
    return 0


if __name__ == "__main__":
    sys.exit(main())
