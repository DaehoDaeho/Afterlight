using System.Collections.Generic;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>잔광 지뢰를 재사용하고 무기 레벨별 활성 상한을 오래된 순서로 집행한다.</summary>
    public sealed class AfterglowMinePool : MonoBehaviour
    {
        [SerializeField] private AfterglowMineActor _prefab;
        [SerializeField] private EnemyTargetRegistry _registry;
        [SerializeField] private CombatFeedbackEmitter _feedback;
        [SerializeField, Min(1)] private int _prewarmCount = 8;
        [SerializeField, Min(1)] private int _hardLimit = 16;

        private readonly Stack<AfterglowMineActor> _available = new();
        private readonly List<AfterglowMineActor> _active = new(16);
        private int _createdCount;
        public int CreatedCount => _createdCount;
        public int ActiveCount => _active.Count;
        public int HardLimit => _hardLimit;

        private void Awake()
        {
            for (var index = 0; index < _prewarmCount; index++) _available.Push(CreateInstance());
        }

        /// <summary>활성 상한을 넘기기 전에 가장 오래된 지뢰를 회수하고 새 지뢰를 설치한다.</summary>
        public bool Spawn(
            Vector3 position,
            int activeLimit,
            float damage,
            float radius,
            bool overheatEnabled,
            float overheatDamagePerSecond,
            float overheatDuration)
        {
            while (_active.Count >= activeLimit && _active.Count > 0) Return(_active[0]);
            var mine = _available.Count > 0
                ? _available.Pop()
                : _createdCount < _hardLimit ? CreateInstance() : null;
            if (mine == null) return false;

            mine.transform.position = position;
            mine.Configure(
                _registry, _feedback, damage, radius, overheatEnabled,
                overheatDamagePerSecond, overheatDuration, Return);
            mine.gameObject.SetActive(true);
            mine.OnRent();
            _active.Add(mine);
            return true;
        }

        public void Return(AfterglowMineActor mine)
        {
            if (mine == null || !mine.gameObject.activeSelf) return;
            _active.Remove(mine);
            mine.OnReturn();
            mine.gameObject.SetActive(false);
            mine.transform.SetParent(transform, false);
            _available.Push(mine);
        }

        private AfterglowMineActor CreateInstance()
        {
            var mine = Instantiate(_prefab, transform);
            mine.name = $"AfterglowMine_{_createdCount:00}";
            mine.gameObject.SetActive(false);
            _createdCount++;
            return mine;
        }
    }
}
