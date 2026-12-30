"""The paper boxes and the candy box: whole, the clean lid and body the Spitter Box opens, and the torn pieces."""
from kit import *

CARD = .0045                # how thick torn card looks, in metres of the model


class Box:
    """One box in its model's own metres; SCALE = the prefab's, so tape and stamps come out the same size on every box."""
    def __init__(s, name, lid, body, scale, tone, lid_tone=None):
        s.name, s.scale, s.tone, s.lid_tone = name, scale, tone, lid_tone or tone
        (s.lx, s.lz, s.ly0, s.ly1), (s.bx, s.bz, s.by0, s.by1) = lid, body
        s.top, s.skirts, s.walls = [], {}, {}      # marks: share of the side

    # A length in the room -> a share of a side.
    def w(s, metres, side): return metres / ((2 * s.lz * s.scale[2]) if side in ('+x', '-x') else (2 * s.lx * s.scale[0]))
    def h(s, metres, y0, y1): return metres / ((y1 - y0) * s.scale[1])

    # ---- the clean parts
    def frame(s, side, x, z, y0, y1):
        up = V(0, y1 - y0, 0)
        return {'+x': (V(x, y0, -z), V(0, 0, 2 * z), up, V(1, 0, 0)), '-x': (V(-x, y0, z), V(0, 0, -2 * z), up, V(-1, 0, 0)),
                '+z': (V(x, y0, z), V(-2 * x, 0, 0), up, V(0, 0, 1)), '-z': (V(-x, y0, -z), V(2 * x, 0, 0), up, V(0, 0, -1))}[side]

    SIDES = ('+x', '-x', '+z', '-z')
    def cells(s):
        jade = s.lid_tone == 'jade'
        return dict(top=s.lid_tone + '_top', skirt=s.lid_tone + '_skirt', side='stripes' if s.tone == 'stripes' else s.tone + '_side', inside='cream_in' if s.tone == 'stripes' else s.tone + '_in')

    def whole(s):
        m, c = Model(), s.cells()
        side(m, V(-s.lx, s.ly1, -s.lz), V(2 * s.lx, 0, 0), V(0, 0, 2 * s.lz), c['top'], marks=s.top, out=(0, 1, 0))
        for k in s.SIDES:
            O, U, W, N = s.frame(k, s.lx, s.lz, s.ly0, s.ly1); side(m, O, U, W, c['skirt'], marks=s.skirts.get(k, ()), out=N)
            # The body goes on behind the lid: only what shows is drawn.
            O, U, W, N = s.frame(k, s.bx, s.bz, s.by0, s.ly0); share = (s.ly0 - s.by0) / (s.by1 - s.by0)
            side(m, O, U, W, c['side'], marks=[(a, b / share, e, min(1, f / share), g, t) for a, b, e, f, g, t in s.walls.get(k, ()) if b < share], out=N, span=(0, 0, 1, share))
        s.under(m, c); s.foot(m, c)
        return m

    def under(s, m, c):
        """The ring under the lid's edge."""
        o, i, y = (s.lx, s.lz), (s.bx, s.bz), s.ly0
        oc = [V(o[0], y, o[1]), V(-o[0], y, o[1]), V(-o[0], y, -o[1]), V(o[0], y, -o[1])]; ic = [V(i[0], y, i[1]), V(-i[0], y, i[1]), V(-i[0], y, -i[1]), V(i[0], y, -i[1])]
        for k in range(4):
            j = (k + 1) % 4; m.face([oc[k], oc[j], ic[j], ic[k]], [layout.uv(c['inside'], .5, .25)] * 4, (0, -1, 0))

    def foot(s, m, c): side(m, V(-s.bx, s.by0, -s.bz), V(2 * s.bx, 0, 0), V(0, 0, 2 * s.bz), c['side'] if c['side'] != 'stripes' else 'cream_in', out=(0, -1, 0), span=(.1, .1, .9, .3))

    # ---- lid and body, clean or torn
    def lid(s, torn):
        m, c, t = Model(), s.cells(), CARD
        # A tear runs in from the +z edge, and one corner of the lid is gone.
        a, b = (.50, .73) if torn else (0, 0)
        top = [(0, 0), (.80, 0), (.86, .10), (1, .13), (1, 1), (b, 1), (.665, .80), (.70, .70), (.60, .60), (.565, .78), (a, 1), (0, 1)] if torn else RECT
        edge = (lambda p, q: not (p[1] == q[1] and p[1] in (0, 1)) and not (p[0] == q[0] and p[0] in (0, 1))) if torn else (lambda p, q: False)
        board(m, V(-s.lx, s.ly1, -s.lz), V(2 * s.lx, 0, 0), V(0, 0, 2 * s.lz), c['top'], c['inside'], t, (0, 1, 0), top, s.top, edge, )
        low = lambda p, q: p[1] == q[1] == 0 or not (p[1] == q[1] or (p[0] == q[0] and p[0] in (0, 1)))
        for k in s.SIDES:
            O, U, W, N = s.frame(k, s.lx, s.lz, s.ly0, s.ly1)
            polys = [RECT]
            if torn and k == '+z': polys = [[(0, 0), (1 - b - .02, .12), (1 - b, 1), (0, 1)], [(1 - a + .04, 0), (1, 0), (1, 1), (1 - a, 1)]]       # (u runs against x here)
            if torn and k == '+x': polys = [[(.13, 1), (.19, .30), (.27, 0), (1, 0), (1, 1)]]
            if torn and k == '-z': polys = [[(0, 0), (.70, 0), (.755, .45), (.80, 1), (0, 1)]]
            for p in polys: board(m, O, U, W, c['skirt'], c['inside'], t, N, p, s.skirts.get(k, ()), low)
        return m

    def body(s, torn):
        m, c, t = Model(), s.cells(), CARD
        rims = {'+x': [(0, 0), (1, 0), (1, .55), (.93, .70), (.84, .66), (.74, .97), (.60, .90), (.50, 1), (.30, .93), (.18, 1), (0, .82)],
                '-x': [(0, 0), (1, 0), (1, .96), (.80, 1), (.66, .80), (.52, .88), (.40, .58), (.30, .74), (.17, .70), (0, .98)],
                '+z': [(0, 0), (1, 0), (1, .82), (.80, 1), (.55, .93), (.42, .99), (.27, .72), (.12, .78), (0, .55)],
                '-z': [(0, 0), (1, 0), (1, .55), (.86, .45), (.72, .82), (.50, .78), (.33, 1), (.14, .92), (0, .98)]} if torn else {}
        # (The corners meet: +x's start is -z's end, and so on round.)
        rims = {k: list(v) for k, v in rims.items()}
        if torn:
            rims['-z'][2] = (1, rims['+x'][-1][1]); rims['+x'][2] = (1, rims['+z'][-1][1]); rims['+z'][2] = (1, rims['-x'][-1][1]); rims['-x'][2] = (1, rims['-z'][-1][1])
        up = lambda p, q: not (p[1] == q[1] == 0) and not (p[0] == q[0] and p[0] in (0, 1))
        for k in s.SIDES:
            O, U, W, N = s.frame(k, s.bx, s.bz, s.by0, s.by1); board(m, O, U, W, c['side'], c['inside'], t, N, rims.get(k, RECT), s.walls.get(k, ()), up)
        s.foot(m, c)
        side(m, V(-s.bx, s.by0 + t, -s.bz), V(2 * s.bx, 0, 0), V(0, 0, 2 * s.bz), c['inside'], out=(0, 1, 0), span=(.1, 0, .9, .35))
        return m


