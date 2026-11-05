import json, sys

src, outdir = sys.argv[1], sys.argv[2]
d = json.load(open(src, encoding="utf-8"))[sys.argv[3] if len(sys.argv) > 3 else "LevelDatabase_Normal"]

def fmt(n):
    if n is None: return ""
    a = abs(n)
    if a >= 1e6: return (f"{n/1e6:.1f}".rstrip("0").rstrip(".")) + "M"
    if a >= 1e4: return (f"{n/1e3:.1f}".rstrip("0").rstrip(".")) + "k"
    return str(n)

def cat(e):
    c = e["cls"]
    if c == "BossEntityDataSO": return "B"
    if c == "RangeEnemyDataSO": return "R"
    if c == "BomberDataSO": return "M"
    if c == "EnemyDataSO": return "E"
    if c == "RewardRoomDataSO": return "A" if e.get("contentMode") == 1 else "$"
    if c == "EndRoomDataSO": return "N"
    if c == "PrincessDataSO": return "P"
    if c == "TeleportGateDataSO": return "T"
    if c == "LeverDataSO": return "L"
    if c == "DoorDataSO": return "D"
    if c == "ItemDataSO": return ["+", "-", "x", "K"][e.get("itemType") or 0]
    return ""

PRIO = "BPNRMEA$x+-KTDL"

def power(e):
    if e["powerOverride"] >= 0: return e["powerOverride"]
    if e["cls"] == "ItemDataSO": return e.get("value") if isinstance(e.get("value"), int) else None
    return e.get("power") if isinstance(e.get("power"), int) else None

def label(e):
    c, p = cat(e), power(e)
    if c == "+": return "+" + fmt(p)
    if c == "-": return "−" + fmt(p)
    if c == "x": return "×" + fmt(p)
    if c == "A": return "!" + fmt(e["ambushPower"]) if e["ambushPower"] >= 0 else "!"
    if c == "$":
        rw = [r for r in e["rewards"] if r[0] > 0]
        return "/".join(("×" if r[0] == 2 else "+") + fmt(r[1]) for r in rw) or "$"
    if c in "BERM" and c: return fmt(p)
    if c == "T": return "T" + str(e["tp"]) if e["tp"] >= 0 else "T"
    return ""

W = 560; PAD = 40

def phase(p, multi, pi):
    nodes = p["graph"]["nodes"] if p["graph"] else []
    num = lambda s: int(s.split("_")[-1]) if s.split("_")[-1].isdigit() else s
    xs = [n["x"] for n in nodes] or [0]; ys = [n["y"] for n in nodes] or [0]
    mnx, mxx, mny, mxy = min(xs), max(xs), min(ys), max(ys)
    sc = (W - PAD * 2) / max(mxx - mnx, 1)
    H = max(220, round((mxy - mny) * sc + PAD * 2))
    pos = {n["id"]: (round(PAD + (n["x"] - mnx) * sc), round(H - PAD - (n["y"] - mny) * sc)) for n in nodes}
    seen, edges = set(), []
    for n in nodes:
        for m in n["nb"]:
            k = tuple(sorted([n["id"], m]))
            if k in seen or m not in pos: continue
            seen.add(k); edges.append([num(n["id"]), num(m)])
    sp = {s["node"]: s["ents"] for s in p["spawns"]}
    st = {"en": 0, "mx": 0, "bo": 0, "bu": 0, "de": 0, "rv": 0}
    out_nodes = []
    for n in nodes:
        ents = sp.get(n["id"], [])
        cats = [cat(e) for e in ents]
        main = next((c for c in PRIO if c in cats), "")
        lbl = " ".join(x for x in (label(e) for e in ents) if x)
        rv = 1 if any(e["rv"] for e in ents) else 0
        names = ", ".join(e["name"] for e in ents)
        x, y = pos[n["id"]]
        out_nodes.append([num(n["id"]), x, y, main, lbl, rv, len(ents)])
        for e in ents:
            c, pw = cat(e), power(e) or 0
            if c in "ERM" and c: st["en"] += 1; st["mx"] = max(st["mx"], pw)
            if c == "B": st["bo"] = max(st["bo"], pw)
            if c == "+": st["bu"] += pw
            if c == "-": st["de"] += pw
            if e["rv"]: st["rv"] += 1
    lt = ["Normal", "SaveTheGirl", "Boss"][int(p["levelType"] or 0)] if (p["levelType"] or "0").isdigit() and int(p["levelType"] or 0) < 3 else p["levelType"]
    info = (f"Start {p['start']} · Power {fmt(int(p['startPower'] or 0))}  |  Enemy {st['en']} · max {fmt(st['mx'])}"
            + (f" · Boss {fmt(st['bo'])}" if st["bo"] else "")
            + f"  |  Buff +{fmt(st['bu'])} · DeBuff −{fmt(st['de'])} · RV {st['rv']}  |  {lt} · {p['timer']}s · id {p['levelId']}")
    title = (f"Phase {pi+1} · " if multi else "") + p["name"]
    linked = {a for e in edges for a in e}
    lonely = [str(n[0]) for n in out_nodes if n[0] not in linked]
    warn = (f"⚠ {p['graph']['name']}: {len(lonely)} node không có cạnh nối (neighborIds trống): " + ", ".join(lonely)) if lonely and len(out_nodes) > 1 else ""
    return [title, info, num(p["start"]) if p["start"] else -1, H, out_nodes, edges, warn]

levels = [[l["index"], [phase(p, len(l["phases"]) > 1, i) for i, p in enumerate(l["phases"])]] for l in d]
for ci in range(4):
    chunk = levels[ci * 20:(ci + 1) * 20]
    s = json.dumps(chunk, ensure_ascii=False, separators=(",", ":"))
    open(f"{outdir}/chunk{ci}.json", "w", encoding="utf-8").write(s)
    print(ci, len(s))
