"""Every spoken line of the Tomorrow's Files cases, with the stable id its recorded voice is keyed to.

    tools/voice_lines                 # JSON Lines on stdout, one spoken line each
    tools/voice_lines --tsv           # the same as tab-separated columns (id, speaker, person, kind, text, action)
    tools/voice_lines --cast          # who speaks: person id, name, the case's voice note

Ids come from the data (data/scenarios/<case>.yaml, <case>_text.yaml, <case>_leads.yaml):
  dlg.<who>.<line>            a person's dialogue line (its `action` is a delivery note, never shown)
  dlg.<who>.<line>.<choice>   their reply to that choice (both ids are in the data, so the pair is stable)
  say.<who>.notice<n>         what they say on noticing you;  say.harker.hunt<n>, say.harker.caught: the hunt
  say.<intervention>.<nn>     a line of an intervention (said by "You" or a person); .release when it ends early
  hint.<case>.<lead>.<src><level>  the porter's stuck nudges (near: his own words; phone: a message he passes on)
  call.<case>.<call>.<nn>, vm.<case>.<outcome>.<nn>  the office phone (the sister, Ade, Mrs Rook, Harker...)
Sounds and narration (who "") have no voice and are not listed. tools/tests/test_voice_lines.py checks every spoken
line has an id and no id is used twice.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parents[2]


def _load(path: Path):
    return yaml.safe_load(path.read_text()) if path.exists() else None


def lines(data_dir: Path = ROOT / "data") -> list[dict]:
    out: list[dict] = []
    scen = data_dir / "scenarios"
    for case_path in sorted(scen.glob("*.yaml")):
        if case_path.name.endswith(("_text.yaml", "_unease.yaml", "_leads.yaml")):
            continue
        case = _load(case_path) or {}
        cid = case.get("id", "")
        names = {p.get("name"): p.get("id") for p in case.get("people", []) or []}

        def add(lid, speaker, person, kind, text, action=None, where=case_path.name):
            out.append({"id": lid, "case": cid, "speaker": speaker, "person": person or "", "kind": kind,
                        "text": text, "action": action or "", "file": f"data/scenarios/{where}"})

        for p in case.get("people", []) or []:
            pid, name = p.get("id"), p.get("name")
            for d in p.get("dialogue", []) or []:
                add(d.get("id"), name, pid, "line", d.get("line"), d.get("action"))
                for c in d.get("choices", []) or []:
                    if c.get("reply"):
                        add(f"{d.get('id')}.{c.get('id')}", name, pid, "reply", c["reply"])
            for n in p.get("on_notice", []) or []:
                if n.get("says"):
                    add(n.get("id"), name, pid, "notice", n["says"], n.get("action"))
            h = p.get("hunt") or {}
            for x in h.get("says", []) or []:
                add(x.get("id") if isinstance(x, dict) else None, name, pid, "hunt", x.get("text") if isinstance(x, dict) else x)
            c = h.get("on_catch_says")
            if c:
                add(c.get("id") if isinstance(c, dict) else None, name, pid, "hunt", c.get("text") if isinstance(c, dict) else c)
        for iv in case.get("interventions", []) or []:
            for ln in (iv.get("lines", []) or []) + ([iv["release_line"]] if iv.get("release_line") else []):
                if ln.get("who"):
                    add(ln.get("id"), ln["who"], names.get(ln["who"]) or ("player" if ln["who"] == "You" else ""), "intervention", ln.get("text"))
        for ln in case.get("understood", []) or []:
            if ln.get("who"):
                add(ln.get("id"), ln["who"], names.get(ln["who"]), "understood", ln.get("text"))

        text = _load(scen / case_path.name.replace(".yaml", "_text.yaml")) or {}
        for call in text.get("calls", []) or []:
            for ln in call.get("lines", []) or []:
                if ln.get("who"):
                    add(ln.get("id"), ln["who"], names.get(ln["who"]), call.get("kind", "call"), ln.get("text"),
                        where=case_path.name.replace(".yaml", "_text.yaml"))

        leads = _load(scen / case_path.name.replace(".yaml", "_leads.yaml")) or {}
        nudger = (leads.get("stuck") or {}).get("person")
        nudger_name = next((p.get("name") for p in case.get("people", []) or [] if p.get("id") == nudger), "")
        for lead in leads.get("leads", []) or []:
            for h in lead.get("hints", []) or []:
                add(h.get("id"), nudger_name, nudger, "hint_" + h.get("source", ""), h.get("text"),
                    "calls it up the stairwell from the lobby" if h.get("source") == "phone" else "says it to you",
                    where=case_path.name.replace(".yaml", "_leads.yaml"))
    return out


def cast(data_dir: Path = ROOT / "data") -> list[dict]:
    res = []
    for case_path in sorted((data_dir / "scenarios").glob("*.yaml")):
        if case_path.name.endswith(("_text.yaml", "_unease.yaml", "_leads.yaml")):
            continue
        for p in (_load(case_path) or {}).get("people", []) or []:
            res.append({"person": p.get("id"), "name": p.get("name"), "voice": p.get("voice", "")})
    return res


def main(argv: list[str]) -> int:
    if "--cast" in argv:
        for c in cast():
            print(json.dumps(c, ensure_ascii=False))
        return 0
    rows = lines()
    if "--tsv" in argv:
        print("id\tspeaker\tperson\tkind\ttext\taction")
        for r in rows:
            print("\t".join(str(r[k]).replace("\t", " ") for k in ("id", "speaker", "person", "kind", "text", "action")))
    else:
        for r in rows:
            print(json.dumps(r, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
