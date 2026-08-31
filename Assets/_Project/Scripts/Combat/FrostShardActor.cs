using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>빙결 코어에서 방사형으로 발사되는 작은 냉기 파편 투사체다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class FrostShardActor : MonoBehaviour, IPoolable
    {
        [SerializeField, Min(0.1f)] private float _speed = 8.5f;
        [SerializeField, Min(0.1f)] private float _lifetime = 0.9f;

        private Vector2 _direction;
        private float _damage;
        private float _remainingLife;
        private Action<FrostShardActor> _returnToPool;
        private CombatFeedbackEmitter _feedback;

        private void Update()
        {
            transform.position += (Vector3)(_direction * (_speed * Time.deltaTime));
            _remainingLife -= Time.deltaTime;
            if (_remainingLife <= 0f) _returnToPool?.Invoke(this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<EnemyActor>(out var enemy) || !enemy.IsAlive) return;
            enemy.TakeDamage(_damage, gameObject);
            _feedback?.PlayFrostImpact(transform.position);
            _returnToPool?.Invoke(this);
        }

        public void Launch(
            Vector2 direction,
            float damage,
            CombatFeedbackEmitter feedback,
            Action<FrostShardActor> returnToPool)
        {
            _direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.up;
            _damage = Mathf.Max(0f, damage);
            _feedback = feedback;
            _returnToPool = returnToPool;
            transform.up = _direction;
        }

        public void OnRent() => _remainingLife = _lifetime;

        public void OnReturn()
        {
            _direction = Vector2.zero;
            _damage = 0f;
            _feedback = null;
            _returnToPool = null;
        }
    }
}
