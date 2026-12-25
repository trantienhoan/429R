"""The running Knight on the Back Road's sign: four small flat pictures, one after the other.
uv run --with pillow --python 3.12 python Tools/RoadArt/running_knight.py <out folder>"""
import math, sys, os
from PIL import Image, ImageDraw
OUT = sys.argv[1]; N = 256; K = 4; S = N * K
GOLD, LIGHT, DARK, RED = (255, 211, 77, 255), (255, 233, 160, 255), (7, 58, 39, 255), (201, 58, 44, 255)
def pic(phase):
    im = Image.new("RGBA", (S, S), (255, 211, 77, 0)); d = ImageDraw.Draw(im)
    def P(x, y): return (x * S, y * S)
    def limb(a, b, c, w, col):
        d.line([P(*a), P(*b), P(*c)], fill=col, width=int(w * S), joint="curve")
        for q in (a, b, c): r = w / 2; d.ellipse([*P(q[0] - r, q[1] - r), *P(q[0] + r, q[1] + r)], fill=col)
    bob = 0.018 * abs(math.sin(phase)); hip = (0.47, 0.60 - bob); neck = (0.55, 0.37 - bob)
    def leg(ph, col):
        s, c = math.sin(ph), math.cos(ph)
        knee = (hip[0] + 0.15 * s + 0.03, hip[1] + 0.14)
        lift = max(0, c) * 0.13
        foot = (knee[0] + (0.10 * s - 0.06 - lift), knee[1] + 0.15 - lift * 0.9)
        limb(hip, knee, foot, 0.085, col); d.line([P(*foot), P(foot[0] + 0.07, foot[1] + 0.005)], fill=col, width=int(0.075 * S)); r = .0375; d.ellipse([*P(foot[0] + .07 - r, foot[1] + .005 - r), *P(foot[0] + .07 + r, foot[1] + .005 + r)], fill=col)
    def arm(ph, col):
        s = math.sin(ph); sh = (neck[0] - 0.02, neck[1] + 0.07); el = (sh[0] - 0.05 + 0.10 * s, sh[1] + 0.12); hand = (el[0] + 0.13, el[1] - 0.05 - 0.06 * s)
        limb(sh, el, hand, 0.07, col)
    back = (201, 150, 40, 255)
    leg(phase + math.pi, back); arm(phase, back)
    # cape
    f = 0.03 * math.sin(phase * 2)
    d.polygon([P(neck[0] - 0.02, neck[1] + 0.02), P(neck[0] - 0.13, neck[1] + 0.05), P(0.20, 0.47 + f), P(0.15, 0.60 - f), P(0.27, 0.62 + f), P(hip[0] - 0.05, hip[1] - 0.02)], fill=RED)
    # body
    d.line([P(*neck), P(*hip)], fill=GOLD, width=int(0.17 * S)); r = .085
    for q in (neck, hip): d.ellipse([*P(q[0] - r, q[1] - r), *P(q[0] + r, q[1] + r)], fill=GOLD)
    d.line([P(hip[0] - .075, hip[1] - .03), P(hip[0] + .09, hip[1] - .01)], fill=DARK, width=int(.03 * S))
    leg(phase, GOLD); arm(phase + math.pi, LIGHT)
    # helmet, visor, plume
    h = (0.61, 0.235 - bob); r = 0.125
    d.polygon([P(h[0] - .03, h[1] - .10), P(h[0] - .16, h[1] - .17 + f), P(h[0] - .25, h[1] - .08 - f), P(h[0] - .13, h[1] - .06), P(h[0] - .10, h[1] - .02)], fill=RED)
    d.ellipse([*P(h[0] - r, h[1] - r), *P(h[0] + r, h[1] + r)], fill=GOLD)
    d.rounded_rectangle([*P(h[0] - r, h[1] - .01), *P(h[0] + r, h[1] + r + .01)], radius=int(.05 * S), fill=GOLD)
    d.rounded_rectangle([*P(h[0] - .005, h[1] - .025), *P(h[0] + r + .01, h[1] + .015)], radius=int(.018 * S), fill=DARK)
    for i in range(3): d.ellipse([*P(h[0] + .03 + i * .03, h[1] + .055), *P(h[0] + .046 + i * .03, h[1] + .071)], fill=DARK)
    return im.resize((N, N), Image.LANCZOS)
os.makedirs(OUT, exist_ok=True); sheet = Image.new("RGBA", (N * 4, N), DARK)
for i in range(4):
    p = pic(math.pi / 2 * i + 0.5); p.save(f"{OUT}/Running_Knight_{i}.png"); sheet.alpha_composite(p, (N * i, 0))
if len(sys.argv) > 2: sheet.save(sys.argv[2])
