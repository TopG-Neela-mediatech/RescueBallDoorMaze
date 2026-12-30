using TMPro;
using UnityEngine;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// Back button (left) and timer pill (right, the size and place of the lives pill in the other games). Positions are set by hand in the
    /// scene and never change at runtime; the last seconds only turn the number red.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private float warnAtSeconds = 10f;
        [SerializeField] private Color normal = new Color32(0x00, 0x84, 0xF0, 255);
        [SerializeField] private Color warning = new Color32(226, 46, 52, 255);
        private int shown = -1;

        public void ShowTime(float seconds)
        {
            int whole = Mathf.CeilToInt(seconds);
            if (whole == shown) return;
            shown = whole;
            timerText.text = whole.ToString();
            timerText.color = whole <= warnAtSeconds ? warning : normal;
        }
    }
}
