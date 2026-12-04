using UnityEngine;

namespace FairyTales.Lessons
{
    /// <summary>
    /// Shrinks a fixed-size group (designed for a wide phone) so it fits its parent: on an iPad
    /// (4:3) the canvas is ~1660 design units wide instead of 1920, and two side-by-side cards
    /// would overlap. Never scales up.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ScaleToFit : MonoBehaviour
    {
        /// <summary>The design width and height the content needs, margins included.</summary>
        public Vector2 size = new(1900, 1080);

        private Vector2 _parent;

        private void OnEnable() => Fit(force: true);

        private void LateUpdate() => Fit(force: false);

        private void Fit(bool force)
        {
            if (transform.parent is not RectTransform parent) return;
            var p = parent.rect.size;
            if (!force && p == _parent) return;
            _parent = p;
            float k = Mathf.Min(1f, p.x / Mathf.Max(1f, size.x), p.y / Mathf.Max(1f, size.y));
            transform.localScale = new Vector3(k, k, 1f);
        }
    }
}
