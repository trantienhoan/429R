"""Reads the game's tracking numbers from Steam (2026-12-15): what % of all players has each achievement (where players
stop: the ROOM_* steps in order) and the summed stats of all players (what they do: kills by fist / weapon / throw...,
things broken by each way, deaths...).

    python Exports/Achievements/read_steam_stats.py                 (from the repo root; plain Python 3, no packages)
    (each run saves a dated .csv; the next run shows how much each number changed since the last saved one)
    python Exports/Achievements/read_steam_stats.py --appid 440     (another game, to check the script works)
    python Exports/Achievements/read_steam_stats.py --appid 17740 --stat global.map.emp_isle   (a stat total there)

It uses Steam's public Web API (no key, no login):
  - ISteamUserStats/GetGlobalAchievementPercentagesForApp: each achievement's % of players.
  - ISteamUserStats/GetGlobalStatsForGame: the sum of each stat over all players. Only stats ticked "Aggregated" on
    Steamworks have one, and only once the stats are published.
The achievement and stat names come from Assets/Scripts/Steam/Achievements.cs, so they stay in step with the game.
Prints a report and saves it as Exports/Achievements/stats/steam_stats_<date>.md (+ a .csv of every number).
Steam's own date range on GetGlobalStatsForGame (startdate / enddate) was tried 2026-12-15 and sent back the all-time
total for 1, 7 and 59 days alike, so "what changed lately" comes from the saved runs instead.
"""
import argparse
import csv
import datetime
import glob
import json
import os
import re
import sys
import urllib.error
import urllib.parse
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
HUB = os.path.join(ROOT, "Assets", "Scripts", "Steam", "Achievements.cs")
OUT = os.path.join(HERE, "stats")
APP_ID = 4665910
API = "https://api.steampowered.com/ISteamUserStats/"

# The funnel, in game order (where players stop).
FUNNEL = ["ROOM_STORAGE", "ROOM_BEDROOM", "ROOM_LIVINGROOM", "ROOM_PLAYROOM", "REACH_ROOFTOP", "BOSS_FIGHT",
          "BEAT_THE_BOSS", "THE_WHOLE_SEED"]
# Stats shown as shares of a whole (what players use most).
SHARES = {
    "Kills by way": ["KILLS_FIST", "KILLS_WEAPON", "KILLS_THROWN", "KILLS_ARROW", "KILLS_BLAST", "KILLS_BEAM"],
    "Breaks by way": ["BREAKS_THROWN", "BREAKS_WEAPON", "BREAKS_FIST"],
    "Mini bosses by kind": ["MINI_SPIDER", "MINI_ROACH", "MINI_BEE"],
}


def names_from_hub():
    """(achievements, stats) API names, in the order Achievements.cs lists them."""
    text = open(HUB, encoding="utf-8").read()
    achievements, stats = [], []
    for ident, api in re.findall(r"\b([A-Z][A-Za-z0-9]*)\s*=\s*\"([A-Z0-9_]+)\"", text):
        (stats if ident.startswith("Stat") else achievements).append(api)
    return list(dict.fromkeys(achievements)), list(dict.fromkeys(stats))


def get(method, params):
    url = API + method + "/?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(url, headers={"User-Agent": "steam-stats-reader"})
    try:
        with urllib.request.urlopen(req, timeout=20) as r:
            return json.loads(r.read().decode("utf-8")), None
    except urllib.error.HTTPError as e:
        return None, f"HTTP {e.code} {e.reason}"
    except (urllib.error.URLError, TimeoutError) as e:
        return None, str(e)
    except json.JSONDecodeError:
        return None, "Steam sent something that isn't JSON"


def achievement_percents(appid):
    data, err = get("GetGlobalAchievementPercentagesForApp/v0002", {"gameid": appid})
    if err:
        if "403" in err:
            err += " (likely because the game is not out yet or its achievements are not published)"
        return {}, err
    rows = (data or {}).get("achievementpercentages", {}).get("achievements", [])
    return {r["name"]: float(r["percent"]) for r in rows}, None if rows else "no achievement percentages yet"


def stat_totals(appid, stats):
    """The total of each stat (None where Steam has none). Asked one at a time, so one stat Steam doesn't know can't
    hide the rest."""
    totals, errors = {}, []
    for name in stats:
        params = {"appid": appid, "count": 1, "name[0]": name}
        data, err = get("GetGlobalStatsForGame/v0001", params)
        resp = (data or {}).get("response", {})
        if err or resp.get("result") != 1:
            totals[name] = None
            errors.append(f"{name}: {err or resp.get('error', 'no total')}")
            continue
        g = resp.get("globalstats", {}).get(name, {})
        totals[name] = int(float(g.get("total", 0))) if "total" in g else None
    return totals, errors


def pct(part, whole):
    return f"{100.0 * part / whole:5.1f}%" if whole else "    -"


def stem_for(appid, day):
    return os.path.join(OUT, f"steam_stats_{day}" if appid == APP_ID else f"steam_stats_{appid}_{day}")


