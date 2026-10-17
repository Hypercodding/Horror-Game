"""Grid of the ph_contact.py tiles: tools/.venv/bin/python blender/scripts/harrow/ph_contact_sheet.py reports/screens/harrow_golden/props_scanned.jpg"""
import json, sys
from PIL import Image, ImageDraw, ImageFont
labels = json.load(open(str(__import__("pathlib").Path(__file__).resolve().parents[3] / "builds/assets/ph_contact/labels.json")))
cols = 6; T = 420; H = 26
rows = (len(labels) + cols - 1) // cols
sheet = Image.new("RGB", (cols * T, rows * (T + H) + 40), (24, 23, 22))
d = ImageDraw.Draw(sheet)
try: font = ImageFont.truetype("/System/Library/Fonts/Supplemental/Arial.ttf", 15); big = ImageFont.truetype("/System/Library/Fonts/Supplemental/Arial.ttf", 20)
except Exception: font = big = ImageFont.load_default()
d.text((10, 8), "Harrow Court: Poly Haven CC0 pieces (SM_Ph*), game textures (albedo+AO, normal, metallic/smoothness), LOD0", fill=(230, 225, 215), font=big)
for i, (f, l) in enumerate(labels):
    x, y = (i % cols) * T, 40 + (i // cols) * (T + H)
    sheet.paste(Image.open(f).convert("RGB"), (x, y))
    d.text((x + 6, y + T + 4), l, fill=(220, 215, 200), font=font)
sheet.save(sys.argv[1], quality=88)
