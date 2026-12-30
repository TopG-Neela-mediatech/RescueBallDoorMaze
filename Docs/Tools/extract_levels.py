"""Reads the ten LEVELS out of RescueBallDoorMazeGDD/Rescue Ball.html -> Docs/Tools/levels.json (the one source for the board
pictures (make_board_art.py) and the LevelData assets (Tools > Rescue Ball > Build Scene)). Only needed again if the HTML changes."""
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
# The user's rules: animated animals are trapped in the blue cage, the robot is the rescuer; yellow buttons open barriers, the winning hole has the flag.
ANIMALS = ["Monkey", "Puppy", "Tiger", "Owl", "Deer", "Kitten", "Bunny", "Otter", "Bear", "Elephant"]
for l, a in zip(out, ANIMALS):
    n = len(l["switches"])
    l["title"] = "Free the " + a
    l["objective"] = ("Roll over the yellow button%s, then" % ("s" if n > 1 else "") if n else "Roll the ball") + " into the hole with the flag to open the %s's cage." % a.lower()
FAIR_TIPS.update({1: "Hold a purple button to turn the maze. The ball rolls downhill!", 3: "Press the first button, go back to the fork, then find the other one.",
                  4: "Both ways lead to the flag. Turn gently past the empty hole on the short way!",
                  5: "Press both buttons. Wait for the moving gate to open, then roll through.", 6: "Follow the spiral inwards. Each button opens the gate ahead.",
                  8: "Use the little nooks to wait. Cross when the moving gate is open.", 9: "In the last room, let the ball drop to the bottom row, then roll to the flag.",
                  10: "Spiral in, wait for the moving gate, and keep to the bottom row at the end."})
for l in out:
    if l["n"] in FAIR_HOLES:
        assert len(FAIR_HOLES[l["n"]]) == len(l["holes"]) or l["n"] == 9
        l["holes"] = [dict(x=x, y=y) for x, y in FAIR_HOLES[l["n"]]]
    l["tip"] = FAIR_TIPS.get(l["n"], l["tip"])
json.dump({"levels": out}, open(os.path.join(ROOT, "Docs", "Tools", "levels.json"), "w"), indent=1)
print(len(out), "levels")
