"""Writes AudioXL/Rescue Ball - Audio Script.xlsx (Sheet1, same columns + widths as every Playschool game) and the
voice tables of the .md between marker comments. Keys must match AudioMapper in Assets/Scripts/SoundManager.cs.
Run:  python Docs/Tools/make_audio_script.py   (also checks every mapper key has a row and every row a key)"""
import os
import re
import openpyxl
from openpyxl.styles import Alignment, Font

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
NAME = "Rescue Ball"
OUT = os.path.join(ROOT, "AudioXL", NAME + " - Audio Script.xlsx")
MD = os.path.join(ROOT, "AudioXL", NAME + " - Audio Script.md")
A = "rescueball"

ROWS = [
    "## Opening story (first launch only; 3 slides; the captions in the builder's BuildStory() are the same text)",
    ("Oh no! The little monkey is stuck behind the door! Let's help Robot save it!", "Excited", "slide1"),
    ("Roll the red ball into the green pocket, and the door will open!", "Encouraging", "slide2"),
    ("Hold a blue button to turn the maze. The ball always rolls down!", "Informative", "slide3"),
    "## Level intros (one pattern, about the same length: ~23 words, assumed ~7.5 s; the intro camera is timed to it: 1) \"Oh no, X is stuck ...!\" zoom on the friend, 2) \"Turn the maze and roll the ball ...\" pan to the green pocket, then to the ball, 3) \"... to free X!\" back to the full view. Never a level number; always ONE friend)",
    ("Oh no, the little monkey is stuck behind the door! Turn the maze and roll the ball into the green pocket to open it!", "Encouraging", "levelintro1"),
    ("Oh no, the little puppy is stuck in the pen! Turn the maze and roll the ball into the green pocket to free it!", "Encouraging", "levelintro2"),
    ("Oh no, Teddy is stuck up on the lift! Roll the ball over button one, then button two, then into the green pocket!", "Encouraging", "levelintro3"),
    ("Oh no, the little duck's boat is stuck! Roll the ball past the dark holes and into the green pocket to help it float!", "Encouraging", "levelintro4"),
    ("Oh no, the little deer is locked in! Roll the ball over the buttons, past the sliding door, and into the green pocket!", "Encouraging", "levelintro5"),
    ("Oh no, the little kitten is stuck in a cage! Roll the ball over one, two and three, then into the green pocket!", "Encouraging", "levelintro6"),
    ("Oh no, the little bunny is stuck in the pen! Roll the ball over the button, past the holes, and into the green pocket!", "Encouraging", "levelintro7"),
    ("Oh no, our otter friend is stuck up on the lift! Roll the ball past the sliding doors and into the green pocket!", "Encouraging", "levelintro8"),
    ("Oh no, our bear friend's boat is stuck! Roll the ball over the buttons, past the holes, and into the green pocket!", "Encouraging", "levelintro9"),
    ("Oh no, the little elephant is locked in! Roll the ball over one, two and three, then into the green pocket!", "Encouraging", "levelintro10"),
    "## Ball fell into a hole (it drops into the tray, then a new try starts) - one picked at random, never within 8 s",
    ("Oops! The ball fell down. Let's try again!", "Encouraging", "fall1"),
    ("That's okay! Roll around the dark hole.", "Encouraging", "fall2"),
    ("Uh-oh! So close. You can do it!", "Encouraging", "fall3"),
    ("Here comes the ball again! Turn the maze slowly.", "Encouraging", "fall4"),
    "## Ball waits at a closed gate (its button is not pressed yet) - one picked at random, at most every 15 s",
    ("The gate is closed. Roll over the yellow button first!", "Informative", "gateclosed1"),
    ("Let's find the yellow button to open this gate!", "Informative", "gateclosed2"),
    "## Ball waits at a closed sliding door - one picked at random, at most every 15 s",
    ("Wait for the sliding door... it will open soon!", "Informative", "shutterwait1"),
    ("The door opens and closes. Get ready to roll!", "Encouraging", "shutterwait2"),
    "## Level won (as the rescue starts) - one picked at random",
    ("Yay! You set our friend free!", "Excited", "levelwin1"),
    ("Hooray! The ball is in! Our friend is free!", "Excited", "levelwin2"),
    ("Woo-hoo! Super rolling, super rescue!", "Excited", "levelwin3"),
    ("Yay! Our friend is safe and happy!", "Cheerful", "levelwin4"),
    "## Idle (no touch for about 10 s; plays with the hand hint) - one picked at random, at most every 15 s",
    ("Hold a blue button to turn the maze!", "Encouraging", "idle1"),
    ("Let's play! Turn the maze and roll the red ball!", "Cheerful", "idle2"),
    ("Can you roll the ball to the green pocket?", "Cheerful", "idle3"),
    "## Ending story (after the last rescue; the slide caption in the builder's BuildOutro() is the same text)",
    ("Hooray! All our friends are free! You are a Rescue Ball Champion!", "Excited", "outro1"),
]

