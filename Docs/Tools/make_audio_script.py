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
    "## Opening story (first launch only; 2 slides; the captions in the builder's BuildStory() are the same text)",
    ("Oh no! Tapu and Sonu found some animals stuck in cages!", "Excited", "slide1"),
    ("Robot's maze can open the cages! Roll the ball to the flag to set them free!", "Encouraging", "slide2"),
    "## Level intros (one pattern, about the same length: ~20 words in short sentences, assumed ~7.5 s; the intro camera is timed to it: 1) \"Oh no, X is stuck!\" zoom on the friend, 2) what to do: pan to the hole with the flag, then to the ball, 3) \"... to the flag!\" back to the full view. Never a level number; always ONE friend)",
    ("Oh no, the little monkey is stuck! Turn the maze. Roll the ball to the flag, and the cage will open!", "Encouraging", "levelintro1"),
    ("Oh no, the little puppy is stuck! Turn the maze. Roll the ball to the flag, and set the puppy free!", "Encouraging", "levelintro2"),
    ("Oh no, the tiger is stuck! Roll over the yellow buttons to open the gates. Then roll to the flag!", "Encouraging", "levelintro3"),
    ("Oh no, the little owl is stuck! Be careful of the empty holes. Roll the ball to the flag to free it!", "Encouraging", "levelintro4"),
    ("Oh no, the little deer is stuck! Press the yellow buttons. Wait for the moving gate. Then roll to the flag!", "Encouraging", "levelintro5"),
    ("Oh no, the little kitten is stuck! Press all the yellow buttons to open the gates. Then roll to the flag!", "Encouraging", "levelintro6"),
    ("Oh no, the little bunny is stuck! Press the yellow button. Be careful of the empty holes. Then roll to the flag!", "Encouraging", "levelintro7"),
    ("Oh no, the otter is stuck! Press the yellow buttons. Wait for the moving gates. Then roll to the flag!", "Encouraging", "levelintro8"),
    ("Oh no, the bear is stuck! Press the yellow buttons. Be careful of the empty holes. Then roll to the flag!", "Encouraging", "levelintro9"),
    ("Oh no, the little elephant is stuck! Press all the yellow buttons to open the gates. Then roll to the flag!", "Encouraging", "levelintro10"),
    "## Must-do tutorial of the first maze (only the shown button works; the line repeats every 8 s until the child does it)",
    ("Press and hold this purple button to turn the maze!", "Informative", "tutorial1"),
    ("Great! Now hold the other button!", "Encouraging", "tutorial2"),
    ("You did it! Now roll the ball to the flag!", "Cheerful", "tutorial3"),
    "## Ball fell into a hole (it drops into the tray, then a new try starts) - one picked at random, never within 8 s",
    ("Oops! The ball fell down. Let's try again!", "Encouraging", "fall1"),
    ("That's okay! Look for the hole with the flag.", "Encouraging", "fall2"),
    ("Uh-oh! So close. You can do it!", "Encouraging", "fall3"),
    ("Here comes the ball again! Turn the maze slowly.", "Encouraging", "fall4"),
    "## Ball waits at a closed barrier (its button is not pressed yet) - one picked at random, at most every 15 s",
    ("The gate is closed. Roll over the yellow button first!", "Informative", "gateclosed1"),
    ("Let's find the yellow button to open this gate!", "Informative", "gateclosed2"),
    "## Ball waits at a closed moving barrier - one picked at random, at most every 15 s",
    ("Wait for the gate... it will open soon!", "Informative", "shutterwait1"),
    ("The gate opens and closes. Get ready to roll!", "Encouraging", "shutterwait2"),
    "## Time is up (the retry pop-up follows and the same maze starts again) - one picked at random, never scolding",
    ("Time is up! Let's try again!", "Encouraging", "timeup1"),
    ("So close! Try again, you can do it!", "Encouraging", "timeup2"),
    ("Good try! Let's try one more time!", "Cheerful", "timeup3"),
    "## Level won (a short cheer as the lid lifts, about 1.5 s; the level outro follows) - one picked at random",
    ("Yay! You did it!", "Excited", "levelwin1"),
    ("Hooray! The ball is in!", "Excited", "levelwin2"),
    ("Woo-hoo! Super rolling!", "Excited", "levelwin3"),
    ("Wow! Look, the cage opens!", "Cheerful", "levelwin4"),
    "## Level outros (the cage is open and the animal jumps for joy; one line per level, right after the short cheer) - never a level number",
    ("The little monkey is free! Great job!", "Excited", "leveloutro1"),
    ("The little puppy is free! Woof, woof! Thank you!", "Excited", "leveloutro2"),
    ("The tiger is free! You are so brave!", "Excited", "leveloutro3"),
    ("The little owl is free! Well done!", "Excited", "leveloutro4"),
    ("The little deer is free! What a good helper you are!", "Excited", "leveloutro5"),
    ("The little kitten is free! Meow! Thank you!", "Excited", "leveloutro6"),
    ("The little bunny is free! Hop, hop, hooray!", "Excited", "leveloutro7"),
    ("The otter is free! You did it!", "Excited", "leveloutro8"),
    ("The bear is free! That was super!", "Excited", "leveloutro9"),
    ("The little elephant is free! You saved all the animals!", "Excited", "leveloutro10"),
    "## Idle (no touch for about 10 s; plays with the hand hint) - one picked at random, at most every 15 s",
    ("Hold a purple button to turn the maze!", "Encouraging", "idle1"),
    ("Let's play! Turn the maze and roll the ball!", "Cheerful", "idle2"),
    ("Can you roll the ball to the flag?", "Cheerful", "idle3"),
    ("Robot needs your help! Press a purple button!", "Encouraging", "idle4"),
    "## Ending story (after the last rescue; the slide caption in the builder's BuildOutro() is the same text)",
    ("Hooray! All the animals are free! You are a super helper!", "Excited", "outro1"),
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
try:
    wb.save(OUT); locked = False
except PermissionError:   # open in Excel: the .md is still written
    locked = True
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
         "Never scolding: falls and time-ups are always encouraging. No line says a level number.", ""]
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
md = re.sub(r"(<!-- clips:begin -->\n).*?(<!-- clips:end -->)", lambda m: m.group(1) + clip_block + "\n" + m.group(2), md, flags=re.S)
md = md.replace("{{COUNT}}", str(len(keys)))
open(MD, "w", encoding="utf-8").write(md)
print("md tables ->", MD)
if locked: raise SystemExit("THE XLSX WAS NOT UPDATED: close it in Excel and run this again")
