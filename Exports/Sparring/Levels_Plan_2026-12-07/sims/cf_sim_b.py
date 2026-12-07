# Variants for Easy aggression and a burst model for Hard's guard HP (imports cf_sim).
import random, sys
sys.path.insert(0, ".")
from cf_sim import CUR, NEW, sim

E2 = dict(NEW["Easy"], gap=[(0.8, 1.3), (0.7, 1.2), (0.6, 1.1)], longest=[2, 3, 3],
          combos=["J", "LJ LJ", "RS", "LH", "LJ RS", "RJ", "LJ LJ RS", "LJ RJ LH"])
E3 = dict(E2, stumble=[1.4, 1.25, 1.1], showSec=0.9)
D2 = dict(NEW["Devil"], gap=[(0.7, 1.15), (0.6, 1.0), (0.5, 0.9)])

for label, st in (("Easy cur", CUR["Easy"]), ("Easy A", NEW["Easy"]), ("Easy B", E2), ("Easy C", E3),
                  ("Exp cur", CUR["Devil"]), ("Exp A", NEW["Devil"]), ("Exp B", D2)):
    for rnd in (1, 2, 3):
        row = []
        for player in ("passive", "guard", "skilled"):
            n = sim(st, rnd, player)
            row.append(f"{player[:4]} p{n['punches']:4.1f} l{n['landed']:4.1f} o{n['openings']:4.1f} {n['open_share']*100:3.0f}%")
        print(f"{label:8s} R{rnd}: " + " | ".join(row))
    print()


def burst(hp, broken, regen_delay, regen, n_burst, rate=2.5, block=0.52, rest=0.4, on_glove=0.55, same_side=0.75,
          runs=4000, seed=9, speeds=(2.2, 4.5)):
    # One burst of n punches at `rate`/s: P(the target glove breaks within the burst), mean hits needed.
    broke = 0
    for k in range(runs):
        rng = random.Random(seed * 131 + k)
        g = hp; nd = 0.0; t = 0.0
        for i in range(n_burst):
            target = rng.random() < same_side
            speed = rng.uniform(*speeds) * 1.8
            s = min(1.0, max(0.0, (speed - 1.0) / 8.0))
            dmg = (1 + 3 * s) * (1.5 if speed >= 7.0 else 1.0)
            if target:
                hit = False
                if t >= nd and rng.random() < block:
                    hit = True; nd = t + rest
                elif rng.random() < on_glove:
                    hit = True
                if hit: g -= dmg
                if g <= 0:
                    broke += 1; break
            t += 1.0 / rate
    return broke / runs


print("Hard: P(break one glove) in one burst of n punches at 2.5/s (75% at the same glove)")
for rnd, hp, blk in ((1, 10, 0.45), (2, 12, 0.52), (3, 13, 0.6)):
    print(f"  R{rnd} hp {hp}: " + "  ".join(f"n{n}={burst(hp, 3.0, 1.8, 5.0, n, block=blk)*100:3.0f}%" for n in (3, 4, 5, 6, 7, 8)))
print("  Super R3 hp 18.2: " + "  ".join(f"n{n}={burst(13*1.4, 2.6, 1.8, 5.0, n, block=0.6)*100:3.0f}%" for n in (4, 5, 6, 7, 8, 9, 10)))
print("Damage per punch (hand speed m/s -> landed jab x1.8 -> guard damage):")
for v in (1.5, 2.0, 2.6, 3.0, 3.5, 4.0, 4.5, 5.0):
    sp = v * 1.8; s = min(1.0, max(0.0, (sp - 1) / 8)); d = (1 + 3 * s) * (1.5 if sp >= 7 else 1)
    print(f"  hand {v} -> {sp:.1f} m/s -> s {s:.2f} -> {d:.1f}")
