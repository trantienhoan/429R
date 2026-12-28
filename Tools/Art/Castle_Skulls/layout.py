"""Castle skulls: where each colour sits on the 512 texture (x, y from the top left, width, height). paint.py paints them, look() in kit.py points at them.
A ramp runs from its light end (top) to its shaded end (bottom)."""
N = 512
RAMPS = {'bone': (4, 4, 92, 196), 'edge': (104, 4, 24, 196), 'rim': (136, 4, 24, 196), 'wall': (168, 4, 24, 196),
         'blue': (304, 4, 68, 196), 'blue_edge': (380, 4, 24, 196), 'blue_rim': (412, 4, 24, 196), 'blue_wall': (444, 4, 24, 196), 'blue_notch': (476, 4, 28, 196),
         'wax': (4, 212, 52, 180), 'wax_edge': (64, 212, 24, 180), 'purple': (96, 212, 52, 180), 'purple_edge': (156, 212, 24, 180),
         'raw': (188, 212, 52, 180), 'raw_edge': (248, 212, 24, 180), 'inside': (280, 212, 44, 180), 'notch': (332, 212, 24, 180), 'violet_wall': (364, 212, 32, 180), 'inlay': (404, 212, 32, 180), 'wick': (444, 212, 20, 180), 'crack': (472, 212, 28, 180)}
PATCHES = {'cap': (4, 404, 100, 100), 'cap_violet': (112, 404, 100, 100), 'frame': (220, 404, 44, 100)}
GEM = [(272, 404, 48, 100), (328, 404, 48, 100), (384, 404, 48, 100), (440, 404, 48, 100)]      # upper left, upper right, lower left, lower right
# the giant's eyes point at the round glowing eye on the Slime texture (middle U .501, V .822, radius .050); the same place here holds a violet one
EYE = (226, 60, 62, 62)
