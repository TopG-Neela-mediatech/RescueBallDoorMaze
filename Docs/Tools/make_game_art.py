"""Cuts the game art out of the user's GDD pictures (RescueBallDoorMazeGDD/*.png) and bakes one maze board per level from levels.json.
Everything lands in Assets/ImportedAssets/0GameAssets/RescueBall/. Replace any PNG there (same name) to swap the art.
Run: python Docs/Tools/make_game_art.py   (needs numpy + Pillow)"""
import glob, json, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import mini_ndimage as nd

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "ImportedAssets", "0GameAssets", "RescueBall")
os.makedirs(OUT, exist_ok=True)
def gdd(key):
    f = [f for f in glob.glob(os.path.join(ROOT, "RescueBallDoorMazeGDD", "*.png")) if key in os.path.basename(f)][0]
    return Image.open(f).convert("RGB")
G = {1: gdd("Workshop"), 2: gdd("Puppy"), 3: gdd("Lift"), 4: gdd("boat"), 5: gdd("Final")}
FROM_SERVER = ("teddy", "robot", "robot_happy")   # replaced by the Asset Library's teddy and stills of the animated robot: never overwritten here
def save(im, name):
    if name not in FROM_SERVER: im.save(os.path.join(OUT, name + ".png"))
def trim(im):
    a = np.array(im)[..., 3] > 40
    ys, xs = np.where(a)
    return im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))

def cut(g, box, bgs, tol=42, holes=(), keep=None, min_area=300, inner=False):
    """Background colours connected to the crop's border become transparent. holes: polygons (GDD px) removed as well."""
    im = G[g].crop(box); a = np.array(im).astype(float); h, w = a.shape[:2]
    bg = np.zeros((h, w), bool)
    for c in bgs: bg |= np.sqrt(((a - np.array(c, float)) ** 2).sum(2)) < tol
    kill = Image.new("L", (w, h)); d = ImageDraw.Draw(kill)
    for p in holes: d.polygon([(x - box[0], y - box[1]) for x, y in p], fill=255)
    bg |= np.array(kill) > 0
    lab, n = nd.label(bg)
    if inner: out = bg
    else:
        edge = set(lab[0]) | set(lab[-1]) | set(lab[:, 0]) | set(lab[:, -1]); edge.discard(0)
        out = np.isin(lab, list(edge)) | (np.array(kill) > 0)
    fg = ~out
    lab, n = nd.label(fg)
    if n:
        s = nd.sum(fg, lab, range(1, n + 1)); fg = np.isin(lab, [i + 1 for i in range(n) if s[i] >= min_area])
    if keep: fg &= keep(a)
    core = nd.binary_erosion(fg, iterations=2)
    # edge pixels take the colour of the nearest solid pixel, so no background tint is left on the outline
    rgb = nd.spread_rgb(a, core)
    alpha = nd.gaussian_filter(nd.binary_erosion(fg, iterations=1).astype(float), 0.8) * 255
    return trim(Image.fromarray(np.dstack([rgb, alpha]).clip(0, 255).astype("uint8"), "RGBA"))

px = lambda g, x, y: tuple(int(v) for v in np.median(np.array(G[g].crop((x - 3, y - 3, x + 4, y + 4))).reshape(-1, 3), 0))

# ---------- background: the level 4 room without board, card, robot, logo, buttons and top bar ----------
bg = np.array(G[4]).astype(float); H, W = bg.shape[:2]
room = np.zeros_like(bg)
wall, shelf_floor, floor = [np.array(px(4, x, y), float) for x, y in ((430, 400), (380, 775), (700, 915))]
yy = np.arange(H)
room[yy < 738] = wall; room[(yy >= 738) & (yy < 807)] = shelf_floor; room[yy >= 807] = floor
keepm = np.zeros((H, W), bool)
for x0, y0, x1, y1 in ((8, 312, 408, 436), (30, 430, 90, 468), (322, 430, 382, 468), (1375, 118, 1660, 268)): keepm[y0:y1, x0:x1] = True   # shelf with boxes, tool rack
far = np.sqrt(((bg - wall) ** 2).sum(2)) > 30
m = nd.gaussian_filter((keepm & nd.binary_dilation(far, iterations=2)).astype(float), 0.8)[..., None]
room = room * (1 - m) + bg * m
room_im = Image.fromarray(room.astype("uint8")).resize((1920, 1080), Image.LANCZOS)
save(room_im, "BG")

