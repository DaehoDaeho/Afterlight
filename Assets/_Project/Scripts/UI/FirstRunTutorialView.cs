using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>첫 실행 안내를 UGUI 텍스트와 버튼으로 표시하는 표현 전용 뷰다.</summary>
    public sealed class FirstRunTutorialView : MonoBehaviour
    {
        [SerializeField] private FirstRunTutorialController _controller;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Text _title;
        [SerializeField] private Text _description;
        [SerializeField] private Text _progress;
        [SerializeField] private Text _nextLabel;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button _skipButton;

        private void Awake()
        {
            _nextButton.onClick.AddListener(_controller.Next);
            _skipButton.onClick.AddListener(_controller.Skip);
            _panel.SetActive(false);
        }

        private void OnEnable()
        {
            _controller.TutorialOpened += Show;
            _controller.StepChanged += ShowStep;
            _controller.TutorialClosed += Hide;
        }

        private void OnDisable()
        {
            _controller.TutorialOpened -= Show;
            _controller.StepChanged -= ShowStep;
            _controller.TutorialClosed -= Hide;
        }

        private void Show() => _panel.SetActive(true);

        private void ShowStep(TutorialStepData step, int index, int count)
        {
            _title.text = step.Title;
            _description.text = step.Description;
            _progress.text = $"{index + 1} / {count}";
            _nextLabel.text = GameLocalization.Text(index == count - 1 ? "START RUN" : "NEXT");
        }

        private void Hide() => _panel.SetActive(false);
    }
}
