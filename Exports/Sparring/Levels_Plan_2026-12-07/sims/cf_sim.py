# Challenge + fairness timing model of PumpkinBoxer's attack loop (Act -> Attack -> Punch), current vs proposed.
# Rough: no positions, a player model gives each punch's outcome. For test targets only.
import random

TRAVEL = {"J": 0.25, "H": 0.30, "U": 0.28, "Y": 0.32, "S": 0.36}
SLOWER = {"J": 0.0, "H": 0.15, "S": 0.2, "U": 0.1, "Y": 0.0}
SHORTEST = 0.2
TAUNT_SECONDS = 1.3
HAY_EVERY = 9.0
OPEN = {"dodge": 1.1, "parry": 1.0, "catch": 0.8, "hay": 2.2}


def parse(lines):
    return [[w[-1] for w in l.split()] for l in lines]


def pick(a, r):
    return a[min(r, len(a) - 1)]


CUR = {
    "Easy": dict(combos=["J", "J", "J", "J", "S", "H", "LJ LJ"], longest=[1, 1, 2], windUp=[0.95, 0.85, 0.75],
                 gap=[(1.7, 2.7), (1.5, 2.4), (1.3, 2.1)], follow=0.7, travel=1.15, recover=0.3, hayFrom=99,
                 hayWind=1.3, taunt=(8, 12), stamina=5, breath=3.0, stepIn=0.0),
    "Hard": dict(combos=["LJ", "RJ", "LH", "LJ RJ", "LJ LJ", "LH RJ", "RJ LH", "LJ RJ LH", "LJ LJ RJ", "LJ RU LH",
                         "RJ LH RJ", "LJ RS LH", "LJ LJ RS LH", "LJ LJ RS LH", "LJ LJ RS LH", "LJ RJ LH RJ",
                         "LJ RJ LU RH", "RY"], longest=[3, 4, 4], windUp=[0.75, 0.65, 0.55],
                 gap=[(1.3, 2.1), (1.1, 1.9), (0.9, 1.6)], follow=0.38, travel=0.9, recover=0.08, hayFrom=2,
                 hayWind=1.3, taunt=(11, 16), stamina=8, breath=2.5, stepIn=0.0),
    "Devil": dict(combos=["LJ RJ", "LJ RJ LH", "LJ RJ LJ RJ", "LH RJ LH", "RU LH RJ", "LJ LJ RJ LH", "LJ RJ LH RJ",
                          "RJ LH RJ LH", "LJ RS LH RU", "LJ LJ RJ LH RJ", "LJ RJ LJ RJ LJ RJ", "LJ RY", "RY"],
                  longest=[4, 5, 6], windUp=[0.55, 0.5, 0.45], gap=[(0.9, 1.5), (0.8, 1.35), (0.7, 1.2)],
                  follow=0.38, travel=0.8, recover=0.05, hayFrom=1, hayWind=1.05, taunt=(9, 14), stamina=10,
                  breath=2.0, stepIn=0.15, side=(6, 10), sidePunches=[4, 5, 6]),
}

NEW = {
    "Easy": dict(CUR["Easy"], combos=["J", "J", "LJ LJ", "RS", "LH", "LJ RS", "RJ", "LJ LJ RS"], longest=[2, 2, 3],
                 windUp=[0.9, 0.82, 0.75], gap=[(1.1, 1.8), (1.0, 1.6), (0.9, 1.4)], stamina=6, breath=3.2,
                 lunges=["RS", "LS", "RH"], lunge=[0.3, 0.38, 0.45], lungeTell=0.25, lungeStep=0.3, lungeCost=2,
                 stumble=[1.6, 1.4, 1.25], bounce=0.55, swingStumble=True, drop=[0.6, 0.5, 0.45], dropSec=0.9,
                 showboat=[0.7, 0.6, 0.5], showSec=1.0),
    "Hard": dict(CUR["Hard"], combos=CUR["Hard"]["combos"] + ["LJ RJ LH RU", "LH RJ LH", "LJ RJ LH RJ LU",
                                                              "LJ LJ RS LH RJ"], longest=[3, 4, 5],
                 gap=[(1.0, 1.6), (0.9, 1.4), (0.75, 1.2)], taunt=(12, 18), stamina=9, breath=2.4, stepIn=0.12,
                 endRecover=0.22),
    "Devil": dict(CUR["Devil"], gap=[(0.8, 1.3), (0.7, 1.15), (0.6, 1.0)], taunt=(7, 11), tauntSec=0.9,
                  stamina=12, stepIn=0.2, side=(5.5, 9), rhythm=[0.2, 0.3, 0.35], showboat2=[0.35, 0.4, 0.45],
                  showSec=0.8, sideExit=0.4),
}