class Carton:
    """Paper_Box_2: a taped carton that breaks in two halves, each round its own old middle."""
    def __init__(s, name, x, z, y, scale, tone):
        s.name, s.x, s.z, s.y, s.scale, s.tone = name, x, z, y, scale, tone
        s.tape, s.down, s.stamp = .056 / scale[0], .070 / scale[1], .10

    def marks(s, x0, x1, side_):
        """Where the tape lies on a side that runs from x0 to x1 (as seen, left to right)."""
        a, b = sorted(((-s.tape / 2 - x0) / (x1 - x0), (s.tape / 2 - x0) / (x1 - x0)))
        return max(0, a), min(1, b)

    def stamps(s, half):
        w, h = s.stamp / s.scale[2] / (2 * half), s.stamp / s.scale[1] / s.y
        return [(.62 - w / 2, .30, .62 + w / 2, .30 + h, 'stamp', False)]

    def whole(s):
        m, c, x, z, y = Model(), s.tone, s.x, s.z, s.y
        a, b = s.marks(-x, x, 'top')
        side(m, V(-x, y, -z), V(2 * x, 0, 0), V(0, 0, 2 * z), c + '_top', marks=[(a, 0, b, 1, 'tape', False)], out=(0, 1, 0))
        for sign in (1, -1): side(m, V(sign * x, 0, -sign * z), V(0, 0, sign * 2 * z), V(0, y, 0), c + '_side', marks=s.stamps(z), out=(sign, 0, 0))
        for sign in (1, -1): side(m, V(sign * x, 0, sign * z), V(-sign * 2 * x, 0, 0), V(0, y, 0), c + '_side', marks=[(a, 1 - s.down / y, b, 1, 'tape', False)], out=(0, 0, sign))
        side(m, V(-x, 0, -z), V(2 * x, 0, 0), V(0, 0, 2 * z), c + '_side', out=(0, -1, 0), span=(.1, .1, .9, .3))
        return m

    def half(s, sign, lo, hi, torn):
        """The half on the SIGN side of x, filling the box LO-HI (its old piece's own)."""
        m, c, t = Model(), s.tone, CARD
        x0, x1 = (hi.x, lo.x) if sign < 0 else (lo.x, hi.x)          # from the break outwards
        z0, z1, y0, y1 = lo.z, hi.z, lo.y, hi.y; wide = abs(x1 - x0); out = 1 if x1 > x0 else -1
        a = s.tape / 2 / wide                                       # half of the tape is on each half
        Z = V(0, 0, z1 - z0); Y = V(0, y1 - y0, 0)
        O = V(x1, y0, z0) if out > 0 else V(x1, y0, z1)
        side(m, O, Z * out, Y, c + '_side', marks=s.stamps((z1 - z0) / 2), out=(out, 0, 0)); side(m, O - V(out * t, 0, 0), Z * out, Y, c + '_in', out=(-out, 0, 0))
        # Here u runs from the break outwards. The torn edges reach the old half's edge at their furthest.
        tear = [(0, 0), (.10, .14), (.02, .27), (.17, .40), (.05, .55), (.13, .68), (0, .82), (.09, 1)]
        def torn_edge(flip): e = [(p[0], 1 - p[1]) for p in tear][::-1] if flip else tear; return e
        def sheet_(O, W, cell, N, marks, flip, hinge=0):
            poly = [(1, 0), (1, 1)] + torn_edge(flip)[::-1] if torn else RECT
            U = V(out * wide, hinge, 0)
            board(m, O - V(0, hinge, 0), U, W, cell, c + '_in', t, N, poly, marks, lambda p, q: min(p[0], q[0]) < .3 and torn or (p[0] == q[0] == 0))
        flap = -.046 if torn else 0                                  # the top flap hangs in a little
        O = V(x0, y1 + 0, z0)
        poly_out = V(0, 1, 0)
        def top():
            poly = [(1, 0), (1, 1)] + torn_edge(False)[::-1] if torn else RECT
            board(m, V(x0, y1 + flap, z0), V(out * wide, -flap, 0), Z, c + '_top', c + '_in', t, (flap / wide * out, 1, 0), poly, [(0, 0, a, 1, 'tape', False)], lambda p, q: min(p[0], q[0]) < .3 and torn)
        top()
        sheet_(V(x0, y0, z1), Y, c + '_side', V(0, 0, 1), [(0, 1 - s.down / s.y, a, 1, 'tape', False)], True)
        sheet_(V(x0, y0, z0), Y, c + '_side', V(0, 0, -1), [(0, 1 - s.down / s.y, a, 1, 'tape', False)], False)
        sheet_(V(x0, y0, z0), Z, c + '_side', V(0, -1, 0), [], True)
        return m


