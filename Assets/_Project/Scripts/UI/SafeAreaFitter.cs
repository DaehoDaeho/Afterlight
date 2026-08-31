using UnityEngine;

namespace Afterlight.UI
{
    /// <summary>
    /// 직렬화된 UGUI RectTransform을 Android 노치와 펀치홀을 제외한 안전 영역에 맞춘다.
    /// 화면 크기나 안전 영역이 변경될 때만 앵커를 다시 계산하여 매 프레임 할당을 피한다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private bool _applyHorizontal = true;
        [SerializeField] private bool _applyVertical = true;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private int _lastScreenWidth;
        private int _lastScreenHeight;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            Refresh(true);
        }

        private void Update() => Refresh(false);

        private void Refresh(bool force)
        {
            var safeArea = Screen.safeArea;
            if (!force && safeArea == _lastSafeArea &&
                Screen.width == _lastScreenWidth && Screen.height == _lastScreenHeight)
                return;

            _lastSafeArea = safeArea;
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            var anchors = CalculateAnchors(safeArea, Screen.width, Screen.height);
            var minimum = _rectTransform.anchorMin;
            var maximum = _rectTransform.anchorMax;
            if (_applyHorizontal)
            {
                minimum.x = anchors.xMin;
                maximum.x = anchors.xMax;
            }
            if (_applyVertical)
            {
                minimum.y = anchors.yMin;
                maximum.y = anchors.yMax;
            }
            _rectTransform.anchorMin = minimum;
            _rectTransform.anchorMax = maximum;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }

        /// <summary>픽셀 안전 영역을 0~1 범위의 Canvas 앵커로 변환한다.</summary>
        public static Rect CalculateAnchors(Rect safeArea, int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0) return new Rect(0f, 0f, 1f, 1f);
            var xMin = Mathf.Clamp01(safeArea.xMin / screenWidth);
            var yMin = Mathf.Clamp01(safeArea.yMin / screenHeight);
            var xMax = Mathf.Clamp01(safeArea.xMax / screenWidth);
            var yMax = Mathf.Clamp01(safeArea.yMax / screenHeight);
            if (xMax < xMin) (xMin, xMax) = (xMax, xMin);
            if (yMax < yMin) (yMin, yMax) = (yMax, yMin);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
