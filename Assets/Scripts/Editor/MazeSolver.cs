#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace tmkoc.balldoormaze.EditorTools
{
    /// <summary>
    /// Proves the mazes with the game's own physics (gates, holes and running shutters included): breadth-first over "turn the board to
    /// one of 8 angles and let the ball settle". Tools > Rescue Ball > Check Mazes. Also drives the walkthrough.
    /// </summary>
    public static class MazeSolver
    {
        private const float H = 1f / 120f, Rot = 90f * Mathf.Deg2Rad;

        [MenuItem("Tools/Rescue Ball/Check Mazes")]
        public static void CheckMenu() => Debug.Log(CheckAll());

        public static string CheckAll()
        {
            var sb = new StringBuilder("[Maze check]\n");
            for (int n = 1; ; n++)
            {
                var d = AssetDatabase.LoadAssetAtPath<LevelData>($"Assets/ScriptableObjects/RescueBall/Level{n}.asset");
                if (d == null) break;
                double t = EditorApplication.timeSinceStartup;
                var sim = new MazeSim(d);
                List<int> p = Solve(sim, sim.NewState(), 3000);
                var (falls, turns) = ClumsyPlayer(sim);
                sb.AppendLine($"  level {n}: clumsy player {falls:0.0} falls, {turns:0.0} turns per win; exact {(p != null ? $"OK in {p.Count} turns: {string.Join(" ", p)}" : "NOT SOLVED")} ({EditorApplication.timeSinceStartup - t:0.0}s)");
            }
            return sb.ToString();
        }

        /// <summary>Board angles (degrees) that win from this state, or null.</summary>
        public static List<int> Solve(MazeSim sim, MazeSim.State from, int maxStates) =>
            Solve(sim, from, maxStates, 2) ?? Solve(sim, from, maxStates * 2, 1);

        /// <summary>step 2 = 45 degree angles, 1 = 22.5 (the prototype's fine mode). Angles are rounded to whole degrees.</summary>
        private static List<int> Solve(MazeSim sim, MazeSim.State from, int maxStates, int step)
        {
            var seen = new HashSet<string> { Key(from) };
            var q = new Queue<(MazeSim.State s, List<int> path)>();
            q.Enqueue((from.Clone(), new List<int>()));
            while (q.Count > 0 && seen.Count < maxStates)
            {
                var (s0, path) = q.Dequeue();
                for (int a = -8 + step; a <= 8; a += step)
                {
                    int deg = Mathf.RoundToInt(a * 22.5f);
                    MazeSim.State s = s0.Clone();
                    Turn(sim, s, deg);
                    if (s.fell) continue;
                    var np = new List<int>(path) { deg };
                    if (s.won) return np;
                    if (seen.Add(Key(s))) q.Enqueue((s, np));
                }
            }
            return null;
        }

        /// <summary>Like Solve, but a turn only counts when stopping up to "slop" degrees early or late does not drop the ball either.</summary>
        public static List<int> SafeSolve(MazeSim sim, MazeSim.State from, int slop, int maxStates = 600)
        {
            var seen = new HashSet<string> { Key(from) };
            var q = new Queue<(MazeSim.State s, List<int> path)>();
            q.Enqueue((from.Clone(), new List<int>()));
            while (q.Count > 0 && seen.Count < maxStates)
            {
                var (s0, path) = q.Dequeue();
                for (int deg = -135; deg <= 180; deg += 45)
                {
                    MazeSim.State s = s0.Clone();
                    Turn(sim, s, deg);
                    if (s.fell) continue;
                    bool safe = true;
                    for (int i = -2; i <= 2 && safe && sim.level.holes.Length > 0; i++)
                    {
                        if (i == 0) continue;
                        MazeSim.State o = s0.Clone();
                        Turn(sim, o, deg + slop * i / 2);
                        safe = !o.fell;
                    }
                    if (!safe) continue;
                    var np = new List<int>(path) { deg };
                    if (s.won) return np;
                    if (seen.Add(Key(s))) q.Enqueue((s, np));
                }
            }
            return null;
        }

        /// <summary>
        /// The child test: a clumsy player who stops every turn up to "slop" degrees wrong, then looks again. Returns the falls and turns
        /// per win (a fall starts the maze again), or -1 when the player gets stuck.
        /// </summary>
        public static (float falls, float turns) ClumsyPlayer(MazeSim sim, int slop = 12, int games = 8)
        {
            var rnd = new System.Random(7);
            int falls = 0, turns = 0;
            for (int g = 0; g < games; g++)
            {
                MazeSim.State s = sim.NewState();
                for (int n = 0; !s.won; n++)
                {
                    if (n > 60) return (-1f, -1f);
                    List<int> p = SafeSolve(sim, s, slop) ?? Solve(sim, s, 600);
                    if (p == null) return (-1f, -1f);
                    Turn(sim, s, p[0] + rnd.Next(-slop, slop + 1)); turns++;
                    if (s.fell) { falls++; s = sim.NewState(); }
                }
            }
            return ((float)falls / games, (float)turns / games);
        }

        /// <summary>
        /// Finer check for mazes that need a turn while the ball is still rolling: a button choice every quarter second
        /// (R, L or . for none). Returns the shortest press list, or null.
        /// </summary>
        public static string TimedSolve(MazeSim sim, MazeSim.State from, float maxSeconds)
        {
            var seen = new HashSet<string>();
            var q = new Queue<(MazeSim.State s, string path)>();
            q.Enqueue((from.Clone(), ""));
            double end = EditorApplication.timeSinceStartup + maxSeconds;
            while (q.Count > 0 && EditorApplication.timeSinceStartup < end)
            {
                var (s0, path) = q.Dequeue();
                foreach (char c in ".RL")
                {
                    MazeSim.State s = s0.Clone();
                    float turn = (c == 'R' ? 1f : c == 'L' ? -1f : 0f) * Rot * H;
                    for (int i = 0; i < 30 && !s.won && !s.fell; i++) { s.angle += turn; sim.Advance(s, H); }
                    if (s.fell) continue;
                    if (s.won) return path + c;
                    var key = new StringBuilder(Key(s));
                    key.Append(Mathf.RoundToInt(s.pos.x / 10)).Append(',').Append(Mathf.RoundToInt(s.pos.y / 10)).Append(',')
                        .Append(Mathf.RoundToInt(s.vel.x / 60)).Append(',').Append(Mathf.RoundToInt(s.vel.y / 60));
                    for (int k = 0; k < s.gateAt.Length; k++) key.Append(',').Append(sim.GateOpen(s, k) >= 1f ? 1 : 0);
                    for (int k = 0; k < s.shutterAt.Length; k++) key.Append(',').Append(Mathf.RoundToInt(sim.ShutterClosesIn(s, k) * 2));
                    if (seen.Add(key.ToString())) q.Enqueue((s, path + c));
                }
            }
            return null;
        }

        public static float Diff(float angle, int deg) => Mathf.Repeat(deg * Mathf.Deg2Rad - angle + Mathf.PI, 2 * Mathf.PI) - Mathf.PI;

        private static void Turn(MazeSim sim, MazeSim.State s, int deg)
        {
            float diff = Diff(s.angle, deg);
            int still = 0;
            for (int i = 0; i < 120 * 14 && !s.won && !s.fell; i++)
            {
                if (Mathf.Abs(diff) > 1e-4f) { float d = Mathf.Sign(diff) * Mathf.Min(Mathf.Abs(diff), Rot * H); s.angle += d; diff -= d; }
                sim.Advance(s, H);
                if (Mathf.Abs(diff) > 1e-4f) continue;
                still = Settled(sim, s) ? still + 1 : 0;
                if (still > 40) break;
            }
        }

        /// <summary>The ball rests, and not just because a gate or shutter is still opening.</summary>
        public static bool Settled(MazeSim sim, MazeSim.State s)
        {
            if (s.vel.magnitude >= 15f) return false;
            for (int k = 0; k < s.shutterAt.Length; k++) if (sim.ShutterOpen(s, k) < 1f) return false;
            for (int k = 0; k < s.gateAt.Length; k++) if (s.gateAt[k] >= 0f && sim.GateOpen(s, k) < 1f) return false;
            return true;
        }

        private static string Key(MazeSim.State s)
        {
            var sb = new StringBuilder();
            sb.Append(Mathf.RoundToInt(s.pos.x / 24)).Append(',').Append(Mathf.RoundToInt(s.pos.y / 24)).Append(',')
                .Append(((Mathf.RoundToInt(s.angle / (Mathf.PI / 8)) % 16) + 16) % 16).Append(',');
            foreach (float f in s.switchAt) sb.Append(f >= 0 ? '1' : '0');
            return sb.ToString();
        }
    }
}
#endif
