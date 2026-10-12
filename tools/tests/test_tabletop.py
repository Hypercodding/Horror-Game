import re

import yaml

from tools.hl.tabletop import OUT, Kit, main, render_all
from tools.hl.validate import ROOT


def test_every_law_has_keeper_rules_and_a_card():
    kit = Kit()
    pages = render_all(kit)
    for lid in kit.body["law_pool"]:
        assert kit.laws[lid]["name"] in pages["law_cards.html"]
        rule = kit.rules[lid]
        assert rule["rule"] and rule["say"]
        has_witness = any(c["type"] == "behaviour" for c in kit.laws[lid]["clues"])
        assert has_witness == ("witness" in rule), f"{lid}: witness text must exist exactly when the Law has a behaviour clue"


def test_every_clue_is_printed_once_with_a_unique_code():
    kit = Kit()
    cards = render_all(kit)["clue_cards.html"]
    clues = [c for p in (ROOT / "data" / "laws").glob("*.yaml") for c in yaml.safe_load(p.read_text())["clues"]]
    codes = re.findall(r"Clue (C\d\d)", cards)
    assert len(codes) == len(set(codes)) == len(clues)


def test_rules_fit_on_two_pages_and_feedback_has_f1_to_f5():
    pages = render_all(Kit())
    assert pages["rules.html"].count('class="page"') == 2
    for q in ("F1", "F2", "F3", "F4", "F5"):
        assert f"<th>{q}</th>" in pages["feedback.html"] or f'<th style="width:9mm">{q}</th>' in pages["feedback.html"]


def test_backstage_shafts_stay_off_the_public_map():
    pages = render_all(Kit())
    assert "Backstage" not in pages["map.html"] and "Backstage shafts" in pages["keeper_sheet.html"]


def test_committed_kit_is_up_to_date():
    assert (OUT / "results.md").exists()
    assert main(["--check"]) == 0
