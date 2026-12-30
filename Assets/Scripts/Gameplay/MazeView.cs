using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// Draws one maze: the hedge board and, on top of it, the holes, the flag, tap buttons, barriers and the golf ball. All of them are
    /// children of the board, so they turn with it; the holes, buttons and flag are turned back so they always stay upright. The winning
    /// hole is the one with the flag. Rolling over a tap button makes its barrier slide away.
    /// </summary>
    public class MazeView : MonoBehaviour
    {
        [SerializeField] private RectTransform boardRoot;   // placed and scaled in the scene: prototype units
        [SerializeField] private RectTransform ghostRoot;
        [SerializeField] private RectTransform tray;
        [SerializeField] private ArtLibrary art;
        [SerializeField] private EffectArt effectArt;

        public const float BoardUnits = 412f;

        private static readonly Color ButtonUp = new Color32(0xFF, 0xD2, 0x3F, 255), ButtonDown = new Color32(0xFF, 0x7E, 0x00, 255);   // pressed = the orange of the back button
        private static readonly Color MovingBar = new Color32(0xFF, 0x9C, 0x8C, 255);   // tint of the barriers that open and close by themselves
        private class ButtonView { public RectTransform rt; public Image img; }
        private class GateView { public RectTransform root; public Image bar; public Vector2 at, kick; public float kicked = 99f; }
        private class ShutterView { public Image a, b; public RectTransform root; public Vector2 at, kick; public float kicked = 99f; }

        private MazeSim sim;
        private MazeSim.State shown;
        private MazeEffects effects;
        private float glintIn;
        public int ParticleCount => effects != null ? effects.Count : 0;
        private readonly List<ButtonView> buttons = new List<ButtonView>();
        private readonly List<GateView> gates = new List<GateView>();
        private readonly List<ShutterView> shutters = new List<ShutterView>();
        private readonly List<RectTransform> upright = new List<RectTransform>();
        private readonly List<RectTransform> holes = new List<RectTransform>();
        private RectTransform ball, pocket, flag, trayBall;
        private float roll;
        private Vector2 lastBall;
        private Image ghostBoard;

        public RectTransform Pocket => pocket;

        /// <summary>A point of the maze (prototype units) in play area units (1280 x 720, y down) at the current board angle.</summary>
        public Vector2 ToPlayArea(Vector2 p, float angle)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle), k = boardRoot.localScale.x;
            Vector2 a = boardRoot.anchoredPosition;
            return new Vector2(640f + a.x, 360f - a.y) + new Vector2(p.x * c - p.y * s, p.x * s + p.y * c) * k;
        }

        public void Build(MazeSim maze)
        {
            sim = maze;
            foreach (Transform t in boardRoot) { t.DOKill(); Destroy(t.gameObject); }
            foreach (Transform t in ghostRoot) Destroy(t.gameObject);
            foreach (Transform t in tray) if (t.name == "TrayBall") Destroy(t.gameObject);
            buttons.Clear(); roll = 0f; gates.Clear(); shutters.Clear(); upright.Clear(); holes.Clear();
            LevelData L = sim.level;

            UiKit.Picture("Board", boardRoot, L.board, Vector2.zero, BoardUnits);

            pocket = UiKit.Picture("Pocket", boardRoot, art.Get("hole"), MazeSim.Centre(L.goal), 36f).rectTransform;
            upright.Add(pocket);

            foreach (TilePoint h in L.holes)
            {
                Image hole = UiKit.Picture("Hole", boardRoot, art.Get("hole"), MazeSim.Centre(h), 36f);
                upright.Add(hole.rectTransform);
                holes.Add(hole.rectTransform);
            }

            foreach (SwitchSpec w in L.switches)
            {
                var v = new ButtonView { img = UiKit.Picture("Button" + w.number, boardRoot, art.Get("tap_button"), MazeSim.Centre(w.x, w.y), 32f) };
                v.rt = v.img.rectTransform;
                upright.Add(v.rt);
                buttons.Add(v);
            }

            for (int k = 0; k < L.gates.Length; k++)
            {
                TilePoint g = L.gates[k];
                var v = new GateView { at = MazeSim.Centre(g) };
                v.root = Across("Barrier" + (k + 1), g.x, g.y);
                v.bar = Bar("Bar", v.root, 0, Color.white);
                gates.Add(v);
            }
            for (int k = 0; k < L.shutters.Length; k++)
            {
                RectTransform root = Across("MovingBarrier" + (k + 1), L.shutters[k].x, L.shutters[k].y);
                shutters.Add(new ShutterView { root = root, at = MazeSim.Centre(L.shutters[k].x, L.shutters[k].y), a = Bar("Left", root, 0, MovingBar), b = Bar("Right", root, 1, MovingBar) });
            }

            effects = new MazeEffects(boardRoot, effectArt); shown = null;
            ball = UiKit.Picture("Ball", boardRoot, art.Get("Ball"), Vector2.zero, MazeSim.BallRadius * 2f + 1f).rectTransform;
            // the flag stands in the winning hole, in front of everything
            flag = UiKit.Picture("Flag", boardRoot, art.Get("flag"), MazeSim.Centre(L.goal), 62f).rectTransform;
            flag.pivot = new Vector2(.05f, .02f);   // the foot of the pole
            upright.Add(flag);
            effects.BurstsToFront();
            trayBall = UiKit.Picture("TrayBall", tray, art.Get("Ball"), Vector2.zero, MazeSim.BallRadius * 2f * boardRoot.localScale.x).rectTransform;
            trayBall.SetAsLastSibling();

            ghostBoard = UiKit.Picture("GhostBoard", ghostRoot, L.board, Vector2.zero, BoardUnits);
            UiKit.Picture("GhostBall", ghostRoot, art.Get("Ball"), Vector2.zero, MazeSim.BallRadius * 2f);
            ghostRoot.gameObject.SetActive(false);
            tray.gameObject.SetActive(false);
        }

        private const float BarLength = 44f;
        private RectTransform Across(string name, int x, int y)
        {
            RectTransform root = UiKit.Node(name, boardRoot, MazeSim.Centre(x, y));
            if (!sim.Vertical(x, y)) root.localEulerAngles = new Vector3(0, 0, 90);
            return root;
        }
        // The barrier picture; it opens by drawing back to the side it hangs on (0 = left, 1 = right).
        private Image Bar(string name, RectTransform root, int side, Color tint)
        {
            Image i = UiKit.Shape(name, root, art.Get("barrier"), Vector2.zero, new Vector2(BarLength, MazeSim.BarrierDepth), tint);
            i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; i.fillOrigin = side;
            return i;
        }

        public void Draw(MazeSim.State s)
        {
            if (sim == null || ball == null) return;
            shown = s;
            if (s.fell || s.won) effects.StopTrail(); else effects.Trail(s.pos, s.vel.magnitude);
            boardRoot.localEulerAngles = new Vector3(0, 0, -s.angle * Mathf.Rad2Deg);
            foreach (RectTransform u in upright) u.eulerAngles = Vector3.zero;

            for (int i = 0; i < buttons.Count; i++)
            {
                ButtonView v = buttons[i];
                // waits with a slow "press me" pulse; pressed it goes flat and orange
                float u = s.switchAt[i] < 0f ? 0f : Mathf.Clamp01((s.time - s.switchAt[i]) / .15f);
                v.img.color = Color.Lerp(ButtonUp, ButtonDown, u);
                v.rt.localScale = Vector3.one * Mathf.Lerp(1f + .06f * Mathf.Sin(Time.time * 4f + i), .8f, u);
            }
            for (int k = 0; k < gates.Count; k++)
            {
                GateView v = gates[k];
                float o = sim.GateOpen(s, k);
                // its button is down: the bar rattles, then slides away
                bool soon = s.gateAt[k] >= 0f && s.time < s.gateAt[k];
                UiKit.Place(v.root, v.at + (soon ? new Vector2(Mathf.Sin(s.time * 60f), Mathf.Cos(s.time * 47f)) : Kick(v.kick, ref v.kicked)));
                v.bar.fillAmount = 1f - o;
            }
            for (int k = 0; k < shutters.Count; k++)
            {
                float w = Mathf.Lerp(21f, 4f, sim.ShutterOpen(s, k)) + 1f;
                float left = sim.ShutterClosesIn(s, k);
                float shake = left > 0.4f && left < 1.3f ? Mathf.Sin(s.time * 45f) * 1.2f : 0f;   // trembles before it closes
                ShutterView h = shutters[k];
                UiKit.Place(h.root, h.at + Kick(h.kick, ref h.kicked));
                shutters[k].a.fillAmount = shutters[k].b.fillAmount = w / BarLength;
                shutters[k].a.rectTransform.anchoredPosition = new Vector2(0f, shake); shutters[k].b.rectTransform.anchoredPosition = new Vector2(0f, -shake);
            }

            Vector2 p = s.pos; float size = 1f;
            if (s.fell)
            {
                float u = Mathf.Clamp01(s.fallTime / 0.5f);
                p = Vector2.Lerp(p, MazeSim.Centre(sim.level.holes[s.fallHole]), u);
                size = 1f - 0.8f * u;
            }
            ball.gameObject.SetActive(!(s.fell && s.fallTime > 0.5f));
            UiKit.Place(ball, p);
            ball.localScale = Vector3.one * size;
            // the dimples roll along with the way it moves on the screen
            Vector2 now = ToPlayArea(s.pos, s.angle) / boardRoot.localScale.x;
            float dx = now.x - lastBall.x;
            if (Mathf.Abs(dx) < 20f) roll -= dx / MazeSim.BallRadius * Mathf.Rad2Deg;
            lastBall = now;
            ball.eulerAngles = new Vector3(0, 0, roll);
            DrawTray(s);
        }

        // A fallen ball drops into a tray under the board, then comes back to the start.
        private void DrawTray(MazeSim.State s)
        {
            bool show = s.fell && s.fallTime > 0.35f;
            if (tray.gameObject.activeSelf != show) tray.gameObject.SetActive(show);
            if (!show) return;
            float u = Mathf.Clamp01((s.fallTime - 0.5f) / 0.4f);
            trayBall.gameObject.SetActive(s.fallTime > 0.5f);
            UiKit.Place(trayBall, new Vector2(0f, Mathf.Lerp(-90f, -8f, u * u)));
        }

        /// <summary>Level intro: the dark holes pulse softly, so they are seen.</summary>
        public void PulseHoles(bool on)
        {
            foreach (RectTransform h in holes)
            {
                h.DOKill(); h.localScale = Vector3.one;
                if (on) h.DOScale(1.25f, 0.45f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(h.gameObject);
            }
        }
        /// <summary>"This one!": the winning hole pops and its flag waves.</summary>
        public void PocketClick()
        {
            pocket.DOPunchScale(Vector3.one * 0.3f, 0.6f, 4, 0.6f).SetLink(pocket.gameObject);
            flag.DOPunchScale(Vector3.one * 0.35f, 0.7f, 4, 0.6f).SetLink(flag.gameObject);
        }
        /// <summary>The ball drops into the winning hole.</summary>
        public void BallIn()
        {
            ball.DOScale(0f, .35f).SetEase(Ease.InBack).SetLink(ball.gameObject);
            effects.FlagStars(MazeSim.Centre(sim.level.goal));
        }

        #region Effects
        public void ButtonPressed(int i) => effects.ButtonPressed(MazeSim.Centre(sim.level.switches[i].x, sim.level.switches[i].y));
        public void BarrierOpens(int k) => effects.BarrierOpens(MazeSim.Centre(sim.level.gates[k]), sim.Vertical(sim.level.gates[k].x, sim.level.gates[k].y));
        public void HedgeHit(Vector2 at, Vector2 away, float speed) => effects.HedgeHit(at, away, speed);
        public void BallFell(int hole) => effects.HoleDust(MazeSim.Centre(sim.level.holes[hole]));
        /// <summary>Sparks, and the bar itself gives a little.</summary>
        public void BarrierHit(Vector2Int tile, Vector2 at, Vector2 away, float speed)
        {
            effects.BarrierHit(at, away, speed);
            Vector2 push = -away * Mathf.Lerp(2f, 5f, speed / 200f);
            for (int k = 0; k < gates.Count; k++) if (sim.level.gates[k].x == tile.x && sim.level.gates[k].y == tile.y) { gates[k].kick = push; gates[k].kicked = 0f; }
            for (int k = 0; k < shutters.Count; k++) if (sim.level.shutters[k].x == tile.x && sim.level.shutters[k].y == tile.y) { shutters[k].kick = push; shutters[k].kicked = 0f; }
        }
        private static Vector2 Kick(Vector2 push, ref float since)
        {
            if (since > .5f) return Vector2.zero;
            since += Time.deltaTime;
            return push * (Mathf.Cos(since * 38f) * Mathf.Exp(-since * 9f));
        }

        // Now and then the flag hole or a button that is still up glints.
        private void Update()
        {
            if (shown == null || shown.won || (glintIn -= Time.deltaTime) > 0f) return;
            glintIn = .55f;
            int n = UnityEngine.Random.Range(0, sim.level.switches.Length + 1);
            if (n == sim.level.switches.Length) effects.Glint(MazeSim.Centre(sim.level.goal));
            else if (shown.switchAt[n] < 0f) effects.Glint(MazeSim.Centre(sim.level.switches[n].x, sim.level.switches[n].y));
        }
        #endregion

        #region Tutorial ghost
        /// <summary>One faint copy of the board and ball, turned by extra degrees (clockwise) from the real one.</summary>
        public void SetGhost(MazeSim.State s, float extraDegrees, float alpha)
        {
            bool on = alpha > 0.001f;
            if (ghostRoot.gameObject.activeSelf != on) ghostRoot.gameObject.SetActive(on);
            if (!on || ghostBoard == null) return;
            ghostRoot.localEulerAngles = new Vector3(0, 0, -(s.angle * Mathf.Rad2Deg + extraDegrees));
            ghostRoot.GetComponent<CanvasGroup>().alpha = alpha;
            var b = (RectTransform)ghostRoot.GetChild(ghostRoot.childCount - 1);
            UiKit.Place(b, s.pos); b.eulerAngles = Vector3.zero;
        }
        public void HideGhost() => ghostRoot.gameObject.SetActive(false);
        #endregion
    }
}