entries = [r for r in ROWS if isinstance(r, tuple)]
keys = [k for _, _, k in entries]
assert len(keys) == len(set(keys)), "duplicate keys"

# --- sheet ---
wb = openpyxl.Workbook()
ws = wb.active
ws.title = "Sheet1"
ws.append(["voiceover_text", "emotion", "activity_name", "voiceover_title"])
for text, emotion, key in entries:
    assert emotion in ("Excited", "Cheerful", "Encouraging", "Informative"), emotion
    assert not re.search(r"\blevel \d", text, re.I), "no level numbers: " + text
    ws.append([text, emotion, A, key])
for col, w in zip("ABCD", (90, 16, 18, 20)):
    ws.column_dimensions[col].width = w
for row in ws.iter_rows():
    for c in row:
        c.font = Font(name="Arial", size=10, bold=c.row == 1)
        c.alignment = Alignment(vertical="top", wrap_text=c.column == 1 and c.row > 1)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
wb.save(OUT)
print(f"{len(entries)} rows -> {OUT}")

# --- mapper check: every key in SoundManager.AudioMapper has a row and every row a key ---
src = open(os.path.join(ROOT, "Assets", "Scripts", "SoundManager.cs"), encoding="utf-8").read()
mapper = src[src.index("class AudioMapper"):]
mapper_keys = set()
for m in re.finditer(r"public string(?:\[\])? \w+ = (\{[^}]*\}|\"[^\"]*\")", mapper):
    mapper_keys.update(re.findall(r"\"([^\"]+)\"", m.group(1)))
rows = set(keys)
missing_rows, missing_keys = sorted(mapper_keys - rows), sorted(rows - mapper_keys)
assert not missing_rows, "mapper keys without a row: %s" % missing_rows
assert not missing_keys, "rows without a mapper key: %s" % missing_keys
print(f"mapper check OK: {len(mapper_keys)} keys == {len(rows)} rows")

# --- story captions in the scene builder are the same text as the lines ---
builder = open(os.path.join(ROOT, "Assets", "Scripts", "Editor", "RescueBallSceneBuilder.cs"), encoding="utf-8").read()
for text, _, key in entries:
    if key.startswith(("slide", "outro")):
        assert '"%s"' % text in builder, "caption differs from the line: " + key
print("story captions OK")

# --- md: voice tables between the markers ---
BEGIN, END = "<!-- voice-script:begin -->", "<!-- voice-script:end -->"
parts = [BEGIN, "", "## 2. Voice-over script", "",
         "Voice direction: a warm, cheerful big-sister / big-brother narrator for ages 3-6. Smiling, clear and slow, short lines. "
         "Never scolding: falls are always encouraging. No line says a level number.", ""]
for r in ROWS:
    if isinstance(r, str):
        parts += ["", "### " + r[3:], "", "| Key | Line | Emotion |", "|---|---|---|"]
    else:
        text, emotion, key = r
        parts.append(f"| `{key}` | \"{text}\" | {emotion} |")
parts += ["", END]
block = "\n".join(parts)
md = open(MD, encoding="utf-8").read()
md = md[:md.index(BEGIN)] + block + md[md.index(END) + len(END):]
clip_block = "```\n" + "\n".join(keys) + "\n```"
md = re.sub(r"(<!-- clips:begin -->\n).*?(\n<!-- clips:end -->)", lambda m: m.group(1) + clip_block + m.group(2), md, flags=re.S)
md = md.replace("{{COUNT}}", str(len(keys)))
open(MD, "w", encoding="utf-8").write(md)
print("md tables ->", MD)
