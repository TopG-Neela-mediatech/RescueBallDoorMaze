# Rescue Ball - Art list

Everything is in `Assets/ImportedAssets/0GameAssets/RescueBall/`. To swap a picture, replace the PNG (same file name, same shape) and run
**Tools > Rescue Ball > Build Scene**. A rebuild keeps the HUD, buttons, board, rescue column, helper and background where you placed them.

`Docs/Tools/make_game_art.py` and `make_story_art.py` write these files again, so do not run them after dropping in final art.

| Files | Where they come from | Final art wanted? |
|---|---|---|
| `boat`, `toolbox` | cut out of the GDD pictures (small, low resolution) | yes: clean PNGs, about 2x the size |
| `door_frame`, `door_leaf`, `latch`, `pen_back`, `pen_front`, `pen_gate`, `card_lift`, `lift_*`, `cushion`, `card_boat`, `card_exit`, `exit_left`, `exit_right`, `padlock` | cut out of the GDD pictures; the pen and the parts hidden behind friends are rebuilt | yes, in the same separate pieces (they move) |
| `BG`, `btn_left`, `btn_right`, `pocket`, `hole`, `gate`, `shutter` | cut out of / matched to the GDD pictures | optional |
| `board_1` - `board_10` | drawn by the script from the level data in the GDD colours | only if the board style changes |
| `ui_circle`, `ui_ring`, `ui_rounded`, `ui_triangle` | plain white shapes, tinted in the game (switches, HUD pill) | optional: a floor-switch picture |
| `Ball`, `cage top`, `cage bottom` | Bounce To The Rescue | no |
| Robot (`AnimatedAnimals/robot`; `robot`, `robot_happy` are stills of it) | Robot Rescue (Train The Robo rig, `Worried` / `Normal` faces) | no |
| `teddy` | Asset Library `Objects/Teddy.png` | no |
| `tray` | server, `Robot Rescue Magnetic Grab/Assets_RobotRescue/robot platform.png` | no |
| Monkey, Dog, Duck, Deer, Cat, Rabbit, Otter, Bear, Elephant (`Assets/ImportedAssets/AnimatedAnimals`) | Asset Library `CharactersAnimation_Packages` (rigs + Animator states) | optional: sad states for duck, otter and bear |
| `Story/story_1` - `story_3`, `Story/outro_1` | put together from the art above + the shared Tapu / Sonu pictures | yes: drawn story panels, 1077 x 622 |

Friends, one trapped per level: monkey (door), puppy (pen), teddy (lift), duck (boat), deer (exit), kitten (cage), bunny (pen), otter (lift),
bear (boat), elephant (last exit). The robot is the rescuer and is never trapped. This differs from the GDD, where he is the one behind the
doors of levels 1 and 5.
