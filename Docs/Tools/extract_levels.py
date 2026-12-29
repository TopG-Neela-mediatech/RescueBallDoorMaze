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
# Five mazes of the prototype had a hole right on the way the ball rolls by itself, so only exact angles (level 5: the board nearly
# upside down) could win. Their holes moved off that way: the bottom of the last room is clear, a hole only catches a ball when the
# board is turned too far. Chosen and checked with the five "children" of Tools > Rescue Ball > Check Mazes.
FAIR_HOLES = {4: [(3, 4), (5, 6)], 5: [(6, 9)], 7: [(4, 6), (7, 6), (6, 7)], 9: [(5, 8), (7, 8), (8, 8)], 10: [(4, 7), (6, 7)]}
FAIR_TIPS = {4: "Both ways lead to the pocket. Turn gently past the holes on the short way!",
             7: "Let the ball drop to the bottom row, then roll along it. The holes are higher up!",
             9: "In the last room, let the ball drop to the bottom row, then roll to the pocket.",
             10: "Spiral in, wait for the shutter, and keep to the bottom row at the end."}
# The robot is the rescuer here, not the one who is trapped (the user's rule; the GDD has him behind the doors of levels 1 and 5).
ANIMALS = {1: "Roll the ball into the pocket to release the monkey's door latch.", 5: "Complete the switch sequence, pass the shutter and reach the pocket to let the deer out."}
for l in out: l["objective"] = ANIMALS.get(l["n"], l["objective"])
for l in out:
    if l["n"] in FAIR_HOLES:
        assert len(FAIR_HOLES[l["n"]]) == len(l["holes"]) or l["n"] == 9
        l["holes"] = [dict(x=x, y=y) for x, y in FAIR_HOLES[l["n"]]]
    l["tip"] = FAIR_TIPS.get(l["n"], l["tip"])
json.dump({"levels": out}, open(os.path.join(ROOT, "Docs", "Tools", "levels.json"), "w"), indent=1)
print(len(out), "levels")
