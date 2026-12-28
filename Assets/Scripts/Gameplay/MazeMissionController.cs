using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// Runs one maze: the intro camera, the two rotation buttons, the ball (MazeSim, fixed 1/240 s steps), falls, the rescue and the win.
    /// No lives and no timer: a ball that drops into a hole lands in the tray and the maze starts again from its opening state.
    /// </summary>
    public class MazeMissionController : MonoBehaviour
    {
        [SerializeField] private MazeView maze;
        [SerializeField] private RescueView rescue;
        [SerializeField] private HUDController hud;
        [SerializeField] private ConfettiBurst confetti;
        [SerializeField] private TutorialController tutorial;
        [SerializeField] private MazeCamera introCamera;
        [SerializeField] private RotateButton leftButton, rightButton;

        [Header("Board turning (degrees per second)")]
        [SerializeField] private float startSpeed = 28f;
        [SerializeField] private float topSpeed = 95f;
        [SerializeField] private float speedUp = 260f;

        [Header("Falls")]
        [SerializeField] private float fallSeconds = 1.8f;

        [Header("Level intro (seconds, in step with the ~7.5 s intro line)")]
        [SerializeField] private float lookAtFriend = 2.5f;
        [SerializeField] private float panSeconds = 0.8f;
        [SerializeField] private float lookAtStop = 0.9f;
        [SerializeField] private float zoomOut = 0.9f;
        [SerializeField] private float friendZoom = 1.9f, boardZoom = 1.6f;

        public MazeSim Sim { get; private set; }
        public MazeSim.State State { get; private set; }
        public bool IntroPlaying { get; private set; }
        public bool Won { get; private set; }
        public int Falls { get; private set; }
        /// <summary>The player (or the tutorial) may turn the board now.</summary>
        public bool CanPlay => active && !IntroPlaying && State != null && !State.won && !State.fell;
        /// <summary>Editor walkthrough: holds a button (-1 left, 1 right, 0 none).</summary>
        public int TestHold { get; set; }

        private bool active;
        private float turnSpeed, acc;
        private bool[] shutterWasOpen;
        private Coroutine routine;
        private SoundManager Snd => GameManager.Instance.SoundManager;

        private void Start()
        {
            GameManager.Instance.OnLevelStart += Begin;
            GameManager.Instance.OnLevelReset += Stop;
        }
        private void OnDestroy()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnLevelStart -= Begin;
            GameManager.Instance.OnLevelReset -= Stop;
        }

        private void Stop()
        {
            active = false; IntroPlaying = false;
            if (routine != null) { StopCoroutine(routine); routine = null; }
            tutorial.StopAll();
            confetti.Clear();
            introCamera.ResetView();
            Snd.SetRoll(0f);
        }

        private void Begin()
        {
            Stop();
            LevelManager lm = GameManager.Instance.LevelManager;
            Snd.ResetThrottles();
            Sim = new MazeSim(lm.CurrentLevelData);
            maze.Build(Sim);
            rescue.Build(Sim.level);
            Falls = 0;
            ResetMaze();
            Snd.PlayLevelIntro(lm.currentLevelIndex);
            routine = StartCoroutine(Intro());
        }

        // Opening state: board straight, ball at the start, switches up, gates shut, shutters stopped.
        private void ResetMaze()
        {
            State = Sim.NewState();
            Won = false; acc = 0f; turnSpeed = 0f;
            shutterWasOpen = new bool[Sim.level.shutters.Length];
            for (int i = 0; i < shutterWasOpen.Length; i++) shutterWasOpen[i] = true;
            hud.SetGoals(Sim.level.switches.Length);
            maze.Draw(State);
        }

        #region Intro
        private IEnumerator Intro()
        {
            IntroPlaying = true;
            yield return null;   // the canvas has its size
            // 1) who is stuck
            rescue.CallForHelp(true);
            yield return Move(rescue.FriendFocus, friendZoom, .7f);
            yield return new WaitForSeconds(lookAtFriend - .7f);
            // 2) the green pocket that frees them, 3) the switches (or holes) on the way, 4) the ball
            rescue.CallForHelp(false);
            yield return Move(At(MazeSim.Centre(Sim.level.goal)), boardZoom, panSeconds);
            maze.PocketClick();
            yield return new WaitForSeconds(lookAtStop);
            maze.ShowHoleRings(true);
            yield return Move(At(Sim.NewState().pos), boardZoom, panSeconds);
            yield return new WaitForSeconds(lookAtStop);
            yield return Move(MazeCamera.Home, 1f, zoomOut);
            EndIntro();
        }
        private Vector2 At(Vector2 p) => maze.ToPlayArea(p, 0f);
        private IEnumerator Move(Vector2 to, float zoom, float seconds)
        {
            Vector2 from = introCamera.Focus; float z = introCamera.Zoom;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                introCamera.Set(Vector2.Lerp(from, to, k), Mathf.Lerp(z, zoom, k));
                yield return null;
            }
            introCamera.Set(to, zoom);
        }
        private void EndIntro()
        {
            introCamera.ResetView();
            rescue.CallForHelp(false);
            maze.ShowHoleRings(false);
            IntroPlaying = false; active = true; routine = null;
            leftButton.Release(); rightButton.Release();
            tutorial.Begin(GameManager.Instance.LevelManager.currentLevelIndex == 0);
        }
        /// <summary>A tap anywhere: straight to the game (the voice line goes on).</summary>
        public void SkipIntro()
        {
            if (!IntroPlaying) return;
            if (routine != null) StopCoroutine(routine);
            EndIntro();
        }
        #endregion

        public void NotifyTouch()
        {
            if (IntroPlaying) { SkipIntro(); return; }
            tutorial.NotifyTouch();
        }

        private int HoldDirection()
        {
            int d = (rightButton.Held ? 1 : 0) - (leftButton.Held ? 1 : 0) + TestHold;
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                int key = (k.rightArrowKey.isPressed || k.dKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed || k.aKey.isPressed ? 1 : 0);
                if (key != 0) { tutorial.NotifyTouch(); d += key; }
            }
