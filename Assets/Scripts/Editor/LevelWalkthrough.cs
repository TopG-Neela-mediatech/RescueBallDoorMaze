#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace tmkoc.balldoormaze.EditorTools
{
    /// <summary>
    /// Play-mode regression: plays every level through the real game (intro, buttons, ball, rescue, win panel, save) with turns found by
    /// MazeSolver from the live state. Tools > Rescue Ball > Run Walkthrough. Result: console "[Walkthrough] ..." and SessionState "RB_Walkthrough".
    /// </summary>
    [InitializeOnLoad]
    public static class LevelWalkthrough
    {
        private const string Flag = "RB_WalkthroughRun";
        private static readonly StringBuilder Log = new StringBuilder();
        private static bool running, guided;
        private static float guideAt;
        private static int won, last = -1, errors, still;
        private static double levelStart;
        private static List<int> plan;

        static LevelWalkthrough()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false)) Begin();
                if (s == PlayModeStateChange.ExitingPlayMode && running) Finish("stopped by hand");
            };
        }

        [MenuItem("Tools/Rescue Ball/Run Walkthrough")]
        public static void Run() { SessionState.SetString(ShotFlag, ""); StartRun(); }

        /// <summary>Same run, plus 1920x1080 pictures of every level (intro, start, rescue) in Temp/Shots. Size: "RB_ShotSize", e.g. 1440x1080.</summary>
        [MenuItem("Tools/Rescue Ball/Run Walkthrough + Pictures")]
        public static void RunWithShots() { SessionState.SetString(ShotFlag, "Temp/Shots"); StartRun(); }

        private const string ShotFlag = "RB_Shots";
        private static RenderTexture rt;
        private static float wonAt, introAt;
        private static int shot;
        private static readonly float[] WinShots = { .2f, 1.2f, 2.2f, 3.4f };

        private static void Shoot(string name)
        {
            string folder = SessionState.GetString(ShotFlag, "");
            if (folder == "") return;
            Camera cam = Camera.main;
            string[] wh = SessionState.GetString("RB_ShotSize", "1920x1080").Split('x');
            if (rt == null) { rt = new RenderTexture(int.Parse(wh[0]), int.Parse(wh[1]), 24); cam.targetTexture = rt; }
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f; }
            if (name == null) return;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllBytes($"{folder}/{name}.jpg", t.EncodeToJPG(85));
            Object.DestroyImmediate(t);
        }

        private static void StartRun()
        {
            SessionState.SetBool(Flag, true);
            SessionState.SetString("RB_Walkthrough", "running");
            if (EditorApplication.isPlaying) Begin(); else EditorApplication.isPlaying = true;
        }

        private static void Begin()
        {
            SessionState.SetBool(Flag, false);
            Log.Clear(); won = 0; last = -1; errors = 0; plan = null; still = 0;
            running = true;
            Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Time.timeScale = SessionState.GetString(ShotFlag, "") == "" ? 4f : 2f;
            rt = null; Shoot(null);
            Application.runInBackground = false; Application.runInBackground = true;   // the switch wakes a player that started behind other windows
        }
        private static void OnLog(string m, string st, LogType t)
        {
            if (t == LogType.Log || t == LogType.Warning) return;
            errors++; Log.AppendLine($"  console {t}: {m}");
        }
        private static void Finish(string why)
        {
            running = false;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1f;
            string r = $"[Walkthrough] {why}. levels won {won}, console errors {errors}\n{Log}";
            SessionState.SetString("RB_Walkthrough", r);
            Debug.Log(r);
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }

        private static void Tick()
        {
            if (!running) return;
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.MissionController == null || gm.MissionController.Sim == null) return;
            MazeMissionController m = gm.MissionController;
            double now = EditorApplication.timeSinceStartup;
            int idx = gm.LevelManager.currentLevelIndex;
            if (idx != last)
            {
                if (last >= 0) { won++; Log.AppendLine($"  level {last + 1} ok ({now - levelStart:0.0}s real, {m.Falls} falls)"); }
                last = idx; levelStart = now; plan = null; still = 0; shot = -2; wonAt = 0f; introAt = Time.time;
                if (won >= gm.LevelManager.TotalLevels) { Finish("all levels won, ending reached, wrapped to the first level"); return; }
            }
            if (now - levelStart > 75) { Finish($"TIMEOUT on level {idx + 1}"); return; }
            if (m.IntroPlaying)
            {
                if (SessionState.GetString(ShotFlag, "") != "" && Time.time - introAt < 1.4f) return;
                Shoot($"L{idx + 1:00}_0intro"); m.SkipIntro(); return;
            }
            if (shot == -2 && !m.Won) { shot = -1; return; }
            if (shot == -1 && !m.Won) { shot = 0; Shoot($"L{idx + 1:00}_1start"); }
            if (m.Won)
            {
                if (wonAt == 0f) wonAt = Time.time;
                if (shot >= 0 && shot < WinShots.Length && Time.time - wonAt >= WinShots[shot]) { Shoot($"L{idx + 1:00}_2win{shot}"); shot++; }
            }
            if (!m.CanPlay) { m.TestHold = 0; plan = null; still = 0; return; }

            if (m.Tutorial.Guiding)   // level 1: the wrong button first (must do nothing), then the right one
            {
                if (guideAt == 0f) guideAt = Time.time;
                bool wrong = Time.time - guideAt < 1.5f;
                m.TestHold = wrong ? -m.Tutorial.GuideDirection : m.Tutorial.GuideDirection;
                if (wrong && m.State.angle != 0f) { errors++; Log.AppendLine("  the wrong button turned the board"); }
                if (m.ClockRunning) { errors++; Log.AppendLine("  the clock runs during the tutorial"); }
                if (!wrong && Time.time - guideAt > .6f && shot == 0) Shoot("L01_1guide" + m.Tutorial.GuideDirection);
                guided = true;
                return;
            }
            if (guided) { guided = false; guideAt = 0f; Log.AppendLine($"  tutorial steps done, clock {(m.ClockRunning ? "started" : "NOT started")} at {m.TimeLeft:0.0}"); if (!m.ClockRunning) errors++; }

            if (plan == null || plan.Count == 0)
            {
                m.TestHold = 0;
                still = m.State.vel.magnitude < 15f ? still + 1 : 0;   // a shut shutter: the solver waits for it
                if (still < 6) return;
                plan = MazeSolver.SafeSolve(m.Sim, m.State, 12, 200) ?? MazeSolver.Solve(m.Sim, m.State, 3000);
                still = 0;
                if (plan == null) { Finish($"no way on from here on level {idx + 1}"); return; }
                plan = new List<int> { plan[0] };   // one turn, then look again
            }
            float diff = MazeSolver.Diff(m.State.angle, plan[0]) * Mathf.Rad2Deg;
            if (Mathf.Abs(diff) < 6f) { m.TestHold = 0; plan = null; }
            else m.TestHold = diff > 0 ? 1 : -1;
        }
    }
}
#endif
