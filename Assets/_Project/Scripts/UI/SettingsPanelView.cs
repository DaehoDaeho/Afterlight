using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>
    /// 저장된 설정과 플레이 기록을 표시하고 사용자의 UGUI 입력을 영구 저장 서비스로 전달한다.
    /// 패널이 열릴 때 최신 데이터를 다시 읽어 장면 전환 후에도 표시를 동기화한다.
    /// </summary>
    public sealed class SettingsPanelView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Slider _masterSlider;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Slider _effectsSlider;
        [SerializeField] private Toggle _vibrationToggle;
        [SerializeField] private Toggle _sixtyFpsToggle;
        [SerializeField] private Text _profileText;
        [SerializeField] private Button _tutorialButton;
        [SerializeField] private Text _tutorialButtonLabel;
        [SerializeField] private Dropdown _languageDropdown;

        private bool _isRefreshing;

        private void OnEnable()
        {
            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
            _masterSlider.onValueChanged.AddListener(HandleValueChanged);
            _musicSlider.onValueChanged.AddListener(HandleValueChanged);
            _effectsSlider.onValueChanged.AddListener(HandleValueChanged);
            _vibrationToggle.onValueChanged.AddListener(HandleToggleChanged);
            _sixtyFpsToggle.onValueChanged.AddListener(HandleToggleChanged);
            _tutorialButton.onClick.AddListener(RequestTutorialReplay);
            _languageDropdown.onValueChanged.AddListener(HandleLanguageChanged);
            _panel.SetActive(false);
        }

        private void OnDisable()
        {
            _openButton.onClick.RemoveListener(Open);
            _closeButton.onClick.RemoveListener(Close);
            _masterSlider.onValueChanged.RemoveListener(HandleValueChanged);
            _musicSlider.onValueChanged.RemoveListener(HandleValueChanged);
            _effectsSlider.onValueChanged.RemoveListener(HandleValueChanged);
            _vibrationToggle.onValueChanged.RemoveListener(HandleToggleChanged);
            _sixtyFpsToggle.onValueChanged.RemoveListener(HandleToggleChanged);
            _tutorialButton.onClick.RemoveListener(RequestTutorialReplay);
            _languageDropdown.onValueChanged.RemoveListener(HandleLanguageChanged);
        }

        /// <summary>설정 패널을 열고 현재 저장 데이터로 모든 컨트롤을 갱신한다.</summary>
        public void Open()
        {
            var service = GamePersistenceController.Instance;
            if (service == null) return;
            _isRefreshing = true;
            var settings = service.Data.Settings;
            _masterSlider.SetValueWithoutNotify(settings.MasterVolume);
            _musicSlider.SetValueWithoutNotify(settings.MusicVolume);
            _effectsSlider.SetValueWithoutNotify(settings.EffectsVolume);
            _vibrationToggle.SetIsOnWithoutNotify(settings.VibrationEnabled);
            _sixtyFpsToggle.SetIsOnWithoutNotify(settings.TargetFrameRate >= 60);
            RefreshLanguageOptions(settings.Language);
            var profile = service.Data.Profile;
            var seconds = Mathf.FloorToInt(profile.BestSurvivalSeconds);
            _profileText.text = GameLocalization.Profile(profile.TotalRuns, profile.Victories, seconds);
            _tutorialButtonLabel.text = GameLocalization.Text("REPLAY TUTORIAL");
            _isRefreshing = false;
            _panel.SetActive(true);
            _panel.transform.parent.SetAsLastSibling();
            _closeButton.Select();
        }

        /// <summary>설정 패널을 닫는다.</summary>
        public void Close() => _panel.SetActive(false);

        private void HandleValueChanged(float value) => Save();
        private void HandleToggleChanged(bool value) => Save();

        private void RequestTutorialReplay()
        {
            var service = GamePersistenceController.Instance;
            if (service == null) return;
            service.RequestTutorialReplay();
            _tutorialButtonLabel.text = GameLocalization.Text("TUTORIAL READY");
        }

        private void HandleLanguageChanged(int value)
        {
            Save();
            RefreshLanguageOptions((GameLanguage)value);
        }

        private void RefreshLanguageOptions(GameLanguage selected)
        {
            _languageDropdown.ClearOptions();
            _languageDropdown.AddOptions(new System.Collections.Generic.List<string>
            {
                GameLocalization.LanguageOption(GameLanguage.System),
                GameLocalization.LanguageOption(GameLanguage.Korean),
                GameLocalization.LanguageOption(GameLanguage.English)
            });
            _languageDropdown.SetValueWithoutNotify((int)selected);
            _languageDropdown.RefreshShownValue();
        }

        private void Save()
        {
            if (_isRefreshing || GamePersistenceController.Instance == null) return;
            GamePersistenceController.Instance.UpdateSettings(
                _masterSlider.value,
                _musicSlider.value,
                _effectsSlider.value,
                _vibrationToggle.isOn,
                _sixtyFpsToggle.isOn ? 60 : 30,
                (GameLanguage)_languageDropdown.value);
        }
    }
}
