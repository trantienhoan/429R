# Rough Monte Carlo of PumpkinBoxer's attack loop vs a STILL player (every punch lands, the player never punches).
# Used only to size the design's numbers (punches/min, mistakes/min, open-time share). Not game code.
import random

TRAVEL = {"J": 0.25, "H": 0.30, "U": 0.28, "Y": 0.32, "S": 0.36}
SLOWER = {"J": 0.0, "H": 0.15, "S": 0.2, "U": 0.1, "Y": 0.0}
TAUNT_SECONDS = 1.3
HAYMAKER_EVERY = 9.0
SHORTEST = 0.2


def parse(lines):
    out = []
    for line in lines:
        steps = []
        for w in line.split():
            m = w[-1]
            steps.append(m)
        out.append(steps)
    return out


def pick(arr, r):
    return arr[min(r, len(arr) - 1)]


def sim(st, rnd, seconds=28.0, seed=0, runs=400):
    tot = dict(punches=0, attacks=0, drops=0, taunts=0, ontaunts=0, winded=0, side=0, haymakers=0, open_time=0.0)
    r = rnd - 1
    combos = parse(st["combos"])
    for k in range(runs):
        rng = random.Random(seed * 1000 + k)
        t = 1.0  # first action 1 s after the bell
        breath = st["stamina"]
        next_taunt = rng.uniform(*st["tauntEvery"])
        next_side = rng.uniform(*st["sideEvery"]) * 0.6 if st.get("sideEvery") else 1e9
        last_hay = -99.0
        open_time = 0.0
        while t < seconds:
            if t >= next_taunt:
                tot["taunts"] += 1
                open_time += TAUNT_SECONDS
                next_taunt = t + rng.uniform(*st["tauntEvery"])
                t += TAUNT_SECONDS + 0.4
                continue
            side_cost = min(st["stamina"], max(2, pick(st.get("sidePunches", [4]), r)))
            side = t >= next_side and breath >= side_cost
            if side:
                next_side = t + rng.uniform(*st["sideEvery"])
                steps = ["J"] * max(2, pick(st["sidePunches"], r))
                t += 0.6  # dash
                tot["side"] += 1
            else:
                most = pick(st["longest"], r)
                hay_ok = rnd >= st["haymakerFrom"] and t - last_hay >= HAYMAKER_EVERY
                ok = [c for c in combos if len(c) <= most and (hay_ok or "Y" not in c)]
                if not ok:
                    ok = [["J"]]
                steps = rng.choice(ok)
                if st.get("stepIn", 0) > 0:
                    t += 0.15
            tot["attacks"] += 1
            winded_now = False
            for i, m in enumerate(steps):
                if m == "Y":
                    w = st["haymakerWindUp"]
                    last_hay = t
                    tot["haymakers"] += 1
                else:
                    w = pick(st["windUp"], r) + SLOWER[m]
                    if i > 0:
                        w *= st["follow"]
                w = max(SHORTEST, w)
                t += w + st["travelTimes"] * TRAVEL[m]
                tot["punches"] += 1
                breath -= 1
                if breath <= 0.01:
                    winded_now = True
                    break
                t += st["recover"]
            if winded_now:
                tot["winded"] += 1
                open_time += st["breath"]
                t += st["breath"] + 0.3
                next_taunt = max(next_taunt, t + st["breath"])
                breath = st["stamina"]
                continue
            # end of the attack: cocky taunt, else a guard drop, else the gap
            if rng.random() < st.get("tauntOnHit", 0.0):
                tot["ontaunts"] += 1
                open_time += TAUNT_SECONDS * 0.7
                next_taunt = t + rng.uniform(*st["tauntEvery"])
                t += TAUNT_SECONDS * 0.7 + 0.4
                continue
            gap = rng.uniform(*pick(st["gap"], r))
            if rng.random() < pick(st.get("drop", [0.0]), r):
                tot["drops"] += 1
                open_time += st["dropSeconds"]
                gap = max(gap, st["dropSeconds"] + 0.3)
            t += gap
        tot["open_time"] += min(open_time, seconds)
    per_min = 60.0 / seconds / runs
    return {k: (v * per_min if k != "open_time" else v / (seconds * runs)) for k, v in tot.items()}