def last_saved(appid, today):
    """(date, {(kind, name): value}) of this app's newest saved run before today, or (None, {})."""
    name = re.compile(re.escape(os.path.basename(stem_for(appid, "@"))).replace("@", r"(\d{4}-\d{2}-\d{2})") + r"\.csv$")
    runs = []
    for f in glob.glob(os.path.join(OUT, "steam_stats_*.csv")):
        m = name.match(os.path.basename(f))
        if m and m.group(1) < today:
            runs.append((m.group(1), f))
    if not runs:
        return None, {}
    day, path = max(runs)
    old = {}
    with open(path, newline="", encoding="utf-8") as f:
        for row in csv.DictReader(f):
            if row.get("value", "") != "":
                old[(row["kind"], row["name"])] = float(row["value"])
    return day, old


def change(new, old):
    if new is None or old is None:
        return ""
    d = new - old
    return f"{d:+.1f}" if isinstance(new, float) and not float(new).is_integer() else f"{int(d):+d}"


def report(appid, extra_stats=()):
    achievements, stats = names_from_hub()
    if appid != APP_ID:
        stats = list(extra_stats)
    today = datetime.date.today().isoformat()
    since, old = last_saved(appid, today)
    percents, perr = achievement_percents(appid)
    totals, serr = stat_totals(appid, stats) if stats else ({}, [])
    lines = [f"# Steam stats, app {appid}, {today}", ""]
    if since:
        lines += [f"The +/- columns are the change since the saved run of {since}.", ""]

    lines += ["## Where players stop (% of all players with each step)", ""]
    if appid == APP_ID:
        lines += ["| Step | Players | Lost since the step before |", "|---|---|---|"]
        before = None
        for step in FUNNEL:
            p = percents.get(step)
            lost = f"{before - p:.1f} points" if p is not None and before is not None else ""
            lines.append(f"| {step} | {f'{p:.1f}%' if p is not None else '-'} | {lost} |")
            if p is not None:
                before = p
        lines.append("")
    lines += ["## Every achievement (% of players)", "", "| Achievement | Players | +/- |", "|---|---|---|"]
    order = achievements if appid == APP_ID else sorted(percents, key=lambda n: -percents[n])
    for name in order:
        p = percents.get(name)
        lines.append(f"| {name} | {f'{p:.1f}%' if p is not None else '-'} | "
                     f"{change(p, old.get(('achievement_percent', name)))} |")
    if perr:
        lines += ["", f"(Achievements: {perr}.)"]
    lines.append("")

    if stats:
        lines += ["## What players do (stat totals, all players added up)", "", "| Stat | All time | +/- |",
                  "|---|---|---|"]
        for name in stats:
            t = totals.get(name)
            lines.append(f"| {name} | {t if t is not None else '-'} | {change(t, old.get(('stat_total', name)))} |")
        lines.append("")
    if appid == APP_ID:
        lines += ["(BEST_* rows are each player's best added up, not one player's best.)", ""]
        for title, group in SHARES.items():
            vals = [totals.get(n) or 0 for n in group]
            whole = sum(vals)
            if whole == 0:
                continue
            lines += [f"**{title}** (of {whole}): " + ", ".join(f"{n} {pct(v, whole).strip()}" for n, v in zip(group, vals)), ""]
        deaths, kills = totals.get("DEATHS") or 0, totals.get("ENEMIES_KILLED") or 0
        if deaths:
            lines += [f"**Enemies per death:** {kills / deaths:.1f}", ""]
        kinds = {k: totals.get(n) or 0 for k, n in (("bugs", "BUGS_SMASHED"), ("slimes", "SLIMES_KILLED"), ("heads", "HEADS_KILLED"))}
        if kills and any(kinds.values()):
            lines += ["**Of all kills:** " + ", ".join(f"{k} {pct(v, kills).strip()}" for k, v in kinds.items()), ""]
    if serr:
        why = {e.split(": ", 1)[-1] for e in serr}
        if len(why) == 1:  # the same answer for every stat: say it once
            lines += [f"(No stat totals: Steam says \"{why.pop()}\" for all {len(serr)} stats.)"]
        else:
            lines += ["(Stats Steam had no total for: " + "; ".join(serr[:6]) + ("; ..." if len(serr) > 6 else "") + ".)"]
        lines += ["(A stat needs \"Aggregated\" ticked on Steamworks and the stats published.)", ""]
    return "\n".join(lines), percents, totals


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--appid", type=int, default=APP_ID, help="the Steam app (default: the game)")
    ap.add_argument("--stat", action="append", default=[], help="with --appid: a stat to total there (repeatable)")
    ap.add_argument("--no-save", action="store_true", help="print only")
    a = ap.parse_args()
    text, percents, totals = report(a.appid, a.stat)
    print(text)
    if a.no_save:
        return
    os.makedirs(OUT, exist_ok=True)
    stem = stem_for(a.appid, datetime.date.today().isoformat())
    with open(stem + ".md", "w", encoding="utf-8") as f:
        f.write(text + "\n")
    with open(stem + ".csv", "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["kind", "name", "value"])
        for n, p in percents.items():
            w.writerow(["achievement_percent", n, p])
        for n, t in totals.items():
            w.writerow(["stat_total", n, "" if t is None else t])
    print(f"\nSaved {stem}.md and .csv", file=sys.stderr)


if __name__ == "__main__":
    main()
