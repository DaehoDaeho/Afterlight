using Afterlight.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Afterlight.UI
{
    /// <summary>
    /// UGUI 포인터 이벤트로 동작하는 플로팅 가상 조이스틱이다.
    /// 런타임 IMGUI를 사용하지 않으며 이동 시스템에는 IMovementInput만 노출한다.
    /// </summary>
    public sealed class FloatingJoystickView : MonoBehaviour,
        IMovementInput,
        IPointerDownHandler,
        IDragHandler,
        IPointerUpHandler
    {
        [SerializeField] private RectTransform _background;
        [SerializeField] private RectTransform _handle;
        [SerializeField, Min(1f)] private float _radius = 90f;
        [SerializeField, Range(0f, 0.5f)] private float _deadZone = 0.1f;
        [SerializeField, Range(0.5f, 1f)] private float _fullSpeedRadius = 0.65f;

        private Canvas _canvas;
        private Vector2 _pointerOrigin;

        /// <inheritdoc />
        public Vector2 Direction { get; private set; }

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
            SetVisible(false);
        }

        /// <inheritdoc />
        public void OnPointerDown(PointerEventData eventData)
        {
            _pointerOrigin = eventData.position;
            _background.position = _pointerOrigin;
            _handle.anchoredPosition = Vector2.zero;
            SetVisible(true);
            UpdateDirection(eventData.position);
        }

        /// <inheritdoc />
        public void OnDrag(PointerEventData eventData) => UpdateDirection(eventData.position);

        /// <inheritdoc />
        public void OnPointerUp(PointerEventData eventData)
        {
            Direction = Vector2.zero;
            _handle.anchoredPosition = Vector2.zero;
            SetVisible(false);
        }

        private void OnDisable()
        {
            Direction = Vector2.zero;
            if (_handle != null)
            {
                _handle.anchoredPosition = Vector2.zero;
            }
        }

        private void UpdateDirection(Vector2 screenPosition)
        {
            var delta = Vector2.ClampMagnitude(screenPosition - _pointerOrigin, _radius);
            Direction = CalculateTouchDirection(delta, _radius, _deadZone, _fullSpeedRadius);
            _handle.anchoredPosition = delta / Mathf.Max(0.0001f, _canvas.scaleFactor);
        }

        /// <summary>
        /// 모바일에서 손가락을 원 끝까지 밀지 않아도 충분한 회피 속도가 나오도록 입력 크기를 재분배한다.
        /// 데드존은 유지해 의도하지 않은 미세 이동을 막고 방향의 아날로그 특성도 보존한다.
        /// </summary>
        public static Vector2 CalculateTouchDirection(
            Vector2 delta, float radius, float deadZone, float fullSpeedRadius)
        {
            var normalized = Vector2.ClampMagnitude(delta / Mathf.Max(1f, radius), 1f);
            var magnitude = normalized.magnitude;
            var safeDeadZone = Mathf.Clamp(deadZone, 0f, 0.49f);
            if (magnitude < safeDeadZone) return Vector2.zero;
            var speed = Mathf.InverseLerp(
                safeDeadZone,
                Mathf.Clamp(fullSpeedRadius, safeDeadZone + 0.01f, 1f),
                magnitude);
            return normalized.normalized * speed;
        }

        private void SetVisible(bool visible)
        {
            _background.gameObject.SetActive(visible);
        }
    }
}
