using System.Collections.Generic;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>하나의 공통 프리팹을 재사용하면서 EnemyDefinition으로 다섯 적 역할을 구성한다.</summary>
    public sealed class EnemyPool : MonoBehaviour, IObjectPool<EnemyActor>
    {
        [SerializeField] private EnemyActor _prefab;
        [SerializeField] private Transform _player;
        [SerializeField] private EnemyTargetRegistry _registry;
        [SerializeField] private EnemyProjectilePool _projectilePool;
        [SerializeField] private ExperienceCellPool _experienceCellPool;
        [SerializeField, Min(1)] private int _prewarmCount = 160;
        [SerializeField, Min(1)] private int _hardLimit = 420;

        private readonly Stack<EnemyActor> _available = new();
        private readonly int[] _activeByKind = new int[7];

        /// <summary>적이 사망해 경험 셀을 생성하기 직전에 적 종류를 알린다.</summary>
        public event System.Action<EnemyKind> EnemyKilled;
        /// <summary>사망 연쇄 공격처럼 적의 종류와 사망 위치가 모두 필요한 시스템에 알린다.</summary>
        public event System.Action<EnemyKind, Vector3> EnemyKilledAt;
        /// <summary>피해 숫자와 카메라 피드백이 구독하는 적 피해 이벤트다.</summary>
        public event System.Action<EnemyActor, float, Vector3, GameObject> EnemyDamaged;
        private int _createdCount;
        private float _currentHealthMultiplier = 1f;
        private float _currentDamageMultiplier = 1f;
        private float _currentSpeedMultiplier = 1f;

        public int ActiveCount { get; private set; }
        public int CreatedCount => _createdCount;
        public int HardLimit => _hardLimit;

        private void Awake()
        {
            for (var index = 0; index < _prewarmCount; index++)
            {
                _available.Push(CreateInstance());
            }
        }

        /// <summary>웨이브가 지정한 종류와 배율로 적을 대여한다.</summary>
        public EnemyActor Rent(
            EnemyDefinition definition,
            float healthMultiplier,
            float damageMultiplier,
            float speedMultiplier)
        {
            if (definition == null)
            {
                return null;
            }

            var instance = _available.Count > 0
                ? _available.Pop()
                : _createdCount < _hardLimit ? CreateInstance() : null;
            if (instance == null)
            {
                return null;
            }

            _currentHealthMultiplier = healthMultiplier;
            _currentDamageMultiplier = damageMultiplier;
            _currentSpeedMultiplier = speedMultiplier;
            instance.Initialize(definition, healthMultiplier, damageMultiplier, speedMultiplier);
            instance.gameObject.SetActive(true);
            instance.OnRent();
            ActiveCount++;
            _activeByKind[(int)definition.Kind]++;
            return instance;
        }

        /// <summary>지원 노드가 생성하는 하위 적을 현재 웨이브 배율로 즉시 배치한다.</summary>
        public void SpawnRequested(EnemyDefinition definition, Vector3 position)
        {
            var enemy = Rent(
                definition,
                _currentHealthMultiplier,
                _currentDamageMultiplier,
                _currentSpeedMultiplier);
            if (enemy != null)
            {
                enemy.transform.position = position;
            }
        }

        /// <summary>특정 적 종류의 현재 활성 수를 반환한다.</summary>
        public int GetActiveCount(EnemyKind kind) => _activeByKind[(int)kind];

        /// <summary>기존 인터페이스 호환용이며 정의 없이 대여할 수 없으므로 null을 반환한다.</summary>
        public EnemyActor Rent() => null;

        public void Return(EnemyActor instance)
        {
            if (instance == null || !instance.gameObject.activeSelf)
            {
                return;
            }

            _activeByKind[(int)instance.Kind] = Mathf.Max(0, _activeByKind[(int)instance.Kind] - 1);
            instance.OnReturn();
            instance.gameObject.SetActive(false);
            instance.transform.SetParent(transform, false);
            _available.Push(instance);
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
        }

        /// <summary>사망한 적을 반환하기 전에 정의된 가치의 경험 셀을 생성한다.</summary>
        private void HandleKilled(EnemyActor instance, int experience, Vector3 position)
        {
            EnemyKilled?.Invoke(instance.Kind);
            EnemyKilledAt?.Invoke(instance.Kind, position);
            _experienceCellPool?.Spawn(position, experience);
            Return(instance);
        }

        private EnemyActor CreateInstance()
        {
            var instance = Instantiate(_prefab, transform);
            instance.name = $"Enemy_{_createdCount:000}";
            instance.Configure(
                _player,
                _registry,
                _projectilePool,
                Return,
                HandleKilled,
                HandleDamaged,
                SpawnRequested);
            instance.gameObject.SetActive(false);
            _createdCount++;
            return instance;
        }

        private void HandleDamaged(
            EnemyActor instance, float damage, Vector3 position, GameObject source)
        {
            EnemyDamaged?.Invoke(instance, damage, position, source);
        }
    }
}
