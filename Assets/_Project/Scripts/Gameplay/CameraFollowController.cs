using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 직교 카메라가 플레이어를 부드럽게 따라가도록 한다.
    /// LateUpdate에서 이동해 플레이어의 물리 이동이 끝난 뒤 화면 위치를 보정한다.
    /// </summary>
    public sealed class CameraFollowController : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField, Min(0f)] private float _smoothTime = 0.08f;
        [SerializeField] private SpriteRenderer _repeatingFloor;
        [SerializeField, Min(1f)] private float _floorRecenterStep = 10f;
        [SerializeField, Min(1f)] private float _mobileStartingOrthographicSize = 7.25f;

        private Vector3 _velocity;
        private float _shakeRemaining;
        private float _shakeMagnitude;

        private void Awake()
        {
            if (TryGetComponent<Camera>(out var worldCamera) && worldCamera.orthographic)
            {
                worldCamera.orthographicSize = CalculateStartingOrthographicSize(
                    worldCamera.orthographicSize,
                    Application.isMobilePlatform,
                    _mobileStartingOrthographicSize);
            }

            // 기존 Gameplay 씬과의 하위 호환을 위해 직렬화 참조가 비어 있을 때만
            // 씬에 미리 배치된 바닥을 한 번 찾아 연결한다. Resources.Load는 사용하지 않는다.
            if (_repeatingFloor == null)
            {
                var floorObject = GameObject.Find("EnvironmentFloor");
                if (floorObject != null) _repeatingFloor = floorObject.GetComponent<SpriteRenderer>();
            }

            EnsureFloorCoversCamera();
        }

        /// <summary>
        /// PC에서는 씬에 설정된 기본값을 유지하고, 모바일에서만 더 넓은 초기 시야를 보장한다.
        /// 이미 더 큰 값이 설정된 경우에는 축소하지 않아 개발자가 의도한 장면 설정을 보존한다.
        /// </summary>
        public static float CalculateStartingOrthographicSize(
            float sceneSize, bool isMobilePlatform, float mobileStartingSize)
        {
            var safeSceneSize = Mathf.Max(1f, sceneSize);
            return isMobilePlatform
                ? Mathf.Max(safeSceneSize, Mathf.Max(1f, mobileStartingSize))
                : safeSceneSize;
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            var desired = new Vector3(_target.position.x, _target.position.y, transform.position.z);
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desired,
                ref _velocity,
                _smoothTime);
            if (_shakeRemaining > 0f)
            {
                _shakeRemaining -= Time.unscaledDeltaTime;
                var offset = UnityEngine.Random.insideUnitCircle * _shakeMagnitude;
                transform.position += new Vector3(offset.x, offset.y, 0f);
                _shakeMagnitude = Mathf.MoveTowards(_shakeMagnitude, 0f, Time.unscaledDeltaTime * 4f);
            }

            RecenterFloor(transform.position);
        }

        /// <summary>
        /// 반복 바닥을 카메라와 가까운 격자 중심으로 이동시킨다.
        /// 작은 격자 단위로만 움직이므로 텍스처 무늬가 화면에서 미끄러지지 않으면서 무제한 이동을 지원한다.
        /// </summary>
        private void RecenterFloor(Vector3 cameraPosition)
        {
            if (_repeatingFloor == null) return;
            var snapped = CalculateFloorCenter(cameraPosition, _floorRecenterStep);
            _repeatingFloor.transform.position = new Vector3(
                snapped.x, snapped.y, _repeatingFloor.transform.position.z);
        }

        /// <summary>월드 위치를 반복 바닥이 사용할 안정적인 격자 중심으로 변환한다.</summary>
        public static Vector2 CalculateFloorCenter(Vector3 worldPosition, float step)
        {
            step = Mathf.Max(1f, step);
            return new Vector2(
                Mathf.Round(worldPosition.x / step) * step,
                Mathf.Round(worldPosition.y / step) * step);
        }

        /// <summary>세로형 모바일 화면의 대각선보다 바닥이 작아 빈 모서리가 생기지 않도록 최소 크기를 보장한다.</summary>
        private void EnsureFloorCoversCamera()
        {
            if (_repeatingFloor == null || !TryGetComponent<Camera>(out var camera) || !camera.orthographic)
                return;

            var visibleHeight = camera.orthographicSize * 2f;
            var visibleWidth = visibleHeight * camera.aspect;
            var requiredSize = Mathf.Ceil(Mathf.Sqrt(
                visibleWidth * visibleWidth + visibleHeight * visibleHeight) + _floorRecenterStep * 2f);
            _repeatingFloor.drawMode = SpriteDrawMode.Tiled;
            _repeatingFloor.size = new Vector2(
                Mathf.Max(_repeatingFloor.size.x, requiredSize),
                Mathf.Max(_repeatingFloor.size.y, requiredSize));
        }

        /// <summary>현재 추적을 유지하면서 짧은 화면 흔들림 충격을 추가한다.</summary>
        public void AddShake(float duration, float magnitude)
        {
            _shakeRemaining = Mathf.Max(_shakeRemaining, duration);
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
        }
    }
}
