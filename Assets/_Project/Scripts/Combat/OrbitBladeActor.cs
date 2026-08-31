using System.Collections.Generic;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 궤도 절단기 칼날 한 개의 충돌 피해와 대상별 재피격 시간을 관리한다.
    /// Dictionary는 미리 용량을 확보하며 전투 중 프레임별 할당을 만들지 않는다.
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
    public sealed class OrbitBladeActor : MonoBehaviour
    {
        private readonly Dictionary<int, float> _nextHitTimes = new(64);
        private float _damage;
        private float _rehitInterval = 0.45f;
        private CombatFeedbackEmitter _feedback;

        private void OnEnable() => _nextHitTimes.Clear();

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.TryGetComponent<EnemyActor>(out var enemy) || !enemy.IsAlive)
            {
                return;
            }

            var id = enemy.GetInstanceID();
            if (_nextHitTimes.TryGetValue(id, out var nextHitTime) && Time.time < nextHitTime)
            {
                return;
            }

            enemy.TakeDamage(_damage, gameObject);
            _feedback?.PlayOrbitHit(transform.position);
            _nextHitTimes[id] = Time.time + _rehitInterval;
        }

        /// <summary>무기 레벨이 바뀔 때 피해량과 재피격 간격을 갱신한다.</summary>
        public void Configure(float damage, float rehitInterval, CombatFeedbackEmitter feedback)
        {
            _damage = Mathf.Max(0f, damage);
            _rehitInterval = Mathf.Max(0.05f, rehitInterval);
            _feedback = feedback;
        }
    }
}
