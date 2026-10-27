import json, sys, datetime

src, tpl, out = sys.argv[1:4]
d = json.load(open(src, encoding="utf-8"))

def slim_ent(e):
    r = {"n": e["name"], "c": e["cls"], "po": e["powerOverride"]}
    if isinstance(e.get("power"), int): r["p"] = e["power"]
    if isinstance(e.get("value"), int): r["v"] = e["value"]
    if isinstance(e.get("itemType"), int): r["t"] = e["itemType"]
    if e.get("isBombTrap") == "1": r["bomb"] = 1
    if e.get("rv"): r["rv"] = 1
    if e["tp"] >= 0: r["tp"] = e["tp"]
    if e["lever"] >= 0: r["lever"] = e["lever"]
    if e["req"]: r["req"] = e["req"]
    if isinstance(e.get("contentMode"), int) and e["contentMode"]: r["cm"] = e["contentMode"]
    if e["ambushPower"] >= 0: r["ap"] = e["ambushPower"]
    if e["rewards"]: r["rw"] = e["rewards"]
    return r

dbs = {}
for db, levels in d.items():
    dbs[db] = [{"index": l["index"], "phases": [{
        "name": p["name"], "levelId": p["levelId"], "levelType": int(p["levelType"] or 0), "enemyTheme": int(p["enemyTheme"] or 0),
        "timer": p["timer"], "start": p["start"], "startPower": p["startPower"],
        "graph": {"nodes": [{"id": n["id"], "x": round(n["x"], 2), "y": round(n["y"], 2), "nb": n["nb"]} for n in p["graph"]["nodes"]]} if p["graph"] else None,
        "spawns": [{"node": s["node"], "ents": [slim_ent(e) for e in s["ents"]]} for s in p["spawns"]],
    } for p in l["phases"]]} for l in levels]

payload = {"generated": datetime.datetime.now().strftime("%Y-%m-%d %H:%M"), "dbs": dbs}
html = open(tpl, encoding="utf-8").read().replace("/*__DATA__*/", json.dumps(payload, ensure_ascii=False, separators=(",", ":")).replace("</", "<\\/"))
open(out, "w", encoding="utf-8").write(html)
print(len(html))
