"""Old and new side by side. uv run --python 3.12 --with pillow python sheet.py <out.jpg>"""
import os, sys
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); LAIR = os.path.join(HERE, '..', '..', '..', 'Assets', 'M_Textures', 'Lair'); P = 720; G = 24; T = 54
im = Image.new('RGB', (G * 4 + P * 2 + 150, G + (P + T) * 2 + 8), (30, 26, 38)); d = ImageDraw.Draw(im); font = ImageFont.load_default(26); small = ImageFont.load_default(17)
for r, (old, new, name) in enumerate((('Lair_Portrait_Room1', 'Winter_Portrait', 'Portrait'), ('Lair_Specimen_Card', 'Winter_Specimen_Card', 'Specimen card'))):
    a, b = Image.open(os.path.join(LAIR, old + '.png')).convert('RGB'), Image.open(os.path.join(HERE, new + '.png')).convert('RGB'); y = G + r * (P + T)
    for i, (q, t) in enumerate(((a, name + ' - today'), (b, name + ' - winter'))):
        x = G + i * (P + G); d.text((x, y), t, (240, 196, 110), font); im.paste(q.resize((P, P), Image.LANCZOS), (x, y + 40)); im.paste(q.resize((150, 150), Image.LANCZOS), (G * 3 + P * 2, y + 40 + i * 180))
    d.text((G * 3 + P * 2, y + 12), '150 px wide', (170, 165, 185), small)
im.save(sys.argv[1], quality=93)
