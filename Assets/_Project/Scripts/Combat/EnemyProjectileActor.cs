using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>스피터가 발사하는 풀링 투사체의 이동, 피해와 수명을 담당한다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class EnemyProjectileActor : MonoBehaviour, IPoolable
    {
        [SerializeField, Min(0f)] private float _speed = 4.8f;
        [SerializeField, Min(0.1f)] private float _maximumLifetime = 4f;

        private Vector2 _direction;
        private float _damage;
        private float _remainingLifetime;
        private Action<EnemyProjectileActor> _returnToPool;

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
            if (!other.TryGetComponent<IPlayerDamageable>(out var player))
            {
                return;
            }

            player.TakeDamage(_damage, gameObject);
            _returnToPool?.Invoke(this);
        }

        /// <summary>대여된 탄환에 발사 방향과 웨이브 보정 피해를 주입한다.</summary>
        public void Launch(Vector2 direction, float damage, Action<EnemyProjectileActor> returnToPool)
        {
            _direction = direction.normalized;
            _damage = damage;
            _returnToPool = returnToPool;
        }

        public void OnRent() => _remainingLifetime = _maximumLifetime;

        public void OnReturn()
        {
            _direction = Vector2.zero;
            _returnToPool = null;
        }
    }
}
