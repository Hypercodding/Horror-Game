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
    # the kit is Hollow Laws on paper: the Matron's Laws (the Echo's, Tomorrow's Files, are not in it)
    pool = set(kit.body["law_pool"])
    clues = [c for p in (ROOT / "data" / "laws").glob("*.yaml") for d in [yaml.safe_load(p.read_text())]
             if d["id"] in pool for c in d["clues"]]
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


def test_public_cards_do_not_link_items_to_laws():
    # v1 playtest: "Binds with <component>" on public Law cards let Wardens name Laws without deducing them
    pages = render_all(Kit())
    for name in ("law_cards.html", "tokens.html", "map.html", "rules.html"):
        assert "Binds with" not in pages[name]
    assert "component — face down" not in pages["tokens.html"]


def test_start_clue_marker_is_never_a_witness_card():
    kit = Kit()
    sheet = render_all(kit)["keeper_sheet.html"]
    for lid in kit.law_ids:
        start = kit.start_clue(lid)
        assert start["type"] != "behaviour"
        assert f"{kit.clue_codes[start['id']]} ◆" in sheet
    assert "(W) ◆" not in sheet


def test_every_law_has_a_rite_and_rulings_page_exists():
    kit = Kit()
    pages = render_all(kit)
    for lid in kit.law_ids:
        assert kit.rules[lid]["rite"] and kit.rules[lid]["rite"].split(" ")[0] in pages["law_cards.html"]
    assert "Rulings" in pages["rulings.html"]


TELL_WORDS = r"\b(breath\w*|footsteps?|footprints?|wet|drip\w*|water|light\w*|dim\w*|flames?|candles?|mirrors?|voices?|whisper\w*|call\w*|count\w*|bells?|ring\w*|scrap\w*|shift\w*|turn\w*|moved?|closer|stone|fog)\b"


def test_atmosphere_never_sounds_like_a_law_tell():
    # v2 playtest: Keepers' scripted atmosphere ("wet footprints", "lights dim", "a slow, wet breath") read as Law tells
    import re

    from tools.hl.tabletop import ROOM_LINES

    kit = Kit()
    lines = list(ROOM_LINES.values()) + [kit.body["tells"][k] for k in ("far_audio", "near_audio", "approach_visual")]
    offenders = [ln for ln in lines if re.search(TELL_WORDS, ln, re.I)]
    assert not offenders, offenders


def test_each_omen_fits_at_least_two_hideable_laws():
    kit = Kit()
    hideable = [l for l in kit.law_ids if kit.laws[l]["visibility"] != "discoverable"]
    for lid in hideable:
        omen = kit.laws[lid]["late_tell"]
        sharing = [o for o in hideable if kit.laws[o]["late_tell"] == omen]
        assert len(sharing) >= 2, f"{lid}: omen names it outright"
