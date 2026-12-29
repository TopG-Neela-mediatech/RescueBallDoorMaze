"""Storyboard pictures (Story/story_1-3.png, outro_1.png), put together from the cut-out GDD art and the shared Tapu / Sonu pictures.
Replace any of them with a drawn panel of the same name. Run after make_game_art.py."""
import os
from PIL import Image, ImageDraw, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
A = os.path.join(ROOT, "Assets", "ImportedAssets"); R = os.path.join(A, "0GameAssets", "RescueBall"); OUT = os.path.join(R, "Story")
os.makedirs(OUT, exist_ok=True)
W, H = 1616, 933   # 1.5 x the 1077 x 622 panels of the earlier games
def img(name, h=None, flip=False, rot=0, folder=R):
    im = Image.open(os.path.join(folder, name + ".png")).convert("RGBA")
    if h: im = im.resize((round(im.width * h / im.height), h), Image.LANCZOS)
    if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    return im.rotate(rot, Image.BICUBIC, expand=True) if rot else im
def put(c, im, cx, bottom): c.alpha_composite(im, (round(cx - im.width / 2), round(bottom - im.height)))
def shadow(c, cx, y, w):
    s = Image.new("RGBA", c.size); ImageDraw.Draw(s).ellipse((cx - w / 2, y - 16, cx + w / 2, y + 16), fill=(90, 45, 20, 70)); c.alpha_composite(s.filter(ImageFilter.GaussianBlur(6)))
def room(shelves=True):
    bg = img("BG"); k = H / 1080; bg = bg.resize((round(1920 * k), H), Image.LANCZOS); x = (bg.width - W) // 2; c = bg.crop((x, 0, x + W, H))
    if not shelves: ImageDraw.Draw(c).rectangle((0, 0, W, round(730 * k)), fill=c.getpixel((W // 2, 40)))
    return c
FR = os.path.join(ROOT, "Docs", "Tools", "friends")   # stills of the animated animals
def door(c, x, y, k, opened=False):
    f = Image.new("RGBA", (560, 460)); f.alpha_composite(img("door_frame"), (50, 6))
    r = img("Monkey_sad", 235, folder=FR); f.alpha_composite(r, (50 + 317 - r.width // 2, 6 + 446 - r.height - 4))
    f.alpha_composite(img("door_leaf"), (92, 50)); f.alpha_composite(img("latch"), (135, 266))
    f = f.resize((round(560 * k), round(460 * k)), Image.LANCZOS); c.alpha_composite(f, (x, y))
def save(c, name):
    m, i = Image.new("L", (W * 2, H * 2)), Image.new("L", (W * 2, H * 2))
    ImageDraw.Draw(m).rounded_rectangle((0, 0, W * 2 - 1, H * 2 - 1), 80, fill=255); ImageDraw.Draw(i).rounded_rectangle((28, 28, W * 2 - 29, H * 2 - 29), 56, fill=255)
    w = Image.new("RGB", c.size, "white"); w.paste(c.convert("RGB"), (0, 0), i.resize(c.size, Image.LANCZOS)); w = w.convert("RGBA"); w.putalpha(m.resize(c.size, Image.LANCZOS))
    w.resize((1077, 622), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))
def ball(b, n, tx, ty, d=62):   # on a 1030 px board: tile centre
    k = 1030 / 412; im = img("Ball", d); x, y = [(26 + (t - 2) * 40 + 20) * k for t in (tx, ty)]; b.alpha_composite(im, (round(x - d / 2), round(y - d / 2)))
def pocket(b, tx, ty):
    k = 1030 / 412; im = img("pocket", 96); x, y = [(26 + (t - 2) * 40 + 20) * k for t in (tx, ty)]; b.alpha_composite(im, (round(x - 48), round(y - 48)))
NEW = os.path.join(A, "NewUI")

c = room(False); door(c, 800, 90, 1.42)
for x, w in ((190, 200), (430, 200), (690, 230)): shadow(c, x, 850, w)
put(c, img("tapu", 500, folder=NEW), 190, 850); put(c, img("sonu", 500, folder=NEW), 430, 850); put(c, img("robot_happy", 420), 690, 850); save(c, "story_1")

c = room(False); door(c, 960, 190, 1.12)
b = img("board_1"); pocket(b, 2, 8); ball(b, 1, 2, 4); b = b.resize((720, 720), Image.LANCZOS)
c.alpha_composite(b, (110, 110)); save(c, "story_2")

c = room(False)
b = img("board_1"); pocket(b, 2, 8); ball(b, 1, 9, 4); b = b.resize((640, 640), Image.LANCZOS).rotate(-22, Image.BICUBIC, expand=True)
c.alpha_composite(b, ((W - b.width) // 2, 40))
L, Rr = img("btn_left", 190), img("btn_right", 190); put(c, L, 230, 860); put(c, Rr, W - 230, 860)
h = img("TutorialHand", 270, folder=NEW); c.alpha_composite(h, (W - 300, 690)); save(c, "story_3")

c = room(False); put(c, img("card_exit").resize((1, 1)), 0, 1)
for n, hh, x, y, f in (("Bear", 320, 190, 735, FR), ("Deer", 350, 500, 735, FR), ("robot_happy", 450, 800, 755, R), ("Elephant", 330, 1130, 735, FR), ("Otter", 230, 1440, 725, FR),
                       ("teddy", 250, 150, 895, R), ("Cat", 260, 370, 895, FR), ("Monkey", 270, 620, 895, FR), ("Duck", 200, 830, 895, FR), ("Rabbit", 290, 1040, 895, FR), ("Dog", 260, 1300, 895, FR)):
    shadow(c, x, y, hh * .8); put(c, img(n, hh, folder=f), x, y)
save(c, "outro_1")
print("story ->", OUT)
