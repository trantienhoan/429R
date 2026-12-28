"""Castle skulls: paints the family's one texture (512) and its glow. uv run --python 3.12 --with numpy --with pillow python paint.py
Colours: plan/art/Skulls/README.md. Places: layout.py."""
import os, numpy as np
from PIL import Image
import layout as L
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'Textures'); os.makedirs(OUT, exist_ok=True)
S = 2; N = L.N * S
def hx(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float) / 255
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): t = np.asarray(t); return a + (b - a) * (t[..., None] if t.ndim else t)
rng = np.random.default_rng(429)
C = np.zeros((N, N, 3)) + hx('#C9935F'); G = np.zeros((N, N, 3))
PAD = 3
def cell(r):
    """The cell with its margin: slices, and 0-1 across and down (0 and 1 sit on the cell's own edges)."""
    x, y, w, h = r; X0, Y0, X1, Y1 = (x - PAD) * S, (y - PAD) * S, (x + w + PAD) * S, (y + h + PAD) * S
    yy, xx = np.mgrid[Y0:Y1, X0:X1].astype(float); return (slice(Y0, Y1), slice(X0, X1)), np.clip(((xx + .5) / S - x) / w, 0, 1), np.clip(((yy + .5) / S - y) / h, 0, 1)
def soft(shape, ny, nx, amount):
    g = rng.random((ny + 2, nx + 2)) - .5; h, w = shape; v = np.linspace(0, ny, h, endpoint=False); u = np.linspace(0, nx, w, endpoint=False); vi, ui = v.astype(int), u.astype(int)
    vf = (v - vi)[:, None]; uf = (u - ui)[None]; vf = vf * vf * (3 - 2 * vf); uf = uf * uf * (3 - 2 * uf)
    return 1 + amount * 2 * ((g[vi][:, ui] * (1 - uf) + g[vi][:, ui + 1] * uf) * (1 - vf) + (g[vi + 1][:, ui] * (1 - uf) + g[vi + 1][:, ui + 1] * uf) * vf)
def ramp(name, stops, glow=None, brush=0.0):
    at, u, v = cell(L.RAMPS[name]); ts = [t for t, _ in stops]; cs = np.array([hx(c) if isinstance(c, str) else c for _, c in stops])
    c = np.dstack([np.interp(v, ts, cs[:, i]) for i in range(3)])
    if brush: c = c * soft(v.shape, 7, 4, brush)[..., None]
    C[at] = np.clip(c, 0, 1)
    if glow is not None: G[at] = np.clip(c * np.interp(v, *zip(*glow))[..., None], 0, 1)
