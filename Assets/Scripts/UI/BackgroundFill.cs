using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// Sits on BGPanel. The background picture keeps the scale set by hand in the scene (1.35); only on screens so wide that
    /// it would leave empty strips at the sides (very wide foldables) it is enlarged just enough to cover them.
    /// Works in play mode only, so the scene value is never overwritten.
    /// </summary>
    public class BackgroundFill : MonoBehaviour
    {
        [SerializeField] private Image picture;
        private const float Spare = 1.01f;   // a hair over the edge, no seam

        private Vector3 handScale;
        private Vector2 lastSize;
        private Sprite lastSprite;

        private void Awake()
        {
            if (picture != null) handScale = picture.rectTransform.localScale;
        }

        private void LateUpdate()
        {
            if (picture == null || picture.sprite == null) return;
            Vector2 size = picture.rectTransform.rect.size;
            if (size == lastSize && picture.sprite == lastSprite) return;
            if (size.x <= 0f || size.y <= 0f) return;
            lastSize = size; lastSprite = picture.sprite;

            float need = NeededScale(size, picture.sprite.rect.size);
            picture.rectTransform.localScale = need > handScale.x ? new Vector3(need * Spare, need * Spare, 1f) : handScale;
        }

        /// <summary>Preserve Aspect draws the picture inside the screen: how much bigger it must be to cover all of it.</summary>
        public static float NeededScale(Vector2 screen, Vector2 sprite)
        {
            float a = screen.x / screen.y, b = sprite.x / sprite.y;
            return Mathf.Max(a / b, b / a);
        }
    }
}
