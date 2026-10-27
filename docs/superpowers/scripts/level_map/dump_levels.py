"""Doc LevelDatabase + LevelConfigSO + MapGraphSO (Unity YAML) -> levels.json. Chi doc, khong ghi asset."""
import json, os, re, sys

ROOT = sys.argv[1]  # .../Assets
OUT = sys.argv[2]
DB_NAMES = ["LevelDatabase_Normal", "LevelDatabase_TapJoy"]

guid_path = {}
for base in [os.path.join(ROOT, "_Game", "Data"), os.path.join(ROOT, "_Game", "Scripts")]:
    for dp, _, fs in os.walk(base):
        for f in fs:
            if not f.endswith(".meta"):
                continue
            p = os.path.join(dp, f)
            with open(p, encoding="utf-8", errors="ignore") as fh:
                m = re.search(r"^guid: (\w+)", fh.read(), re.M)
            if m:
                guid_path[m.group(1)] = p[:-5]

def read(p):
    with open(p, encoding="utf-8-sig", errors="ignore") as fh:
        return fh.read()

def field(txt, name, default=None):
    m = re.search(r"^  " + name + r": ?(.*)$", txt, re.M)
    return m.group(1).strip() if m else default

def guid_of(s):
    m = re.search(r"guid: (\w+)", s or "")
    return m.group(1) if m else None

def class_of(txt):
    g = guid_of(field(txt, "m_Script"))
    p = guid_path.get(g)
    return os.path.splitext(os.path.basename(p))[0] if p else "?"

entity_cache = {}
def entity(g):
    if g in entity_cache:
        return entity_cache[g]
    p = guid_path.get(g)
    info = {"name": "?", "cls": "?"}
    if p and os.path.exists(p):
        t = read(p)
        info = {"name": field(t, "m_Name"), "cls": class_of(t),
                "power": field(t, "power"), "value": field(t, "value"),
                "itemType": field(t, "itemType"), "isBombTrap": field(t, "isBombTrap"),
                "contentMode": field(t, "contentMode")}
        for k in ("power", "value", "itemType", "contentMode"):
            if info[k] is not None and re.fullmatch(r"-?\d+", info[k]):
                info[k] = int(info[k])
    entity_cache[g] = info
    return info

def parse_graph(g):
    p = guid_path.get(g)
    if not p:
        return None
    t = read(p)
    nodes = []
    part = t.split("\n  nodes:\n", 1)[1].split("\n  connections:", 1)[0] if "\n  nodes:\n" in t else ""
    for blk in re.split(r"\n  - id: ", "\n" + part)[1:]:
        nid = blk.split("\n", 1)[0].strip()
        pm = re.search(r"localPosition: \{x: ([-\d.e]+), y: ([-\d.e]+)", blk)
        nb = re.findall(r"^    - (\S+)$", blk, re.M)
        nodes.append({"id": nid, "x": float(pm.group(1)), "y": float(pm.group(2)), "nb": nb})
    return {"name": field(t, "m_Name"), "nodes": nodes}

def parse_level(g):
    p = guid_path.get(g)
    if not p:
        return None
    t = read(p)
    lv = {"name": field(t, "m_Name"), "levelId": field(t, "levelId"), "levelType": field(t, "levelType"),
          "enemyTheme": field(t, "enemyTheme"), "timer": field(t, "timerSeconds"),
          "start": field(t, "playerStartNodeId"), "startPower": field(t, "playerStartPower"),
          "graph": parse_graph(guid_of(field(t, "mapGraphSO")))}
    nxt = re.search(r"^  nextPhases:\n((?:  - .*\n)*)", t, re.M)
    lv["next"] = re.findall(r"guid: (\w+)", nxt.group(1)) if nxt else []
    spawns = []
    part = t.split("\n  spawnConfigs:\n", 1)[1] if "\n  spawnConfigs:\n" in t else ""
    for blk in re.split(r"\n  - nodeId: ", "\n" + part)[1:]:
        nid = blk.split("\n", 1)[0].strip()
        ents = []
        for eb in re.split(r"\n    - data: ", blk)[1:]:
            e = dict(entity(guid_of(eb.split("\n", 1)[0])))
            def ef(n):
                m = re.search(r"^      " + n + r": ?(.*)$", eb, re.M)
                return m.group(1).strip() if m else None
            po = int(ef("powerOverride") or -1)
            e["powerOverride"] = po
            e["rv"] = ef("requireRewardedAd") == "1"
            if ef("useItemTypeOverride") == "1":
                e["itemType"] = int(ef("itemTypeOverride"))
            e["tp"] = int(ef("teleportPairId") or -1)
            e["lever"] = int(ef("leverTriggerId") or -1)
            e["req"] = ef("requiredTriggerIds") or ""
            if ef("overrideRewardRoomContent") == "1":
                e["contentMode"] = int(ef("rewardRoomContentModeOverride") or 0)
            e["ambushPower"] = int(ef("rewardRoomAmbushPowerOverride") or -1)
            rw = re.findall(r"powerMode: (\d+)\n\s+value: (-?\d+)", eb)
            e["rewards"] = [[int(a), int(b)] for a, b in rw]
            ents.append(e)
        spawns.append({"node": nid, "ents": ents})
    lv["spawns"] = spawns
    return lv

out = {}
for db in DB_NAMES:
    dbp = next((v for v in guid_path.values() if os.path.basename(v) == db + ".asset"), None)
    if not dbp:
        continue
    levels = []
    for i, g in enumerate(re.findall(r"guid: (\w+)", read(dbp).split("\n  levels:\n", 1)[1].split("\n  [a-z]", 1)[0])):
        first = parse_level(g)
        if not first:
            continue
        phases = [first]
        for ng in first["next"]:
            ph = parse_level(ng)
            if ph:
                phases.append(ph)
        levels.append({"index": i + 1, "phases": phases})
    out[db] = levels

with open(OUT, "w", encoding="utf-8") as fh:
    json.dump(out, fh, ensure_ascii=False)
print({k: len(v) for k, v in out.items()}, "entities:", len(entity_cache))
print(sorted({(e["cls"]) for e in entity_cache.values()}))
