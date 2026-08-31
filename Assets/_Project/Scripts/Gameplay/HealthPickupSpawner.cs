using System.Collections.Generic;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 전투 시간 동안 일정 주기로 플레이어 주변의 화면 안쪽에 회복 아이템을 배치한다.
    /// 소수의 아이템을 시작 시 미리 생성하여 런타임 Instantiate와 Destroy를 피한다.
    /// </summary>
    public sealed class HealthPickupSpawner : MonoBehaviour
    {
        [SerializeField] private PlayerActor _player;
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(0f)] private float _firstSpawnDelay = 45f;
        [SerializeField, Min(1f)] private float _spawnInterval = 30f;
        [SerializeField, Min(0.5f)] private float _spawnRadius = 2.2f;
        [SerializeField, Min(0f)] private float _healAmount = 30f;
        [SerializeField, Range(1, 8)] private int _maximumActive = 5;

        private readonly Stack<HealthPickupActor> _available = new();
        private readonly HashSet<HealthPickupActor> _active = new();
        private float _nextSpawnTime;

        public int ActiveCount => _active.Count;
        public float HealAmount => _healAmount;

        /// <summary>자동 생성 사이의 대기 시간으로, UI와 테스트가 실제 런타임 설정을 확인할 때 사용한다.</summary>
        public float SpawnInterval => _spawnInterval;

        /// <summary>동시에 월드에 유지할 수 있도록 시작 시 사전 생성하는 회복 아이템 수다.</summary>
        public int MaximumActive => _maximumActive;

        private void Awake()
        {
            _nextSpawnTime = _firstSpawnDelay;
            for (var index = 0; index < _maximumActive; index++)
            {
                var instanceObject = Instantiate(_prefab, transform);
                var instance = instanceObject.GetComponent<HealthPickupActor>();
                instance.name = $"HealthPickup_{index + 1:00}";
                instanceObject.SetActive(false);
                _available.Push(instance);
            }
        }

        private void Update()
        {
            if (_player == null || Time.time < _nextSpawnTime) return;

            // 프레임 지연이 있어도 다음 생성 시각을 현재 시각 기준으로 안정적으로 재설정한다.
            _nextSpawnTime = Time.time + _spawnInterval;
            TrySpawn();
        }

        /// <summary>풀에 여유가 있을 때 플레이어 주변의 무작위 방향에 아이템을 배치한다.</summary>
        private bool TrySpawn()
        {
            if (_available.Count == 0) return false;

            var direction = Random.insideUnitCircle;
            if (direction.sqrMagnitude < 0.01f) direction = Vector2.right;
            direction.Normalize();

            var instance = _available.Pop();
            instance.transform.position = _player.transform.position + (Vector3)(direction * _spawnRadius);
            instance.Configure(this, _healAmount);
            instance.gameObject.SetActive(true);
            _active.Add(instance);
            return true;
        }

        /// <summary>획득된 아이템을 비활성화해 다음 주기에서 재사용한다.</summary>
        public void Return(HealthPickupActor instance)
        {
            if (instance == null || !_active.Remove(instance)) return;

            instance.gameObject.SetActive(false);
            instance.transform.SetParent(transform, false);
            _available.Push(instance);
        }

#if UNITY_EDITOR
        /// <summary>자동 테스트가 실제 시간을 기다리지 않고 생성 규칙을 확인하도록 한 번 생성한다.</summary>
        public bool DebugSpawnNow() => TrySpawn();
#endif
    }
}
