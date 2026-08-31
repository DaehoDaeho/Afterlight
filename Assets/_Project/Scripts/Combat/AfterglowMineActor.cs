using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>적 접촉 시 주변 적에게 범위 피해와 선택적 과열을 적용하는 풀링 지뢰다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class AfterglowMineActor : MonoBehaviour, IPoolable
    {
        private readonly EnemyActor[] _targets = new EnemyActor[96];
        private EnemyTargetRegistry _registry;
        private CombatFeedbackEmitter _feedback;
        private Action<AfterglowMineActor> _returnToPool;
        private float _damage;
        private float _radius;
        private bool _overheatEnabled;
        private float _overheatDamagePerSecond;
        private float _overheatDuration;
        private bool _armed;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_armed || !other.TryGetComponent<EnemyActor>(out var enemy) || !enemy.IsAlive)
            {
                return;
            }

            Explode();
        }

        /// <summary>대여된 지뢰에 이번 무기 레벨의 폭발 수치를 스냅샷으로 주입한다.</summary>
        public void Configure(
            EnemyTargetRegistry registry,
            CombatFeedbackEmitter feedback,
            float damage,
            float radius,
            bool overheatEnabled,
            float overheatDamagePerSecond,
            float overheatDuration,
            Action<AfterglowMineActor> returnToPool)
        {
            _registry = registry;
            _feedback = feedback;
            _damage = damage;
            _radius = radius;
            _overheatEnabled = overheatEnabled;
            _overheatDamagePerSecond = overheatDamagePerSecond;
            _overheatDuration = overheatDuration;
            _returnToPool = returnToPool;
        }

        private void Explode()
        {
            _armed = false;
            var count = _registry.FillNearby(transform.position, _radius, _targets);
            for (var index = 0; index < count; index++)
            {
                var target = _targets[index];
                target.TakeDamage(_damage, gameObject);
                if (_overheatEnabled && target.IsAlive)
                {
                    target.ApplyOverheat(_overheatDamagePerSecond, _overheatDuration, gameObject);
                }
                _targets[index] = null;
            }

            _feedback?.PlayMineExplosion(transform.position, _radius);
            _returnToPool?.Invoke(this);
        }

        public void OnRent() => _armed = true;

        public void OnReturn()
        {
            _armed = false;
            _returnToPool = null;
        }
    }
}