# ---------- characters ----------
W4, F4 = px(4, 430, 400), px(4, 380, 775); SH4 = px(4, 100, 787)
save(cut(4, (8, 436, 385, 797), [W4, F4, SH4, (205, 145, 95)], 40), "robot")
W2, F2 = px(2, 390, 300), px(2, 390, 850)
save(cut(2, (10, 420, 385, 796), [W2, F2], 40, holes=[[(278, 520), (300, 440), (360, 440), (360, 552), (312, 552)]]), "robot_happy")
sky3 = px(3, 1340, 300)
save(cut(3, (1385, 178, 1565, 319), [sky3, px(3, 1340, 200)], 60, holes=[[(1550, 180), (1565, 180), (1565, 245), (1550, 225)]]), "teddy")
W4c = px(4, 1290, 330)
save(cut(4, (1300, 312, 1432, 408), [W4c], 45, keep=lambda a: ((a[..., 0] > 200) & (a[..., 2] < 130) & (a[..., 1] > 90)) | (a.sum(2) < 180)), "duck")
boatk = lambda a: ((a[..., 2] > a[..., 0] + 30) | ((a[..., 0] > 190) & (a[..., 1] < 110) & (a[..., 2] < 110)) | (a.min(2) > 222) | ((a.max(2) - a.min(2) < 45) & (a.min(2) > 110)))
b = cut(4, (1266, 372, 1480, 486), [W4c, px(4, 1250, 530), px(4, 1330, 492), px(4, 1420, 480)], 40, holes=[[(1266, 432), (1283, 444), (1293, 487), (1266, 487)]])
ba = np.array(b).astype(float); rgb = ba[..., :3]
ok = nd.binary_opening(boatk(rgb), iterations=2); lab, n = nd.label(ok); s = nd.sum(ok, lab, range(1, n + 1)); ok = nd.binary_fill_holes(nd.binary_closing(lab == (np.argmax(s) + 1), iterations=5))
yel = (rgb[..., 0] > 200) & (rgb[..., 1] > 150) & (rgb[..., 2] < 110); ok &= ~nd.binary_dilation(yel, iterations=2)
lab, n = nd.label(ok); s = nd.sum(ok, lab, range(1, n + 1)); ok = lab == (np.argmax(s) + 1)
ba[..., 3] *= nd.gaussian_filter(ok.astype(float), 0.8); save(trim(Image.fromarray(ba.astype("uint8"), "RGBA")), "boat")
WALLP = px(2, 1240, 500); PEN_IN = px(2, 1290, 590); RAIL = px(2, 1440, 628)
P2 = np.array(G[2]).astype(float)
save(cut(2, (1326, 487, 1551, 636), [WALLP, W2, PEN_IN, RAIL], 30, holes=[[(1552, 484), (1524, 484), (1524, 520), (1549, 560), (1552, 575)], [(1326, 625), (1364, 625), (1364, 637), (1326, 637)], [(1406, 621), (1452, 621), (1452, 637), (1406, 637)], [(1494, 625), (1552, 625), (1552, 637), (1494, 637)]]), "puppy")

