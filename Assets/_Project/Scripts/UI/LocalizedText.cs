using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>씬에 직렬화된 영어 원문을 보존하고 언어가 바뀔 때 UGUI Text를 즉시 갱신한다.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string _englishSource;
        private Text _label;
        private string _lastLocalizedValue;

        private void Awake()
        {
            _label = GetComponent<Text>();
            if (string.IsNullOrEmpty(_englishSource)) _englishSource = _label.text;
            Refresh();
        }

        private void OnEnable()
        {
            GameLocalization.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => GameLocalization.LanguageChanged -= Refresh;

        /// <summary>현재 언어에 맞는 번역을 UGUI Text에 반영한다.</summary>
        public void Refresh()
        {
            if (_label == null) _label = GetComponent<Text>();
            // 다른 뷰가 런타임 수치나 카드 설명을 기록했다면 그 동적 문자열의 소유권을 침범하지 않는다.
            if (_label.text != _englishSource &&
                (string.IsNullOrEmpty(_lastLocalizedValue) || _label.text != _lastLocalizedValue))
            {
                return;
            }

            _lastLocalizedValue = GameLocalization.Text(_englishSource);
            _label.text = _lastLocalizedValue;
        }
    }
}
