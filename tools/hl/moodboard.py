"""Mood board page (research/27 Day 41): docs/moodboard/index.html from the owner's own or CC0 photos.

Every image must have a line in docs/moodboard/sources.txt ("<file> | own / CC0 | source"); images without one,
or with any other licence, are refused (exit 1) so nothing unlicensed reaches the board.
"""
from __future__ import annotations

import html
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BOARD = ROOT / "docs/moodboard"
GROUPS = ["coast", "sanatorium", "rust", "fog", "light", "other"]
IMAGES = {".jpg", ".jpeg", ".png", ".webp"}
PALETTE = [("Amber safety", "#E8A33D"), ("Sodium", "#C97F2A"), ("Sea-glass", "#7FB8B0"), ("Sea-glass deep", "#2E5652"),
           ("Grey-blue", "#5B6670"), ("Slate", "#3B4248"), ("Bone", "#CFC6B4"), ("Rust", "#7A4A2E")]


def sources(board: Path) -> dict[str, tuple[str, str]]:
    out = {}
    f = board / "sources.txt"
    for line in (f.read_text().splitlines() if f.exists() else []):
        if line.strip() and not line.startswith("#"):
            parts = [p.strip() for p in line.split("|")]
            if len(parts) >= 3:
                out[parts[0]] = (parts[1], parts[2])
    return out


def build(board: Path = BOARD) -> tuple[str, list[str]]:
    src, problems, cards = sources(board), [], {g: [] for g in GROUPS}
    for img in sorted(p for p in board.iterdir() if p.suffix.lower() in IMAGES):
        lic = src.get(img.name)
        if lic is None or lic[0].lower() not in {"own", "cc0"}:
            problems.append(f"{img.name}: needs a sources.txt line with licence 'own' or 'CC0'")
            continue
        group = img.name.split("_", 1)[0] if img.name.split("_", 1)[0] in GROUPS else "other"
        cards[group].append(f'<figure><img src="{html.escape(img.name)}" loading="lazy" alt="">'
                            f'<figcaption>{html.escape(img.name)} · {html.escape(lic[0])} · {html.escape(lic[1])}</figcaption></figure>')
    swatches = "".join(f'<div class="sw"><span style="background:{c}"></span>{n}<br><code>{c}</code></div>' for n, c in PALETTE)
    sections = "".join(f"<h2>{g}</h2><div class=grid>{''.join(c)}</div>" for g, c in cards.items() if c) or \
        "<p>No photos yet: add your own or CC0 photos and list them in sources.txt.</p>"
    page = f"""<!doctype html><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1">
<title>Hollow Laws mood board</title>
<style>
:root{{--bg:#16191c;--fg:#d9d3c6;--muted:#8b949c}}
body{{margin:0;padding:16px;background:var(--bg);color:var(--fg);font:15px/1.5 system-ui,sans-serif}}
h1{{font-weight:600}} h2{{text-transform:capitalize;color:var(--muted);margin-top:32px}}
.grid{{display:grid;grid-template-columns:repeat(auto-fill,minmax(240px,1fr));gap:12px}}
figure{{margin:0}} img{{width:100%;aspect-ratio:4/3;object-fit:cover;border-radius:4px;filter:saturate(.8)}}
figcaption{{font-size:12px;color:var(--muted)}}
.pal{{display:flex;flex-wrap:wrap;gap:12px}} .sw{{font-size:12px}} .sw span{{display:block;width:72px;height:40px;border-radius:4px}}
</style>
<h1>Hollow Laws — mood board</h1>
<p>Analog Film Realism (docs/art-bible.md). Own or CC0 photos only.</p>
<div class=pal>{swatches}</div>{sections}
"""
    return page, problems


def main() -> int:
    page, problems = build()
    for p in problems:
        print("REFUSED:", p)
    (BOARD / "index.html").write_text(page)
    print(f"moodboard: {page.count('<figure>')} photos -> {BOARD / 'index.html'}")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