BONE, SHADE, SOCKET, DEEP = '#FFE2B5', '#BD865A', '#49304A', '#27192C'
ramp('bone', [(0, '#FFEBC8'), (.30, BONE), (.62, '#EDC08D'), (1, SHADE)], brush=.022)
ramp('edge', [(0, '#FFF0D3'), (.4, '#FFE6BD'), (.75, '#F1C693'), (1, '#C99263')])
ramp('rim', [(0, '#FFF0D2'), (.5, '#F3CD9C'), (1, '#CC9566')])
ramp('wall', [(0, '#C48D60'), (.16, '#A26F50'), (.42, '#5C3B40'), (.72, '#36223A'), (1, DEEP)])
ramp('notch', [(0, '#7A4F42'), (.5, '#432C37'), (1, DEEP)])
ramp('blue', [(0, '#6C8CE4'), (.30, '#5877D3'), (.62, '#4461B8'), (1, '#30468F')], brush=.022)
ramp('blue_edge', [(0, '#86A3F2'), (.4, '#6E8CE4'), (.75, '#5270C9'), (1, '#3A539F')])
ramp('blue_rim', [(0, '#89A5F4'), (.5, '#5F7DD8'), (1, '#3E57A6')])
ramp('blue_wall', [(0, '#3C55A4'), (.16, '#30448A'), (.42, '#2B2C57'), (.72, '#28203A'), (1, DEEP)])
ramp('blue_notch', [(0, '#2D3C78'), (.5, '#26264C'), (1, DEEP)])
ramp('wax', [(0, '#FFD98A'), (.35, '#FFC565'), (.7, '#F5A93F'), (1, '#D98A2E')], brush=.015)
ramp('wax_edge', [(0, '#FFF2C4'), (.5, '#FFDB93'), (1, '#F0AE4C')])
ramp('purple', [(0, '#C489F4'), (.35, '#A862E0'), (.7, '#8F43CE'), (1, '#6B2FA3')], brush=.015)
ramp('purple_edge', [(0, '#E9C2FF'), (.5, '#CB92F6'), (1, '#9A54D6')])
ramp('raw', [(0, '#F1C38D'), (.5, '#D9A06C'), (1, '#A8724C')], brush=.05)                # broken bone: the tan inside
ramp('raw_edge', [(0, '#FFF1D4'), (.5, '#F6D2A2'), (1, '#D29C6C')])
ramp('inside', [(0, '#C9966A'), (.5, '#A87553'), (1, '#7C5240')], brush=.03)               # the back of a mask
ramp('violet_wall', [(0, '#C18AD0'), (.16, '#8A4FB8'), (.45, '#5A2A92'), (1, '#8F43CE')], glow=[(0, 0), (.16, .02), (.45, .14), (1, .55)])
ramp('inlay', [(0, '#B45CF0'), (.5, '#8F43CE'), (1, '#7A2FC0')], glow=[(0, .55), (1, .40)])
ramp('crack', [(0, '#DDAA78'), (.5, '#8E5F63'), (1, '#4E2374')])
ramp('wick', [(0, '#6B4433'), (1, '#3A2430')])
# socket ends: dark, a breath of plum low in the middle; the giant's: violet light lying at the bottom
at, u, v = cell(L.PATCHES['cap']); d = np.hypot((u - .5) * 1.15, v - .66) / .62; C[at] = mix(mix(np.broadcast_to(hx(DEEP), u.shape + (3,)), hx(SOCKET), 1 - ss(.0, 1.0, d)), hx('#1E1322'), .55 * (1 - ss(.0, .34, v)))
at, u, v = cell(L.PATCHES['cap_violet']); d = np.hypot((u - .5) * .92, (v - 1.02) * 1.0); k = 1 - ss(.02, .98, d)
c = mix(mix(np.broadcast_to(hx('#2A1440'), u.shape + (3,)), hx('#8F43CE'), ss(.05, .55, k)), hx('#E9B4FF'), ss(.55, 1.0, k)); C[at] = c; G[at] = c * (.10 + 1.0 * k ** 1.3)[..., None]
at, u, v = cell(L.PATCHES['frame']); C[at] = mix(np.broadcast_to(hx('#2F4391'), u.shape + (3,)), hx('#1F2D68'), v)
for r, top, foot, g in zip(L.GEM, ('#D3FDFF', '#7DF4FF', '#48EFFA', '#22BFE0'), ('#8CF6FF', '#48EFFA', '#25CBEA', '#1593C4'), (.55, .48, .42, .34)):
    at, u, v = cell(r); c = mix(np.broadcast_to(hx(top), u.shape + (3,)), hx(foot), v); C[at] = c; G[at] = c * g
at, u, v = cell(L.EYE); d = np.hypot((u - .5) / .5, (v - .5) / .5); c = mix(mix(np.broadcast_to(hx('#F3D2FF'), u.shape + (3,)), hx('#C06BF5'), ss(.25, .55, d)), hx('#6B2FA3'), ss(.55, .95, d)); C[at] = c; G[at] = c * (1 - .7 * ss(.4, 1, d))[..., None]
# a breath of the colour itself, as the barrels (and the old bone) have it for the dark rooms
lin = lambda c: np.clip(c, 0, 1) ** 2.2
G = np.clip(lin(G) + .11 * lin(C), 0, 1) ** (1 / 2.2)
def save(a, name): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).resize((L.N, L.N), Image.BOX).save(os.path.join(OUT, name)); print('##', name)
save(C, 'Castle_Skulls.png'); save(G, 'Castle_Skulls_Glow.png')
