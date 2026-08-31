using System;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>튜토리얼 한 단계의 제목과 설명을 전달하는 읽기 전용 데이터다.</summary>
    public readonly struct TutorialStepData
    {
        public TutorialStepData(string title, string description)
        {
            Title = title;
            Description = description;
        }

        public string Title { get; }
        public string Description { get; }
    }

    /// <summary>
    /// 최초 실행과 다시 보기 요청을 판정하고 튜토리얼 단계 및 시간 정지를 관리한다.
    /// 화면 표현은 UGUI 뷰에 이벤트로 위임한다.
    /// </summary>
    public sealed class FirstRunTutorialController : MonoBehaviour
    {
#if UNITY_EDITOR
        /// <summary>자동 PlayMode 테스트가 튜토리얼 정지 화면에 막히지 않도록 하는 스위치다.</summary>
        public static bool SuppressForTests { get; set; }
#endif
        private const int TutorialStepCount = 4;

        private int _stepIndex;
        private bool _isOpen;

        public event Action<TutorialStepData, int, int> StepChanged;
        public event Action TutorialOpened;
        public event Action TutorialClosed;

        public bool IsOpen => _isOpen;
        public int StepIndex => _stepIndex;
        public static int StepCount => TutorialStepCount;

        private void Start()
        {
#if UNITY_EDITOR
            if (SuppressForTests) return;
#endif
            var persistence = GamePersistenceController.Instance;
            if (persistence == null) return;
            var replayRequested = persistence.ConsumeTutorialReplayRequest();
            if (!persistence.TutorialCompleted || replayRequested) Open();
        }

        /// <summary>첫 단계부터 튜토리얼을 열고 게임 시간을 정지한다.</summary>
        public void Open()
        {
            if (_isOpen) return;
            _isOpen = true;
            _stepIndex = 0;
            Time.timeScale = 0f;
            TutorialOpened?.Invoke();
            PublishStep();
        }

        /// <summary>다음 단계로 이동하며 마지막 단계에서는 튜토리얼을 완료한다.</summary>
        public void Next()
        {
            if (!_isOpen) return;
            if (_stepIndex >= TutorialStepCount - 1)
            {
                Complete();
                return;
            }
            _stepIndex++;
            PublishStep();
        }

        /// <summary>현재 단계와 관계없이 완료 상태를 저장하고 게임을 시작한다.</summary>
        public void Skip() => Complete();

        private void PublishStep() => StepChanged?.Invoke(
            new TutorialStepData(GameLocalization.TutorialTitle(_stepIndex), GameLocalization.TutorialDescription(_stepIndex)),
            _stepIndex, TutorialStepCount);

        private void Complete()
        {
            if (!_isOpen) return;
            _isOpen = false;
            GamePersistenceController.Instance?.MarkTutorialCompleted();
            Time.timeScale = 1f;
            TutorialClosed?.Invoke();
        }

        private void OnDestroy()
        {
            if (_isOpen) Time.timeScale = 1f;
        }
    }
}
