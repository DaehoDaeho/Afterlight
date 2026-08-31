using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 가장 가까운 적에서 시작해 제한 반경 안의 다음 적으로 전격을 연쇄한다.
    /// 대상과 LineRenderer 배열을 사전 할당하여 발동 중 관리 힙 할당을 만들지 않는다.
    /// </summary>
    public sealed class ArcRelayWeapon : MonoBehaviour
    {
        private const int MaximumTargets = 7;

        [SerializeField] private EnemyTargetRegistry _targets;
        [SerializeField] private LineRenderer[] _arcLines;
        [SerializeField] private CombatFeedbackEmitter _feedback;
        [SerializeField] private bool _isUnlocked;
        [SerializeField, Min(0f)] private float _damage = 9f;
        [SerializeField, Min(0.1f)] private float _activationInterval = 1.35f;
        [SerializeField, Range(1, MaximumTargets)] private int _chainTargetCount = 2;
        [SerializeField, Min(0.5f)] private float _acquisitionRadius = 5.2f;
        [SerializeField, Min(0f)] private float _chainRadius = 2.7f;
        [SerializeField] private bool _shockEnabled;
        [SerializeField, Min(0.1f)] private float _shockDuration = 2f;
        [SerializeField, Min(0.01f)] private float _visualDuration = 0.12f;

        private readonly EnemyActor[] _chainTargets = new EnemyActor[MaximumTargets];
        private float _remainingCooldown;
        private float _visualRemaining;

        public bool IsUnlocked => _isUnlocked;
        public float Damage => _damage;
        public float ActivationInterval => _activationInterval;
        public int ChainTargetCount => _chainTargetCount;
        public bool ShockEnabled => _shockEnabled;
        public float AcquisitionRadius => _acquisitionRadius;

        private void Awake() => HideLines();

        private void Update()
        {
            UpdateVisualLifetime();
            if (!_isUnlocked)
            {
                return;
            }

            _remainingCooldown -= Time.deltaTime;
            var effectiveRange = PlatformWeaponRange.GetRangedAcquisitionRadius(
                _acquisitionRadius, Camera.main);
            if (_remainingCooldown > 0f ||
                !_targets.TryGetNearest(transform.position, effectiveRange, out var first))
            {
                return;
            }

            Fire(first);
            _remainingCooldown = _activationInterval;
        }

        private void Fire(EnemyActor first)
        {
            _chainTargets[0] = first;
            var targetCount = 1;
            while (targetCount < _chainTargetCount)
            {
                var origin = _chainTargets[targetCount - 1].transform.position;
                if (!_targets.TryGetNearestExcluding(
                        origin, _chainRadius, _chainTargets, targetCount, out var next))
                {
                    break;
                }

                _chainTargets[targetCount++] = next;
            }

            var previousPosition = transform.position;
            for (var index = 0; index < targetCount; index++)
            {
                var target = _chainTargets[index];
                var targetPosition = target.transform.position;
                target.TakeArcDamage(_damage, gameObject, _shockEnabled, _shockDuration);
                ShowLine(index, previousPosition, targetPosition);
                previousPosition = targetPosition;
            }

            _visualRemaining = _visualDuration;
            _feedback?.PlayArc(first.transform.position);
        }

        private void ShowLine(int index, Vector3 start, Vector3 end)
        {
            if (index >= _arcLines.Length)
            {
                return;
            }

            var line = _arcLines[index];
            line.gameObject.SetActive(true);
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
        }

        private void UpdateVisualLifetime()
        {
            if (_visualRemaining <= 0f)
            {
                return;
            }

            _visualRemaining -= Time.deltaTime;
            if (_visualRemaining <= 0f)
            {
                HideLines();
            }
        }

        private void HideLines()
        {
            if (_arcLines == null) return;
            for (var index = 0; index < _arcLines.Length; index++)
            {
                if (_arcLines[index] != null) _arcLines[index].gameObject.SetActive(false);
            }
        }

        public void Unlock() => _isUnlocked = true;
        public void UpgradeDamage(float amount) => _damage = Mathf.Max(0f, _damage + amount);
        public void UpgradeCooling(float multiplier) =>
            _activationInterval = Mathf.Max(0.45f, _activationInterval * Mathf.Clamp(multiplier, 0.1f, 1f));
        public void UpgradeChainCount() => _chainTargetCount = Mathf.Min(MaximumTargets, _chainTargetCount + 1);
        public void EnableShock() => _shockEnabled = true;

        /// <summary>공통 원거리 강화가 첫 연쇄 대상까지의 탐색 거리를 비율로 늘린다.</summary>
        public void UpgradeRange(float multiplier) =>
            _acquisitionRadius = Mathf.Max(0.5f, _acquisitionRadius * Mathf.Max(1f, multiplier));
    }
}
