using UnityEngine;

namespace JourneyHome.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaLayout : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void Awake() => rectTransform = GetComponent<RectTransform>();
        private void OnEnable() => Apply();
        private void Update()
        {
            if (lastSafeArea != Screen.safeArea ||
                lastScreenSize != new Vector2Int(Screen.width, Screen.height)) Apply();
        }

        private void Apply()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Rect area = Screen.safeArea;
            rectTransform.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            rectTransform.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            lastSafeArea = area;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }
}
