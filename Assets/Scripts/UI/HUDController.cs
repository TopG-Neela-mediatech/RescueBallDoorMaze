using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// Back button (left) and, on the levels with floor switches, the goal pill (right): switch 1, 2, (3), then the green pocket.
    /// There are no lives and no timer (GDD). Positions are set by hand in the scene and never change at runtime.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private GameObject goalsRoot;
        [SerializeField] private GoalPip[] pips;
        [SerializeField] private Image pocketPip;
        [SerializeField] private Image pocketTick;
        [SerializeField] private Color waiting = new Color32(0xFF, 0xD2, 0x3F, 255);
        [SerializeField] private Color done = new Color32(0x34, 0xD3, 0x7A, 255);

        [System.Serializable] public class GoalPip { public GameObject root; public Image fill; }

        /// <summary>Shows the pips for this level; the unused ones on the left are hidden, so the pocket always stays in place.</summary>
        public void SetGoals(int switches)
        {
            goalsRoot.SetActive(switches > 0);
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].root.SetActive(i < switches);
                pips[i].fill.color = waiting;
            }
            pocketTick.enabled = false;
        }

        public void SetSwitchDone(int index)
        {
            if (index < 0 || index >= pips.Length) return;
            pips[index].fill.color = done;
            Flash(pips[index].fill);
        }

        public void SetPocketDone() { pocketTick.enabled = true; Flash(pocketPip); }

        // feedback = a colour flash only, the HUD never moves
        private static void Flash(Image img)
        {
            Color c = img.color;
            img.DOKill();
            img.color = Color.white;
            img.DOColor(c, 0.5f);
        }
    }
}
