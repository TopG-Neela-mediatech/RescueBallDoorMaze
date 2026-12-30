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
                sb.Append($"  level {n} ({d.timeLimit:0}s): ");
                foreach (var (who, sees, reaction, sloppy, speed, enough) in Children)
                {
                    var c = ChildPlayer(sim, sees, 20, reaction, sloppy, 180f, speed, enough);
                    var t30 = ChildPlayer(sim, sees, 40, reaction, sloppy, d.timeLimit, speed, enough, 11);   // the same child against the clock
                    sb.Append($"{who} {c.falls:0.0} falls {c.seconds:0}s wins {c.won:P0}, in time {t30.won:P0}; ");
                }
                sb.AppendLine($"exact {(p != null ? $"OK in {p.Count} turns: {string.Join(" ", p)}" : "NOT SOLVED")} ({EditorApplication.timeSinceStartup - t:0.0}s)");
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

        /// <summary>The children every maze must be fair to: name, sees the holes, reaction (s), sloppiness (degrees), turning speed, stops this early (degrees).</summary>
        public static readonly (string who, bool sees, float reaction, float sloppy, float speed, float enough)[] Children =
        {
            ("careful", true, .35f, 14f, 95f, 12f), ("ignores holes", false, .35f, 14f, 95f, 12f), ("very sloppy", false, .5f, 22f, 95f, 12f),
            ("slow tapper", false, .5f, 14f, 32f, 12f), ("gentle", false, .5f, 10f, 60f, 50f),
        };

        /// <summary>
        /// The child test that counts: plays in real time with the two buttons and the game's own turning speed. The child tilts the board
        /// so that the next bit of the way is downhill, sees everything "reaction" seconds late, stops up to about "sloppy" degrees wrong and
        /// never plans ahead. seesHoles false = simply heads for the switch or pocket as if there were no holes. A fall starts the maze
        /// again, as in the game. A low topSpeed is a child who taps the buttons instead of holding them, a high
        /// "enough" one who stops turning that many degrees early, as soon as the ball rolls. Returns falls and seconds per win, the share of games won inside "patience" seconds, and the slowest win.
        /// </summary>
        public static (float falls, float seconds, float won, float worst) ChildPlayer(MazeSim sim, bool seesHoles, int games = 20, float reaction = .35f, float sloppy = 14f, float patience = 180f, float topSpeed = 95f, float enough = 12f, int seed = 5)
        {
            const float startSpeed = 28f, speedUp = 260f, look = .15f;   // speeds: MazeMissionController
            var rnd = new System.Random(seed);
            float falls = 0, seconds = 0, worst = 0; int won = 0;
            for (int g = 0; g < games; g++)
            {
                MazeSim.State s = sim.NewState();
                var seen = new Queue<(Vector2Int way, float angle)>();
                Vector2Int aimWay = Vector2Int.zero; float aimError = 0f, speed = 0f, t = 0f, nextLook = 0f; int hold = 0;
                while (!s.won && t < patience)
                {
                    if (t >= nextLook)
                    {
                        nextLook = t + look;
                        seen.Enqueue((Way(sim, s, seesHoles), s.angle));
                        if (seen.Count > Mathf.RoundToInt(reaction / look))
                        {
                            var (way, angle) = seen.Dequeue();
                            if (way != aimWay) { aimWay = way; aimError = ((float)(rnd.NextDouble() + rnd.NextDouble()) - 1f) * 2f * sloppy; }
                            float diff = Mathf.Repeat(Mathf.Atan2(way.x, way.y) + aimError * Mathf.Deg2Rad - angle + Mathf.PI, 2 * Mathf.PI) - Mathf.PI;
                            hold = way == Vector2Int.zero || Mathf.Abs(diff) < enough * Mathf.Deg2Rad ? 0 : diff > 0 ? 1 : -1;
                        }
                    }
                    speed = hold == 0 ? 0f : Mathf.Min(topSpeed, Mathf.Max(speed, startSpeed) + speedUp * H);
                    s.angle += hold * speed * Mathf.Deg2Rad * H;
                    sim.Advance(s, H); t += H;
                    if (s.fell) { falls++; t += 1.6f; nextLook = t; hold = 0; seen.Clear(); aimWay = Vector2Int.zero; s = sim.NewState(); }
                }
                if (s.won) won++;
                seconds += t; worst = Mathf.Max(worst, t);
            }
            return (falls / games, seconds / games, (float)won / games, worst);
        }

        // The next step of the shortest way to the next switch or the pocket.
        private static readonly Vector2Int[] Steps = { Vector2Int.right, Vector2Int.left, new Vector2Int(0, 1), new Vector2Int(0, -1) };
        private static Vector2Int Way(MazeSim sim, MazeSim.State s, bool seesHoles)
        {
            const int G = MazeSim.Grid;
            LevelData L = sim.level;
            Vector2Int from = MazeSim.TileAt(s.pos), to = new Vector2Int(L.goal.x, L.goal.y);
            for (int i = 0; i < L.switches.Length; i++) if (s.switchAt[i] < 0f) { to = new Vector2Int(L.switches[i].x, L.switches[i].y); break; }
            bool Free(Vector2Int c)
            {
                if (sim.IsWall(c.x, c.y)) return false;
                if (seesHoles) foreach (TilePoint h in L.holes) if (h.x == c.x && h.y == c.y) return false;
                return true;
            }
            var dist = new int[G * G];
            for (int i = 0; i < dist.Length; i++) dist[i] = 999;
            var q = new Queue<Vector2Int>(); q.Enqueue(to); dist[to.y * G + to.x] = 0;
            while (q.Count > 0)
            {
                Vector2Int c = q.Dequeue();
                foreach (Vector2Int d in Steps)
                {
                    Vector2Int n = c + d;
                    if (!Free(n) || dist[n.y * G + n.x] < 999) continue;
                    dist[n.y * G + n.x] = dist[c.y * G + c.x] + 1; q.Enqueue(n);
                }
            }
            // several equally short ways: keep rolling the way the board already tips
            var down = new Vector2(Mathf.Sin(s.angle), Mathf.Cos(s.angle));
            Vector2Int best = Vector2Int.zero; float bestScore = -9f;
            foreach (Vector2Int d in Steps)
            {
                Vector2Int n = from + d;
                if (sim.IsWall(n.x, n.y) || dist[n.y * G + n.x] >= dist[from.y * G + from.x]) continue;
                float score = Vector2.Dot(down, d);
                if (score > bestScore) { bestScore = score; best = d; }
            }
            return best;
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
