using UnityEngine;

namespace PipeFlow.UI
{
    /// <summary>
    /// Resizes a RectTransform to the device safe area (dodging notches and the
    /// home indicator). Put this on each screen's content root. Re-applies when the
    /// safe area or resolution changes (e.g. orientation flip, notch reveal).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rect;
        private Rect lastSafeArea = new Rect(0, 0, 0, 0);
        private Vector2Int lastScreen = Vector2Int.zero;

        private void Awake() => rect = GetComponent<RectTransform>();

        private void OnEnable() => Apply();

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea ||
                Screen.width != lastScreen.x ||
                Screen.height != lastScreen.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (Screen.width == 0 || Screen.height == 0) return;

            lastSafeArea = Screen.safeArea;
            lastScreen = new Vector2Int(Screen.width, Screen.height);

            Rect sa = Screen.safeArea;
            Vector2 min = sa.position;
            Vector2 max = sa.position + sa.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            if (float.IsNaN(min.x) || float.IsNaN(min.y) || float.IsNaN(max.x) || float.IsNaN(max.y))
                return;

            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
