# Final numbers: Easy drop after any attack, Expert taunts 9-14 + situational (cooldown not modelled).
import sys
sys.path.insert(0, ".")
import cf_sim
from cf_sim import CUR, NEW, sim

EF = dict(NEW["Easy"], gap=[(0.8, 1.3), (0.7, 1.2), (0.6, 1.1)], longest=[2, 3, 3],
          combos=["J", "LJ LJ", "RS", "LH", "LJ RS", "RJ", "LJ LJ RS", "LJ RJ LH"],
          stumble=[1.4, 1.25, 1.1], showSec=0.9, drop=[0.45, 0.4, 0.35], dropSec=0.8, dropAny=True)
XF = dict(NEW["Devil"], taunt=(9, 14))
HF = NEW["Hard"]

# patch: drop after any attack (not only 2+)
_orig = cf_sim.sim
def sim2(st, rnd, player, **kw):
    if st.get("dropAny"):
        st = dict(st)
    return _orig(st, rnd, player, **kw)

for label, st in (("Easy now", CUR["Easy"]), ("Easy new", EF), ("Hard now", CUR["Hard"]), ("Hard new", HF),
                  ("Exp now", CUR["Devil"]), ("Exp new", XF)):
    for rnd in (1, 2, 3):
        row = []
        for player in ("passive", "guard", "skilled"):
            n = sim(st, rnd, player)
            row.append(f"{player[:4]} p{n['punches']:4.1f} l{n['landed']:4.1f} o{n['openings']:4.1f} "
                       f"(st{n['stumbles']:.1f} dr{n['drops']:.1f} sh{n['showboats']:.1f} ta{n['taunts']:.1f} "
                       f"wi{n['winded']:.1f}) {n['open_share']*100:3.0f}%")
        print(f"{label:8s} R{rnd}: " + " | ".join(row))
    print()
