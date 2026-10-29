"""diff_*.json (ZZ_Difficulty) -> difficulty.json: moi level 1 dong + diem do kho 0-100."""
import json, sys

files, out = sys.argv[1:-1], sys.argv[-1]
levels = [l for f in files for l in json.load(open(f, encoding="utf-8"))["levels"]]

STUCK = "Kẹt"
SHORT = {"Kẹt": "Kẹt (mồi nhử)", "Thua combat": "Đánh enemy mạnh hơn", "Item làm": "Item/bẫy", "Phục kích": "Phục kích",
         "Nổ Bomber": "Bomber nổ", "Range Enemy": "Bị Range bắn", "Vượt giới hạn": "Đi vòng quá lâu", "Hết phase": "Không tới đích"}

def short(reason):
    return next((v for k, v in SHORT.items() if reason.startswith(k)), reason)

rows = []
for l in sorted(levels, key=lambda x: x["index"]):
    runs = l["runs"] or 1
    if l.get("error"):
        rows.append({"level": l["index"], "name": l["root"], "error": l["error"]})
        continue
    ws, wg, wr = l["winSensible"] / runs, l["winGreedy"] / runs, l["winRandom"] / runs
    margins = [p["arrivalMin"] / p["ceilingValue"] for p in l["phases"] if p["ceilingValue"] > 0 and p["arrivalMin"] > 0]
    margin = min(margins) if margins else None
    bait = sum(c["n"] for c in l["reasonsSensible"] if c["key"].startswith(STUCK)) / runs
    blocked = ws == 0
    tight = 1.0 if blocked else 0.0 if margin is None else min(1.0, max(0.0, (1.3 - margin) / 0.3))
    score = round(100 * (0.35 * (1 - ws) + 0.30 * (1 - wr) + 0.25 * tight + 0.10 * (1 - wg)))
    # Ưu tiên lý do thua của người chơi cẩn thận; bấm bừa gần như luôn thua vì đánh enemy mạnh hơn.
    main_loss = next((short(src[0]["key"]) for src in (l["reasonsSensible"], l["reasonsGreedy"], l["reasonsRandom"]) if src), "")
    if blocked:
        main_loss = "Không có đường qua"
    bait_nodes = ", ".join(f'P{int(s["key"].split(":")[0]) + 1} {s["key"].split(":")[1]} ({s["n"]})' for s in l["stuckAfter"][:3])
    rows.append({
        "level": l["index"], "name": l["root"], "phases": len(l["phases"]), "startPower": l["startPower"],
        "score": score, "winSensible": round(ws, 3), "winGreedy": round(wg, 3), "winRandom": round(wr, 3),
        "bait": round(bait, 3), "margin": round(margin, 2) if margin is not None else None,
        "goal": " / ".join(f'{p["ceilingNode"] or "-"} {p["ceilingValue"]:,}' for p in l["phases"]),
        "mainLoss": main_loss, "baitNodes": bait_nodes, "blocked": 1 if blocked else 0, "error": "",
    })

json.dump(rows, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=0)
print(len(rows), "rows; errors:", [r["level"] for r in rows if r.get("error")])
