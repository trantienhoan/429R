"""Christmas Steam art: the v6 renderer (v6/render_user_v6.py, unchanged) run on Steam_Art_xmas.blend, writing into
renders_xmas/raw instead of renders_v6/raw. Same cameras, same boss slide for the tall pictures.
  blender -b Exports/Steam_Art/Steam_Art_xmas.blend --python Exports/Steam_Art/xmas/render_xmas.py -- [preview] [only=Library] [pct=..] [samples=..]
Then: uv run --with pillow python Exports/Steam_Art/xmas/compose_xmas.py [preview]
"""
import os
HERE_X = os.path.dirname(os.path.abspath(__file__))
V6 = os.path.normpath(os.path.join(HERE_X, "..", "v6", "render_user_v6.py"))
src = open(V6, encoding="utf-8").read()
old = 'OUT = os.path.join(HERE, "..", "renders_v6", "raw" + ("_preview" if PREVIEW else ""))'
assert old in src, "render_user_v6.py changed: update render_xmas.py"
src = src.replace(old, 'OUT = os.path.join(HERE, "..", "renders_xmas", "raw" + ("_preview" if PREVIEW else ""))')
g = {"__file__": V6, "__name__": "__main__"}
exec(compile(src, V6, "exec"), g)
