# Attack loop vs a DEFENDING bot: each punch dodged with p_dodge, else blocked by the shield with p_block, else lands.
# Counts the man's openings (mistakes) per minute and the share of time he's open. Rough, for test targets only.
import random, sys
sys.path.insert(0, ".")
from boxer_sim import OLD, NEW, parse, pick, TRAVEL, SLOWER, TAUNT_SECONDS, HAYMAKER_EVERY, SHORTEST
from boxer_sim4 import FINAL

OPEN_DODGE, OPEN_HAY = 1.1, 2.2

def sim(st, rnd, p_dodge, p_block, seconds=28.0, runs=400, seed=3):
    r = rnd - 1
    combos = parse(st["combos"])
    tot = dict(punches=0, landed=0, stumbles=0, spins=0, haymiss=0, bounces=0, drops=0, taunts=0, winded=0, open=0.0)
    for k in range(runs):
        rng = random.Random(seed * 997 + k)
        t, breath = 1.0, st["stamina"]
        next_taunt = rng.uniform(*st["tauntEvery"])
        next_side = rng.uniform(*st["sideEvery"]) * 0.6 if st.get("sideEvery") else 1e9
        last_hay, opent = -99.0, 0.0
        while t < seconds:
            if t >= next_taunt:
                tot["taunts"] += 1; opent += TAUNT_SECONDS
                next_taunt = t + rng.uniform(*st["tauntEvery"]); t += TAUNT_SECONDS + 0.4; continue
            side_cost = min(st["stamina"], max(2, pick(st.get("sidePunches", [4]), r)))
            if t >= next_side and breath >= side_cost:
                next_side = t + rng.uniform(*st["sideEvery"]); steps = ["J"] * max(2, pick(st["sidePunches"], r)); t += 0.6
            else:
                most = pick(st["longest"], r)
                hay_ok = rnd >= st["haymakerFrom"] and t - last_hay >= HAYMAKER_EVERY
                ok = [c for c in combos if len(c) <= most and (hay_ok or "Y" not in c)] or [["J"]]
                steps = rng.choice(ok)
                if st.get("stepIn", 0) > 0: t += 0.15
            landed_here, broke, winded = 0, False, False
            for i, m in enumerate(steps):
                if m == "Y": w = st["haymakerWindUp"]; last_hay = t
                else:
                    w = pick(st["windUp"], r) + SLOWER[m]
                    if i > 0: w *= st["follow"]
                t += max(SHORTEST, w) + st["travelTimes"] * TRAVEL[m]
                tot["punches"] += 1
                x = rng.random()
                if x < p_dodge:
                    base = OPEN_HAY if m == "Y" else OPEN_DODGE
                    o = base * st.get("miss", 1.0)
                    tot["stumbles"] += 1
                    if m == "Y": tot["haymiss"] += 1
                    elif m == "S" and st.get("spin"): tot["spins"] += 1
                    opent += o; t += o + 0.35; breath -= 2; broke = True
                elif x < p_dodge + p_block and m != "Y":
                    breath -= 1
                    if st.get("bounce", 0) > 0:
                        tot["bounces"] += 1; opent += st["bounce"]; t += st["bounce"] + 0.35; broke = True
                else:
                    tot["landed"] += 1; landed_here += 1; breath -= 1
                if breath <= 0.01:
                    winded = True; break
                if broke: break
                t += st["recover"]
            if winded:
                tot["winded"] += 1; opent += st["breath"]; t += st["breath"] + 0.3
                next_taunt = max(next_taunt, t + st["breath"]); breath = st["stamina"]; continue
            if broke: continue
            if landed_here >= 1 and rng.random() < st.get("tauntOnHit", 0.0):
                tot["taunts"] += 1; opent += TAUNT_SECONDS * 0.7
                next_taunt = t + rng.uniform(*st["tauntEvery"]); t += TAUNT_SECONDS * 0.7 + 0.4; continue
            gap = rng.uniform(*pick(st["gap"], r))
            if rng.random() < pick(st.get("drop", [0.0]), r):
                tot["drops"] += 1; opent += st["dropSeconds"]; gap = max(gap, st["dropSeconds"] + 0.3)
            t += gap
        tot["open"] += min(opent, seconds)
    pm = 60.0 / seconds / runs
    return {k: (v * pm if k != "open" else v / (seconds * runs)) for k, v in tot.items()}

E = dict(FINAL["easy"], miss=1.5, spin=True, bounce=0.5)
H = dict(FINAL["hard"], miss=1.0)
D = dict(FINAL["devil"], miss=0.7)
OE = dict(OLD["easy"]); OH = dict(OLD["hard"]); OD = dict(OLD["devil"])
for label, st, o in (("easy", E, OE), ("hard", H, OH), ("devil", D, OD)):
    for rnd in (1, 2, 3):
        n = sim(st, rnd, 0.35, 0.3); old = sim(o, rnd, 0.35, 0.3)
        print("%-5s R%d decent-bot NEW punch %4.1f landed %4.1f stumbles %4.1f (spins %3.1f hay %3.1f) bounces %4.1f drops %3.1f taunts %3.1f winded %3.1f open %2.0f%% | OLD punch %4.1f landed %4.1f open %2.0f%%" % (
            label, rnd, n["punches"], n["landed"], n["stumbles"], n["spins"], n["haymiss"], n["bounces"], n["drops"], n["taunts"], n["winded"], n["open"] * 100, old["punches"], old["landed"], old["open"] * 100))