# ---------------------------------------------------------------------------------------------- the seven
BIG_LID, BIG_BODY = (.1914, .2492, .2733, .36205), (.18055, .2389, .0092, .2820)
FLAT_LID, FLAT_BODY = (.22465, .17245, .1166, .1986), (.21945, .1659, .0085, .1167)


def across(b, width, cell, at=.5, axis='x'):
    """A strip over the lid and down both skirts: along X (it goes down the +x and -x sides) or along Z."""
    ends = ('+x', '-x') if axis == 'x' else ('+z', '-z')
    w = b.w(width, ends[0])
    if axis == 'x': b.top.append((0, at - w / 2, 1, at + w / 2, cell, True))
    else: b.top.append((at - w / 2, 0, at + w / 2, 1, cell, False))
    for k in ends:
        c = at if k in ('+x', '-z') else 1 - at
        b.skirts.setdefault(k, []).append((c - w / 2, 0, c + w / 2, 1, cell, False))
    return w, ends


def down(b, width, cell, ends, length=None, at=.5):
    """The same strip going on down the body: LENGTH metres in the room, or all the way."""
    for k in ends:
        half = b.bz if k in ('+x', '-x') else b.bx; full = 2 * half * b.scale[2 if k in ('+x', '-x') else 0]
        lid = b.lz if k in ('+x', '-x') else b.lx
        c = .5 + ((at if k in ('+x', '-z') else 1 - at) - .5) * lid / half; w = width / full
        h = 1 if length is None else b.h(length, b.by0, b.by1) + (b.by1 - b.ly0) / (b.by1 - b.by0)
        b.walls.setdefault(k, []).append((c - w / 2, 1 - h, c + w / 2, 1, cell, False))


