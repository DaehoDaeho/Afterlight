using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>개발 테스트 런의 시작 상태를 식별한다.</summary>
    public enum DevelopmentRunPreset
    {
        Standard,
        Elite,
        Boss
    }

    /// <summary>장면 재시작 사이에 개발 프리셋과 자동 반복 설정만 유지한다.</summary>
    public static class DevelopmentRunSession
    {
        public static DevelopmentRunPreset SelectedPreset { get; set; } = DevelopmentRunPreset.Standard;
        public static bool AutoRestartEnabled { get; set; }

        /// <summary>프리셋이 적용할 강화 순서를 반환한다. 해금이 선행되어 의존 강화가 유효하다.</summary>
        public static IReadOnlyList<UpgradeKind> GetBuild(DevelopmentRunPreset preset)
        {
            if (preset == DevelopmentRunPreset.Elite)
            {
                return new[]
                {
                    UpgradeKind.PulseDamage, UpgradeKind.PulseDamage,
                    UpgradeKind.PulseCooling, UpgradeKind.PulseCooling,
                    UpgradeKind.PulseProjectile,
                    UpgradeKind.OrbitUnlock, UpgradeKind.OrbitDamage,
                    UpgradeKind.OrbitDamage, UpgradeKind.OrbitBlade,
                    UpgradeKind.ArcUnlock, UpgradeKind.ArcDamage
                };
            }
            if (preset == DevelopmentRunPreset.Boss)
            {
                return new[]
                {
                    UpgradeKind.PulseDamage, UpgradeKind.PulseDamage,
                    UpgradeKind.PulseCooling, UpgradeKind.PulseCooling,
                    UpgradeKind.PulseProjectile,
                    UpgradeKind.OrbitUnlock, UpgradeKind.OrbitDamage,
                    UpgradeKind.OrbitDamage, UpgradeKind.OrbitBlade, UpgradeKind.OrbitSpeed,
                    UpgradeKind.ArcUnlock, UpgradeKind.ArcDamage, UpgradeKind.ArcDamage,
                    UpgradeKind.ArcCooling, UpgradeKind.ArcShock,
                    UpgradeKind.MineUnlock, UpgradeKind.MineDamage, UpgradeKind.MineOverheat
                };
            }
            return Array.Empty<UpgradeKind>();
        }
    }

    /// <summary>
    /// 개발 빌드의 배속, 테스트 프리셋과 반복 재시작을 관리한다.
    /// 릴리스 빌드에서는 스스로 비활성화되어 게임 규칙에 접근하지 않는다.
    /// </summary>
    public sealed class DevelopmentDebugController : MonoBehaviour
    {
        [SerializeField] private RunEncounterDirector _encounterDirector;
        [SerializeField] private EnemySpawnDirector _spawnDirector;
        [SerializeField] private PlayerUpgradeController _upgradeController;
        [SerializeField] private GameFlowController _gameFlow;
        [SerializeField, Min(0.1f)] private float _autoRestartDelay = 1f;

        private Coroutine _restartRoutine;

        public event Action<DevelopmentRunPreset, bool> ConfigurationChanged;
        public float SelectedTimeScale { get; private set; } = 1f;
        public DevelopmentRunPreset SelectedPreset => DevelopmentRunSession.SelectedPreset;
        public bool AutoRestartEnabled => DevelopmentRunSession.AutoRestartEnabled;

        private void Awake()
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            gameObject.SetActive(false);
#endif
        }

        private void OnEnable()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _encounterDirector.RunFinished += HandleRunFinished;
#endif
        }

        private void Start()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ApplySelectedPreset();
            ConfigurationChanged?.Invoke(SelectedPreset, AutoRestartEnabled);
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_encounterDirector != null) _encounterDirector.RunFinished -= HandleRunFinished;
#endif
        }

        public void SetTimeScale(float value)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            SelectedTimeScale = Mathf.Clamp(value, 1f, 4f);
            Time.timeScale = SelectedTimeScale;
#endif
        }

        /// <summary>선택한 프리셋으로 깨끗한 Gameplay 장면을 다시 시작한다.</summary>
        public void SelectPreset(DevelopmentRunPreset preset)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DevelopmentRunSession.SelectedPreset = preset;
            Time.timeScale = 1f;
            _gameFlow.RestartRun();
#endif
        }

        /// <summary>런 종료 후 같은 프리셋을 반복할지 전환한다.</summary>
        public void ToggleAutoRestart()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DevelopmentRunSession.AutoRestartEnabled = !DevelopmentRunSession.AutoRestartEnabled;
            ConfigurationChanged?.Invoke(SelectedPreset, AutoRestartEnabled);
#endif
        }

        private void ApplySelectedPreset()
        {
            foreach (var kind in DevelopmentRunSession.GetBuild(SelectedPreset))
            {
                _upgradeController.DebugApplyUpgrade(kind);
            }
            if (SelectedPreset == DevelopmentRunPreset.Elite) JumpTo(329.5f);
            if (SelectedPreset == DevelopmentRunPreset.Boss) JumpTo(419.5f);
        }

        private void JumpTo(float elapsed)
        {
            _encounterDirector.DebugSetElapsedTime(elapsed);
            _spawnDirector.DebugSetElapsedTime(elapsed);
        }

        private void HandleRunFinished(bool victory)
        {
            if (!AutoRestartEnabled || _restartRoutine != null) return;
            _restartRoutine = StartCoroutine(RestartAfterDelay());
        }

        private IEnumerator RestartAfterDelay()
        {
            yield return new WaitForSecondsRealtime(_autoRestartDelay);
            Time.timeScale = 1f;
            _gameFlow.RestartRun();
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Time.timeScale > 1f) Time.timeScale = 1f;
#endif
        }
    }
}
