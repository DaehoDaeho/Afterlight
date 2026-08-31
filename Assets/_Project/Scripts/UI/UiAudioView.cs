using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>현재 Canvas의 UGUI 버튼을 공통 UI 클릭 사운드에 연결한다.</summary>
    public sealed class UiAudioView : MonoBehaviour
    {
        [SerializeField] private Button[] _buttons;

        private void OnEnable()
        {
            foreach (var button in _buttons)
                if (button != null) button.onClick.AddListener(PlayClick);
        }

        private void OnDisable()
        {
            foreach (var button in _buttons)
                if (button != null) button.onClick.RemoveListener(PlayClick);
        }

        private static void PlayClick()
        {
            GameAudioController.Instance?.PlayUiClick();
        }
    }
}
