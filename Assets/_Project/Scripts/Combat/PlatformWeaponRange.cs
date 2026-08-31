using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 원거리 무기의 표적 탐색 범위를 실행 플랫폼과 실제 카메라 화면 크기에 맞게 계산한다.
    /// 화면 비율에 따른 유효 사거리 차이를 완화하되 넓은 PC 화면 전체를 자동 공격하지 않도록 상한을 둔다.
    /// </summary>
    public static class PlatformWeaponRange
    {
        private const float VisibleDiagonalCoverage = 0.82f;
        private const float MaximumBaseMultiplier = 1.65f;

        /// <summary>모든 플랫폼에서 동일한 화면 비율 규칙과 안전 상한으로 원거리 탐색 반경을 반환한다.</summary>
        public static float GetRangedAcquisitionRadius(float baseRadius, Camera camera)
        {
            var safeBaseRadius = Mathf.Max(0.5f, baseRadius);
            if (camera != null && camera.orthographic)
            {
                return CalculateBalancedRadius(safeBaseRadius, camera.orthographicSize, camera.aspect);
            }
            return safeBaseRadius;
        }

        /// <summary>
        /// 세로 화면은 위아래 끝까지 사거리를 보강하고, 가로 화면은 기본 사거리의 1.65배에서 제한한다.
        /// 넓은 화면이 전투를 자동으로 해결하지 않으면서 화면 비율에 따른 불이익도 줄이는 절충값이다.
        /// </summary>
        public static float CalculateBalancedRadius(float baseRadius, float halfHeight, float aspect)
        {
            var safeBaseRadius = Mathf.Max(0.5f, baseRadius);
            var safeHalfHeight = Mathf.Max(0.5f, halfHeight);
            var safeAspect = Mathf.Max(0.1f, aspect);
            var halfWidth = safeHalfHeight * safeAspect;
            var coveredViewRadius = Mathf.Sqrt(
                halfWidth * halfWidth + safeHalfHeight * safeHalfHeight) * VisibleDiagonalCoverage;
            return Mathf.Clamp(
                coveredViewRadius,
                safeBaseRadius,
                safeBaseRadius * MaximumBaseMultiplier);
        }
    }
}
