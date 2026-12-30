using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// Runs one maze: the intro camera, the two rotation buttons, the ball (MazeSim, fixed 1/240 s steps), falls, the rescue and the win.
    /// A ball that drops into a hole lands in the tray and the maze starts again from its opening state (the clock waits meanwhile).
    /// The clock starts when the child can play; on the first level it starts after the two must-do tutorial steps.
    /// Time up = the shared retry pop-up.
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
        [SerializeField] private float lookAtFriend = 1.4f;
        [SerializeField] private float panSeconds = 1.25f;
        [SerializeField] private float lookAtStop = 0.45f;
        [SerializeField] private float zoomOut = 1.3f;
        [SerializeField] private float friendZoom = 1.7f, boardZoom = 1.4f;

        public TutorialController Tutorial => tutorial;
        public MazeSim Sim { get; private set; }
        public MazeSim.State State { get; private set; }
        public bool IntroPlaying { get; private set; }
        public bool Won { get; private set; }
        public int Falls { get; private set; }
        public float TimeLeft { get; private set; }
        public bool ClockRunning { get; private set; }
        /// <summary>The player (or the tutorial) may turn the board now.</summary>
        public bool CanPlay => active && !IntroPlaying && State != null && !State.won && !State.fell;
        /// <summary>Editor walkthrough: holds a button (-1 left, 1 right, 0 none).</summary>
        public int TestHold { get; set; }

        private bool active;
        private float turnSpeed, acc;
        private bool[] shutterWasOpen;
        private Coroutine routine, cameraRoutine;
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
            active = false; IntroPlaying = false; ClockRunning = false;
            if (cameraRoutine != null) { StopCoroutine(cameraRoutine); cameraRoutine = null; }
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
            TimeLeft = Sim.level.timeLimit;
            hud.ShowTime(TimeLeft);
            if (lm.IsRetry) { routine = StartCoroutine(ShortIntro()); return; }   // the story was just told: straight back to the maze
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
            maze.Draw(State);
        }

        #region Intro
        private IEnumerator Intro()
        {
            IntroPlaying = true;
            yield return null; yield return null;   // the canvas has its size and the first, long frame is over
            yield return new WaitForSeconds(.2f);
            // 1) who is stuck in the cage
            rescue.CallForHelp(true);
            yield return introCamera.Glide(rescue.FriendFocus, friendZoom, panSeconds);
            yield return new WaitForSeconds(lookAtFriend);
            // 2) the hole with the flag that opens it, 3) the golf ball, 4) the whole room
            rescue.CallForHelp(false);
            yield return introCamera.Glide(At(MazeSim.Centre(Sim.level.goal)), boardZoom, panSeconds);
            maze.PocketClick();
            yield return new WaitForSeconds(lookAtStop);
            maze.PulseHoles(true);
            yield return introCamera.Glide(At(Sim.NewState().pos), boardZoom, panSeconds);
            yield return new WaitForSeconds(lookAtStop);
            yield return introCamera.Glide(MazeCamera.Home, 1f, zoomOut);
            EndIntro();
        }
        private IEnumerator ShortIntro()
        {
            IntroPlaying = true;
            yield return new WaitForSeconds(.6f);
            EndIntro();
        }
        private Vector2 At(Vector2 p) => maze.ToPlayArea(p, 0f);
        private void EndIntro()
        {
            // skipped half way: the camera still glides back, while the child can play already
            if (introCamera.Zoom > 1.001f) cameraRoutine = StartCoroutine(introCamera.Glide(MazeCamera.Home, 1f, .7f));
            else introCamera.ResetView();
            rescue.CallForHelp(false);
            maze.PulseHoles(false);
            IntroPlaying = false; active = true; routine = null;
            leftButton.Release(); rightButton.Release();
            bool firstLevel = GameManager.Instance.LevelManager.currentLevelIndex == 0;
            bool guided = firstLevel && !GameManager.Instance.LevelManager.IsRetry;
            if (guided) tutorial.BeginGuided(); else tutorial.Begin(firstLevel);
            ClockRunning = !firstLevel;   // the first level waits: for the must-do steps, on a retry for the first touch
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
            Touched();
        }
        // Every touch: hides the hand, and the first one starts the clock of the tutorial level.
        private void Touched()
        {
            tutorial.NotifyTouch();
            if (active && !Won && !tutorial.Guiding) ClockRunning = true;
        }
        /// <summary>The must-do steps of level 1 are done: free play, the clock starts.</summary>
        public void GuideDone() { if (active && !Won) ClockRunning = true; }
        /// <summary>The board turns right now because a button is held.</summary>
        public bool Turning { get; private set; }

        private int HoldDirection()
        {
            int d = (rightButton.Held ? 1 : 0) - (leftButton.Held ? 1 : 0) + TestHold;
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                int key = (k.rightArrowKey.isPressed || k.dKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed || k.aKey.isPressed ? 1 : 0);
                if (key != 0) { Touched(); d += key; }
            }
