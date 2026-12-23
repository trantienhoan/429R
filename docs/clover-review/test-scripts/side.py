# usage: side.py OUT LEFT RIGHT [LABEL_LEFT] [LABEL_RIGHT] - two pictures side by side at the same height, labelled
import sys
from PIL import Image, ImageDraw, ImageFont
out, a, b = sys.argv[1:4]
la = sys.argv[4] if len(sys.argv) > 4 else 'left'
lb = sys.argv[5] if len(sys.argv) > 5 else 'right'
A = Image.open(a).convert('RGB'); B = Image.open(b).convert('RGB')
H = 720
A = A.resize((round(A.width * H / A.height), H)); B = B.resize((round(B.width * H / B.height), H))
pad, top = 16, 44
img = Image.new('RGB', (A.width + B.width + pad * 3, H + top + pad), (24, 24, 28))
img.paste(A, (pad, top)); img.paste(B, (A.width + pad * 2, top))
d = ImageDraw.Draw(img)
try: f = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 24)
except Exception: f = ImageFont.load_default()
d.text((pad, 10), la, fill=(240, 240, 240), font=f); d.text((A.width + pad * 2, 10), lb, fill=(240, 240, 240), font=f)
img.save(out)
print(out, img.size)
