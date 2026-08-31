using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 전진하는 빙결 코어의 이동과 주기적인 냉기 파편 피해를 담당한다.
    /// 물리 검색 대신 표적 레지스트리를 사용해 모바일에서도 불필요한 할당을 만들지 않는다.
    /// </summary>
    public sealed class FrostCoreActor : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField, Min(0.1f)] private float _travelSpeed = 5.4f;
        [SerializeField, Min(0.1f)] private float _travelDuration = 1.55f;
        [SerializeField, Min(0.05f)] private float _shardInterval = 0.22f;

        private CombatFeedbackEmitter _feedback;
        private Action<FrostCoreActor> _returnToPool;
        private Action<Vector2, float, int, float> _emitShardRing;
        private Vector2 _direction;
        private float _damage;
        private float _remainingLife;
        private float _remainingShardCooldown;
        private int _shardCount;
        private float _burstRotation;

        private void Update()
        {
            transform.position += (Vector3)(_direction * (_travelSpeed * Time.deltaTime));
            transform.Rotate(0f, 0f, 210f * Time.deltaTime);
            _remainingLife -= Time.deltaTime;
            _remainingShardCooldown -= Time.deltaTime;

            if (_remainingLife > 0f && _remainingShardCooldown <= 0f)
            {
                EmitShards(_damage, _shardCount);
                _feedback?.PlayFrostVolley(transform.position);
                _remainingShardCooldown += _shardInterval;
                // 매 방출마다 각도를 어긋나게 해 파편 사이의 빈 방향을 다음 방출이 채우게 한다.
                _burstRotation = (_burstRotation + 23f) % 360f;
            }

            if (_remainingLife <= 0f)
            {
                // 이동 종료 시 더 넓은 범위에 두 배의 파편을 뿌려 마무리 타격을 체감시킨다.
                EmitShards(_damage * 1.35f, Mathf.Max(12, _shardCount * 3));
                _feedback?.PlayFrostBurst(transform.position);
                _returnToPool?.Invoke(this);
            }
        }

        private void EmitShards(float damage, int projectileCount)
        {
            if (_emitShardRing == null) return;
            var count = Mathf.Max(1, projectileCount);
            var angleStep = 360f / count;
            for (var index = 0; index < count; index++)
            {
                _emitShardRing(transform.position, damage, index, angleStep);
            }
        }

        /// <summary>풀에서 꺼낸 코어에 이번 발사의 전투 값을 주입한다.</summary>
        public void Launch(
            Vector2 direction,
            float damage,
            int shardCount,
            CombatFeedbackEmitter feedback,
            Action<Vector2, float, int, float> emitShardRing,
            Action<FrostCoreActor> returnToPool)
        {
            _direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.up;
            _damage = Mathf.Max(0f, damage);
            _shardCount = Mathf.Clamp(shardCount, 1, 12);
            _feedback = feedback;
            _emitShardRing = emitShardRing;
            _returnToPool = returnToPool;
        }

        public void OnRent()
        {
            _remainingLife = _travelDuration;
            _remainingShardCooldown = 0f;
            _burstRotation = 0f;
            if (_renderer != null) _renderer.color = new Color(0.45f, 0.95f, 1f, 1f);
        }

        public void OnReturn()
        {
            _feedback = null;
            _emitShardRing = null;
            _returnToPool = null;
        }
    }
}
