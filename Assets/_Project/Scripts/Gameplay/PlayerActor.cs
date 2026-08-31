using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 플레이어의 체력과 피격 무적시간을 관리하고 UI가 구독할 상태 변경 이벤트를 제공한다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class PlayerActor : MonoBehaviour, IPlayerDamageable
    {
#if UNITY_EDITOR
        /// <summary>장시간 PlayMode 테스트가 전투 종료 없이 웨이브를 관찰하기 위한 에디터 전용 스위치다.</summary>
        public static bool SuppressDamageForTests { get; set; }
#endif
        [SerializeField, Min(1f)] private float _maximumHealth = 100f;
        [SerializeField, Min(0f)] private float _invulnerabilityDuration = 0.35f;

        private Health _health;
        private float _invulnerableUntil;

        /// <summary>현재 체력이 변경될 때 현재값과 최대값을 전달한다.</summary>
        public event Action<float, float> HealthChanged;

        /// <summary>실제로 적용된 피해량과 피해 원본을 관찰 시스템에 전달한다.</summary>
        public event Action<float, GameObject> Damaged;

        /// <summary>플레이어가 사망했을 때 한 번 발생한다.</summary>
        public event Action Died;

        /// <inheritdoc />
        public bool IsAlive => _health != null && _health.IsAlive;

        /// <summary>현재 체력이다.</summary>
        public float CurrentHealth => _health?.Current ?? 0f;

        /// <summary>최대 체력이다.</summary>
        public float MaximumHealth => _health?.Maximum ?? _maximumHealth;

        private void Awake() => _health = new Health(_maximumHealth);

        private void Start() => HealthChanged?.Invoke(_health.Current, _health.Maximum);

        /// <inheritdoc />
        public void TakeDamage(float amount, GameObject source)
        {
#if UNITY_EDITOR
            if (SuppressDamageForTests) return;
#endif
            if (!IsAlive || Time.time < _invulnerableUntil)
            {
                return;
            }

            var applied = _health.ApplyDamage(amount);
            if (applied <= 0f)
            {
                return;
            }

            _invulnerableUntil = Time.time + _invulnerabilityDuration;
            Damaged?.Invoke(applied, source);
            HealthChanged?.Invoke(_health.Current, _health.Maximum);
            if (!_health.IsAlive)
            {
                Died?.Invoke();
            }
        }

        /// <summary>레벨업 선택으로 체력을 회복하되 최대 체력을 넘지 않는다.</summary>
        public void Heal(float amount)
        {
            if (amount <= 0f || _health == null || !_health.IsAlive)
            {
                return;
            }

            _health.Restore(amount);
            HealthChanged?.Invoke(_health.Current, _health.Maximum);
        }
    }
}
