using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 적 사망 지점에서 직선으로 비행하며 처음 만난 생존 적 하나에 피해를 주는 풀링 투사체다.
    /// 매 프레임 물리 검색을 만들지 않고 EnemyTargetRegistry의 고정 배열 조회를 사용한다.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class DeathShardActor : MonoBehaviour, IPoolable
    {
        [SerializeField, Min(0.05f)] private float _hitRadius = 0.32f;
        private readonly EnemyActor[] _nearby = new EnemyActor[4];
        private EnemyTargetRegistry _targets;
        private CombatFeedbackEmitter _feedback;
        private Action<DeathShardActor> _returnToPool;
        private Vector2 _direction;
        private Vector3 _previousPosition;
        private float _damage;
        private float _speed;
        private float _remainingDistance;
        private LineRenderer _line;

        public void Configure(EnemyTargetRegistry targets, CombatFeedbackEmitter feedback,
            Action<DeathShardActor> returnToPool)
        {
            _targets = targets;
            _feedback = feedback;
            _returnToPool = returnToPool;
            _line = GetComponent<LineRenderer>();
        }

        public void Launch(Vector3 position, Vector2 direction, float damage, float speed, float distance)
        {
            transform.position = position;
            _previousPosition = position;
            _direction = direction.normalized;
            _damage = Mathf.Max(0f, damage);
            _speed = Mathf.Max(0.1f, speed);
            _remainingDistance = Mathf.Max(0.1f, distance);
            gameObject.SetActive(true);
            OnRent();
        }

        private void Update()
        {
            var travel = Mathf.Min(_speed * Time.deltaTime, _remainingDistance);
            transform.position += (Vector3)(_direction * travel);
            _remainingDistance -= travel;
            UpdateStreak();

            var count = _targets.FillNearby(transform.position, _hitRadius, _nearby);
            if (count > 0)
            {
                _nearby[0].TakeDamage(_damage, gameObject);
                _feedback?.PlayDeathShardImpact(transform.position);
                _returnToPool?.Invoke(this);
                return;
            }

            if (_remainingDistance <= 0f) _returnToPool?.Invoke(this);
        }

        private void UpdateStreak()
        {
            if (_line == null) return;
            _line.SetPosition(0, _previousPosition);
            _line.SetPosition(1, transform.position);
            _previousPosition = transform.position;
        }

        public void OnRent()
        {
            if (_line != null) _line.enabled = true;
        }

        public void OnReturn()
        {
            if (_line != null) _line.enabled = false;
        }
    }
}
