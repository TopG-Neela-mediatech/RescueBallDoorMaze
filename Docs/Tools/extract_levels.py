"""Reads the ten LEVELS out of RescueBallDoorMazeGDD/Rescue Ball.html -> Docs/Tools/levels.json (the one source for the board
pictures (make_game_art.py) and the LevelData assets (Tools > Rescue Ball > Build Scene)). Only needed again if the HTML changes."""
import json, os, re
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
src = open(os.path.join(ROOT, "RescueBallDoorMazeGDD", "Rescue Ball.html"), encoding="utf-8").read()
js = src[src.index("const LEVELS = [") + 15:]
js = js[:js.index("];") + 1]
js = re.sub(r'([{,\s])([A-Za-z]+):(?=\s*["\[\d{tfn-])', r'\1"\2":', js)   # bare keys -> "keys"
js = re.sub(r",(\s*[\]}])", r"\1", js)
levels = json.loads(js)
pt = lambda q: {"x": q[0], "y": q[1]}
out = [dict(n=L["n"], title=L["name"], objective=L["objective"], tip=L["tip"],
            carve=[dict(x0=c[0], y0=c[1], x1=c[2], y1=c[3]) for c in L["carve"]], start=pt(L["S"]), goal=pt(L["G"]),
            switches=[dict(number=s["n"], x=s["x"], y=s["y"], gate=s.get("gate", -1),
                           shutter=s.get("starts", 0 if s.get("startsShutter") else -1)) for s in L["sw"]],
            gates=L["gates"], holes=[pt(h) for h in L["holes"]], shutters=L.get("shutters") or []) for L in levels]
# Two mazes of the prototype were too hard for small children (exact timing or exact angles). The smallest change that fixes each one:
# maze 7: one hole moves by one tile; maze 9: one hole is taken out. Checked with Tools > Rescue Ball > Check Mazes (the "clumsy player").
HOLE_MOVES = {7: ((6, 7), (7, 7)), 9: ((7, 9), None)}
def move_holes(levels):
    for l in levels:
        if l["n"] in HOLE_MOVES:
            a, b = HOLE_MOVES[l["n"]]
            assert dict(x=a[0], y=a[1]) in l["holes"], l["n"]
            l["holes"] = [dict(x=b[0], y=b[1]) if (h["x"], h["y"]) == a and b else h for h in l["holes"] if b or (h["x"], h["y"]) != a]
move_holes(out)
json.dump({"levels": out}, open(os.path.join(ROOT, "Docs", "Tools", "levels.json"), "w"), indent=1)
print(len(out), "levels")
