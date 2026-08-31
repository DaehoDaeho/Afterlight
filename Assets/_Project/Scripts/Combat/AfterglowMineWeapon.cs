using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>플레이어 이동 거리를 누적하여 뒤쪽 경로에 잔광 지뢰를 설치한다.</summary>
    public sealed class AfterglowMineWeapon : MonoBehaviour
    {
        [SerializeField] private AfterglowMinePool _pool;
        [SerializeField] private bool _isUnlocked;
        [SerializeField, Min(0f)] private float _damage = 20f;
        [SerializeField, Min(0.1f)] private float _installationDistance = 3.5f;
        [SerializeField, Min(0f)] private float _explosionRadius = 1.2f;
        [SerializeField, Min(1)] private int _activeLimit = 5;
        [SerializeField] private bool _overheatEnabled;
        [SerializeField, Min(0f)] private float _overheatDamagePerSecond = 4f;
        [SerializeField, Min(0.1f)] private float _overheatDuration = 3f;

        private Vector3 _previousPosition;
        private float _distanceAccumulator;

        public bool IsUnlocked => _isUnlocked;
        public float Damage => _damage;
        public float InstallationDistance => _installationDistance;
        public float ExplosionRadius => _explosionRadius;
        public int ActiveLimit => _activeLimit;
        public bool OverheatEnabled => _overheatEnabled;

        private void Awake() => _previousPosition = transform.position;

        private void Update()
        {
            var currentPosition = transform.position;
            if (_isUnlocked)
            {
                _distanceAccumulator += Vector3.Distance(currentPosition, _previousPosition);
                if (_distanceAccumulator >= _installationDistance)
                {
                    if (_pool.Spawn(
                            _previousPosition, _activeLimit, _damage, _explosionRadius,
                            _overheatEnabled, _overheatDamagePerSecond, _overheatDuration))
                    {
                        _distanceAccumulator %= _installationDistance;
                    }
                }
            }
            _previousPosition = currentPosition;
        }

        public void Unlock()
        {
            _isUnlocked = true;
            _distanceAccumulator = 0f;
            _previousPosition = transform.position;
        }
        public void UpgradeDamage(float amount) => _damage = Mathf.Max(0f, _damage + amount);
        public void UpgradeFrequency(float amount) =>
            _installationDistance = Mathf.Max(1.1f, _installationDistance - Mathf.Max(0f, amount));
        /// <summary>강화된 네 번의 범위 증가가 모두 적용되도록 최종 반경 3.0까지 확장한다.</summary>
        public void UpgradeRadius(float amount) => _explosionRadius = Mathf.Min(3f, _explosionRadius + amount);
        public void UpgradeActiveLimit(int amount) => _activeLimit = Mathf.Min(8, _activeLimit + Mathf.Max(0, amount));
        public void EnableOverheat() => _overheatEnabled = true;
    }
}
