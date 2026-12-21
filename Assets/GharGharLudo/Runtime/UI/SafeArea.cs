using UnityEngine;

namespace GharGharLudo
{
    /// <summary>Keeps children inside the device safe area (notches, punch holes and rounded corners).</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        Rect _last;
        Vector2Int _lastSize;

        void Update()
        {
            var sa = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if ((sa == _last && size == _lastSize) || Screen.width == 0 || Screen.height == 0) return;
            _last = sa;
            _lastSize = size;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
