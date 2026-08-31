using UnityEngine;

namespace Afterlight.UI
{
    /// <summary>
    /// 버튼의 실제 UGUI 영역이 기준 해상도에서 최소 크기보다 작아지지 않도록 보정한다.
    /// 시각 요소를 새로 만들지 않고 기존 RectTransform 크기만 확장한다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class MinimumTouchTarget : MonoBehaviour
    {
        [SerializeField, Min(44f)] private float _minimumSize = 88f;
        private RectTransform _rectTransform;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            EnsureMinimumSize();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_rectTransform != null) EnsureMinimumSize();
        }

        private void EnsureMinimumSize()
        {
            var size = _rectTransform.rect.size;
            var delta = _rectTransform.sizeDelta;
            if (size.x < _minimumSize) delta.x += _minimumSize - size.x;
            if (size.y < _minimumSize) delta.y += _minimumSize - size.y;
            _rectTransform.sizeDelta = delta;
        }
    }
}
