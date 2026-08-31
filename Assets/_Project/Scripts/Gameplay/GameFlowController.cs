using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// Gameplay 장면의 일시정지와 장면 전환을 관리한다.
    /// UI 구현을 알지 않으며 상태 변경은 이벤트로 외부에 전달한다.
    /// </summary>
    public sealed class GameFlowController : MonoBehaviour
    {
        [SerializeField] private RunEncounterDirector _runDirector;
        [SerializeField] private PlayerUpgradeController _upgradeController;
        [SerializeField] private string _mainMenuSceneName = "MainMenu";
        [SerializeField] private string _gameplaySceneName = "Gameplay";

        private bool _isPaused;
        private bool _runFinished;

        public event Action<bool> PauseChanged;

        public bool IsPaused => _isPaused;

        private void OnEnable()
        {
            _runDirector.RunFinished += HandleRunFinished;
        }

        private void OnDisable()
        {
            _runDirector.RunFinished -= HandleRunFinished;
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) TogglePause();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && !_isPaused && !_runFinished) Pause();
        }

        /// <summary>현재 상태에 따라 일시정지와 재개를 전환한다.</summary>
        public void TogglePause()
        {
            if (_runFinished) return;
            if (_isPaused) Resume(); else Pause();
        }

        /// <summary>게임 시간을 멈추고 일시정지 상태를 알린다.</summary>
        public void Pause()
        {
            // 강화 선택 자체가 이미 게임을 정지시키는 최상위 모달이므로 그 위에 일시정지를 열지 않는다.
            if (_isPaused || _runFinished || _upgradeController.IsPresenting) return;
            _isPaused = true;
            Time.timeScale = 0f;
            PauseChanged?.Invoke(true);
        }

        /// <summary>게임 시간을 정상화하고 일시정지 화면을 닫는다.</summary>
        public void Resume()
        {
            if (!_isPaused || _runFinished) return;
            _isPaused = false;
            // 같은 프레임에 강화 선택이 열린 경우에도 선택이 끝나기 전에는 시간을 재개하지 않는다.
            Time.timeScale = _upgradeController.IsPresenting ? 0f : 1f;
            PauseChanged?.Invoke(false);
        }

        /// <summary>현재 런을 처음부터 다시 시작한다.</summary>
        public void RestartRun()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(_gameplaySceneName);
        }

        /// <summary>시간 배율을 복구한 뒤 메인 메뉴로 돌아간다.</summary>
        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(_mainMenuSceneName);
        }

        private void HandleRunFinished(bool victory)
        {
            _runFinished = true;
            _isPaused = false;
            PauseChanged?.Invoke(false);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
