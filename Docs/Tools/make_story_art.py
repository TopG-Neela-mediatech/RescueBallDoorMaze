"""Story pictures: story_1-2.png = the drawn storyboard slides with a white frame, outro_1.png = put together from the game art.
Replace outro_1.png with a drawn panel of the same name if there is one."""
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
def framed(art):   # the white frame of the Bounce To The Rescue slides: 18 of 1077 px wide, square inside, outer corners 20
    b, k = round(art.width * 18 / 1041), 2; size = (art.width + 2 * b, art.height + 2 * b)
    m = Image.new("L", (size[0] * k, size[1] * k)); ImageDraw.Draw(m).rounded_rectangle((0, 0, size[0] * k - 1, size[1] * k - 1), round(b * k * 20 / 18), fill=255)
    out = Image.new("RGB", size, "white"); out.paste(art.convert("RGB"), (b, b)); out.putalpha(m.resize(size, Image.LANCZOS)); return out
def save(c, name): framed(c).save(os.path.join(OUT, name + ".png"))

# The two opening slides are the drawn storyboard (server: RescueBallDoorMaze/Assets/Storyboard/1st.png, 2nd.png); only the white frame is added, around the art.
for name, src in (("story_1", "1st"), ("story_2", "2nd")):
    save(Image.open(os.path.join(ROOT, "Docs", "Tools", "story_art", src + ".png")), name)

c = room(); 
for n, hh, x, y, f in (("Bear", 320, 190, 735, FR), ("Deer", 350, 500, 735, FR), ("robot_happy", 450, 800, 755, R), ("Elephant", 330, 1130, 735, FR), ("Otter", 230, 1440, 725, FR),
                       ("Tiger", 240, 185, 895, FR), ("Cat", 250, 430, 895, FR), ("Monkey", 260, 650, 895, FR), ("Owl", 210, 830, 895, FR), ("Rabbit", 290, 1040, 895, FR), ("Dog", 260, 1300, 895, FR)):
    shadow(c, x, y, hh * .8); put(c, img(n, hh, folder=f), x, y)
save(c, "outro_1")
print("story ->", OUT)
