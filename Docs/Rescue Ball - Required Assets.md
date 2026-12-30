# Rescue Ball - Art list

Everything is in `Assets/ImportedAssets/0GameAssets/RescueBall/`. To swap a picture, replace the PNG (same file name, same shape) and run
**Tools > Rescue Ball > Build Scene**. A rebuild keeps the HUD, buttons, board, rescue column, helper and background where you placed them.

The game's look comes from the server folder `RescueBallDoorMaze/Assets`. `board_1` - `board_10` are drawn from `Maze.png` + `MazeBG.png` by
`Docs/Tools/make_board_art.py` (copies of the two in `Docs/Tools/maze_art`); run it again after changing either picture or `levels.json`.

| Files | Where they come from | Final art wanted? |
|---|---|---|
| `BG` | server `BG.png` | no |
| `board_1` - `board_10` | server `Maze.png` (hedge) on `MazeBG.png` (floor) | no |
| `hole` (winning and losing), `flag` | server `Hole.png`, `Flag.png` | no |
| `barrier` | server `Barrier.png`; the ones that open by themselves are tinted red | no |
| `tap_button` | server `BallTapButton.png`, tinted yellow like the barriers | no |
| `btn_left`, `btn_right` | server `Button.png` (right = mirrored) | no |
| `Ball` | server `GolfBall.png`, cropped to the ball | no |
| `cage top`, `cage bottom` | Bounce To The Rescue | no |
| Robot (`AnimatedAnimals/robot`; `robot`, `robot_happy` are stills of it) | Robot Rescue (Train The Robo rig, `Worried` / `Normal` faces) | no |
| Timer icon | shared `NewUI/timerbutton.png` | no |
| `tray` | server, `Robot Rescue Magnetic Grab/Assets_RobotRescue/robot platform.png` | no |
| Monkey, Dog, Tiger, Owl, Deer, Cat, Rabbit, Otter, Bear, Elephant (`Assets/ImportedAssets/AnimatedAnimals`) | Asset Library `CharactersAnimation_Packages` (rigs + Animator states) | optional: sad states for duck, otter and bear |
| `Story/story_1`, `story_2` | the drawn storyboard slides (server `RescueBallDoorMaze/Assets/Storyboard`), with a white frame | no |
| `Story/outro_1` | put together from the game art + stills of the animated animals | yes: a drawn ending slide, 1920 x 1080 |

One animated animal per level, always in the blue cage of Bounce To The Rescue: monkey, puppy, tiger, owl, deer, kitten, bunny, otter, bear,
elephant. The robot is the rescuer and is never trapped. This differs from the GDD (robot, puppy, teddy, duck behind a door, pen, lift and boat).
The old pictures of those machines are still in the folder but are no longer used by the game.