PLAYERS = {
    # per punch: (dodge, parry, catch-met, shield-block) ; the rest lands. Haymaker: dodge share only.
    "passive": (0.0, 0.0, 0.0, 0.0, 0.0),
    "guard": (0.0, 0.0, 0.0, 0.75, 0.0),
    "skilled": (0.3, 0.2, 0.1, 0.3, 0.7),
}


def outcome(rng, player, move):
    d, p, c, b, hd = PLAYERS[player]
    x = rng.random()
    if move == "Y":
        return "dodge" if x < hd else "hit"
    if x < d: return "dodge"
    if x < d + p: return "parry"
    if x < d + p + c: return "catch"
    if x < d + p + c + b: return "block"
    return "hit"


def sim(st, rnd, player, seconds=60.0, runs=300, seed=1):
    r = rnd - 1
    combos = parse(st["combos"])
    lunges = parse(st.get("lunges", []))
    tot = dict(punches=0, landed=0, open_t=0.0, openings=0, stumbles=0, drops=0, showboats=0, taunts=0, winded=0,
               hay_dodged=0, min_tell=9.0)
    for k in range(runs):
        rng = random.Random(seed * 7919 + k)
        t, breath = 1.0, st["stamina"]
        next_taunt = t + rng.uniform(*st["taunt"])
        next_side = t + rng.uniform(*st["side"]) * 0.6 if st.get("side") else 1e9
        last_hay = -99.0
        while t < seconds:
            if t >= next_taunt:
                ts = st.get("tauntSec", TAUNT_SECONDS)
                tot["taunts"] += 1; tot["openings"] += 1; tot["open_t"] += ts
                next_taunt = t + rng.uniform(*st["taunt"]); t += ts + 0.4; continue
            side = False
            lunge = False
            if t >= next_side and breath >= min(st["stamina"], pick(st["sidePunches"], r)):
                next_side = t + rng.uniform(*st["side"]); steps = ["J"] * pick(st["sidePunches"], r); t += 0.6
                side = True
            elif lunges and rng.random() < pick(st["lunge"], r):
                steps = rng.choice(lunges); lunge = True; t += st["lungeStep"]
            else:
                most = pick(st["longest"], r)
                hay_ok = rnd >= st["hayFrom"] and t - last_hay >= HAY_EVERY
                ok = [c for c in combos if len(c) <= most and (hay_ok or "Y" not in c)] or [["J"]]
                steps = rng.choice(ok)
                if st.get("stepIn", 0) > 0: t += st["stepIn"]
            landed_here, opened, winded = 0, False, False
            for i, m in enumerate(steps):
                if m == "Y":
                    w = st["hayWind"]; last_hay = t
                else:
                    w = pick(st["windUp"], r) + SLOWER[m]
                    if i > 0: w *= st["follow"]
                    if lunge and i == 0: w += st["lungeTell"]
                if st.get("rhythm") and len(steps) >= 3 and i == len(steps) - 1 and rng.random() < pick(st["rhythm"], r):
                    t += 0.3
                w = max(SHORTEST, w)
                tot["min_tell"] = min(tot["min_tell"], w)
                t += w + st["travel"] * TRAVEL[m]
                tot["punches"] += 1
                o = outcome(rng, player, m)
                cost = st.get("lungeCost", 1) if lunge else 1
                if o == "dodge": cost = max(cost, 2)
                breath -= cost
                if o == "hit":
                    tot["landed"] += 1; landed_here += 1
                if m == "Y" and o == "dodge":
                    tot["hay_dodged"] += 1; tot["openings"] += 1; tot["open_t"] += OPEN["hay"]; t += OPEN["hay"]; opened = True
                elif lunge and o != "hit":
                    s = pick(st["stumble"], r) * (st["bounce"] if o == "block" else 1.0)
                    tot["stumbles"] += 1; tot["openings"] += 1; tot["open_t"] += s; t += s; opened = True
                elif st.get("swingStumble") and o == "dodge" and m in "SH":
                    s = pick(st["stumble"], r) * 0.75
                    tot["stumbles"] += 1; tot["openings"] += 1; tot["open_t"] += s; t += s; opened = True
                elif o in ("dodge", "parry", "catch"):
                    s = OPEN[o]; tot["openings"] += 1; tot["open_t"] += s; t += s; opened = True
                if breath <= 0.01:
                    winded = True; tot["winded"] += 1; tot["openings"] += 1
                    tot["open_t"] += st["breath"]; t += st["breath"] + 0.3; breath = st["stamina"]
                    break
                if opened: break
                t += st["recover"]
            if opened or winded:
                t += 0.35
                continue
            if side and st.get("sideExit"):
                tot["openings"] += 1; tot["open_t"] += st["sideExit"]; t += st["sideExit"]
            if st.get("endRecover") and len(steps) >= 4:
                t += st["endRecover"]
            # after the combo (still in guard): showboat (Easy any landed; Expert 2+ landed), else a drop (Easy 2+)
            if st.get("showboat") and landed_here > 0 and rng.random() < pick(st["showboat"], r):
                tot["showboats"] += 1; tot["openings"] += 1; tot["open_t"] += st["showSec"]; t += st["showSec"] + 0.3
            elif st.get("showboat2") and landed_here >= 2 and rng.random() < pick(st["showboat2"], r):
                tot["showboats"] += 1; tot["openings"] += 1; tot["open_t"] += st["showSec"]; t += st["showSec"] + 0.3
            elif st.get("drop") and (len(steps) >= 2 or st.get("dropAny")) and rng.random() < pick(st["drop"], r):
                tot["drops"] += 1; tot["openings"] += 1; tot["open_t"] += st["dropSec"]; t += st["dropSec"] + 0.3
            t += rng.uniform(*pick(st["gap"], r))
    m = runs * (seconds - 1.0) / 60.0
    out = {k: (v / m if k not in ("min_tell",) else v) for k, v in tot.items()}
    out["open_share"] = tot["open_t"] / (runs * (seconds - 1.0))
    return out


