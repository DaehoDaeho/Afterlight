using Afterlight.Combat;
using Afterlight.Core;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 장면별 BGM과 주요 게임 이벤트 효과음을 재생하는 영속 오디오 서비스다.
    /// AudioMixer 그룹으로 출력 경로를 분리하고 저장된 채널 볼륨을 즉시 반영한다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class GameAudioController : MonoBehaviour
    {
        [SerializeField] private AudioMixerGroup _musicGroup;
        [SerializeField] private AudioMixerGroup _effectsGroup;
        [SerializeField] private AudioMixerGroup _uiGroup;
        [SerializeField] private AudioClip _menuMusic;
        [SerializeField] private AudioClip _gameplayMusic;
        [SerializeField] private AudioClip _bossMusic;
        [SerializeField] private AudioClip _victoryClip;
        [SerializeField] private AudioClip _defeatClip;
        [SerializeField] private AudioClip _levelUpClip;
        [SerializeField] private AudioClip _enemyDefeatedClip;
        [SerializeField] private AudioClip _playerHitClip;
        [SerializeField] private AudioClip _experienceCollectedClip;
        [SerializeField] private AudioClip _healthCollectedClip;
        [SerializeField] private AudioClip _uiClickClip;
        [SerializeField, Range(0f, 1f)] private float _musicBaseVolume = 0.65f;
        [SerializeField, Range(0f, 1f)] private float _effectsBaseVolume = 1f;
        [SerializeField, Range(0f, 2f)] private float _uiClickVolumeScale = 1f;
        [SerializeField, Range(0.35f, 1f)] private float _signatureDuckMultiplier = 0.64f;
        [SerializeField, Min(0.01f)] private float _duckAttackDuration = 0.025f;
        [SerializeField, Min(0.05f)] private float _duckReleaseDuration = 0.24f;

        private AudioSource _musicSource;
        private AudioSource _criticalEffectsSource;
        private AudioSource _repeatEffectsSource;
        private AudioSource _pickupEffectsSource;
        private AudioSource _uiSource;
        private RunEncounterDirector _runDirector;
        private PlayerProgression _progression;
        private PlayerActor _player;
        private EnemyPool _enemyPool;
        private GameHapticFeedback _hapticFeedback;
        private float _lastEnemySoundTime = -10f;
        private float _lastExperienceSoundTime = -10f;
        private float _lastKnownPlayerHealth;
        private float _savedMusicVolume;
        private float _currentMusicDuck = 1f;
        private float _requestedMusicDuck = 1f;
        private float _duckUntil;

        public static GameAudioController Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            // Unity의 숫자가 작을수록 음성 우선순위가 높다. 중요 이벤트와 UI를 반복 적중음보다
            // 먼저 보존해 32개 실제 음성 예산이 찼을 때도 게임에 필요한 신호가 잘리지 않게 한다.
            _musicSource = ConfigureSource(GetComponent<AudioSource>(), _musicGroup, true, 8);
            _criticalEffectsSource = ConfigureSource(
                gameObject.AddComponent<AudioSource>(), _effectsGroup, false, 28);
            _repeatEffectsSource = ConfigureSource(
                gameObject.AddComponent<AudioSource>(), _effectsGroup, false, 144);
            _pickupEffectsSource = ConfigureSource(
                gameObject.AddComponent<AudioSource>(), _effectsGroup, false, 92);
            _uiSource = ConfigureSource(gameObject.AddComponent<AudioSource>(), _uiGroup, false, 16);
            _savedMusicVolume = _musicBaseVolume;
            // 오디오와 촉각 피드백은 같은 영속 게임 이벤트 경로를 공유하지만,
            // 기기 진동 구현은 별도 서비스에 맡겨 각 책임과 플랫폼 분기를 분리한다.
            _hapticFeedback = GetComponent<GameHapticFeedback>();
            if (_hapticFeedback == null) _hapticFeedback = gameObject.AddComponent<GameHapticFeedback>();
            PrepareEffectClips();
            ExperienceCellActor.ExperienceCollected += HandleExperienceCollected;
            HealthPickupActor.HealthCollected += HandleHealthCollected;
            AudioPrioritySignal.SignatureEffectStarted += HandleSignatureEffectStarted;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            if (GamePersistenceController.Instance != null)
                GamePersistenceController.Instance.DataChanged += ApplySavedVolumes;
            ApplySavedVolumes();
            ConfigureScene(SceneManager.GetActiveScene());
        }

        /// <summary>UGUI 버튼이 선택되었을 때 짧은 UI 효과음을 재생한다.</summary>
        public void PlayUiClick()
        {
            // 원본 무료 UI 클립은 피크가 낮으므로 전투 효과음 속에서도 명확히 들리는 배율을 적용한다.
            if (_uiClickClip != null) _uiSource.PlayOneShot(_uiClickClip, _uiClickVolumeScale);
        }

        /// <summary>UI 클릭음 가독성 회귀 테스트가 현재 재생 배율을 확인한다.</summary>
        public float UiClickVolumeScale => _uiClickVolumeScale;

        private static AudioSource ConfigureSource(
            AudioSource source, AudioMixerGroup group, bool loop, int priority)
        {
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;
            source.priority = Mathf.Clamp(priority, 0, 256);
            return source;
        }

        /// <summary>
        /// 중요 전투음이 시작된 짧은 구간만 BGM을 빠르게 낮추고 부드럽게 복원한다.
        /// Time.timeScale이 0인 업그레이드·일시정지 UI에서도 복원이 멈추지 않도록 비스케일 시간을 쓴다.
        /// </summary>
        private void Update()
        {
            if (_musicSource == null) return;
            var isDucking = Time.unscaledTime < _duckUntil;
            var target = isDucking ? _requestedMusicDuck : 1f;
            var duration = target < _currentMusicDuck ? _duckAttackDuration : _duckReleaseDuration;
            var speed = 1f / Mathf.Max(0.001f, duration);
            _currentMusicDuck = Mathf.MoveTowards(
                _currentMusicDuck, target, Time.unscaledDeltaTime * speed);
            _musicSource.volume = _savedMusicVolume * _currentMusicDuck;
            if (!isDucking && Mathf.Approximately(_currentMusicDuck, 1f))
                _requestedMusicDuck = 1f;
        }

        /// <summary>
        /// 모바일과 에디터에서 첫 재생이 누락되지 않도록 짧은 효과음의 오디오 데이터를 미리 준비한다.
        /// 임포터의 Preload Audio Data 설정에 의존하지 않으므로 씬 진입 직후 발생하는 피격·레벨업도 안정적으로 출력된다.
        /// </summary>
        private void PrepareEffectClips()
        {
            foreach (var clip in new[]
                     {
                         _victoryClip, _defeatClip, _levelUpClip,
                         _enemyDefeatedClip, _playerHitClip,
                         _experienceCollectedClip, _healthCollectedClip, _uiClickClip
                     })
            {
                if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
                    clip.LoadAudioData();
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => ConfigureScene(scene);

        private void ConfigureScene(Scene scene)
        {
            // 이 컨트롤러는 DontDestroyOnLoad로 유지되므로 PlayOneShot으로 재생 중인 소리도
            // 명시적으로 정지하지 않으면 다음 씬까지 이어질 수 있다. 새 씬의 오디오를 구성하기 전에
            // 이전 씬에서 시작된 효과음과 UI 클릭음을 항상 제거한다.
            StopTransientAudio();
            DetachSceneEvents();
            if (scene.name == "MainMenu")
            {
                PlayMusic(_menuMusic);
                return;
            }

            if (scene.name != "Gameplay") return;
            _runDirector = FindFirstObjectByType<RunEncounterDirector>();
            _progression = FindFirstObjectByType<PlayerProgression>();
            _player = FindFirstObjectByType<PlayerActor>();
            _enemyPool = FindFirstObjectByType<EnemyPool>();
            if (_runDirector != null)
            {
                _runDirector.BossSpawned += HandleBossSpawned;
                _runDirector.RunFinished += HandleRunFinished;
            }
            if (_progression != null) _progression.LevelGained += HandleLevelGained;
            if (_player != null)
            {
                _lastKnownPlayerHealth = _player.MaximumHealth;
                _player.HealthChanged += HandlePlayerHealthChanged;
            }
            if (_enemyPool != null) _enemyPool.EnemyKilled += HandleEnemyKilled;
            ApplySavedVolumes();
            PlayMusic(_gameplayMusic);
        }

        private void PlayMusic(AudioClip clip)
        {
            if (clip == null || _musicSource.clip == clip && _musicSource.isPlaying) return;
            _musicSource.Stop();
            _musicSource.clip = clip;
            if (clip != null) _musicSource.Play();
        }

        /// <summary>
        /// 씬과 의미적으로 연결된 일회성 효과음 및 UI 소리를 즉시 정지한다.
        /// BGM은 PlayMusic이 목적지 씬의 곡으로 교체하며, 같은 Gameplay 씬 재시작에서는 자연스럽게 유지한다.
        /// </summary>
        private void StopTransientAudio()
        {
            if (_criticalEffectsSource != null) _criticalEffectsSource.Stop();
            if (_repeatEffectsSource != null) _repeatEffectsSource.Stop();
            if (_pickupEffectsSource != null) _pickupEffectsSource.Stop();
            if (_uiSource != null) _uiSource.Stop();
            _duckUntil = 0f;
            _requestedMusicDuck = 1f;
            _currentMusicDuck = 1f;
            _lastEnemySoundTime = -10f;
            _lastExperienceSoundTime = -10f;
        }

#if UNITY_EDITOR
        private string _lastEffectNameForTests = string.Empty;
        private int _healthEffectRequestCountForTests;
        /// <summary>PlayMode 회귀 테스트가 영구 오디오 채널의 재생 상태를 관찰할 수 있게 한다.</summary>
        public bool IsEffectsChannelPlayingForTests =>
            _criticalEffectsSource != null && _criticalEffectsSource.isPlaying ||
            _repeatEffectsSource != null && _repeatEffectsSource.isPlaying ||
            _pickupEffectsSource != null && _pickupEffectsSource.isPlaying;
        /// <summary>PlayMode 회귀 테스트가 UI 오디오 채널의 재생 상태를 관찰할 수 있게 한다.</summary>
        public bool IsUiChannelPlayingForTests => _uiSource != null && _uiSource.isPlaying;
        /// <summary>PlayMode 회귀 테스트가 현재 배경음 이름을 확인할 수 있게 한다.</summary>
        public string CurrentMusicNameForTests => _musicSource != null && _musicSource.clip != null
            ? _musicSource.clip.name : string.Empty;
        /// <summary>PlayMode 회귀 테스트가 가장 최근에 요청된 효과음 클립을 확인한다.</summary>
        public string LastEffectNameForTests => _lastEffectNameForTests;
        /// <summary>최대 체력 획득을 포함해 회복음 요청이 누락되지 않았는지 확인한다.</summary>
        public int HealthEffectRequestCountForTests => _healthEffectRequestCountForTests;
        /// <summary>전용 고음량 UI 클릭음이 씬에 직렬화됐는지 확인한다.</summary>
        public string UiClickClipNameForTests => _uiClickClip != null ? _uiClickClip.name : string.Empty;
        /// <summary>중요 이벤트 채널이 반복 이벤트 채널보다 높은 우선순위인지 확인한다.</summary>
        public int CriticalEffectsPriorityForTests => _criticalEffectsSource != null
            ? _criticalEffectsSource.priority : 256;
        /// <summary>반복 이벤트 채널의 설정된 음성 우선순위를 확인한다.</summary>
        public int RepeatEffectsPriorityForTests => _repeatEffectsSource != null
            ? _repeatEffectsSource.priority : -1;
        /// <summary>현재 중요 효과음으로 인해 적용 중인 BGM 배율을 확인한다.</summary>
        public float CurrentMusicDuckForTests => _currentMusicDuck;
        /// <summary>PlayMode 테스트가 실제 덕킹 경로를 동일하게 요청한다.</summary>
        public void RequestSignatureDuckForTests(float holdDuration = 0.2f) =>
            HandleSignatureEffectStarted(holdDuration, _signatureDuckMultiplier);
#endif

        private void HandleBossSpawned(EnemyActor boss)
        {
            PlayMusic(_bossMusic);
            _hapticFeedback.Play(HapticFeedbackKind.BossWarning);
        }

        private void HandleRunFinished(bool victory)
        {
            _musicSource.Stop();
            var clip = victory ? _victoryClip : _defeatClip;
            if (clip != null) _criticalEffectsSource.PlayOneShot(clip, 1f);
        }

        private void HandleLevelGained(int level)
        {
            if (_levelUpClip == null) return;
            HandleSignatureEffectStarted(0.3f, 0.58f);
            _criticalEffectsSource.PlayOneShot(_levelUpClip, 1f);
        }

        private void HandleEnemyKilled(EnemyKind kind)
        {
            if (_enemyDefeatedClip == null || Time.unscaledTime - _lastEnemySoundTime < 0.08f) return;
            _lastEnemySoundTime = Time.unscaledTime;
            _repeatEffectsSource.PlayOneShot(
                _enemyDefeatedClip, kind == EnemyKind.RootNetworkCore ? 1f : 0.55f);
        }

        private void HandlePlayerHealthChanged(float current, float maximum)
        {
            if (current < _lastKnownPlayerHealth && _playerHitClip != null)
            {
                HandleSignatureEffectStarted(0.16f, 0.7f);
                _criticalEffectsSource.PlayOneShot(_playerHitClip, 0.95f);
            }
            if (current < _lastKnownPlayerHealth)
            {
                _hapticFeedback.Play(current <= 0f
                    ? HapticFeedbackKind.PlayerDied
                    : HapticFeedbackKind.PlayerDamaged);
            }
            _lastKnownPlayerHealth = current;
        }

        /// <summary>
        /// 짧은 간격으로 여러 구슬을 흡수할 때 효과음이 중첩되지 않도록 한 번으로 묶어 조용히 재생한다.
        /// 낮은 재생 배율은 전투음과 음악을 방해하지 않으면서 획득 사실만 전달한다.
        /// </summary>
        private void HandleExperienceCollected()
        {
            if (_experienceCollectedClip == null ||
                Time.unscaledTime - _lastExperienceSoundTime < 0.09f)
                return;
            _lastExperienceSoundTime = Time.unscaledTime;
            _pickupEffectsSource.PlayOneShot(_experienceCollectedClip, 0.3f);
        }

        /// <summary>회복 성공을 부드러운 단일 효과음으로 전달해 전투음을 방해하지 않게 한다.</summary>
        private void HandleHealthCollected()
        {
            if (_healthCollectedClip == null) return;
#if UNITY_EDITOR
            _lastEffectNameForTests = _healthCollectedClip.name;
            _healthEffectRequestCountForTests++;
#endif
            // 경험치 획득음과 동일한 체감 레벨로 맞춰 반복 획득 피드백이 튀지 않게 한다.
            _pickupEffectsSource.PlayOneShot(_healthCollectedClip, 0.32f);
        }

        /// <summary>
        /// 여러 중요음이 연달아 요청되면 종료 시간을 연장하고, 그중 가장 강한 덕킹 배율을 유지한다.
        /// BGM만 낮추므로 플레이어 피격·UI·무기 효과음끼리의 상대 음량은 변하지 않는다.
        /// </summary>
        private void HandleSignatureEffectStarted(float holdDuration, float musicMultiplier)
        {
            _duckUntil = Mathf.Max(_duckUntil, Time.unscaledTime + Mathf.Max(0.05f, holdDuration));
            _requestedMusicDuck = Mathf.Min(
                _requestedMusicDuck, Mathf.Min(_signatureDuckMultiplier, musicMultiplier));
        }

        private void ApplySavedVolumes()
        {
            var persistence = GamePersistenceController.Instance;
            if (persistence == null || persistence.Data == null) return;
            _savedMusicVolume = _musicBaseVolume * persistence.Data.Settings.MusicVolume;
            _musicSource.volume = _savedMusicVolume * _currentMusicDuck;
            _criticalEffectsSource.volume = _effectsBaseVolume * persistence.Data.Settings.EffectsVolume;
            _repeatEffectsSource.volume = _effectsBaseVolume * persistence.Data.Settings.EffectsVolume;
            _pickupEffectsSource.volume = _effectsBaseVolume * persistence.Data.Settings.EffectsVolume;
            _uiSource.volume = persistence.Data.Settings.EffectsVolume;
            foreach (var source in FindObjectsByType<AudioSource>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (source != _criticalEffectsSource && source != _repeatEffectsSource &&
                    source != _pickupEffectsSource && source.outputAudioMixerGroup == _effectsGroup)
                    source.volume = persistence.Data.Settings.EffectsVolume;
            }
        }

        private void DetachSceneEvents()
        {
            if (_runDirector != null)
            {
                _runDirector.BossSpawned -= HandleBossSpawned;
                _runDirector.RunFinished -= HandleRunFinished;
            }
            if (_progression != null) _progression.LevelGained -= HandleLevelGained;
            if (_player != null) _player.HealthChanged -= HandlePlayerHealthChanged;
            if (_enemyPool != null) _enemyPool.EnemyKilled -= HandleEnemyKilled;
            _runDirector = null;
            _progression = null;
            _player = null;
            _enemyPool = null;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            ExperienceCellActor.ExperienceCollected -= HandleExperienceCollected;
            HealthPickupActor.HealthCollected -= HandleHealthCollected;
            AudioPrioritySignal.SignatureEffectStarted -= HandleSignatureEffectStarted;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (GamePersistenceController.Instance != null)
                GamePersistenceController.Instance.DataChanged -= ApplySavedVolumes;
            DetachSceneEvents();
            Instance = null;
        }
    }
}
