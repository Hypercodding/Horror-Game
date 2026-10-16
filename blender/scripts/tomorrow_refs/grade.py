"""Film grade for the reference renders: the game's chosen look (tools/hl/lookdev.py grade_ac), then JPG 85.

    tools/.venv/bin/python blender/scripts/tomorrow_refs/grade.py in.png out.jpg
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT))
from tools.hl.lookdev import grade_ac, load  # noqa: E402


def main(src: str, dst: str) -> int:
    a = load(Path(src))
    out = grade_ac(a, seed=1964)
    img = Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8))
    img.save(dst, quality=85, subsampling=0, optimize=True)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1], sys.argv[2]))
