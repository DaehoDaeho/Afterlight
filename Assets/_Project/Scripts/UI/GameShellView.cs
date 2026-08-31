using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>
    /// Gameplay의 일시정지 및 장면 전환 버튼을 표시하는 UGUI 전용 뷰다.
    /// 게임 상태 판단은 GameFlowController에 위임한다.
    /// </summary>
    public sealed class GameShellView : MonoBehaviour
    {
        [SerializeField] private GameFlowController _controller;
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private Button _pauseButton;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private Button _resultRestartButton;
        [SerializeField] private Button _resultMenuButton;

        private void OnEnable()
        {
            _controller.PauseChanged += HandlePauseChanged;
            _pauseButton.onClick.AddListener(_controller.TogglePause);
            _resumeButton.onClick.AddListener(_controller.Resume);
            _restartButton.onClick.AddListener(_controller.RestartRun);
            _menuButton.onClick.AddListener(_controller.ReturnToMainMenu);
            _resultRestartButton.onClick.AddListener(_controller.RestartRun);
            _resultMenuButton.onClick.AddListener(_controller.ReturnToMainMenu);
            HandlePauseChanged(_controller.IsPaused);
        }

        private void OnDisable()
        {
            _controller.PauseChanged -= HandlePauseChanged;
            _pauseButton.onClick.RemoveListener(_controller.TogglePause);
            _resumeButton.onClick.RemoveListener(_controller.Resume);
            _restartButton.onClick.RemoveListener(_controller.RestartRun);
            _menuButton.onClick.RemoveListener(_controller.ReturnToMainMenu);
            _resultRestartButton.onClick.RemoveListener(_controller.RestartRun);
            _resultMenuButton.onClick.RemoveListener(_controller.ReturnToMainMenu);
        }

        private void HandlePauseChanged(bool paused)
        {
            _pausePanel.SetActive(paused);
            if (paused) _resumeButton.Select();
        }
    }
}
