using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 메인 메뉴에서 게임 시작과 애플리케이션 종료를 담당한다.
    /// 장면 이름을 직렬화하여 화면 표현과 장면 전환 책임을 분리한다.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string _gameplaySceneName = "Gameplay";

        /// <summary>시간 배율을 초기화한 뒤 새 게임 장면을 연다.</summary>
        public void StartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(_gameplaySceneName);
        }

        /// <summary>플랫폼에 맞게 게임을 종료한다.</summary>
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
