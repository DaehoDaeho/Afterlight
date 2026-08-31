using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>
    /// 플레이어 체력을 UGUI Slider에 표시한다.
    /// 모델을 수정하지 않고 이벤트를 화면 표현으로 변환하는 View 역할만 수행한다.
    /// </summary>
    public sealed class PlayerHudView : MonoBehaviour
    {
        [SerializeField] private PlayerActor _player;
        [SerializeField] private Slider _healthSlider;

        private void OnEnable()
        {
            _player.HealthChanged += HandleHealthChanged;
            HandleHealthChanged(_player.CurrentHealth, _player.MaximumHealth);
        }

        private void OnDisable() => _player.HealthChanged -= HandleHealthChanged;

        private void HandleHealthChanged(float current, float maximum)
        {
            _healthSlider.minValue = 0f;
            _healthSlider.maxValue = maximum;
            _healthSlider.value = current;
        }
    }
}
