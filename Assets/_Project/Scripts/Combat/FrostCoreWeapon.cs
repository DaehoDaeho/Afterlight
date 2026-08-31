using System.Collections.Generic;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 가장 가까운 적 방향으로 빙결 코어를 자동 발사하고 코어 인스턴스를 재사용한다.
    /// 해금 전에는 어떤 갱신이나 생성도 수행하지 않는다.
    /// </summary>
    public sealed class FrostCoreWeapon : MonoBehaviour
    {
        [SerializeField] private EnemyTargetRegistry _targets;
        [SerializeField] private FrostCoreActor _corePrefab;
        [SerializeField] private FrostShardActor _shardPrefab;
        [SerializeField] private CombatFeedbackEmitter _feedback;
        [SerializeField] private bool _isUnlocked;
        [SerializeField, Min(0.2f)] private float _fireInterval = 4.2f;
        [SerializeField, Min(0f)] private float _damage = 7f;
        [SerializeField, Min(1)] private int _shardCount = 3;
        [SerializeField, Min(1f)] private float _acquisitionRadius = 7f;
        [SerializeField, Min(1)] private int _poolSize = 4;
        [SerializeField, Min(8)] private int _shardPoolSize = 96;

        private readonly Stack<FrostCoreActor> _available = new();
        private readonly Stack<FrostShardActor> _availableShards = new();
        private int _createdShardCount;
        private float _remainingCooldown;

        public bool IsUnlocked => _isUnlocked;
        public float Damage => _damage;
        public float FireInterval => _fireInterval;
        public int ShardCount => _shardCount;
        public float AcquisitionRadius => _acquisitionRadius;

        private void Awake()
        {
            if (_corePrefab == null) return;
            for (var index = 0; index < _poolSize; index++) _available.Push(CreateCore(index));
            if (_shardPrefab != null)
                for (var index = 0; index < _shardPoolSize; index++) _availableShards.Push(CreateShard());
        }

        private void Update()
        {
            if (!_isUnlocked || _targets == null || _corePrefab == null || _shardPrefab == null) return;
            _remainingCooldown -= Time.deltaTime;
            var range = PlatformWeaponRange.GetRangedAcquisitionRadius(_acquisitionRadius, Camera.main);
            if (_remainingCooldown > 0f || !_targets.TryGetNearest(transform.position, range, out var target)) return;

            var direction = ((Vector2)(target.transform.position - transform.position)).normalized;
            var core = _available.Count > 0 ? _available.Pop() : CreateCore(_poolSize++);
            core.transform.position = transform.position + (Vector3)(direction * 0.55f);
            core.gameObject.SetActive(true);
            core.OnRent();
            core.Launch(direction, _damage, _shardCount, _feedback, EmitShard, ReturnCore);
            _feedback?.PlayFrostLaunch(core.transform.position);
            _remainingCooldown = _fireInterval;
        }

        private FrostCoreActor CreateCore(int index)
        {
            var core = Instantiate(_corePrefab, transform.parent);
            core.name = $"FrostCore_{index:00}";
            core.gameObject.SetActive(false);
            return core;
        }

        private void ReturnCore(FrostCoreActor core)
        {
            if (core == null || !core.gameObject.activeSelf) return;
            core.OnReturn();
            core.gameObject.SetActive(false);
            _available.Push(core);
        }

        /// <summary>코어가 요청한 방사형 순번을 실제 냉기 파편 투사체로 변환한다.</summary>
        private void EmitShard(Vector2 origin, float damage, int index, float angleStep)
        {
            var shard = _availableShards.Count > 0 ? _availableShards.Pop() : CreateShard();
            var angle = (index * angleStep + Time.time * 105f) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            shard.transform.position = origin + direction * 0.18f;
            shard.gameObject.SetActive(true);
            shard.OnRent();
            shard.Launch(direction, damage, _feedback, ReturnShard);
        }

        private FrostShardActor CreateShard()
        {
            var shard = Instantiate(_shardPrefab, transform.parent);
            shard.name = $"FrostShard_{_createdShardCount++:000}";
            shard.gameObject.SetActive(false);
            return shard;
        }

        private void ReturnShard(FrostShardActor shard)
        {
            if (shard == null || !shard.gameObject.activeSelf) return;
            shard.OnReturn();
            shard.gameObject.SetActive(false);
            _availableShards.Push(shard);
        }

        public void Unlock() { _isUnlocked = true; _remainingCooldown = 0f; }
        public void UpgradeDamage(float amount) => _damage = Mathf.Max(0f, _damage + amount);
        public void UpgradeCooling(float multiplier) =>
            _fireInterval = Mathf.Max(1.5f, _fireInterval * Mathf.Clamp(multiplier, 0.1f, 1f));
        public void UpgradeShardCount() => _shardCount = Mathf.Min(7, _shardCount + 1);
        /// <summary>공통 원거리 강화가 빙결 코어의 표적 탐색 거리를 비율로 늘린다.</summary>
        public void UpgradeRange(float multiplier) =>
            _acquisitionRadius = Mathf.Max(1f, _acquisitionRadius * Mathf.Max(1f, multiplier));
    }
}
