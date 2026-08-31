using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 펄스 니들 투사체의 이동, 충돌과 수명만 담당한다.
    /// 피해량과 발사 방향은 무기에서 주입받아 무기 규칙과 표현 객체를 분리한다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ProjectileActor : MonoBehaviour, IPoolable
    {
        [SerializeField, Min(0f)] private float _speed = 12f;
        [SerializeField, Min(0.1f)] private float _maximumLifetime = 2f;

        private Vector2 _direction;
        private float _damage;
        private float _remainingLifetime;
        private int _remainingPierces;
        private Action<ProjectileActor> _returnToPool;
        private CombatFeedbackEmitter _feedback;

        private void Update()
        {
            transform.position += (Vector3)(_direction * (_speed * Time.deltaTime));
            _remainingLifetime -= Time.deltaTime;
            if (_remainingLifetime <= 0f)
            {
                _returnToPool?.Invoke(this);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<EnemyActor>(out var target) || !target.IsAlive)
            {
                return;
            }

            target.TakeDamage(_damage, gameObject);
            _feedback?.PlayImpact(transform.position);
            if (_remainingPierces > 0)
            {
                _remainingPierces--;
                return;
            }

            _returnToPool?.Invoke(this);
        }

        /// <summary>발사할 투사체의 런타임 값을 설정한다.</summary>
        public void Launch(
            Vector2 direction,
            float damage,
            int pierceCount,
            Action<ProjectileActor> returnToPool,
            CombatFeedbackEmitter feedback)
        {
            _direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.up;
            _damage = damage;
            _remainingPierces = Mathf.Max(0, pierceCount);
            _returnToPool = returnToPool;
            _feedback = feedback;
        }

        /// <inheritdoc />
        public void OnRent() => _remainingLifetime = _maximumLifetime;

        /// <inheritdoc />
        public void OnReturn()
        {
            _direction = Vector2.zero;
            _damage = 0f;
            _remainingPierces = 0;
            _returnToPool = null;
            _feedback = null;
        }
    }
}
