import sys
sys.path.insert(0, ".")
from boxer_sim import sim, OLD, NEW

hard_combos = OLD["hard"]["combos"] + ["LH RH", "RJ LH RU", "LJ RJ LH RU", "LJ RJ LH RJ LH"]
VARS = {
    "hardA": dict(NEW["hard"], combos=hard_combos, stamina=10, breath=2.2, longest=[4, 4, 5],
                  gap=[(0.9, 1.4), (0.8, 1.25), (0.65, 1.05)]),
    "hardB": dict(NEW["hard"], combos=hard_combos, stamina=10, breath=2.3, longest=[3, 4, 5],
                  gap=[(0.95, 1.5), (0.8, 1.3), (0.65, 1.1)]),
    "easyA": dict(NEW["easy"], tauntOnHit=0.2, drop=[0.4, 0.35, 0.3], stamina=6, breath=3.5,
                  gap=[(1.0, 1.6), (0.9, 1.5), (0.8, 1.3)]),
    "easyB": dict(NEW["easy"], tauntOnHit=0.2, drop=[0.4, 0.35, 0.3], stamina=5, breath=3.5,
                  gap=[(1.0, 1.6), (0.9, 1.5), (0.8, 1.3)], longest=[2, 2, 3]),
    "devilA": dict(NEW["devil"], stamina=13, breath=1.8, tauntOnHit=0.15, gap=[(0.7, 1.15), (0.6, 1.0), (0.5, 0.9)]),
}
for name, st in VARS.items():
    for rnd in (1, 2, 3):
        d = sim(st, rnd, seed=1)
        print("%-6s R%d punch/min %5.1f att/min %4.1f wind/min %3.1f taunt/min %3.1f+%3.1f drop/min %3.1f side/min %3.1f hay/min %3.1f open %2.0f%%" % (
            name, rnd, d["punches"], d["attacks"], d["winded"], d["taunts"], d["ontaunts"], d["drops"], d["side"], d["haymakers"], d["open_time"] * 100))
