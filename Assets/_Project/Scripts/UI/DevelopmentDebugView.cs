using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>개발 전용 명령을 UGUI Button으로 전달하고 현재 반복 설정을 표시한다.</summary>
    public sealed class DevelopmentDebugView : MonoBehaviour
    {
        [SerializeField] private DevelopmentDebugController _controller;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _normalSpeed;
        [SerializeField] private Button _doubleSpeed;
        [SerializeField] private Button _quadSpeed;
        [SerializeField] private Button _standardPreset;
        [SerializeField] private Button _elitePreset;
        [SerializeField] private Button _bossPreset;
        [SerializeField] private Button _autoRestart;
        [SerializeField] private Text _autoRestartLabel;
        [SerializeField] private Text _statusText;

        private void Awake()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _normalSpeed.onClick.AddListener(() => _controller.SetTimeScale(1f));
            _doubleSpeed.onClick.AddListener(() => _controller.SetTimeScale(2f));
            _quadSpeed.onClick.AddListener(() => _controller.SetTimeScale(4f));
            _standardPreset.onClick.AddListener(
                () => _controller.SelectPreset(DevelopmentRunPreset.Standard));
            _elitePreset.onClick.AddListener(
                () => _controller.SelectPreset(DevelopmentRunPreset.Elite));
            _bossPreset.onClick.AddListener(
                () => _controller.SelectPreset(DevelopmentRunPreset.Boss));
            _autoRestart.onClick.AddListener(_controller.ToggleAutoRestart);
            _controller.ConfigurationChanged += Refresh;
            // 개발 도구가 기본 플레이 화면과 스토어 캡처를 가리지 않도록 기본값은 숨긴다.
            // 필요할 때 Hierarchy에서 패널을 명시적으로 활성화할 수 있다.
            _panel.SetActive(false);
            Refresh(_controller.SelectedPreset, _controller.AutoRestartEnabled);
#else
            _panel.SetActive(false);
#endif
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_controller != null) _controller.ConfigurationChanged -= Refresh;
#endif
        }

        private void Refresh(DevelopmentRunPreset preset, bool autoRestart)
        {
            _autoRestartLabel.text = autoRestart ? "AUTO ON" : "AUTO OFF";
            _statusText.text = $"PRESET: {preset.ToString().ToUpperInvariant()}";
        }
    }
}
