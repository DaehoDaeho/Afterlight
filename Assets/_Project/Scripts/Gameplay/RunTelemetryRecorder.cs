using System;
using System.Collections.Generic;
using System.IO;
using Afterlight.Combat;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 런타임 이벤트를 구독해 한 런의 밸런스 리포트를 구성한다.
    /// 기록은 로컬 저장소에만 위임하며 게임 규칙이나 결과 판정에는 관여하지 않는다.
    /// </summary>
    public sealed class RunTelemetryRecorder : MonoBehaviour
    {
#if UNITY_EDITOR
        /// <summary>PlayMode 테스트가 개발자의 실제 텔레메트리 폴더를 수정하지 않도록 한다.</summary>
        public static bool SuppressDiskWritesForTests { get; set; }
#endif
        [SerializeField] private RunEncounterDirector _runDirector;
        [SerializeField] private PlayerActor _player;
        [SerializeField] private PlayerProgression _progression;
        [SerializeField] private PlayerUpgradeController _upgradeController;
        [SerializeField] private EnemyPool _enemyPool;

        private readonly Dictionary<EnemyKind, int> _killsByEnemy = new();
        private readonly Dictionary<string, float> _damageByWeapon = new();
        private RunTelemetryReport _report;
        private IRunTelemetryRepository _repository;
        private bool _saved;

        /// <summary>런 리포트 계산이 끝난 직후 로컬 개발 UI와 분석 시스템에 전달한다.</summary>
        public event Action<RunTelemetryReport> ReportCompleted;

        /// <summary>마지막으로 저장된 리포트 경로다. 저장 전에는 빈 문자열이다.</summary>
        public string LastSavedPath { get; private set; } = string.Empty;

        /// <summary>현재 런의 리포트다. 런 종료 전에는 계속 작성 중인 상태다.</summary>
        public RunTelemetryReport CurrentReport => _report;

        /// <summary>런 종료 지표 계산이 끝났는지 나타낸다.</summary>
        public bool HasCompletedReport => _saved;

        private void Awake()
        {
            _repository = new JsonRunTelemetryRepository(
                Path.Combine(Application.persistentDataPath, "Telemetry"));
            _report = new RunTelemetryReport
            {
                SessionId = Guid.NewGuid().ToString("N"),
                StartedAtUtc = DateTime.UtcNow.ToString("O")
            };
            RecordLevel(_progression != null ? _progression.Level : 1);
        }

        private void OnEnable()
        {
            if (_progression != null) _progression.LevelGained += RecordLevel;
            if (_upgradeController != null) _upgradeController.UpgradeSelected += RecordUpgrade;
            if (_enemyPool != null) _enemyPool.EnemyKilled += RecordKill;
            if (_enemyPool != null) _enemyPool.EnemyDamaged += RecordWeaponDamage;
            if (_player != null) _player.Damaged += RecordDamage;
            if (_runDirector != null) _runDirector.RunFinished += CompleteRun;
        }

        private void OnDisable()
        {
            if (_progression != null) _progression.LevelGained -= RecordLevel;
            if (_upgradeController != null) _upgradeController.UpgradeSelected -= RecordUpgrade;
            if (_enemyPool != null) _enemyPool.EnemyKilled -= RecordKill;
            if (_enemyPool != null) _enemyPool.EnemyDamaged -= RecordWeaponDamage;
            if (_player != null) _player.Damaged -= RecordDamage;
            if (_runDirector != null) _runDirector.RunFinished -= CompleteRun;
        }

        private float CurrentRunTime => _runDirector != null ? _runDirector.ElapsedTime : 0f;

        private void RecordLevel(int level) => _report.LevelTimeline.Add(new LevelTelemetryEntry
        {
            Level = level,
            Time = CurrentRunTime
        });

        private void RecordUpgrade(UpgradeKind kind, int rank) =>
            _report.UpgradeTimeline.Add(new UpgradeTelemetryEntry
            {
                Kind = kind.ToString(),
                Rank = rank,
                Time = CurrentRunTime
            });

        private void RecordKill(EnemyKind kind)
        {
            _killsByEnemy.TryGetValue(kind, out var count);
            _killsByEnemy[kind] = count + 1;
        }

        private void RecordDamage(float amount, GameObject source)
        {
            _report.DamageTaken += Mathf.Max(0f, amount);
            _report.FinalDamageSource = DescribeDamageSource(source);
        }

        private void RecordWeaponDamage(
            EnemyActor enemy, float amount, Vector3 position, GameObject source)
        {
            var weapon = DescribeWeapon(source);
            if (weapon == null || amount <= 0f) return;
            _damageByWeapon.TryGetValue(weapon, out var total);
            _damageByWeapon[weapon] = total + amount;
        }

        /// <summary>전투 객체의 컴포넌트로 네 가지 출시 무기를 안정적으로 식별한다.</summary>
        public static string DescribeWeapon(GameObject source)
        {
            if (source == null) return null;
            if (source.TryGetComponent<ProjectileActor>(out _)) return "PULSE";
            if (source.TryGetComponent<OrbitBladeActor>(out _)) return "ORBIT";
            if (source.TryGetComponent<ArcRelayWeapon>(out _)) return "ARC";
            if (source.TryGetComponent<AfterglowMineActor>(out _)) return "MINE";
            if (source.TryGetComponent<FrostCoreActor>(out _)) return "FROST_CORE";
            if (source.TryGetComponent<DeathShardActor>(out _)) return "DEATH_SHARD";
            if (source.TryGetComponent<LightningStormWeapon>(out _)) return "LIGHTNING_STORM";
            return null;
        }

        private static string DescribeDamageSource(GameObject source)
        {
            if (source == null) return "UNKNOWN";
            if (source.TryGetComponent<EnemyActor>(out var enemy)) return enemy.Kind.ToString();
            if (source.TryGetComponent<EnemyProjectileActor>(out _)) return "ENEMY_PROJECTILE";
            return source.name;
        }

        private void CompleteRun(bool victory)
        {
            if (_saved) return;
            _saved = true;
            _report.Victory = victory;
            _report.Duration = CurrentRunTime;
            _report.FinalLevel = _progression != null ? _progression.Level : 1;
            _report.TotalKills = _runDirector != null ? _runDirector.DefeatedEnemies : 0;
            _report.KillsByEnemy.Clear();
            foreach (var pair in _killsByEnemy)
            {
                _report.KillsByEnemy.Add(new EnemyKillTelemetryEntry
                {
                    Kind = pair.Key.ToString(),
                    Count = pair.Value
                });
            }
            _report.DamageByWeapon.Clear();
            foreach (var pair in _damageByWeapon)
            {
                _report.DamageByWeapon.Add(new WeaponDamageTelemetryEntry
                {
                    Weapon = pair.Key,
                    Damage = pair.Value
                });
            }

            ReportCompleted?.Invoke(_report);

            try
            {
#if UNITY_EDITOR
                if (SuppressDiskWritesForTests)
                {
                    return;
                }
#endif
                LastSavedPath = _repository.Save(_report);
                Debug.Log($"AFTERLIGHT_TELEMETRY_SAVED: {LastSavedPath}");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Run telemetry could not be saved. {exception.Message}");
            }
        }
    }
}
