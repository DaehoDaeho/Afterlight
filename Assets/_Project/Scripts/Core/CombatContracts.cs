using System;
using UnityEngine;

namespace Afterlight.Core
{
    /// <summary>
    /// 이동 가능한 게임 객체가 소비하는 방향 입력을 제공한다.
    /// 입력 장치와 이동 규칙을 분리하기 위해 UI 조이스틱이 이 계약을 구현한다.
    /// </summary>
    public interface IMovementInput
    {
        /// <summary>정규화되지 않은 2차원 이동 입력을 반환한다.</summary>
        Vector2 Direction { get; }
    }

    /// <summary>
    /// 체력을 가진 대상이 외부에 노출하는 최소 계약이다.
    /// 무기와 적은 구체적인 Player 또는 Enemy 형식을 알지 않고 이 계약만 사용한다.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>대상이 현재 피해를 받을 수 있는지 나타낸다.</summary>
        bool IsAlive { get; }

        /// <summary>피해 요청을 대상에게 적용한다.</summary>
        /// <param name="amount">방어 계산 전의 양수 피해량.</param>
        /// <param name="source">피해를 발생시킨 객체. 없으면 null이다.</param>
        void TakeDamage(float amount, GameObject source);
    }

    /// <summary>
    /// 적의 접촉 피해가 플레이어 대상만 구분할 수 있도록 하는 표식 계약이다.
    /// Combat 어셈블리가 구체적인 PlayerActor 형식을 참조하지 않게 한다.
    /// </summary>
    public interface IPlayerDamageable : IDamageable
    {
    }

    /// <summary>경험 셀이 구체적인 플레이어 구현을 알지 않고 경험치를 전달하는 계약이다.</summary>
    public interface IExperienceReceiver
    {
        /// <summary>수집한 경험치 값을 성장 시스템에 전달한다.</summary>
        void ReceiveExperience(int amount);
    }

    /// <summary>
    /// 생성과 회수를 반복하는 객체가 풀 수명 주기에 맞춰 상태를 초기화하도록 한다.
    /// </summary>
    public interface IPoolable
    {
        /// <summary>풀이 객체를 활성화한 직후 호출한다.</summary>
        void OnRent();

        /// <summary>객체를 비활성화하기 직전에 호출한다.</summary>
        void OnReturn();
    }

    /// <summary>
    /// 풀 객체를 생성자와 소비자 사이에서 교환하는 일반 계약이다.
    /// </summary>
    /// <typeparam name="T">풀에서 관리하는 Component 형식.</typeparam>
    public interface IObjectPool<T> where T : Component
    {
        /// <summary>사용 가능한 객체를 가져온다.</summary>
        T Rent();

        /// <summary>사용이 끝난 객체를 풀에 반환한다.</summary>
        void Return(T instance);
    }

    /// <summary>
    /// 체력 값과 사망 전이를 Unity 컴포넌트와 독립적으로 관리한다.
    /// </summary>
    public sealed class Health
    {
        private float _current;

        /// <summary>지정한 최대 체력으로 새 체력 모델을 만든다.</summary>
        /// <param name="maximum">0보다 큰 최대 체력.</param>
        public Health(float maximum)
        {
            if (maximum <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum));
            }

            Maximum = maximum;
            _current = maximum;
        }

        /// <summary>최대 체력이다.</summary>
        public float Maximum { get; }

        /// <summary>현재 체력이다.</summary>
        public float Current => _current;

        /// <summary>현재 생존 상태다.</summary>
        public bool IsAlive => _current > 0f;

        /// <summary>현재 체력을 최대치로 초기화한다.</summary>
        public void Reset() => _current = Maximum;

        /// <summary>피해를 적용하고 실제로 감소한 체력을 반환한다.</summary>
        public float ApplyDamage(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return 0f;
            }

            var before = _current;
            _current = Mathf.Max(0f, _current - amount);
            return before - _current;
        }

        /// <summary>양수 체력을 최대치 범위 안에서 회복하고 실제 회복량을 반환한다.</summary>
        public float Restore(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return 0f;
            }

            var before = _current;
            _current = Mathf.Min(Maximum, _current + amount);
            return _current - before;
        }
    }
}
