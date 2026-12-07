import sys
sys.path.insert(0, ".")
from boxer_sim import sim, OLD, NEW

VAR = {
    "easy": dict(NEW["easy"], tauntOnHit=0.2, drop=[0.4, 0.35, 0.3]),
    "hard": dict(NEW["hard"], stamina=10, breath=2.2),
    "devil": dict(NEW["devil"], stamina=13, breath=1.8, tauntOnHit=0.15),
}
for name in ("easy", "hard", "devil"):
    for rnd in (1, 2, 3):
        d = sim(VAR[name], rnd, seed=1)
        print("%-5s R%d VAR punch/min %5.1f att/min %4.1f wind/min %3.1f taunt/min %3.1f+%3.1f drop/min %3.1f side/min %3.1f hay/min %3.1f open %2.0f%%" % (
            name, rnd, d["punches"], d["attacks"], d["winded"], d["taunts"], d["ontaunts"], d["drops"], d["side"], d["haymakers"], d["open_time"] * 100))
