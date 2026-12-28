"""Castle skulls: puts look.py's renders on the concept's night blue, with labels. uv run --python 3.12 --with pillow python sheets.py picturesdir"""
import os, sys, glob
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = sys.argv[1]; C = os.path.join(OUT, 'cells'); NIGHT, CREAM = (20, 27, 51, 255), (255, 233, 200, 255)
font = lambda n: ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', n)
def on(im, bg=NIGHT): b = Image.new('RGBA', im.size, bg); b.alpha_composite(im.convert('RGBA')); return b
def label(im, text, size=26): b = Image.new('RGBA', (im.width, im.height + size + 16), NIGHT); b.paste(im, (0, size + 16)); ImageDraw.Draw(b).text((12, 7), text, CREAM, font(size)); return b
def stack(ims):
    b = Image.new('RGBA', (max(i.width for i in ims), sum(i.height for i in ims)), NIGHT); y = 0
    for i in ims: b.paste(i, (0, y)); y += i.height
    return b
VIEWS = 'front, three-quarter, side, back, from below'
for f in sorted(glob.glob(os.path.join(C, '[1-6]_*.png'))):
    n = os.path.basename(f)[:-4]; text = n[2:].replace('_', ' ') + '   |   ' + ('front, turned right, turned left, side, from above' if 'worn' in n else VIEWS if 'pieces' not in n else 'four sides and below'); label(on(Image.open(f)), text).convert('RGB').save(os.path.join(OUT, n + '.png'))
# by shape alone: the two hats without colour, and small
h = Image.open(os.path.join(C, '1_hats_after.png')); g = on(h, (150, 150, 150, 255)).convert('L').convert('RGBA'); label(g, 'hats without colour').convert('RGB').save(os.path.join(OUT, '1_hats_no_colour.png'))
names = ['Chip', 'Grump', 'Candle', 'Curse', 'Stuffs', 'Chaos', 'Mask', 'Giant']; cells = [Image.open(os.path.join(C, 'family_%d.png' % i)).convert('RGBA') for i in range(8)]; S = cells[0].width
fam = Image.new('RGBA', (S * 4, (S + 50) * 2), NIGHT)
for i, (n, c) in enumerate(zip(names, cells)):
    x, y = i % 4 * S, i // 4 * (S + 50); fam.alpha_composite(c, (x, y)); d = ImageDraw.Draw(fam); w = d.textlength(n.upper(), font(34)); d.text((x + (S - w) / 2, y + S - 2), n.upper(), CREAM, font(34))
con = Image.open(os.path.join(HERE, '..', '..', '..', 'plan', 'art', 'Skulls', 'Skull-Family.png')).convert('RGBA'); con = con.resize((fam.width, round(con.height * fam.width / con.width)))
label(stack([con, label(fam, 'the models')]), 'the concept').convert('RGB').save(os.path.join(OUT, 'family.png'))
# far away: 72 pixels, on the dark room, on snow
small = [c.resize((72, 72), Image.LANCZOS) for c in cells]; far = Image.new('RGBA', (72 * 8, 144), NIGHT); far.paste((226, 236, 246, 255), (0, 72, 72 * 8, 144))
for i, c in enumerate(small): far.alpha_composite(c, (i * 72, 0)); far.alpha_composite(c, (i * 72, 72))
far.resize((far.width * 2, far.height * 2), Image.NEAREST).convert('RGB').save(os.path.join(OUT, 'family_small.png')); print('##', len(os.listdir(OUT)), 'files')
