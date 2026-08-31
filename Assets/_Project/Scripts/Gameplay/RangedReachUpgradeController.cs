using Afterlight.Combat;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 한 번의 레벨업 선택을 모든 발사형 무기와 카메라 시야에 일관되게 적용한다.
    /// 무기별 강화 세부 구현은 각 무기에 위임하고 이 객체는 공통 정책만 조정한다.
    /// </summary>
    public sealed class RangedReachUpgradeController : MonoBehaviour
    {
        [SerializeField] private PulseNeedleWeapon _pulseNeedle;
        [SerializeField] private ArcRelayWeapon _arcRelay;
        [SerializeField] private FrostCoreWeapon _frostCore;
        [SerializeField] private Camera _worldCamera;
        [SerializeField, Range(1f, 1.2f)] private float _visionMultiplierPerRank = 1.08f;
        [SerializeField, Min(1f)] private float _maximumOrthographicSize = 8f;

        public float CurrentVisionSize =>
            _worldCamera != null && _worldCamera.orthographic ? _worldCamera.orthographicSize : 0f;

        /// <summary>세 원거리 무기의 사거리와 직교 카메라 시야를 한 단계 확장한다.</summary>
        public void Apply(float weaponRangeMultiplier)
        {
            var safeWeaponMultiplier = Mathf.Max(1f, weaponRangeMultiplier);
            _pulseNeedle?.UpgradeRange(safeWeaponMultiplier);
            _arcRelay?.UpgradeRange(safeWeaponMultiplier);
            _frostCore?.UpgradeRange(safeWeaponMultiplier);

            if (_worldCamera != null && _worldCamera.orthographic)
            {
                _worldCamera.orthographicSize = Mathf.Min(
                    _maximumOrthographicSize,
                    _worldCamera.orthographicSize * _visionMultiplierPerRank);
            }
        }
    }
}
