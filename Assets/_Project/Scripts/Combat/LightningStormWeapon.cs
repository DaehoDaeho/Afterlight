using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 플레이어 주변의 무작위 지점을 고른 뒤 그 부근의 적 무리에 즉시 범위 피해를 준다.
    /// LineRenderer를 순환 재사용해 낙뢰가 겹쳐도 런타임 오브젝트를 생성하지 않는다.
    /// </summary>
    public sealed class LightningStormWeapon : MonoBehaviour
    {
        [SerializeField] private EnemyTargetRegistry _targets;
        [SerializeField] private LineRenderer[] _boltLines;
        [SerializeField] private ParticleSystem _strikeFlashParticles;
        [SerializeField] private ParticleSystem _strikeSparkParticles;
        [SerializeField] private CombatFeedbackEmitter _feedback;
        [SerializeField] private bool _isUnlocked;
        [SerializeField, Min(0f)] private float _damage = 28f;
        [SerializeField, Min(0.2f)] private float _activationInterval = 1.75f;
        [SerializeField, Min(0.1f)] private float _strikeRadius = 1.35f;
        [SerializeField, Min(0.5f)] private float _placementRadius = 3.8f;
        [SerializeField, Min(0.01f)] private float _visualDuration = 0.16f;

        private readonly EnemyActor[] _nearby = new EnemyActor[32];
        private readonly float[] _lineRemaining = new float[3];
        private float _remainingCooldown;
        private int _nextLine;

        public bool IsUnlocked => _isUnlocked;
        public float Damage => _damage;
        public float ActivationInterval => _activationInterval;
        public float StrikeRadius => _strikeRadius;
        public float PlacementRadius => _placementRadius;

        private void Awake() => HideAllLines();

        private void Update()
        {
            UpdateLines();
            if (!_isUnlocked) return;
            _remainingCooldown -= Time.deltaTime;
            if (_remainingCooldown > 0f) return;

            var randomPoint = (Vector2)transform.position + Random.insideUnitCircle * _placementRadius;
            if (_targets.TryGetNearest(randomPoint, _strikeRadius * 2.2f, out var anchor))
                randomPoint = anchor.transform.position;

            Strike(randomPoint);
            _remainingCooldown = _activationInterval;
        }

        private void Strike(Vector2 position)
        {
            var count = _targets.FillNearby(position, _strikeRadius, _nearby);
            for (var index = 0; index < count; index++)
                _nearby[index].TakeArcDamage(_damage, gameObject, false, 0f);

            ShowBolt(position);
            ShowImpactParticles(position);
            _feedback?.PlayLightningStrike(position);
        }

        /// <summary>낙하 지점에 순간 섬광과 방사형 전기 파편을 겹쳐 타격 범위를 명확히 보여 준다.</summary>
        private void ShowImpactParticles(Vector2 position)
        {
            if (_strikeFlashParticles != null)
            {
                _strikeFlashParticles.transform.position = position;
                _strikeFlashParticles.Emit(10);
            }
            if (_strikeSparkParticles != null)
            {
                _strikeSparkParticles.transform.position = position;
                _strikeSparkParticles.Emit(24);
            }
        }

        private void ShowBolt(Vector2 impact)
        {
            if (_boltLines == null || _boltLines.Length == 0) return;
            var lineIndex = _nextLine++ % _boltLines.Length;
            var line = _boltLines[lineIndex];
            if (line == null) return;
            line.gameObject.SetActive(true);
            line.enabled = true;
            line.positionCount = 5;
            line.SetPosition(0, impact + new Vector2(0f, 5.5f));
            line.SetPosition(1, impact + new Vector2(Random.Range(-0.35f, 0.35f), 4f));
            line.SetPosition(2, impact + new Vector2(Random.Range(-0.45f, 0.45f), 2.5f));
            line.SetPosition(3, impact + new Vector2(Random.Range(-0.25f, 0.25f), 1.1f));
            line.SetPosition(4, impact);
            _lineRemaining[lineIndex] = _visualDuration;
        }

        private void UpdateLines()
        {
            if (_boltLines == null) return;
            for (var index = 0; index < _boltLines.Length; index++)
            {
                if (_lineRemaining[index] <= 0f) continue;
                _lineRemaining[index] -= Time.deltaTime;
                if (_lineRemaining[index] <= 0f && _boltLines[index] != null)
                    HideLine(_boltLines[index]);
            }
        }

        private void HideAllLines()
        {
            if (_boltLines == null) return;
            for (var index = 0; index < _boltLines.Length; index++)
                if (_boltLines[index] != null) HideLine(_boltLines[index]);
        }

        /// <summary>라인의 오브젝트, 렌더러, 정점 수를 함께 초기화해 원점의 잔상 점까지 제거한다.</summary>
        private static void HideLine(LineRenderer line)
        {
            line.positionCount = 0;
            line.enabled = false;
            line.gameObject.SetActive(false);
        }

        private void OnDisable() => HideAllLines();

        public void Unlock() { _isUnlocked = true; _remainingCooldown = 0.25f; }
        public void UpgradeDamage(float amount) => _damage = Mathf.Max(0f, _damage + amount);
        public void UpgradeCooling(float multiplier) =>
            _activationInterval = Mathf.Max(0.75f, _activationInterval * Mathf.Clamp(multiplier, 0.1f, 1f));
        public void UpgradeRadius(float amount) => _strikeRadius = Mathf.Min(2.8f, _strikeRadius + Mathf.Max(0f, amount));

#if UNITY_EDITOR
        /// <summary>PlayMode 테스트가 실제 타격 시각·청각 경로를 즉시 재현한다.</summary>
        public void DebugStrikeForTests(Vector2 position) => Strike(position);
#endif
    }
}
