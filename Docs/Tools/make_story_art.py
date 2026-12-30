"""Storyboard pictures (Story/story_1-2.png, outro_1.png), put together from the game art.
Replace any of them with a drawn panel of the same name. Run after make_board_art.py."""
import math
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
def room():
    bg = img("BG"); k = H / 1080; bg = bg.resize((round(1920 * k), H), Image.LANCZOS); x = (bg.width - W) // 2; c = bg.crop((x, 0, x + W, H))
    return c
FR = os.path.join(ROOT, "Docs", "Tools", "friends")   # stills of the animated animals
def cage(c, cx, bottom, w, who, tall, aside):   # the blue cage, same proportions as RescueView
    tray, lid = img("cage bottom"), img("cage top")
    tray = tray.resize((round(w), round(w * tray.height / tray.width)), Image.LANCZOS); lid = lid.resize((round(w * .9), round(w * .9 * lid.height / lid.width)), Image.LANCZOS)
    shadow(c, cx, bottom, w * 1.05); put(c, tray, cx, bottom)
    put(c, img(who + "_sad", round(w * tall), folder=FR), cx + w * aside, bottom - tray.height * .6); put(c, lid, cx, bottom - tray.height * .55)
def save(c, name):
    m, i = Image.new("L", (W * 2, H * 2)), Image.new("L", (W * 2, H * 2))
    ImageDraw.Draw(m).rounded_rectangle((0, 0, W * 2 - 1, H * 2 - 1), 80, fill=255); ImageDraw.Draw(i).rounded_rectangle((28, 28, W * 2 - 29, H * 2 - 29), 56, fill=255)
    w = Image.new("RGB", c.size, "white"); w.paste(c.convert("RGB"), (0, 0), i.resize(c.size, Image.LANCZOS)); w = w.convert("RGBA"); w.putalpha(m.resize(c.size, Image.LANCZOS))
    w.resize((1077, 622), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))
def ball(b, n, tx, ty, d=62):   # on a 1030 px board: tile centre
    k = 1030 / 412; im = img("Ball", d); x, y = [(26 + (t - 2) * 40 + 20) * k for t in (tx, ty)]; b.alpha_composite(im, (round(x - d / 2), round(y - d / 2)))
def pocket(b, tx, ty):
    k = 1030 / 412; im = img("hole", 90); x, y = [(26 + (t - 2) * 40 + 20) * k for t in (tx, ty)]; b.alpha_composite(im, (round(x - 45), round(y - 45)))
def flag(c, x, y, h): c.alpha_composite(img("flag", h), (round(x - h * .012), round(y - h * .98)))   # always upright, foot in the hole
NEW = os.path.join(A, "NewUI")

def child(c, name, h, show, cx):   # from the chest up, at the lower edge of the picture
    im = Image.open(os.path.join(FR, name + ".png")).convert("RGBA"); im = im.crop(im.getbbox()); im = im.resize((round(im.width * h / im.height), h), Image.LANCZOS)
    c.alpha_composite(im.crop((0, 0, im.width, show)), (round(cx - im.width / 2), H - 14 - show))
c = room()   # Tapu and Sonu find the animals in the cages (the story of the GDD)
cage(c, 555, 560, 290, "Rabbit", .56, -.045); cage(c, 1061, 560, 290, "Deer", .56, -.13)
cage(c, 245, 810, 390, "Monkey", .53, -.075); cage(c, 1371, 810, 390, "Tiger", .5, .09)
child(c, "Tapu_sad", 690, 345, 685); child(c, "Sonu_sad", 610, 318, 1000); save(c, "story_1")

c = room()   # turn the maze, roll the ball to the flag, the cage opens
cage(c, 1330, 610, 380, "Monkey", .53, -.075)
b = img("board_1"); pocket(b, 2, 8); ball(b, 1, 9, 4); b = b.resize((640, 640), Image.LANCZOS).rotate(-22, Image.BICUBIC, expand=True)
X = 745; c.alpha_composite(b, (X - b.width // 2, 40))
u, v, t = 640 * (46 / 412 - .5), 640 * (286 / 412 - .5), math.radians(22)   # the hole on the turned board
flag(c, X + u * math.cos(t) - v * math.sin(t), 40 + b.height / 2 + u * math.sin(t) + v * math.cos(t), 100)
shadow(c, 170, 640, 200); put(c, img("robot_happy", 370), 170, 640); put(c, img("btn_left", 190), 170, 870); put(c, img("btn_right", 190), W - 230, 870)
c.alpha_composite(img("TutorialHand", 250, folder=NEW), (W - 290, 675)); save(c, "story_2")

c = room(); 
for n, hh, x, y, f in (("Bear", 320, 190, 735, FR), ("Deer", 350, 500, 735, FR), ("robot_happy", 450, 800, 755, R), ("Elephant", 330, 1130, 735, FR), ("Otter", 230, 1440, 725, FR),
                       ("Tiger", 240, 185, 895, FR), ("Cat", 250, 430, 895, FR), ("Monkey", 260, 650, 895, FR), ("Owl", 210, 830, 895, FR), ("Rabbit", 290, 1040, 895, FR), ("Dog", 260, 1300, 895, FR)):
    shadow(c, x, y, hh * .8); put(c, img(n, hh, folder=f), x, y)
save(c, "outro_1")
print("story ->", OUT)
