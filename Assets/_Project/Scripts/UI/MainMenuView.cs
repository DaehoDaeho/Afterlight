using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>메인 메뉴 UGUI 버튼을 게임 시작 및 종료 동작에 연결한다.</summary>
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private MainMenuController _controller;
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _quitButton;

        private void OnEnable()
        {
            _startButton.onClick.AddListener(_controller.StartGame);
            _quitButton.onClick.AddListener(_controller.QuitGame);
            _startButton.Select();
        }

        private void OnDisable()
        {
            _startButton.onClick.RemoveListener(_controller.StartGame);
            _quitButton.onClick.RemoveListener(_controller.QuitGame);
        }
    }
}
