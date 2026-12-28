"""The flat mark, large, and at thumbnail sizes on brown, pumpkin and snow. python -I preview.py <out.png>"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import skull as K


def mark(px, back, look='brown', reach=1.25):
    n = px * 3; g = (np.arange(n) + .5) / n * 2 - 1; u, v = np.meshgrid(g * reach, -g * reach); base = np.zeros((n, n, 3)) + np.array(back) / 255
    rng = np.random.default_rng(4); grain = np.asarray(Image.fromarray((rng.random((9, 9)) * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), float) / 255
    return Image.fromarray((K.paint(u, v, base, .006, K.LOOKS[look], grain)[0] * 255).astype(np.uint8)).resize((px, px), Image.LANCZOS)


if __name__ == '__main__':
    B = {'brown': (74, 40, 22), 'pumpkin': (240, 124, 34), 'snow': (232, 236, 252)}
    W = Image.new('RGB', (1620, 760), (70, 70, 70)); W.paste(mark(620, B['brown']), (10, 10)); x = 640
    W.paste(mark(300, B['pumpkin']), (x, 10)); W.paste(mark(300, B['snow']), (x + 310, 10)); W.paste(mark(300, (226, 222, 214), 'white'), (x + 620, 10)); y = 330
    for back in ('brown', 'pumpkin', 'snow'):
        xx = x
        for s in (128, 64, 32, 20): W.paste(mark(s, B[back]), (xx, y)); xx += s + 12
        small = mark(32, B[back]).resize((128, 128), Image.NEAREST); W.paste(small, (xx + 20, y)); W.paste(mark(20, B[back]).resize((128, 128), Image.NEAREST), (xx + 170, y)); y += 140
    W.save(sys.argv[1])
