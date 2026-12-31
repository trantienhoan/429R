"""Web balls, the paint: one 256 x 256 picture for every mesh (and the same one in the bees' violet). Broad flat colours with
soft gradients; every island is painted 4 texels past its edges, so mip maps don't bleed.
Places are texels from the picture's top left corner."""
import math, struct, zlib
import numpy as np
SIZE, FINE = 256, 4
def rgb(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)]) / 255
WHITE = dict(edge='#F7FAFF', main='#DCE7FF', main_2='#CDDBFE', main_3='#B9CBFA', turned='#A6BDF6', turned_2='#97AFF0', fold='#788BD5', panel='#A9BFF7',
             gap_rim='#3E4584', gap='#30356D', gap_deep='#252957', deep='#151933', eye='#FFAC25', eye_mid='#FFF3AB')
POISON = dict(edge='#F0DBFF', main='#C598F5', main_2='#B98BF2', main_3='#AC7DEA', turned='#A273E4', turned_2='#9466D8', fold='#7446B4', panel='#9A69DE',
              gap_rim='#54307A', gap='#432364', gap_deep='#331A4E', deep='#1D0E30', eye='#FFAC25', eye_mid='#FFF3AB')
# x, y, wide, high
PANEL = (4, 4, 128, 72)
MAIN, MAIN_2 = (140, 4, 112, 32), (140, 44, 112, 32)
TURNED, TURNED_2 = (4, 84, 120, 32), (132, 84, 120, 32)
STEP, PIT, DEEP = (4, 132, 56, 24), (68, 132, 88, 48), (164, 132, 88, 48)
EYE, TAIL = (4, 172, 56, 56), (68, 188, 88, 32)
SILK = {'main': (MAIN, MAIN_2), 'turned': (TURNED, TURNED_2)}


def uv(cell, u, v):
    """A place in a cell, 0..1 from its left and from its top, as a UV."""
    x, y, w, h = cell; return ((x + u * w) / SIZE, 1 - (y + v * h) / SIZE)


def soft(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * np.asarray(t)[..., None]


def paint(colours, panel):
    """panel: what lies on the emblem's piece of the band, from build.py: its middle and the edges round it, in texels."""
    C = {k: rgb(v) for k, v in colours.items()}; n = SIZE * FINE; img = np.zeros((n, n, 3)); img[:] = C['gap']
    yy, xx = (np.mgrid[0:n, 0:n] + .5) / FINE
    def cell(c, colour):
        x, y, w, h = c; m = (xx > x - 4) & (xx < x + w + 4) & (yy > y - 4) & (yy < y + h + 4)
        X, Y = np.clip(xx[m] - x, 0, w), np.clip(yy[m] - y, 0, h); img[m] = colour(X, Y, w, h)
    def silk(tone, shade, rim):
        def colour(X, Y, w, h):
            c = mix(C[tone], C[shade], soft(0, 1, Y / h) * .55)                          # a broad gradient across
            end = 1 - soft(3, 17, np.minimum(X, w - X)); c = mix(c, C['fold'], end * .9)  # in the shade of the wrap over it
            side = 1 - soft(2.6, 4.2, np.minimum(Y, h - Y)); return mix(c, rim, side * (1 - end * .75))
        return colour
    cell(MAIN, silk('main', 'main_2', C['edge'])); cell(MAIN_2, silk('main_2', 'main_3', C['edge']))
    cell(TURNED, silk('turned', 'turned_2', C['main'])); cell(TURNED_2, silk('turned_2', 'fold', C['main_2']))
    cell(STEP, lambda X, Y, w, h: mix(mix(C['edge'], C['turned'], soft(.2, .6, Y / h)), C['fold'], soft(.5, .95, Y / h)))
    cell(PIT, lambda X, Y, w, h: mix(mix(C['gap_rim'], C['gap'], soft(0, .45, Y / h)), C['gap_deep'], soft(.45, 1, Y / h)))
    cell(DEEP, lambda X, Y, w, h: mix(C['gap_deep'], C['deep'], soft(0, .5, Y / h)))
    def eye(X, Y, w, h):
        r = np.hypot(X - w / 2, Y - h / 2) / (w / 2); return mix(C['eye_mid'], C['eye'], soft(.2, .6, r))
    cell(EYE, eye)
    cell(TAIL, lambda X, Y, w, h: mix(mix(C['main_2'], C['main'], X / w), C['edge'], soft(.62, .95, X / w)))
    # the emblem's piece of the band
    x, y, w, h = PANEL; m = (xx > x - 4) & (xx < x + w + 4) & (yy > y - 4) & (yy < y + h + 4); P = np.stack([xx[m], yy[m]], -1)
    def near(a, b):
        a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; t = np.clip(((P - a) @ d) / max(d @ d, 1e-9), 0, 1); return np.linalg.norm(P - a - t[:, None] * d, axis=1)
    mid, size = np.array(panel['middle']), panel['radius']; r = np.linalg.norm(P - mid, axis=1) / size
    c = mix(C['panel'], C['main_2'], soft(.95, 1.75, r))
    for a, b in panel['under']: c = mix(c, C['fold'], (1 - soft(2, 11, near(a, b))) * .9)
    for a, b in panel['edges']: c = mix(c, C['edge'], 1 - soft(2.4, 3.8, near(a, b)))
    web = np.full(len(P), 9e9); turn = panel['turn']
    at = lambda k, q: mid + size * q * np.array([math.sin(math.radians(turn + 60 * k)), -math.cos(math.radians(turn + 60 * k))])
    for k in range(6):
        web = np.minimum(web, near(mid, at(k, 1)))
        for q in (.42, .78):
            sag = at(k + .5, q * .74); web = np.minimum(web, np.minimum(near(at(k, q), sag), near(sag, at(k + 1, q))))
    img[m] = mix(c, C['edge'], 1 - soft(1.35, 2.15, web))
    return img.reshape(SIZE, FINE, SIZE, FINE, 3).mean((1, 3))


def save(img, path):
    """An 8-bit RGB PNG (no alpha), the numbers as they are: sRGB."""
    d = (np.clip(img, 0, 1) * 255 + .5).astype(np.uint8); raw = b''.join(b'\0' + row.tobytes() for row in d)
    def chunk(k, b): return struct.pack('>I', len(b)) + k + b + struct.pack('>I', zlib.crc32(k + b))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', SIZE, SIZE, 8, 2, 0, 0, 0)) + chunk(b'sRGB', b'\0') + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))
