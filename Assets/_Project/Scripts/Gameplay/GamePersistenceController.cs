using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 장면 사이에서 유지되는 설정 및 플레이 기록 서비스다.
    /// 저장소 생성, 런 결과 구독, 런타임 설정 적용을 한 지점에서 조정한다.
    /// </summary>
    public sealed class GamePersistenceController : MonoBehaviour
    {
        private const string SaveFileName = "afterlight-save-v1.json";
        private IGameSaveRepository _repository;
        private RunEncounterDirector _runDirector;
        private static bool _tutorialReplayRequested;

        public static GamePersistenceController Instance { get; private set; }
#if UNITY_EDITOR
        /// <summary>PlayMode 테스트가 실제 사용자 저장 파일을 수정하지 않도록 하는 에디터 전용 스위치다.</summary>
        public static bool SuppressDiskWritesForTests { get; set; }
#endif
        public event Action DataChanged;
        public GameSaveData Data { get; private set; }
        public bool TutorialCompleted => Data?.Profile?.TutorialCompleted == true;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            _repository = new JsonGameSaveRepository(
                Path.Combine(Application.persistentDataPath, SaveFileName));
            Data = _repository.Load();
            ApplySettings();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            AttachRunDirector();
        }

        /// <summary>UGUI에서 전달된 설정을 저장하고 즉시 런타임에 적용한다.</summary>
        public void UpdateSettings(
            float master, float music, float effects, bool vibration, int targetFrameRate,
            GameLanguage language)
        {
            Data.Settings.MasterVolume = master;
            Data.Settings.MusicVolume = music;
            Data.Settings.EffectsVolume = effects;
            Data.Settings.VibrationEnabled = vibration;
            Data.Settings.TargetFrameRate = targetFrameRate;
            Data.Settings.Language = language;
            Data.Sanitize();
            ApplySettings();
            SaveAndNotify();
        }

        /// <summary>설정 화면에서 다음 Gameplay 진입 한 번에 튜토리얼을 다시 표시하도록 예약한다.</summary>
        public void RequestTutorialReplay()
        {
            _tutorialReplayRequested = true;
            DataChanged?.Invoke();
        }

        /// <summary>예약된 튜토리얼 다시 보기 요청을 한 번만 소비한다.</summary>
        public bool ConsumeTutorialReplayRequest()
        {
            var requested = _tutorialReplayRequested;
            _tutorialReplayRequested = false;
            return requested;
        }

        /// <summary>최초 튜토리얼을 완료한 상태를 로컬 저장 파일에 기록한다.</summary>
        public void MarkTutorialCompleted()
        {
            if (Data.Profile.TutorialCompleted) return;
            Data.Profile.TutorialCompleted = true;
            SaveAndNotify();
        }

        private void ApplySettings()
        {
            AudioListener.volume = Data.Settings.MasterVolume;
            Application.targetFrameRate = Data.Settings.TargetFrameRate;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            GameLocalization.SetLanguage(Data.Settings.Language);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            AttachRunDirector();
        }

        private void AttachRunDirector()
        {
            if (_runDirector != null) _runDirector.RunFinished -= HandleRunFinished;
            _runDirector = FindFirstObjectByType<RunEncounterDirector>();
            if (_runDirector != null) _runDirector.RunFinished += HandleRunFinished;
        }

        private void HandleRunFinished(bool victory)
        {
            Data.Profile.RecordRun(
                victory,
                _runDirector.ElapsedTime,
                _runDirector.DefeatedEnemies,
                _runDirector.FinalLevel,
                _runDirector.DiscoveredEnemyMask);
            SaveAndNotify();
        }

        private void SaveAndNotify()
        {
            try
            {
#if UNITY_EDITOR
                if (SuppressDiskWritesForTests)
                {
                    DataChanged?.Invoke();
                    return;
                }
#endif
                _repository.Save(Data);
                DataChanged?.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogError($"Save data could not be written. {exception.Message}");
            }
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_runDirector != null) _runDirector.RunFinished -= HandleRunFinished;
            Instance = null;
        }
    }
}
