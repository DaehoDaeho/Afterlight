using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 현재 카메라의 실제 화면 비율을 기준으로 적 생성 위치를 계산한다.
    /// 세로형 Android와 가로형 PC가 같은 씬을 사용해도 적은 항상 화면 바로 바깥에서 등장한다.
    /// </summary>
    public static class PlatformSpawnPositionCalculator
    {
        /// <summary>네 화면 변 중 하나를 골라 가시 영역 바깥의 임의 위치를 반환한다.</summary>
        public static Vector3 RandomOutsideView(
            Camera camera,
            Vector3 fallbackCenter,
            float fallbackRadius,
            float mobileMargin,
            float desktopMargin)
        {
            if (!CanUseCamera(camera)) return RandomOnCircle(fallbackCenter, fallbackRadius);

            var margin = SelectMargin(mobileMargin, desktopMargin);
            var halfHeight = camera.orthographicSize;
            var halfWidth = halfHeight * camera.aspect;
            var center = camera.transform.position;

            return Random.Range(0, 4) switch
            {
                0 => World(center.x - halfWidth - margin, center.y + Random.Range(-halfHeight, halfHeight)),
                1 => World(center.x + halfWidth + margin, center.y + Random.Range(-halfHeight, halfHeight)),
                2 => World(center.x + Random.Range(-halfWidth, halfWidth), center.y - halfHeight - margin),
                _ => World(center.x + Random.Range(-halfWidth, halfWidth), center.y + halfHeight + margin)
            };
        }

        /// <summary>정예와 보스를 화면 오른쪽 바깥에 일관되게 배치한다.</summary>
        public static Vector3 RightOutsideView(
            Camera camera,
            Vector3 fallbackCenter,
            float fallbackRadius,
            float mobileMargin,
            float desktopMargin)
        {
            if (!CanUseCamera(camera)) return fallbackCenter + Vector3.right * fallbackRadius;

            var margin = SelectMargin(mobileMargin, desktopMargin);
            return World(
                camera.transform.position.x + camera.orthographicSize * camera.aspect + margin,
                camera.transform.position.y);
        }

        /// <summary>플랫폼별 화면 바깥 여백을 선택한다. PC는 넓은 화면에서 등장 순간이 보이지 않도록 더 큰 값을 쓴다.</summary>
        public static float SelectMargin(float mobileMargin, float desktopMargin)
        {
#if UNITY_STANDALONE
            return Mathf.Max(0.1f, desktopMargin);
#else
            return Mathf.Max(0.1f, mobileMargin);
#endif
        }

        private static bool CanUseCamera(Camera camera) => camera != null && camera.orthographic;

        private static Vector3 RandomOnCircle(Vector3 center, float radius)
        {
            var direction = Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.01f) direction = Vector2.right;
            return center + (Vector3)(direction * Mathf.Max(1f, radius));
        }

        private static Vector3 World(float x, float y) => new(x, y, 0f);
    }
}