def guard_hp(rate, hp, broken, regen_delay=2.0, regen=4.0, block=0.52, rest=0.4, seconds=60.0, runs=400, seed=5,
             speeds=(2.0, 4.5)):
    # Player punches at `rate` per s, alternating hands (each hand drains the glove on its side). A noticed punch is
    # blocked (glove damage) with `block` if his defence rest has passed and that glove isn't broken; otherwise 35% of
    # the rest still land on that glove at his closed guard. Damage = lerp(1, 4, s), s from the landed speed (hand speed
    # x1.8 jab), x1.5 at >= 7 m/s.
    breaks, first, down_t = 0, [], 0.0
    for k in range(runs):
        rng = random.Random(seed * 31 + k)
        g = [hp, hp]; last = [-99.0, -99.0]; until = [0.0, 0.0]; nd = 0.0; t = 0.0; got_first = False
        dt = 1.0 / rate
        side = 0
        while t < seconds:
            for i in range(2):
                if until[i] > t: continue
                if t - last[i] >= regen_delay: g[i] = min(hp, g[i] + regen * dt)
            speed = rng.uniform(*speeds) * 1.8
            s = min(1.0, max(0.0, (speed - 1.0) / 8.0))
            dmg = (1 + 3 * s) * (1.5 if speed >= 7.0 else 1.0)
            i = side
            if until[i] <= t:
                hit_glove = (t >= nd and rng.random() < block)
                if hit_glove: nd = t + rest
                elif rng.random() < 0.35: hit_glove = True
                if hit_glove:
                    g[i] -= dmg; last[i] = t
                    if g[i] <= 0:
                        breaks += 1; until[i] = t + broken; g[i] = hp; down_t += broken
                        if not got_first: first.append(t); got_first = True
            side ^= rng.random() < 0.6
            t += dt
    return breaks / (runs * seconds / 60.0), (sum(first) / len(first) if first else None), down_t / (runs * seconds)


if __name__ == "__main__":
    for name in ("Easy", "Hard", "Devil"):
        for rnd in (1, 2, 3):
            for player in ("passive", "guard", "skilled"):
                c = sim(CUR[name], rnd, player)
                n = sim(NEW[name], rnd, player)
                print(f"{name} R{rnd} {player:7s} | punches/min {c['punches']:5.1f} -> {n['punches']:5.1f} | "
                      f"landed/min {c['landed']:5.1f} -> {n['landed']:5.1f} | openings/min {c['openings']:5.1f} -> "
                      f"{n['openings']:5.1f} (stumble {n['stumbles']:.1f} drop {n['drops']:.1f} show {n['showboats']:.1f} "
                      f"taunt {n['taunts']:.1f} winded {n['winded']:.1f} hay {n['hay_dodged']:.1f}) | open time "
                      f"{c['open_share']*100:4.1f}% -> {n['open_share']*100:4.1f}% | min tell {n['min_tell']:.2f}")
        print()
    print("Hard guard HP: punches/s, HP, broken s -> breaks/min, first break s, share of time a glove is down")
    for rnd, hp, br in ((1, 10, 3.5), (2, 12, 3.0), (3, 13, 2.6)):
        for rate in (1.0, 1.5, 2.0):
            b, f, d = guard_hp(rate, hp, br, block=(0.45, 0.52, 0.6)[rnd - 1])
            print(f"  R{rnd} hp {hp} broken {br}s  {rate} p/s -> {b:4.1f} breaks/min, first at {f if f is None else round(f, 1)} s, glove down {d*100:4.1f}%")
    print("Super Man Hard (guard x1.4):")
    for rate in (1.0, 1.5, 2.0):
        b, f, d = guard_hp(rate, 13 * 1.4, 2.6, block=0.6)
        print(f"  {rate} p/s -> {b:4.1f} breaks/min, first at {f if f is None else round(f, 1)} s, down {d*100:4.1f}%")
