"""Draws the ten mazes (board_1-10.png) from the artist's Maze.png (hedge) and MazeBG.png (floor), copied from the server folder
RescueBallDoorMaze/Assets to Docs/Tools/maze_art, and the paths in levels.json: the hedge lies on the floor and the paths are cut out of it;
the paths and the outside of the hedge have the same bumpy leaf edge. Run after changing levels.json or either picture (needs numpy)."""
import json, os
import numpy as np
from PIL import Image, ImageDraw
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Docs", "Tools", "maze_art"); OUT = os.path.join(ROOT, "Assets", "ImportedAssets", "0GameAssets", "RescueBall")
K, U, RIM = 4, 412, 26      # work at 4 px per game unit; board 412 x 412 units = 9 x 9 tiles of 40 + a rim of 26
N = U * K
hedge, floor = [Image.open(os.path.join(ART, n + ".png")).convert("RGBA").resize((N, N), Image.LANCZOS) for n in ("Maze", "MazeBG")]
cut = hedge.width // 6     # only the inside of the hedge picture: its own wavy outline is replaced by leaf bumps
hedge_a = np.array(hedge.crop((cut, cut, N - cut, N - cut)).resize((N, N), Image.LANCZOS)); floor_a = np.array(floor)

def outline(rnd):
    """The outer shape of the hedge: a rounded square with the same leaf bumps as along the paths. Nothing is drawn outside it."""
    im = Image.new("L", (N, N)); dr = ImageDraw.Draw(im)
    edge, r0, corner = 2.4 * K, 18 * K, 30 * K
    b = edge + 1.6 * K; dr.rounded_rectangle((b, b, N - 1 - b, N - 1 - b), corner, fill=255)
    a, c = edge + r0, corner - r0 + 4 * K                    # bump centres: a rounded square 18 units further in
    side = N - 2 * (a + c); arc = np.pi / 2 * c; total = 4 * (side + arc); n = round(total / (23 * K))
    for i in range(n):
        t = i * total / n; q = int(t // (side + arc)); t -= q * (side + arc)
        if t < side: x, y = a + c + t, a
        else: w = (t - side) / c; x, y = N - a - c + c * np.sin(w), a + c - c * np.cos(w)
        for _ in range(q): x, y = N - y, x                   # the next side: a quarter turn
        r = r0 + rnd.uniform(0, 1.8) * K; dr.ellipse((x - r, y - r, x + r, y + r), fill=255)
    return im

def leaves(rects, rnd):
    """Wall mask round the path rectangles: pulled back a little, then round leaf bumps along every edge (about 2 units either way)."""
    y, x = np.mgrid[0:N, 0:N].astype(np.float32); dist = np.full((N, N), 1e9, np.float32)
    for x0, y0, x1, y1 in rects:
        dist = np.minimum(dist, np.hypot(np.maximum(np.maximum(x0 - x, x - x1), 0), np.maximum(np.maximum(y0 - y, y - y1), 0)))
    wall = dist > 1.6 * K
    im = Image.fromarray((wall * 255).astype("uint8")); dr = ImageDraw.Draw(im)
    r0 = 18 * K
    q = np.argwhere(np.abs(dist - r0) < .8).astype(np.float32)   # the line 18 units inside the wall
    v = np.zeros_like(q); best = np.full(len(q), 1e9, np.float32)   # which way the nearest path lies: both sides of a thin wall get their own leaves
    for x0, y0, x1, y1 in rects:
        dy, dx = np.clip(q[:, 0], y0, y1) - q[:, 0], np.clip(q[:, 1], x0, x1) - q[:, 1]
        d = np.hypot(dy, dx); m = d < best; best[m] = d[m]; v[m] = np.stack((dy, dx), 1)[m]
    v /= best[:, None]
    near = np.full(len(q), 1e9, np.float32); gap = 23 * K; kept = []
    while len(q) and near.max() >= gap:                          # leaf after leaf, each right next to the last one
        ok = np.where(near >= gap, near, 1e9); n = int(ok.argmin()); kept.append(q[n])
        near = np.where(v @ v[n] > -.5, np.minimum(near, np.hypot(q[:, 0] - q[n][0], q[:, 1] - q[n][1])), near)
    for y, x in kept:
        r = r0 + (rnd.uniform(0, 1.8)) * K; dr.ellipse((x - r, y - r, x + r, y + r), fill=255)
    return np.array(im) > 127

def board(L):
    rects = [[(RIM + (v - 2) * 40) * K for v in (c["x0"], c["y0"], c["x1"] + 1, c["y1"] + 1)] for c in L["carve"]]
    wall = leaves(rects, np.random.RandomState(L["n"]))
    d = 4 * K; low = np.zeros_like(wall); low[d:] = wall[:-d]
    a = floor_a.copy(); a[..., 3] = 255
    a[low & ~wall, :3] = (a[low & ~wall, :3] * .72).astype("uint8")   # the hedge throws a small shadow, so walls read as walls
    a[wall, :3] = hedge_a[wall, :3]
    a[..., 3] = np.array(outline(np.random.RandomState(100 + L["n"])))   # the floor only shows through the paths, never outside the hedge
    Image.fromarray(a).resize((1030, 1030), Image.LANCZOS).save(os.path.join(OUT, "board_%d.png" % L["n"]))
if __name__ == "__main__":
    from multiprocessing import Pool
    with Pool(4) as pool: pool.map(board, json.load(open(os.path.join(ROOT, "Docs", "Tools", "levels.json")))["levels"])
    print("10 boards ->", OUT)