OLD = {
    "easy": dict(combos=["J", "J", "J", "J", "S", "H", "LJ LJ"], longest=[1, 1, 2], windUp=[0.95, 0.85, 0.75],
                 gap=[(1.7, 2.7), (1.5, 2.4), (1.3, 2.1)], follow=0.7, travelTimes=1.15, recover=0.3, haymakerFrom=99,
                 haymakerWindUp=1.3, tauntEvery=(8, 12), stamina=5, breath=3.0),
    "hard": dict(combos=["LJ", "RJ", "LH", "LJ RJ", "LJ LJ", "LH RJ", "RJ LH", "LJ RJ LH", "LJ LJ RJ", "LJ RU LH", "RJ LH RJ",
                         "LJ RS LH", "LJ LJ RS LH", "LJ LJ RS LH", "LJ LJ RS LH", "LJ RJ LH RJ", "LJ RJ LU RH", "RY"],
                 longest=[3, 4, 4], windUp=[0.75, 0.65, 0.55], gap=[(1.3, 2.1), (1.1, 1.9), (0.9, 1.6)], follow=0.38,
                 travelTimes=0.9, recover=0.08, haymakerFrom=2, haymakerWindUp=1.3, tauntEvery=(11, 16), stamina=8, breath=2.5),
    "devil": dict(combos=["LJ RJ", "LJ RJ LH", "LJ RJ LJ RJ", "LH RJ LH", "RU LH RJ", "LJ LJ RJ LH", "LJ RJ LH RJ", "RJ LH RJ LH",
                          "LJ RS LH RU", "LJ LJ RJ LH RJ", "LJ RJ LJ RJ LJ RJ", "LJ RY", "RY"],
                  longest=[4, 5, 6], windUp=[0.55, 0.5, 0.45], gap=[(0.9, 1.5), (0.8, 1.35), (0.7, 1.2)], follow=0.38,
                  travelTimes=0.8, recover=0.05, haymakerFrom=1, haymakerWindUp=1.05, tauntEvery=(9, 14), stamina=10, breath=2.0,
                  stepIn=0.08, sideEvery=(6, 10), sidePunches=[4, 5, 6]),
}

NEW = {
    "easy": dict(OLD["easy"], combos=["J", "J", "J", "LJ LJ", "RS", "LH", "LJ RS", "RS LS", "LJ RJ", "RY"], longest=[2, 2, 3],
                 gap=[(1.1, 1.8), (1.0, 1.6), (0.9, 1.4)], recover=0.35, haymakerFrom=3, haymakerWindUp=1.5,
                 tauntEvery=(7, 11), breath=3.5, stepIn=0.12, drop=[0.45, 0.4, 0.35], dropSeconds=1.1, tauntOnHit=0.25),
    "hard": dict(OLD["hard"], combos=OLD["hard"]["combos"] + ["LH RH", "RJ LH RU", "LJ RJ LH RU"],
                 gap=[(1.0, 1.6), (0.85, 1.4), (0.7, 1.2)], stamina=9, stepIn=0.08, drop=[0.1, 0.08, 0.06], dropSeconds=0.5),
    "devil": dict(OLD["devil"], combos=OLD["devil"]["combos"] + ["LJ RJ LH RU LH", "LH RH LH", "RJ LU RH LJ"],
                  gap=[(0.75, 1.25), (0.65, 1.1), (0.55, 0.95)], tauntEvery=(8, 12), stamina=12, breath=1.8, stepIn=0.2,
                  sideEvery=(5, 8), tauntOnHit=0.4),
}

if __name__ == "__main__":
    for name in ("easy", "hard", "devil"):
        for rnd in (1, 2, 3):
            o = sim(OLD[name], rnd, seed=1)
            n = sim(NEW[name], rnd, seed=1)
            def f(d):
                return ("punch/min %5.1f  att/min %4.1f  wind/min %3.1f  taunt/min %3.1f+%3.1f  drop/min %3.1f  side/min %3.1f  hay/min %3.1f  open %2.0f%%" %
                        (d["punches"], d["attacks"], d["winded"], d["taunts"], d["ontaunts"], d["drops"], d["side"], d["haymakers"], d["open_time"] * 100))
            print(f"{name:5s} R{rnd} OLD {f(o)}")
            print(f"{name:5s} R{rnd} NEW {f(n)}")
