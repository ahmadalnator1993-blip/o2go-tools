using UnityEngine;

namespace MomNext
{
    /// Keeps a UI panel inside the device safe area, so the start and retry buttons are never under a notch or off screen.
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        Rect _last; Vector2Int _size;
        void Update()
        {
            var r = Screen.safeArea;
            if (r == _last && _size.x == Screen.width && _size.y == Screen.height) return;
            _last = r; _size = new Vector2Int(Screen.width, Screen.height);
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height);
            rt.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