# ---------- pocket, hole, gate, shutter, buttons ----------
LAV2, LAV4 = px(2, 940, 780), px(4, 805, 440)
save(cut(2, (966, 737, 1070, 843), [LAV2], 40), "pocket")
save(cut(4, (814, 400, 904, 482), [LAV4, px(4, 860, 479), px(4, 895, 405)], 48), "hole")
def deskew(g, cx, cy, w, h, deg):
    im = G[g].crop((cx - 150, cy - 150, cx + 150, cy + 150)).rotate(deg, Image.BICUBIC)
    return im.crop((150 - w // 2, 150 - h // 2, 150 + w // 2, 150 + h // 2)).convert("RGBA")
def rounded(im, r):
    k = 4; m = Image.new("L", (im.width * k, im.height * k)); ImageDraw.Draw(m).rounded_rectangle((0, 0, m.width - 1, m.height - 1), r * k, fill=255)
    im.putalpha(m.resize(im.size, Image.LANCZOS)); return im
save(rounded(deskew(3, 806, 513, 88, 60, 7.5), 6), "gate")
save(rounded(deskew(5, 874, 760, 58, 96, 6), 4), "shutter")
B5 = px(5, 340, 900)
save(cut(5, (52, 774, 319, 936), [B5], 50), "btn_left"); save(cut(5, (1353, 774, 1620, 936), [B5], 50), "btn_right")
save(cut(3, (1478, 692, 1668, 806), [px(3, 1440, 720), px(3, 1440, 860), px(3, 1220, 690), px(3, 1440, 760)], 45), "toolbox")

# ---------- level 1 door: frame with a dark opening, one door leaf (the other is mirrored), latch ----------
S = 4
fr = Image.new("RGBA", (450 * S, 447 * S)); d = ImageDraw.Draw(fr)
def arch(x0, x1, ytop, yside, ybot, fill):
    d.pieslice((x0 * S, ytop * S, x1 * S, (2 * yside - ytop) * S), 180, 360, fill=fill); d.rectangle((x0 * S, yside * S - 2, x1 * S, ybot * S), fill=fill)
arch(0, 449, 0, 183, 446, px(1, 1168, 600)); arch(33, 416, 34, 183, 446, (98, 52, 150)); arch(42, 407, 44, 183, 446, px(1, 1552, 440))
save(fr.resize((450, 447), Image.LANCZOS), "door_frame")
row = np.array(G[1].crop((1196, 520, 1364, 521)).filter(ImageFilter.MedianFilter(3))).astype("uint8")
leaf = Image.fromarray(np.repeat(row, 403, 0)).resize((183, 403), Image.BICUBIC)
mk = Image.new("L", (183 * S, 403 * S)); dm = ImageDraw.Draw(mk)
dm.pieslice((0, 0, 366 * S, 2 * 139 * S), 180, 270, fill=255); dm.rectangle((0, 139 * S - 2, 183 * S, 403 * S), fill=255)
leaf.putalpha(mk.resize(leaf.size, Image.LANCZOS)); save(leaf, "door_leaf")
OR1 = px(1, 1210, 700)
save(cut(1, (1212, 548, 1384, 657), [OR1, px(1, 1290, 700), px(1, 1345, 700), px(1, 1430, 580), px(1, 1376, 660), px(1, 1376, 555), px(1, 1385, 650), px(1, 1378, 575)], 45,
         keep=lambda a: (a[..., 0] > 150) & (a[..., 2] < 90) & (a[..., 1] > a[..., 2] + 60)), "latch")

# ---------- level 2 pen: back (inside), front rails, gate panel; puppy ----------
# all three pieces are measured in the GDD picture x3 from (1230, 480); pen_back / pen_front share one 420 x 300 canvas
def poly3(d, pts, **k): d.polygon([(x * 4 / 3, y * 4 / 3) for x, y in pts], **k)
rimc, inc = px(2, 1276, 582), PEN_IN
hull_pts = [(38, 338), (245, 235), (1020, 235), (1226, 338), (1226, 740), (970, 858), (296, 858), (38, 740)]
im = Image.new("RGBA", (420 * 4, 300 * 4)); d = ImageDraw.Draw(im)
poly3(d, hull_pts, fill=rimc); poly3(d, [(90, 338), (275, 260), (998, 260), (1173, 338), (1173, 700), (940, 845), (320, 845), (90, 700)], fill=inc)
save(im.resize((420, 300), Image.LANCZOS), "pen_back")
src = P2[480:780, 1230:1650].copy()
src[142:152, 130:268] = P2[624:634, 1356:1357]          # the paws on the rail
src[150:156, 130:268] = src[157:158, 200:201]
rgbp = Image.fromarray(src.clip(0, 255).astype("uint8"))
def piece(pts, cutout=None, box=None, r=None):
    m = Image.new("L", (420 * 4, 300 * 4)); d = ImageDraw.Draw(m)
    if pts: poly3(d, pts, fill=255)
    if r: d.rounded_rectangle([v * 4 / 3 for v in r], 30, fill=255)
    if cutout: d.rectangle([v * 4 / 3 for v in cutout], fill=0)
    q = rgbp.convert("RGBA"); q.putalpha(m.resize((420, 300), Image.LANCZOS)); return q.crop(box) if box else q
save(piece([(38, 338), (90, 340), (296, 426), (970, 426), (1173, 340), (1226, 338), (1226, 740), (970, 856), (296, 856), (38, 740)], (346, 400, 918, 900)), "pen_front")
save(piece(None, box=(115, 141, 307, 287), r=(347, 427, 917, 857)), "pen_gate")

# ---------- picture cards ----------
def framed(im, r=44, b=12):
    """White rounded frame round a picture, like the GDD's rescue cards."""
    im = im.convert("RGB"); big = (im.width * 4, im.height * 4)
    outer, inner = Image.new("L", big), Image.new("L", big)
    ImageDraw.Draw(outer).rounded_rectangle((0, 0, big[0] - 1, big[1] - 1), r * 4, fill=255)
    ImageDraw.Draw(inner).rounded_rectangle((b * 4, b * 4, big[0] - 1 - b * 4, big[1] - 1 - b * 4), (r - b) * 4, fill=255)
    w = Image.new("RGB", im.size, "white"); w.paste(im, (0, 0), inner.resize(im.size, Image.LANCZOS)); w = w.convert("RGBA"); w.putalpha(outer.resize(im.size, Image.LANCZOS)); return w
c3 = np.array(G[3]).astype(float)
sky = np.array(sky3, float); fl = np.array(px(3, 1325, 490), float)
c3[161:453, 1291:1651] = sky; c3[453:537, 1291:1651] = fl
save(framed(Image.fromarray(c3.astype("uint8")).crop((1291, 161, 1651, 537))), "card_lift")
save(cut(3, (1345, 455, 1602, 527), [tuple(fl), tuple(sky)], 50, keep=lambda a: (a[..., 0] > 150) & (a[..., 1] < 110)), "cushion")
save(cut(3, (1390, 424, 1558, 474), [tuple(fl), tuple(sky)], 45, keep=lambda a: ~((a[..., 0] > 150) & (a[..., 1] < 110)) & (a[..., 2] < 170)), "lift_base")
save(cut(3, (1366, 316, 1582, 349), [tuple(sky)], 60, keep=lambda a: (a[..., 0] > 200) & (a[..., 2] < 110) & (a[..., 1] > 150)), "lift_platform")
save(cut(3, (1405, 347, 1543, 427), [tuple(sky)], 45, inner=True, keep=lambda a: a[..., 0] < 200), "lift_scissor")

c4 = np.array(G[4]).astype(float); wc, fc = np.array(W4c, float), np.array(px(4, 1250, 530), float)
hull = np.zeros(c4.shape[:2], bool); sub = (slice(312, 487), slice(1264, 1482)); a = c4[sub]
wood = (a[..., 0] > 140) & (a[..., 0] < 235) & (a[..., 2] < 120) & (a[..., 1] < 165) & (a[..., 1] > a[..., 0] * .42) & (a[..., 0] - a[..., 1] > 50) & (a[..., 1] > 78)
notbg = (np.sqrt(((a - wc) ** 2).sum(2)) > 14) & (np.sqrt(((a - fc) ** 2).sum(2)) > 14)
lab, n = nd.label(wood); s = nd.sum(wood, lab, range(1, n + 1)); wood = np.isin(lab, [i + 1 for i in range(n) if s[i] > 260])
wood[:128] = False
clear = nd.binary_dilation(notbg & ~wood, iterations=2) & ~nd.binary_erosion(wood)
Y = np.arange(312, 487)[:, None, None]; a[:] = np.where(clear[..., None], np.where(Y < 470, wc, fc), a); c4[sub] = a
im4 = Image.fromarray(c4.astype("uint8")); dr = ImageDraw.Draw(im4)
dr.polygon([(1286, 478), (1350, 446), (1480, 441), (1416, 486)], fill=px(4, 1460, 452))
im4 = im4.crop((1226, 279, 1660, 589)); save(framed(im4), "card_boat")

c5 = np.array(G[5]).astype(float); grey = np.array(px(5, 1610, 290), float)
c5[300:563, 1528:1654] = grey
for x in range(1498, 1530): c5[318:563, x] = c5[318:563, 2796 - x]
c5[563:566, 1500:1640] = c5[563:566, 1270:1271]
lk = np.array(G[5]).astype(float)
door = c5.copy()
for x in range(1360, 1434): door[402:488, x] = np.median(door[380:398, x], 0)
P = [(1294, 563), (1294, 356), (1317, 333), (1475, 333), (1499, 356), (1499, 563)]
def poly(pts, im):
    m = Image.new("L", (im.width * 3, im.height * 3)); ImageDraw.Draw(m).polygon([(x * 3, y * 3) for x, y in pts], fill=255); return m.resize(im.size, Image.LANCZOS)
di = Image.fromarray(door.astype("uint8")); pm = poly(P, di)
for nm, xa, xb in (("exit_left", 1294, 1397), ("exit_right", 1397, 1500)):
    q = di.convert("RGBA"); q.putalpha(pm); save(q.crop((xa, 333, xb, 563)), nm)
op = np.array(di).astype(float); out = Image.fromarray(op.astype("uint8")); dr = ImageDraw.Draw(out)
dr.polygon([(1293, 563), (1293, 355), (1316, 332), (1477, 332), (1501, 356), (1501, 563)], fill=(150, 220, 255)); dr.polygon([(1293, 563), (1293, 505), (1501, 505), (1501, 563)], fill=(140, 208, 104))
out = out.crop((1244, 223, 1665, 594)); save(framed(out), "card_exit")
save(cut(5, (1360, 402, 1434, 488), [px(5, 1350, 440), px(5, 1396, 390), px(5, 1445, 440)], 45), "padlock")

# ---------- simple UI shapes (tinted in the game) ----------
def shape(fn, w, h, name):
    im = Image.new("RGBA", (w * 4, h * 4), (255, 255, 255, 0)); fn(ImageDraw.Draw(im)); save(im.resize((w, h), Image.LANCZOS), name)
shape(lambda d: d.ellipse((4, 4, 507, 507), fill="white"), 128, 128, "ui_circle")
shape(lambda d: d.ellipse((24, 24, 488, 488), outline="white", width=44), 128, 128, "ui_ring")
shape(lambda d: d.rounded_rectangle((0, 0, 511, 511), 160, fill="white"), 128, 128, "ui_rounded")
shape(lambda d: d.polygon([(60, 40), (460, 256), (60, 472)], fill="white"), 128, 128, "ui_triangle")

# ---------- boards: 41.2 tiles units... 412 x 412 game units (9 x 9 tiles of 40 + a 26 rim), 2.5 px per unit ----------
LV = json.load(open(os.path.join(ROOT, "Docs", "Tools", "levels.json")))["levels"]
K, U, RIM = 5, 412, 26
top, side, rim, rimside, lav = (125, 36, 184), (92, 24, 146), (150, 54, 212), (112, 36, 168), (221, 190, 255)
def smooth(m, r):   # rounds convex and concave corners of a mask
    f = nd.gaussian_filter(m.astype(np.float32), r); return f > .5
for L in LV:
    N = U * K; fl = np.zeros((N, N), bool)
    for c in L["carve"]:
        X0, Y0, X1, Y1 = [int((RIM + (v - 2) * 40) * K) for v in (c["x0"], c["y0"], c["x1"] + 1, c["y1"] + 1)]; fl[Y0:Y1, X0:X1] = True
    fl = smooth(fl, 5 * K)
    d = 5 * K; up = np.zeros_like(fl); up[d:] = fl[:-d]; shade = fl & ~up
    im = Image.new("RGBA", (N, N)); dr = ImageDraw.Draw(im)
    dr.rounded_rectangle((0, 0, N - 1, N - 1), 34 * K, fill=rimside); dr.rounded_rectangle((0, 0, N - 1, N - 1 - 7 * K), 34 * K, fill=rim)
    o = 16 * K; dr.rounded_rectangle((o, o, N - 1 - o, N - 1 - o), 14 * K, fill=top)
    a = np.array(im); a[fl] = lav + (255,); a[shade] = side + (255,)
    Image.fromarray(a).resize((1030, 1030), Image.LANCZOS).save(os.path.join(OUT, "board_%d.png" % L["n"]))
print("art ->", OUT)
