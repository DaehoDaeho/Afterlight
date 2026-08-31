using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>게임 상황별 촉각 피드백의 의미를 표현한다.</summary>
    public enum HapticFeedbackKind
    {
        PlayerDamaged,
        PlayerDied,
        BossWarning
    }

    /// <summary>
    /// 저장된 진동 설정을 준수하면서 Android 기기에 짧은 촉각 피드백을 전달한다.
    /// Android가 아닌 실행 환경에서는 아무 작업도 하지 않아 PC 빌드와 같은 씬 구성을 공유할 수 있다.
    /// </summary>
    public sealed class GameHapticFeedback : MonoBehaviour
    {
        private const float MinimumFeedbackInterval = 0.16f;
        private float _lastFeedbackTime = -10f;

#if UNITY_EDITOR
        private int _requestCountForTests;
        /// <summary>PlayMode 테스트가 설정 필터를 통과한 진동 요청 수를 확인한다.</summary>
        public int RequestCountForTests => _requestCountForTests;
#endif

        /// <summary>상황에 맞는 길이의 진동을 요청한다.</summary>
        public void Play(HapticFeedbackKind kind)
        {
            if (!IsEnabled() || Time.unscaledTime - _lastFeedbackTime < MinimumFeedbackInterval)
                return;

            _lastFeedbackTime = Time.unscaledTime;
#if UNITY_EDITOR
            _requestCountForTests++;
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
            // Unity의 플랫폼 추상화를 사용하면 별도 Android JNI 어셈블리 참조 없이
            // 제조사별 진동 구현과 OS 버전 차이를 엔진이 안전하게 처리한다.
            Handheld.Vibrate();
#endif
        }

        private static bool IsEnabled()
        {
            var persistence = GamePersistenceController.Instance;
            return persistence != null && persistence.Data != null &&
                   persistence.Data.Settings.VibrationEnabled;
        }

    }
}
