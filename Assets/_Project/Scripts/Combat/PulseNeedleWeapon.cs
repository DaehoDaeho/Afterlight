using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 가장 가까운 적을 일정 간격으로 탐색해 펄스 니들을 자동 발사한다.
    /// 표적 목록과 투사체 생명 주기는 협력 객체에 위임한다.
    /// </summary>
    public sealed class PulseNeedleWeapon : MonoBehaviour
    {
        [SerializeField] private EnemyTargetRegistry _targets;
        [SerializeField] private ProjectilePool _projectiles;
        [SerializeField] private CombatFeedbackEmitter _feedback;
        [SerializeField, Min(0.05f)] private float _fireInterval = 0.75f;
        [SerializeField, Min(0f)] private float _damage = 10f;
        [SerializeField, Min(0f)] private float _muzzleOffset = 0.45f;
        [SerializeField, Min(0.5f)] private float _acquisitionRadius = 5.2f;
        [SerializeField, Min(1)] private int _projectileCount = 1;
        [SerializeField, Range(0, 3)] private int _pierceCount;
        [SerializeField, Min(0f)] private float _spreadAngle = 10f;

        private float _remainingCooldown;

        public float Damage => _damage;
        public float FireInterval => _fireInterval;
        public int ProjectileCount => _projectileCount;
        public float AcquisitionRadius => _acquisitionRadius;
        /// <summary>첫 적중 이후 추가로 관통할 수 있는 적의 수다.</summary>
        public int PierceCount => _pierceCount;

        private void Update()
        {
            _remainingCooldown -= Time.deltaTime;
            var effectiveRange = PlatformWeaponRange.GetRangedAcquisitionRadius(
                _acquisitionRadius, Camera.main);
            if (_remainingCooldown > 0f ||
                !_targets.TryGetNearest(transform.position, effectiveRange, out var target))
            {
                return;
            }

            FireAt(target.transform.position);
            _remainingCooldown = _fireInterval;
        }

        private void FireAt(Vector3 targetPosition)
        {
            var direction = ((Vector2)(targetPosition - transform.position)).normalized;
            for (var index = 0; index < _projectileCount; index++)
            {
                var center = (_projectileCount - 1) * 0.5f;
                var shotDirection = Quaternion.Euler(
                    0f, 0f, (index - center) * _spreadAngle) * direction;
                var projectile = _projectiles.Rent();
                if (projectile == null)
                {
                    break;
                }

                projectile.transform.position = transform.position +
                                                (Vector3)(shotDirection * _muzzleOffset);
                projectile.Launch(
                    shotDirection, _damage, _pierceCount, _projectiles.Return, _feedback);
            }

            _feedback?.PlayFire(transform.position + (Vector3)(direction * _muzzleOffset));
        }

        /// <summary>펄스 니들의 기본 피해를 영구 증가시킨다.</summary>
        public void UpgradeDamage(float amount) => _damage = Mathf.Max(0f, _damage + amount);

        /// <summary>발사 간격을 안전한 최솟값까지 비율로 감소시킨다.</summary>
        public void UpgradeCooling(float multiplier) =>
            _fireInterval = Mathf.Max(0.25f, _fireInterval * Mathf.Clamp(multiplier, 0.1f, 1f));

        /// <summary>한 번에 발사하는 투사체를 수직 슬라이스 상한까지 늘린다.</summary>
        public void UpgradeProjectileCount() => _projectileCount = Mathf.Min(3, _projectileCount + 1);

        /// <summary>투사체 한 발이 추가로 관통할 적 수를 최대 3명까지 증가시킨다.</summary>
        public void UpgradePiercing() => _pierceCount = Mathf.Min(3, _pierceCount + 1);

        /// <summary>공통 원거리 강화가 펄스 니들의 표적 탐색 거리를 비율로 늘린다.</summary>
        public void UpgradeRange(float multiplier) =>
            _acquisitionRadius = Mathf.Max(0.5f, _acquisitionRadius * Mathf.Max(1f, multiplier));
    }
}
