using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>
    /// 레벨업 시 3개 강화 선택지를 표시하고 버튼 입력만 성장 컨트롤러에 전달하는 UGUI 뷰다.
    /// 강화 규칙을 소유하지 않아 표현 교체가 전투 로직에 영향을 주지 않는다.
    /// </summary>
    public sealed class LevelUpPanelView : MonoBehaviour
    {
        [SerializeField] private PlayerUpgradeController _controller;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Text _heading;
        [SerializeField] private Button[] _buttons;
        [SerializeField] private Text[] _titles;
        [SerializeField] private Text[] _descriptions;

        private void Awake()
        {
            for (var index = 0; index < _buttons.Length; index++)
            {
                var capturedIndex = index;
                _buttons[index].onClick.AddListener(() => _controller.Select(capturedIndex));
            }

            _panel.SetActive(false);
        }

        private void OnEnable()
        {
            _controller.ChoicesPresented += Show;
            _controller.ChoicesClosed += Hide;
        }

        private void OnDisable()
        {
            _controller.ChoicesPresented -= Show;
            _controller.ChoicesClosed -= Hide;
        }

        private void Show(int level, UpgradeChoiceData[] choices)
        {
            _heading.text = GameLocalization.LevelUpHeading(level);
            for (var index = 0; index < _buttons.Length; index++)
            {
                var hasChoice = index < choices.Length;
                _buttons[index].gameObject.SetActive(hasChoice);
                if (hasChoice)
                {
                    _titles[index].text = choices[index].Title;
                    _descriptions[index].text = choices[index].Description;
                }
            }

            _panel.SetActive(true);
        }

        private void Hide() => _panel.SetActive(false);
    }
}
