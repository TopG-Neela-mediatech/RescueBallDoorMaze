using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// Draws one maze: the board picture and, on top of it, the pocket, holes, switches, gates, shutters and the ball. All of them are
    /// children of the board, so they turn with it; the ball's shine and the numbers are turned back so they always stay upright.
    /// </summary>
    public class MazeView : MonoBehaviour
    {
        [SerializeField] private RectTransform boardRoot;   // placed and scaled in the scene: prototype units
        [SerializeField] private RectTransform ghostRoot;
        [SerializeField] private RectTransform tray;
        [SerializeField] private ArtLibrary art;
        [SerializeField] private TMP_FontAsset font;

        private static readonly Color Yellow = new Color32(0xFF, 0xD2, 0x3F, 255), YellowDark = new Color32(0xE0, 0xA9, 0x1A, 255);
        private static readonly Color Green = new Color32(0x34, 0xD3, 0x7A, 255), GreenDark = new Color32(0x1C, 0x9E, 0x5A, 255);
        private static readonly Color Ink = new Color32(0x3C, 0x1A, 0x78, 255);
        public const float BoardUnits = 412f;

        private class SwitchView { public Image side, top; public RectTransform root; public Image[] dots; public Vector2 at, gate; }
        private class GateView { public RectTransform slats; public Image img; public GameObject badge; }
        private class ShutterView { public RectTransform a, b; public Image warn; }

        private MazeSim sim;
        private readonly List<SwitchView> switches = new List<SwitchView>();
        private readonly List<GateView> gates = new List<GateView>();
        private readonly List<ShutterView> shutters = new List<ShutterView>();
        private readonly List<RectTransform> upright = new List<RectTransform>();
        private readonly List<Image> rings = new List<Image>();
        private RectTransform ball, pocket, trayBall;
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
            switches.Clear(); gates.Clear(); shutters.Clear(); upright.Clear(); rings.Clear();
            LevelData L = sim.level;

            UiKit.Picture("Board", boardRoot, L.board, Vector2.zero, BoardUnits);
            RectTransform links = UiKit.Node("Links", boardRoot, Vector2.zero);

            pocket = UiKit.Picture("Pocket", boardRoot, art.Get("pocket"), MazeSim.Centre(L.goal), 38f).rectTransform;
            upright.Add(pocket);

            foreach (TilePoint h in L.holes)
            {
                Image hole = UiKit.Picture("Hole", boardRoot, art.Get("hole"), MazeSim.Centre(h), 36f);
                upright.Add(hole.rectTransform);
                Image ring = UiKit.Shape("Ring", hole.transform, art.Get("ui_ring"), Vector2.zero, new Vector2(56, 56), Color.white);
                ring.enabled = false; rings.Add(ring);
            }

            foreach (SwitchSpec w in L.switches)
            {
                var v = new SwitchView { at = MazeSim.Centre(w.x, w.y) };
                v.root = UiKit.Node("Switch" + w.number, boardRoot, v.at);
                upright.Add(v.root);
                v.side = UiKit.Shape("Side", v.root, art.Get("ui_circle"), new Vector2(0, 2.5f), new Vector2(34, 34), YellowDark);
                v.top = UiKit.Shape("Top", v.root, art.Get("ui_circle"), Vector2.zero, new Vector2(34, 34), Yellow);
                UiKit.Label(w.number.ToString(), v.top.transform, font, 23, Ink);
                if (w.gate >= 0)
                {
                    v.gate = MazeSim.Centre(L.gates[w.gate]);
                    int n = Mathf.Max(2, Mathf.RoundToInt((v.gate - v.at).magnitude / 13f));
                    v.dots = new Image[n - 1];
                    for (int i = 1; i < n; i++)
                        v.dots[i - 1] = UiKit.Shape("Dot", links, art.Get("ui_circle"), Vector2.Lerp(v.at, v.gate, i / (float)n), new Vector2(4.5f, 4.5f), Yellow);
                }
                switches.Add(v);
            }

            for (int k = 0; k < L.gates.Length; k++)
            {
                TilePoint g = L.gates[k];
                RectTransform root = UiKit.Node("Gate" + (k + 1), boardRoot, MazeSim.Centre(g));
                bool vertical = !sim.IsWall(g.x, g.y - 1) || !sim.IsWall(g.x, g.y + 1);
                var v = new GateView();
                v.img = UiKit.Shape("Slats", root, art.Get("gate"), Vector2.zero, new Vector2(42, 34), Color.white);
                v.slats = v.img.rectTransform;
                if (!vertical) root.localEulerAngles = new Vector3(0, 0, 90);
                Image badge = UiKit.Shape("Badge", root, art.Get("ui_circle"), Vector2.zero, new Vector2(21, 21), Color.white);
                upright.Add(badge.rectTransform);
                foreach (SwitchSpec w in L.switches) if (w.gate == k) UiKit.Label(w.number.ToString(), badge.transform, font, 16, Ink);
                v.badge = badge.gameObject;
                gates.Add(v);
            }

            for (int k = 0; k < L.shutters.Length; k++)
            {
                ShutterSpec h = L.shutters[k];
                RectTransform root = UiKit.Node("Shutter" + (k + 1), boardRoot, MazeSim.Centre(h.x, h.y));
                bool vertical = !sim.IsWall(h.x, h.y - 1) && !sim.IsWall(h.x, h.y + 1);
                if (!vertical) root.localEulerAngles = new Vector3(0, 0, 90);
                var v = new ShutterView();
                v.warn = UiKit.Shape("Warn", root, art.Get("ui_rounded"), Vector2.zero, new Vector2(44, 44), new Color(1f, .82f, .25f, .0f));
                v.a = Half(root, 0f); v.b = Half(root, 1f);
                shutters.Add(v);
            }

            ball = UiKit.Picture("Ball", boardRoot, art.Get("Ball"), Vector2.zero, MazeSim.BallRadius * 2f + 1f).rectTransform;
            trayBall = UiKit.Picture("TrayBall", tray, art.Get("Ball"), Vector2.zero, MazeSim.BallRadius * 2f * boardRoot.localScale.x).rectTransform;
            trayBall.SetAsFirstSibling();

            ghostBoard = UiKit.Picture("GhostBoard", ghostRoot, L.board, Vector2.zero, BoardUnits);
            UiKit.Picture("GhostBall", ghostRoot, art.Get("Ball"), Vector2.zero, MazeSim.BallRadius * 2f);
            ghostRoot.gameObject.SetActive(false);
            tray.gameObject.SetActive(false);
        }

        private RectTransform Half(RectTransform root, float side)
        {
            Image i = UiKit.Shape(side < .5f ? "Left" : "Right", root, art.Get("shutter"), new Vector2(side < .5f ? -21f : 21f, 0f), new Vector2(21, 30), Color.white);
            i.rectTransform.pivot = new Vector2(side, 0.5f);
            return i.rectTransform;
        }

        public void Draw(MazeSim.State s)
        {
            if (sim == null || ball == null) return;
            boardRoot.localEulerAngles = new Vector3(0, 0, -s.angle * Mathf.Rad2Deg);
            foreach (RectTransform u in upright) u.eulerAngles = Vector3.zero;

            for (int i = 0; i < switches.Count; i++)
            {
                SwitchView v = switches[i];
                bool on = s.switchAt[i] >= 0f;
                v.top.color = on ? Green : Yellow; v.side.color = on ? GreenDark : YellowDark;
                UiKit.Place(v.top.rectTransform, new Vector2(0, on ? 2f : 0f));   // stays pressed down
                if (v.dots == null) continue;
                // green runs along the dots from the switch to its gate before the gate opens
                float run = on ? (s.time - s.switchAt[i]) / MazeSim.GateDelay : 0f;
                for (int d = 0; d < v.dots.Length; d++) v.dots[d].color = run >= (d + 1f) / v.dots.Length ? Green : Yellow;
            }
            for (int k = 0; k < gates.Count; k++)
            {
                float o = sim.GateOpen(s, k);
                gates[k].slats.localScale = new Vector3(1f, 1f - o, 1f);
                gates[k].img.enabled = o < 1f;
                if (gates[k].badge.activeSelf != (o <= 0f)) gates[k].badge.SetActive(o <= 0f);
            }
            for (int k = 0; k < shutters.Count; k++)
            {
                float w = Mathf.Lerp(21f, 4f, sim.ShutterOpen(s, k));
                shutters[k].a.sizeDelta = shutters[k].b.sizeDelta = new Vector2(w, 30f);
                float left = sim.ShutterClosesIn(s, k);
                bool warn = left > 0.4f && left < 1.3f;   // blinks before it closes
                shutters[k].warn.color = new Color(1f, .82f, .25f, warn ? 0.35f + 0.35f * Mathf.Sin(s.time * 14f) : 0f);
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
            ball.eulerAngles = Vector3.zero;   // the shine stays top-left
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
            UiKit.Place(trayBall, new Vector2(0f, Mathf.Lerp(-90f, -14f, u * u)));
        }

        /// <summary>Level intro: pulses a white ring round every hole.</summary>
        public void ShowHoleRings(bool on)
        {
            foreach (Image r in rings)
            {
                r.DOKill(); r.enabled = on; r.color = Color.white;
                if (on) r.DOFade(0.15f, 0.35f).SetLoops(-1, LoopType.Yoyo).SetLink(r.gameObject);
            }
        }
        public void PocketClick() => pocket.DOPunchScale(Vector3.one * 0.35f, 0.5f, 5, 0.6f).SetLink(pocket.gameObject);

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
