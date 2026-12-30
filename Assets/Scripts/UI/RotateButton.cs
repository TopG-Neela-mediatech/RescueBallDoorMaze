using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace tmkoc.balldoormaze
{
    /// <summary>One of the two round buttons: held = the board turns. Several fingers may hold it; it lets go when the last one lifts.</summary>
    public class RotateButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Tooltip("The picture that dips while held (a child, so the button's own place set in the scene never changes).")]
        [SerializeField] private RectTransform visual;

        private readonly HashSet<int> pointers = new HashSet<int>();
        private float dip;

        public bool Held => pointers.Count > 0;
        /// <summary>The tutorial hand is pressing it (looks pressed, does nothing).</summary>
        public bool DemoPressed { get; set; }

        public void OnPointerDown(PointerEventData e)
        {
            pointers.Add(e.pointerId);
            if (GameManager.Instance != null && GameManager.Instance.SoundManager != null) GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.Click);
            var m = GameManager.Instance != null ? GameManager.Instance.MissionController : null;
            if (m != null) m.NotifyTouch();
        }
        public void OnPointerUp(PointerEventData e) => pointers.Remove(e.pointerId);
        public void Release() => pointers.Clear();
        private void OnDisable() { pointers.Clear(); DemoPressed = false; }
        private void OnApplicationFocus(bool focus) { if (!focus) pointers.Clear(); }
        private void OnApplicationPause(bool paused) { if (paused) pointers.Clear(); }

        private void Update()
        {
            dip = Mathf.MoveTowards(dip, Held || DemoPressed ? 1f : 0f, Time.unscaledDeltaTime * 10f);
            if (visual != null) visual.localScale = Vector3.one * (1f - 0.1f * dip);
        }
    }
}
