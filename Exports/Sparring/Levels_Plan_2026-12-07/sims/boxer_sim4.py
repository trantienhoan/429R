import sys
sys.path.insert(0, ".")
from boxer_sim import sim, OLD, NEW

hard_combos = OLD["hard"]["combos"] + ["LH RH", "RJ LH RU", "LJ RJ LH RU", "LJ RJ LH RJ LH"]
FINAL = {
    "easy": dict(NEW["easy"], tauntOnHit=0.2, drop=[0.4, 0.35, 0.3], stamina=5, breath=3.5,
                 gap=[(1.0, 1.6), (0.9, 1.5), (0.8, 1.3)], longest=[2, 2, 3]),
    "hard": dict(NEW["hard"], combos=hard_combos, stamina=10, breath=2.5, longest=[4, 4, 5],
                 gap=[(0.9, 1.4), (0.8, 1.25), (0.65, 1.05)]),
    "devil": dict(NEW["devil"], combos=OLD["devil"]["combos"] + ["LJ RJ LH RU LH", "LH RH LH", "RJ LU RH LJ"], stamina=13,
                  breath=2.0, tauntOnHit=0.2, gap=[(0.7, 1.15), (0.6, 1.0), (0.5, 0.9)]),
}
for name, st in FINAL.items():
    for rnd in (1, 2, 3):
        o = sim(OLD[name], rnd, seed=7)
        d = sim(st, rnd, seed=7)
        print("%-5s R%d punch/min %5.1f (old %5.1f) att/min %4.1f wind/min %3.1f (old %3.1f) taunt/min %3.1f+%3.1f drop/min %3.1f side/min %3.1f (old %3.1f) hay/min %3.1f open %2.0f%% (old %2.0f%%)" % (
            name, rnd, d["punches"], o["punches"], d["attacks"], d["winded"], o["winded"], d["taunts"], d["ontaunts"], d["drops"], d["side"], o["side"], d["haymakers"], d["open_time"] * 100, o["open_time"] * 100))
