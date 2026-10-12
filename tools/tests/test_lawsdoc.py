from tools.hl.lawsdoc import main, render
from tools.hl.validate import ROOT


def test_every_law_has_a_row():
    text = render()
    for p in (ROOT / "data" / "laws").glob("*.yaml"):
        assert f"`law.{p.stem}`" in text


def test_committed_doc_is_up_to_date():
    assert main(["--check"]) == 0