def stamp(b, k, size, u, v, cell='stamp'):
    half = b.bz if k in ('+x', '-x') else b.bx; w = size / (2 * half * b.scale[2 if k in ('+x', '-x') else 0]); h = b.h(size, b.by0, b.by1)
    b.walls.setdefault(k, []).append((u - w / 2, v - h / 2, u + w / 2, v + h / 2, cell, False))


def handle(b, k):
    half = b.bz if k in ('+x', '-x') else b.bx; w = .07 / (2 * half * b.scale[2 if k in ('+x', '-x') else 0]); h = b.h(.020, b.by0, b.by1)
    b.walls.setdefault(k, []).append((.5 - w / 2, .72, .5 + w / 2, .72 + h, 'dark', False))


def all_boxes():
    big = (.8, .8, .8)
    b0 = Box('Paper_Box_0', BIG_LID, BIG_BODY, big, 'caramel')          # the shop's box of boxes: a slate ribbon and a gold seal
    for axis in ('x', 'z'): w, ends = across(b0, .046, 'ribbon', axis=axis); down(b0, .046, 'ribbon', ends)
    wx, wz = .070 / (2 * b0.lx * .8), .070 / (2 * b0.lz * .8); b0.top.append((.5 - wx / 2, .5 - wz / 2, .5 + wx / 2, .5 + wz / 2, 'seal', False))
    b1 = Box('Paper_Box_1', BIG_LID, BIG_BODY, big, 'caramel')          # tape over the lid, a handle hole at both ends
    w, ends = across(b1, .050, 'tape', axis='x'); down(b1, .050, 'tape', ends, .035)
    for k in ('+z', '-z'): handle(b1, k)
    b3 = Box('Paper_Box_3', FLAT_LID, FLAT_BODY, (.6, .6, .6), 'honey')
    w, ends = across(b3, .034, 'tape', axis='z'); down(b3, .034, 'tape', ends, .012)
    b4 = Box('Paper_Box_4', FLAT_LID, FLAT_BODY, (.69, 1.1804, .8165), 'honey')      # a clover stamp on two sides
    w, ends = across(b4, .042, 'tape', axis='x'); down(b4, .042, 'tape', ends, .022)
    for k in ('+z', '-z'): stamp(b4, k, .078, .5, .47)
    b5 = Box('Paper_Box_5', FLAT_LID, FLAT_BODY, (.66, .957, 1.518), 'honey')        # the long one: tape twice
    for at in (.25, .75): w, ends = across(b5, .042, 'tape', at, 'x'); down(b5, .042, 'tape', ends, .018, at)
    cb = Box('Candy_Box', BIG_LID, BIG_BODY, big, 'stripes', 'jade')     # candy stripes, a jade lid with a gold edge, a candy on it
    for k in Box.SIDES: cb.skirts[k] = [(0, 0, 1, .20, 'gold_band', False)]
    size = .150; wx, wz = size / (2 * cb.lx * .8), size / (2 * cb.lz * .8); cb.top.append((.5 - wx / 2, .5 - wz / 2, .5 + wx / 2, .5 + wz / 2, 'candy', False))
    for k in ('+x', '-x'): stamp(cb, k, .125, .5, .46, 'candy')
    return [b0, b1, b3, b4, b5, cb], Carton('Paper_Box_2', .1599, .1583, .2766, big, 'honey')
