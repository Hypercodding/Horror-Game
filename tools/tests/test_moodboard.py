from PIL import Image  # noqa: F401  (matplotlib pulls in Pillow)

from tools.hl.moodboard import build


def png(path):
    Image.new("RGB", (4, 4)).save(path)


def test_only_own_or_cc0_photos_reach_the_board(tmp_path):
    png(tmp_path / "fog_pier.png")
    png(tmp_path / "rust_rail.png")
    png(tmp_path / "game_screenshot.png")
    (tmp_path / "sources.txt").write_text("fog_pier.png | own | Pier at dawn\nrust_rail.png | CC0 | Wikimedia\ngame_screenshot.png | fair use | x\n")
    page, problems = build(tmp_path)
    assert 'src="fog_pier.png"' in page and 'src="rust_rail.png"' in page
    assert "game_screenshot.png" not in page
    assert len(problems) == 1


def test_unlisted_photo_is_refused(tmp_path):
    png(tmp_path / "coast_cliff.jpg")
    page, problems = build(tmp_path)
    assert problems and "<figure>" not in page
