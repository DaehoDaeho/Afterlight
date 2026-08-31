using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>플레이어의 현재 레벨과 경험치 진행도를 상시 표시하는 UGUI 뷰다.</summary>
    public sealed class ProgressionHudView : MonoBehaviour
    {
        [SerializeField] private PlayerProgression _progression;
        [SerializeField] private Slider _experienceSlider;
        [SerializeField] private Text _levelText;

        private void OnEnable()
        {
            _progression.ProgressChanged += HandleProgressChanged;
            HandleProgressChanged(
                _progression.Level,
                _progression.CurrentExperience,
                _progression.RequiredExperience);
        }

        private void OnDisable() => _progression.ProgressChanged -= HandleProgressChanged;

        private void HandleProgressChanged(int level, int current, int required)
        {
            _levelText.text = $"LV {level}";
            _experienceSlider.maxValue = Mathf.Max(1, required);
            _experienceSlider.value = current;
        }
    }
}
