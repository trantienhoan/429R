"""Where everything lies in the one picture (1024 x 1024), shared by paint.py and model.py. Pixels run from the top left."""
SIZE = 1024
CELL = 128
PAD = 6                     # painted, but never used by a model (so neighbours don't bleed in when it is far away)

# One colour from dark (bottom) to light (top), as in the wrapped candies' picture. (colour, shine 0-1)
RAMPS = {
    'emerald': ('#0C8A62', .86), 'amber': ('#D9861C', .86), 'blue': ('#2357B8', .86), 'cork': ('#C08A58', .12),
    'gold': ('#E8AC42', .55), 'raw': ('#E9C596', .08), 'dark': ('#3A2518', .05), 'ivory': ('#F4E6C6', .15),
}
# Painted sides: a soft shade towards the foot and a light line along the folds. (colour, shine, top, foot, line's width across, down)
PANELS = {
    'honey_side': ('#CE9A62', .12, 1.04, .84, 2, 3), 'honey_top': ('#E2B682', .12, 1.02, .97, 3, 2), 'honey_skirt': ('#DAA972', .12, 1.04, .92, 1, 6), 'honey_in': ('#A97646', .06, 1.0, .62, 1, 2),
    'caramel_side': ('#B97F4C', .12, 1.04, .82, 2, 3), 'caramel_top': ('#D0996A', .12, 1.02, .97, 3, 2), 'caramel_skirt': ('#C68D5C', .12, 1.04, .92, 1, 6), 'caramel_in': ('#93613A', .06, 1.0, .62, 1, 2),
    'jade_top': ('#0F7F5C', .35, 1.04, .94, 2, 2), 'jade_skirt': ('#0D7353', .35, 1.04, .90, 1, 0), 'cream_in': ('#D9C39A', .08, 1.0, .66, 1, 2),
}
NAMES = list(RAMPS) + list(PANELS)
CELLS = {n: ((i % 8) * CELL, (i // 8) * CELL, CELL, CELL) for i, n in enumerate(NAMES)}      # x, y, w, h
# Painted things of their own.
CELLS.update({
    'tape': (384, 256, 128, 128), 'ribbon': (512, 256, 128, 128), 'gold_band': (640, 256, 128, 128), 'stripes': (768, 256, 256, 128),
    'stamp': (0, 512, 256, 256), 'skull': (256, 512, 384, 256), 'label': (640, 512, 384, 256), 'candy': (0, 768, 256, 256), 'seal': (256, 768, 256, 256),
})
DARK, LIGHT = .42, 1.42     # a ramp's ends: 1 is the colour itself


def uv(cell, u, v):
    """u, v: 0-1 from the cell's lower left."""
    x, y, w, h = CELLS[cell]
    return ((x + PAD + u * (w - 2 * PAD)) / SIZE, 1 - (y + h - PAD - v * (h - 2 * PAD)) / SIZE)


def shade(cell, s):
    """A place in a ramp: shade s (1 = the colour itself)."""
    return uv(cell, .5, (max(DARK, min(LIGHT, s)) - DARK) / (LIGHT - DARK))
