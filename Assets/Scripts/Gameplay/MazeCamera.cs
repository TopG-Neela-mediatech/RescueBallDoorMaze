using System.Collections;
using UnityEngine;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// A UI "camera" for the level intro: zooms / pans LevelMain (board and rescue scene; not the background or the HUD) so a point of the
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
            Focus = focus; Zoom = Mathf.Max(1f, zoom);
            Self.localScale = new Vector3(Zoom, Zoom, 1f);
            Self.anchoredPosition = -Clamped(focus, Zoom) * Zoom;
        }

        // The point of LevelMain that lands on the screen centre: as near to the focus as the edges of the normal view allow.
        private Vector2 Clamped(Vector2 focus, float zoom)
        {
            Vector2 p = Self.InverseTransformPoint(playArea.TransformPoint(new Vector2(focus.x - 640f, 360f - focus.y)));
            Vector2 max = Self.rect.size * (0.5f * (1f - 1f / zoom));
            return new Vector2(Mathf.Clamp(p.x, -max.x, max.x), Mathf.Clamp(p.y, -max.y, max.y));
        }

        /// <summary>
        /// Glides to a new view. The visible window itself is eased (its place and its size together, already clamped at both ends), so the
        /// picture never slides along an edge, and speed starts and ends at zero. Long frames are cut short: no jump right after a level is built.
        /// </summary>
        public IEnumerator Glide(Vector2 to, float zoom, float seconds)
        {
            zoom = Mathf.Max(1f, zoom);
            float w0 = 1f / Zoom, w1 = 1f / zoom;
            Vector2 c0 = -Self.anchoredPosition / Zoom, c1 = Clamped(to, zoom);
            for (float t = 0f; t < 1f; t += Mathf.Min(Time.deltaTime, 1f / 30f) / seconds)
            {
                float k = t * t * t * (t * (t * 6f - 15f) + 10f);
                float z = 1f / Mathf.Lerp(w0, w1, k);
                Self.localScale = new Vector3(z, z, 1f);
                Self.anchoredPosition = -Vector2.Lerp(c0, c1, k) * z;
                Zoom = z; Focus = Vector2.Lerp(Focus, to, k);
                yield return null;
            }
            Set(to, zoom);
        }
    }
}
