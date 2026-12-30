using System;
using UnityEngine;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// The rotating-maze physics, ported 1:1 from the GDD prototype (Rescue Ball.html). Everything is in the board's own frame:
    /// units of the prototype (tile = 40), y down, board centre = (0, 0). Angle is the board's clockwise turn in radians, so gravity
    /// in the board's frame is (sin, cos). No Unity physics, so the editor solver and the game always agree.
    /// </summary>
    public class MazeSim
    {
        public const float Tile = 40f, BallRadius = 12f, Step = 1f / 240f;
        public const int Grid = 13;
        private const float Gravity = 520f, Damp = 0.8f, MaxSpeed = 250f, Bounce = 0.2f;
        public const float GateDelay = 0.2f, GateTime = 0.6f;

        public class State
        {
            public Vector2 pos, vel;
            public float angle, time;
            public float[] switchAt, gateAt, shutterAt;   // time each was pressed / starts to open / starts to cycle, -1 = not yet
            public float[] gap;   // how far each sliding door stands open: 0 = shut, 1 = open
            public bool won, fell;
            public float fallTime, impact;
            public int fallHole = -1;
            public Vector2 impactAt, impactAway;          // where the hardest knock was, and the way back from it
            public float barHit; public Vector2 barAt, barAway; public Vector2Int barTile;   // the same for a shut barrier
            public int newSwitch = -1, newGate = -1, bumpedGate = -1;   // events, cleared by the reader

            public State Clone()
            {
                var s = (State)MemberwiseClone();
                s.switchAt = (float[])switchAt.Clone(); s.gateAt = (float[])gateAt.Clone(); s.shutterAt = (float[])shutterAt.Clone(); s.gap = (float[])gap.Clone();
                return s;
            }
        }

        public readonly LevelData level;
        private readonly bool[] wall = new bool[Grid * Grid];

        public MazeSim(LevelData level)
        {
            this.level = level;
            for (int i = 0; i < wall.Length; i++) wall[i] = true;
            foreach (TileRect c in level.carve)
                for (int y = c.y0; y <= c.y1; y++) for (int x = c.x0; x <= c.x1; x++) wall[y * Grid + x] = false;
        }

        public static Vector2 Centre(int x, int y) => new Vector2((x - 6) * Tile, (y - 6) * Tile);
        public static Vector2 Centre(TilePoint p) => Centre(p.x, p.y);
        public static Vector2Int TileAt(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / Tile + 6.5f), Mathf.FloorToInt(p.y / Tile + 6.5f));
        public bool IsWall(int x, int y) => x < 0 || y < 0 || x >= Grid || y >= Grid || wall[y * Grid + x];

        public State NewState()
        {
            float[] Fill(int n, float v = -1f) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = v; return a; }
            return new State { pos = Centre(level.start), switchAt = Fill(level.switches.Length), gateAt = Fill(level.gates.Length), shutterAt = Fill(level.shutters.Length), gap = Fill(level.shutters.Length, 1f) };
        }

        /// <summary>0 = shut, 1 = open. A sliding door that has not been started stays open.</summary>
        public float ShutterOpen(State s, int k) => s.gap[k];

        // The gap between the two halves is 34 wide when open and the ball is 24, so it fits from 0.71 on.
        private const float BallFits = 0.75f, DoorSpeed = 2f;
        private void MoveShutters(State s, float dt)
        {
            for (int k = 0; k < level.shutters.Length; k++)
            {
                ShutterSpec sh = level.shutters[k];
                bool open = s.shutterAt[k] < 0f || s.time < s.shutterAt[k] || (s.time - s.shutterAt[k]) % (sh.open + sh.closed) < sh.open - 1f / DoorSpeed;
                if (!open && s.gap[k] >= BallFits)
                {
                    // like a lift door: while the ball is between the bars it waits, it never shuts on the ball
                    const float along = BarrierDepth / 2 + BallRadius - 0.01f, across = Tile / 2 + BallRadius - 0.01f;
                    Vector2 d = s.pos - Centre(sh.x, sh.y);
                    if (!Vertical(sh.x, sh.y)) d = new Vector2(d.y, d.x);
                    if (Mathf.Abs(d.y) < along && Mathf.Abs(d.x) < across) continue;
                }
                s.gap[k] = Mathf.MoveTowards(s.gap[k], open ? 1f : 0f, DoorSpeed * dt);
            }
        }
        /// <summary>Seconds until a running, open shutter closes (big when it is not running).</summary>
        public float ShutterClosesIn(State s, int k)
        {
            if (s.shutterAt[k] < 0f || s.time < s.shutterAt[k]) return 99f;
            ShutterSpec sh = level.shutters[k];
            float u = (s.time - s.shutterAt[k]) % (sh.open + sh.closed);
            return u < sh.open ? sh.open - u : 0f;
        }
        public float GateOpen(State s, int k) => s.gateAt[k] < 0f ? 0f : Mathf.Clamp01((s.time - s.gateAt[k]) / GateTime);

        /// <summary>The way through a barrier runs up / down (the bar lies across it).</summary>
        public bool Vertical(int x, int y) => !IsWall(x, y - 1) || !IsWall(x, y + 1);
        /// <summary>Thickness of the bars of the barriers, exactly as drawn.</summary>
        public const float BarrierDepth = 16f;

        // What stops the ball on a tile: a whole wall tile, or the thin bar of a barrier across its middle.
        private bool Blocked(State s, int x, int y, out Vector2 half)
        {
            half = new Vector2(Tile / 2, Tile / 2);
            if (IsWall(x, y)) return true;
            bool bar = false;
            for (int k = 0; k < level.gates.Length; k++)
                if (level.gates[k].x == x && level.gates[k].y == y && !(s.gateAt[k] >= 0f && s.time >= s.gateAt[k] + GateTime)) bar = true;
            for (int k = 0; k < level.shutters.Length; k++)
                if (level.shutters[k].x == x && level.shutters[k].y == y && s.gap[k] < BallFits) bar = true;   // solid until the ball really fits through the gap you see
            if (!bar) return false;
            half = Vertical(x, y) ? new Vector2(Tile / 2, BarrierDepth / 2) : new Vector2(BarrierDepth / 2, Tile / 2);
            return true;
        }

        private static bool PushOut(State s, Vector2 c, Vector2 h, out float hit, out Vector2 near, out Vector2 n)
        {
            hit = 0f; n = Vector2.zero;
            near = new Vector2(Mathf.Clamp(s.pos.x, c.x - h.x, c.x + h.x), Mathf.Clamp(s.pos.y, c.y - h.y, c.y + h.y));
            Vector2 d = s.pos - near;
            float dist = d.magnitude, pen;
            if (dist >= BallRadius) return false;
            if (dist > 1e-5f) { n = d / dist; pen = BallRadius - dist; }
            else
            {
                float ox = h.x - Mathf.Abs(s.pos.x - c.x), oy = h.y - Mathf.Abs(s.pos.y - c.y);
                if (ox < oy) { n = new Vector2(s.pos.x < c.x ? -1 : 1, 0); pen = ox + BallRadius; }
                else { n = new Vector2(0, s.pos.y < c.y ? -1 : 1); pen = oy + BallRadius; }
            }
            s.pos += n * pen;
            float vn = Vector2.Dot(s.vel, n);
            if (vn < 0f) { s.vel -= (1f + Bounce) * vn * n; hit = -vn; }
            return true;
        }

        public void Advance(State s, float dt = Step)
        {
            if (s.won) return;
            s.time += dt;
            if (s.fell) { s.fallTime += dt; return; }
            MoveShutters(s, dt);
            s.vel += new Vector2(Mathf.Sin(s.angle), Mathf.Cos(s.angle)) * (Gravity * dt);
            s.vel *= Mathf.Exp(-Damp * dt);
            Vector2 goal = Centre(level.goal), toGoal = goal - s.pos;
            float dg = toGoal.magnitude;
            if (dg < 30f) s.vel += toGoal / Mathf.Max(dg, 1f) * (520f * dt * (1f - dg / 30f) * 3f);
            float sp = s.vel.magnitude;
            if (sp > MaxSpeed) s.vel *= MaxSpeed / sp;
            s.pos += s.vel * dt;

            Vector2Int t = TileAt(s.pos);
            for (int y = t.y - 1; y <= t.y + 1; y++)
                for (int x = t.x - 1; x <= t.x + 1; x++)
                {
                    if (!Blocked(s, x, y, out Vector2 half) || !PushOut(s, Centre(x, y), half, out float hit, out Vector2 at, out Vector2 away)) continue;
                    if (hit > s.impact) { s.impact = hit; s.impactAt = at; s.impactAway = away; }
                    if (IsWall(x, y)) continue;
                    if (hit > s.barHit) { s.barHit = hit; s.barAt = at; s.barAway = away; s.barTile = new Vector2Int(x, y); }
                    for (int k = 0; k < level.gates.Length; k++) if (level.gates[k].x == x && level.gates[k].y == y && s.gateAt[k] < 0f) s.bumpedGate = k;
                }

            for (int i = 0; i < level.switches.Length; i++)
            {
                SwitchSpec w = level.switches[i];
                if (s.switchAt[i] >= 0f || (s.pos - Centre(w.x, w.y)).magnitude >= 16f) continue;
                s.switchAt[i] = s.time; s.newSwitch = i;
                if (w.gate >= 0) { s.gateAt[w.gate] = s.time + GateDelay; s.newGate = w.gate; }
                if (w.shutter >= 0 && w.shutter < s.shutterAt.Length) s.shutterAt[w.shutter] = s.time + GateDelay;
            }
            for (int i = 0; i < level.holes.Length; i++)
                if ((s.pos - Centre(level.holes[i])).magnitude < 13f) { s.fell = true; s.fallTime = 0f; s.fallHole = i; return; }
            if (dg < 13f) { s.won = true; s.pos = goal; s.vel = Vector2.zero; }
        }

        #region Which way next (idle tutorial)
        /// <summary>
        /// The way the ball should roll next (a unit step in the board's frame): the shortest free route to the next unpressed switch,
        /// or to the pocket, that avoids holes. Zero when there is no route.
        /// </summary>
        public Vector2Int NextDirection(State s)
        {
            Vector2Int from = TileAt(s.pos), to = new Vector2Int(level.goal.x, level.goal.y);
            for (int i = 0; i < level.switches.Length; i++) if (s.switchAt[i] < 0f) { to = new Vector2Int(level.switches[i].x, level.switches[i].y); break; }
            if (from == to) return Vector2Int.zero;
            var dist = new int[Grid * Grid];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var q = new System.Collections.Generic.Queue<Vector2Int>();
            q.Enqueue(to); dist[to.y * Grid + to.x] = 0;
            while (q.Count > 0)
            {
                Vector2Int c = q.Dequeue();
                foreach (Vector2Int d in Dirs)
                {
                    Vector2Int n = c + d;
                    if (!Free(s, n) || dist[n.y * Grid + n.x] >= 0) continue;
                    dist[n.y * Grid + n.x] = dist[c.y * Grid + c.x] + 1; q.Enqueue(n);
                }
            }
            if (IsWall(from.x, from.y) || dist[from.y * Grid + from.x] < 0) return Vector2Int.zero;
            foreach (Vector2Int d in Dirs)
            {
                Vector2Int n = from + d;
                if (Free(s, n) && dist[n.y * Grid + n.x] == dist[from.y * Grid + from.x] - 1) return d;
            }
            return Vector2Int.zero;
        }
        private static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.left, new Vector2Int(0, 1), new Vector2Int(0, -1) };
        private bool Free(State s, Vector2Int t)
        {
            if (IsWall(t.x, t.y)) return false;
            for (int k = 0; k < level.gates.Length; k++) if (level.gates[k].x == t.x && level.gates[k].y == t.y && s.gateAt[k] < 0f) return false;
            foreach (TilePoint h in level.holes) if (h.x == t.x && h.y == t.y) return false;
            return true;
        }
        /// <summary>+1 = turn clockwise (right button), -1 = left button: the shorter turn that makes the ball roll the right way.</summary>
        public int HelpfulTurn(State s)
        {
            Vector2Int d = NextDirection(s);
            if (d == Vector2Int.zero) return 1;
            float diff = Mathf.Repeat(Mathf.Atan2(d.x, d.y) - s.angle + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
            return diff >= 0f ? 1 : -1;
        }
        #endregion
    }
}