#endif
            if (d != 0) tutorial.NotifyTouch();   // a finger that stays on a button is not idle
            return Mathf.Clamp(d, -1, 1);
        }

        private void Update()
        {
            if (!active || State == null || Won) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            int dir = State.fell ? 0 : HoldDirection();
            turnSpeed = dir == 0 ? 0f : Mathf.Min(topSpeed, Mathf.Max(turnSpeed, startSpeed) + speedUp * dt);

            acc += dt;
            while (acc >= MazeSim.Step)
            {
                acc -= MazeSim.Step;
                State.angle += dir * turnSpeed * Mathf.Deg2Rad * MazeSim.Step;
                Sim.Advance(State);
            }
            ReadEvents();
            maze.Draw(State);
            Snd.SetRoll(State.won || State.fell ? 0f : State.vel.magnitude / 250f);
            if (State.won) { Won = true; routine = StartCoroutine(WinRoutine()); }
            else if (State.fell && State.fallTime >= fallSeconds)
            {
                ResetMaze();
                Snd.PlaySFX(SoundManager.SfxType.Reload);
            }
        }

        private bool fallHeard;
        private void ReadEvents()
        {
            if (State.impact > 45f) Snd.PlaySFX(SoundManager.SfxType.WallTap, Mathf.Clamp(State.impact / 200f, .2f, 1f));
            State.impact = 0f;
            if (State.newSwitch >= 0)
            {
                Snd.PlaySFX(SoundManager.SfxType.Switch);
                hud.SetSwitchDone(State.newSwitch);
                if (State.newGate >= 0) StartCoroutine(GateSound(State));
                State.newSwitch = State.newGate = -1;
            }
            if (State.bumpedGate >= 0) { if (State.vel.magnitude < 20f) Snd.PlayGateClosed(); State.bumpedGate = -1; }
            for (int k = 0; k < shutterWasOpen.Length; k++)
            {
                bool open = Sim.ShutterOpen(State, k) >= .5f;
                if (open != shutterWasOpen[k]) Snd.PlaySFX(SoundManager.SfxType.Shutter);
                shutterWasOpen[k] = open;
                ShutterSpec sh = Sim.level.shutters[k];
                if (!open && (State.pos - MazeSim.Centre(sh.x, sh.y)).magnitude < 48f) Snd.PlayShutterWait();
            }
            if (State.fell && !fallHeard) { Snd.PlaySFX(SoundManager.SfxType.Fall); Snd.PlayFall(); rescue.HelperSad(); Falls++; }
            fallHeard = State.fell;
        }
        private IEnumerator GateSound(MazeSim.State of)
        {
            yield return new WaitForSeconds(MazeSim.GateDelay);
            if (of == State) Snd.PlaySFX(SoundManager.SfxType.Gate);
        }

        private IEnumerator WinRoutine()
        {
            tutorial.StopAll();
            Snd.SetRoll(0f);
            Snd.PlaySFX(SoundManager.SfxType.Pocket);
            maze.PocketClick();
            hud.SetPocketDone();
            yield return new WaitForSeconds(.45f);
            Snd.PlayLevelWin();
            Coroutine play = StartCoroutine(rescue.Play());
            yield return new WaitForSeconds(1.3f);
            Snd.PlaySFX(SoundManager.SfxType.Confetti);
            confetti.Play();
            yield return play;
            active = false; routine = null;
            GameManager.Instance.InvokeLevelWin();
        }
    }
}
