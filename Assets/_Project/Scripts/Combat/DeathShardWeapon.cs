using System.Collections.Generic;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 적 사망 시 정확히 세 방향으로 파편을 방출하는 연쇄 광역 무기다.
    /// 파편이 만든 사망도 다시 파편을 만들 수 있지만 풀 상한으로 폭발적 생성량을 제한한다.
    /// </summary>
    public sealed class DeathShardWeapon : MonoBehaviour
    {
        public const int ShardsPerDeath = 3;
        [SerializeField] private EnemyPool _enemyPool;
        [SerializeField] private EnemyTargetRegistry _targets;
        [SerializeField] private DeathShardActor _shardPrefab;
        [SerializeField] private CombatFeedbackEmitter _feedback;
        [SerializeField] private bool _isUnlocked;
        [SerializeField, Min(0f)] private float _damage = 16f;
        [SerializeField, Min(0.1f)] private float _travelSpeed = 10.5f;
        [SerializeField, Min(0.1f)] private float _travelDistance = 4.2f;
        [SerializeField, Min(3)] private int _poolSize = 72;

        private readonly Stack<DeathShardActor> _available = new();
        public bool IsUnlocked => _isUnlocked;
        public float Damage => _damage;
        public float TravelDistance => _travelDistance;
        /// <summary>현재 비행 중인 파편 수다. 씬 통합 테스트와 런타임 진단에 사용한다.</summary>
        public int ActiveShardCount => _poolSize - _available.Count;

        private void Awake()
        {
            if (_shardPrefab == null)
            {
                Debug.LogError("DeathShardWeapon: 파편 프리팹 참조가 없어 파열 파편을 초기화할 수 없습니다.", this);
                enabled = false;
                return;
            }

            for (var index = 0; index < _poolSize; index++)
            {
                var shard = Instantiate(_shardPrefab, transform.parent);
                shard.name = $"DeathShard_{index:00}";
                shard.Configure(_targets, _feedback, Return);
                shard.gameObject.SetActive(false);
                _available.Push(shard);
            }
        }

        private void OnEnable()
        {
            if (_enemyPool != null) _enemyPool.EnemyKilledAt += HandleEnemyKilled;
        }

        private void OnDisable()
        {
            if (_enemyPool != null) _enemyPool.EnemyKilledAt -= HandleEnemyKilled;
        }

        private void HandleEnemyKilled(EnemyKind kind, Vector3 position)
        {
            if (!_isUnlocked) return;
            if (_available.Count > 0) _feedback?.PlayDeathShardLaunch(position);
            var offset = Random.Range(0f, 120f);
            for (var index = 0; index < ShardsPerDeath && _available.Count > 0; index++)
            {
                var direction = CalculateShardDirection(index, offset);
                _available.Pop().Launch(position, direction, _damage, _travelSpeed, _travelDistance);
            }
        }

        /// <summary>세 파편이 임의 회전값을 유지하면서 항상 120도 간격으로 분산되게 계산한다.</summary>
        public static Vector2 CalculateShardDirection(int index, float offsetDegrees)
        {
            var angle = (offsetDegrees + Mathf.Clamp(index, 0, ShardsPerDeath - 1) * 120f) *
                        Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private void Return(DeathShardActor shard)
        {
            if (shard == null || !shard.gameObject.activeSelf) return;
            shard.OnReturn();
            shard.gameObject.SetActive(false);
            _available.Push(shard);
        }

        public void Unlock() => _isUnlocked = true;
        public void UpgradeDamage(float amount) => _damage = Mathf.Max(0f, _damage + amount);
        public void UpgradeTravelDistance(float multiplier) =>
            _travelDistance = Mathf.Min(8f, _travelDistance * Mathf.Max(1f, multiplier));
    }
}