#endif
            if (d != 0) Touched();   // a finger that stays on a button is not idle
            return Mathf.Clamp(d, -1, 1);
        }

        private void Update()
        {
            if (!active || State == null || Won) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            int dir = State.fell ? 0 : HoldDirection();
            bool guiding = tutorial.Guiding;
            if (guiding && dir != tutorial.GuideDirection) dir = 0;   // only the button of the tutorial step works
            Turning = dir != 0;
            turnSpeed = dir == 0 ? 0f : Mathf.Min(topSpeed, Mathf.Max(turnSpeed, startSpeed) + speedUp * dt);

            acc += dt;
            while (acc >= MazeSim.Step)
            {
                acc -= MazeSim.Step;
                State.angle += dir * turnSpeed * Mathf.Deg2Rad * MazeSim.Step;
                if (guiding && dir != 0 && State.angle * dir > tutorial.GuideLimit * dir * Mathf.Deg2Rad) State.angle = tutorial.GuideLimit * Mathf.Deg2Rad;
                Sim.Advance(State);
            }
            ReadEvents();
            maze.Draw(State);
            Snd.SetRoll(State.won || State.fell ? 0f : State.vel.magnitude / 250f);
            if (State.won) { Won = true; routine = StartCoroutine(WinRoutine()); }
            else if (State.fell)
            {
                if (State.fallTime < fallSeconds) return;
                ResetMaze();
                Snd.PlaySFX(SoundManager.SfxType.Reload);
            }
            else if (ClockRunning)
            {
                TimeLeft = Mathf.Max(0f, TimeLeft - dt);
                hud.ShowTime(TimeLeft);
                if (TimeLeft <= 0f) routine = StartCoroutine(TimeUpRoutine());
            }
        }

        private bool fallHeard;
        private float nextBarHit;
        private void ReadEvents()
        {
            if (State.barHit > 25f && Time.time >= nextBarHit) { nextBarHit = Time.time + .18f; maze.BarrierHit(State.barTile, State.barAt, State.barAway, State.barHit); Snd.PlaySFX(SoundManager.SfxType.BarrierHit, Mathf.Clamp(State.barHit / 160f, .3f, 1f)); }
            else if (State.impact > 45f && State.barHit < State.impact)
            {
                Snd.PlaySFX(SoundManager.SfxType.WallTap, Mathf.Clamp(State.impact / 200f, .2f, 1f));
                if (State.impact > 70f) maze.HedgeHit(State.impactAt, State.impactAway, State.impact);
            }
            State.impact = State.barHit = 0f;
            if (State.newSwitch >= 0)
            {
                Snd.PlaySFX(SoundManager.SfxType.Switch);
                maze.ButtonPressed(State.newSwitch);
                if (State.newGate >= 0) StartCoroutine(GateOpens(State, State.newGate));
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
            if (State.fell && !fallHeard) { Snd.PlaySFX(SoundManager.SfxType.Fall); Snd.PlayFall(); maze.BallFell(State.fallHole); rescue.HelperSad(); Falls++; }
            fallHeard = State.fell;
        }
        private IEnumerator GateOpens(MazeSim.State of, int gate)
        {
            yield return new WaitForSeconds(MazeSim.GateDelay);
            if (of != State) yield break;
            Snd.PlaySFX(SoundManager.SfxType.Gate);
            maze.BarrierOpens(gate);
        }

        private IEnumerator TimeUpRoutine()
        {
            active = false; ClockRunning = false;
            tutorial.StopAll();
            leftButton.Release(); rightButton.Release();
            Snd.SetRoll(0f);
            float said = Snd.PlayTimeUp();
            rescue.HelperSad();
            yield return new WaitForSeconds(Mathf.Clamp(said + .2f, 1.6f, 5f));   // the line ends before the pop-up
            routine = null;
            GameManager.Instance.InvokeLevelLose();
        }

        private IEnumerator WinRoutine()
        {
            ClockRunning = false;
            tutorial.StopAll();
            Snd.SetRoll(0f);
            Snd.PlaySFX(SoundManager.SfxType.Pocket);
            maze.PocketClick();
            maze.BallIn();
            yield return new WaitForSeconds(.45f);
            Snd.PlayLevelWin();   // a short cheer while the lid lifts
            Coroutine play = StartCoroutine(rescue.Play());
            yield return new WaitForSeconds(1.3f);
            Snd.PlaySFX(SoundManager.SfxType.Confetti);
            confetti.Play();
            // then the ending of this level: the freed animal by name
            for (float t = 0f; t < 1.2f && Snd.IsVoicePlaying; t += Time.deltaTime) yield return null;
            float ends = Time.time + Mathf.Clamp(Snd.PlayLevelOutro(GameManager.Instance.LevelManager.currentLevelIndex), 0f, 5f) + .2f;
            yield return play;
            while (Time.time < ends) yield return null;
            active = false; routine = null;
            GameManager.Instance.InvokeLevelWin();
        }
    }
}
