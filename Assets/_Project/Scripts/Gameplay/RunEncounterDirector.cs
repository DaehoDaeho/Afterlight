using System;
using Afterlight.Combat;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 8:00 정예, 13:00 보스와 15:00 제한시간을 관리하여 한 런의 승패를 확정한다.
    /// 일반 웨이브 생성과 분리되어 고정 이벤트의 책임만 가진다.
    /// </summary>
    public sealed class RunEncounterDirector : MonoBehaviour
    {
        [SerializeField] private EnemyPool _enemyPool;
        [SerializeField] private Transform _player;
        [SerializeField] private PlayerActor _playerActor;
        [SerializeField] private PlayerProgression _progression;
        [SerializeField] private EnemyDefinition _eliteDefinition;
        [SerializeField] private EnemyDefinition _bossDefinition;
        [SerializeField, Min(0f)] private float _eliteSpawnTime = 480f;
        [SerializeField, Min(0f)] private float _bossSpawnTime = 780f;
        [SerializeField, Min(0f)] private float _failureTime = 900f;
        [SerializeField, Min(1f)] private float _spawnRadius = 8f;
        [SerializeField, Min(0.1f)] private float _mobileScreenMargin = 1.25f;
        [SerializeField, Min(0.1f)] private float _desktopScreenMargin = 1.35f;

        private bool _eliteSpawned;
        private bool _bossSpawned;
        private bool _isFinished;

        public event Action<float> TimeChanged;
        public event Action<EnemyActor> BossSpawned;
        public event Action<bool> RunFinished;

        public float ElapsedTime { get; private set; }
        public int DefeatedEnemies { get; private set; }
        public int DiscoveredEnemyMask { get; private set; }
        public int FinalLevel => _progression != null ? _progression.Level : 1;

        private void OnEnable()
        {
            _enemyPool.EnemyKilled += HandleEnemyKilled;
            _playerActor.Died += HandlePlayerDied;
        }

        private void OnDisable()
        {
            _enemyPool.EnemyKilled -= HandleEnemyKilled;
            _playerActor.Died -= HandlePlayerDied;
        }

        private void Update()
        {
            if (_isFinished) return;
            ElapsedTime += Time.deltaTime;
            TimeChanged?.Invoke(ElapsedTime);

            if (!_eliteSpawned && ElapsedTime >= _eliteSpawnTime)
            {
                _eliteSpawned = true;
                SpawnFixed(_eliteDefinition, 1f);
            }
            if (!_bossSpawned && ElapsedTime >= _bossSpawnTime)
            {
                _bossSpawned = true;
                var boss = SpawnFixed(_bossDefinition, 1f);
                if (boss != null) BossSpawned?.Invoke(boss);
            }
            if (ElapsedTime >= _failureTime)
            {
                Finish(false);
            }
        }

        private EnemyActor SpawnFixed(EnemyDefinition definition, float healthMultiplier)
        {
            var enemy = _enemyPool.Rent(definition, healthMultiplier, 1f, 1f);
            if (enemy != null)
            {
                enemy.transform.position = PlatformSpawnPositionCalculator.RightOutsideView(
                    Camera.main,
                    _player.position,
                    _spawnRadius,
                    _mobileScreenMargin,
                    _desktopScreenMargin);
            }
            return enemy;
        }

        private void HandleEnemyKilled(EnemyKind kind)
        {
            DefeatedEnemies++;
            DiscoveredEnemyMask |= 1 << (int)kind;
            if (kind == EnemyKind.RootNetworkCore) Finish(true);
        }

        private void HandlePlayerDied() => Finish(false);

        private void Finish(bool victory)
        {
            if (_isFinished) return;
            _isFinished = true;
            Time.timeScale = 0f;
            RunFinished?.Invoke(victory);
        }

        /// <summary>개발 빌드에서 반복 테스트할 시간으로 안전하게 이동한다.</summary>
        public void DebugSetElapsedTime(float elapsed)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_isFinished) return;
            ElapsedTime = Mathf.Clamp(elapsed, 0f, _failureTime - 0.1f);
            TimeChanged?.Invoke(ElapsedTime);
#endif
        }

        private void OnDestroy()
        {
            if (_isFinished) Time.timeScale = 1f;
        }
    }
}
