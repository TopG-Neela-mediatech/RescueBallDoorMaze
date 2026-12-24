using UnityEngine;
using UnityEngine.EventSystems;

namespace tmkoc.balldoormaze
{
    /// <summary>Full-screen touch area behind the buttons: a tap skips the level intro and counts as "not idle".</summary>
    public class TapToSkip : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private MazeMissionController mission;
        public void OnPointerDown(PointerEventData e) => mission.NotifyTouch();
    }
}
