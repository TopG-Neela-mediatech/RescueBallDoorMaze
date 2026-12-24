using UnityEngine;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// A UI "camera" for the level intro: zooms / pans LevelMain (background, board and rescue scene; not the HUD) so a point of the
    /// 1280 x 720 play area (y down) sits at the screen centre. Clamped so it never shows past the edges of the normal view.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class MazeCamera : MonoBehaviour
    {
        [SerializeField] private RectTransform playArea;
        private RectTransform self;
        public Vector2 Focus { get; private set; } = Home;
        public float Zoom { get; private set; } = 1f;
        public static readonly Vector2 Home = new Vector2(640f, 360f);

        private RectTransform Self => self != null ? self : self = (RectTransform)transform;

        public void ResetView()
        {
            Self.localScale = Vector3.one;
            Self.anchoredPosition = Vector2.zero;
            Zoom = 1f; Focus = Home;
        }

        public void Set(Vector2 focus, float zoom)
        {
            zoom = Mathf.Max(1f, zoom);
            Focus = focus; Zoom = zoom;
            Vector2 world = playArea.TransformPoint(new Vector2(focus.x - 640f, 360f - focus.y));
            Vector2 a = -(Vector2)Self.InverseTransformPoint(world) * zoom;
            Vector2 max = Self.rect.size * (0.5f * (zoom - 1f));
            Self.localScale = new Vector3(zoom, zoom, 1f);
            Self.anchoredPosition = new Vector2(Mathf.Clamp(a.x, -max.x, max.x), Mathf.Clamp(a.y, -max.y, max.y));
        }
    }
}
