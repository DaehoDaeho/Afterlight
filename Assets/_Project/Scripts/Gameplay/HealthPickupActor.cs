using System;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 플레이어가 접촉하면 지정량의 체력을 회복하고 풀로 돌아가는 회복 아이템이다.
    /// 생성 주기 관리는 스포너에 위임하여 획득 책임만 담당한다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class HealthPickupActor : MonoBehaviour
    {
        /// <summary>회복 아이템이 실제 체력을 회복했을 때 오디오와 연출 계층에 알린다.</summary>
        public static event Action HealthCollected;

        private HealthPickupSpawner _owner;
        private float _healAmount;
        private Vector3 _baseScale;

        private void Awake() => _baseScale = transform.localScale;

        private void Update()
        {
            // 정적인 아이템도 화면에서 쉽게 식별되도록 작은 호흡 애니메이션만 적용한다.
            var pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.08f;
            transform.localScale = _baseScale * pulse;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<PlayerActor>(out var player)) return;

            player.Heal(_healAmount);
            // 체력이 이미 최대여도 아이템은 획득되어 풀로 돌아가므로 획득 피드백은 항상 제공한다.
            HealthCollected?.Invoke();
            _owner?.Return(this);
        }

        /// <summary>스포너가 대여한 아이템에 회복량과 반환 대상을 주입한다.</summary>
        public void Configure(HealthPickupSpawner owner, float healAmount)
        {
            _owner = owner;
            _healAmount = Mathf.Max(0f, healAmount);
            transform.localScale = _baseScale;
        }
    }
}
