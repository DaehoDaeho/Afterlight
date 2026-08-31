using System.Collections.Generic;
using Afterlight.Combat;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// WaveSchedule을 읽어 종류별 생성률과 활성 상한을 독립적으로 집행한다.
    /// 각 적은 생성 시점의 체력·피해·속도 배율을 스냅샷으로 받아 웨이브 전환에 흔들리지 않는다.
    /// </summary>
    public sealed class EnemySpawnDirector : MonoBehaviour
    {
        [SerializeField] private EnemyPool _pool;
        [SerializeField] private Transform _player;
        [SerializeField] private WaveSchedule _schedule;
        [SerializeField, Min(1f)] private float _spawnRadius = 8f;
        [SerializeField, Min(0.1f)] private float _mobileScreenMargin = 1.25f;
        [SerializeField, Min(0.1f)] private float _desktopScreenMargin = 1.35f;
        [SerializeField, Min(1)] private int _globalSoftLimit = 320;

        private readonly Dictionary<EnemyDefinition, float> _accumulators = new();
        private float _elapsedTime;

        /// <summary>현재 런의 경과 시간이다. 테스트와 HUD가 읽을 수 있으나 외부에서 변경할 수 없다.</summary>
        public float ElapsedTime => _elapsedTime;

        /// <summary>개발 및 에디터 테스트에서 특정 웨이브 구간을 검증할 시간으로 이동한다.</summary>
        public void DebugSetElapsedTime(float elapsed)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _elapsedTime = Mathf.Max(0f, elapsed);
#endif
        }

        private void Update()
        {
            if (_player == null || _pool == null || _schedule == null)
            {
                return;
            }

            _elapsedTime += Time.deltaTime;
            var segment = _schedule.FindSegment(_elapsedTime);
            if (segment == null)
            {
                return;
            }

            var damageMultiplier = GetDamageMultiplier(_elapsedTime);
            var speedMultiplier = GetSpeedMultiplier(_elapsedTime);
            foreach (var group in segment.Groups)
            {
                ProcessGroup(group, segment.HealthMultiplier, damageMultiplier, speedMultiplier);
            }
        }

        private void ProcessGroup(
            WaveSpawnGroup group,
            float healthMultiplier,
            float damageMultiplier,
            float speedMultiplier)
        {
            if (group.Enemy == null || group.RatePerSecond <= 0f)
            {
                return;
            }

            _accumulators.TryGetValue(group.Enemy, out var accumulator);
            accumulator += group.RatePerSecond * Time.deltaTime;
            while (accumulator >= 1f &&
                   _pool.ActiveCount < _globalSoftLimit &&
                   _pool.GetActiveCount(group.Enemy.Kind) < group.ActiveLimit)
            {
                if (!SpawnOne(group.Enemy, healthMultiplier, damageMultiplier, speedMultiplier))
                {
                    break;
                }

                accumulator -= 1f;
            }

            _accumulators[group.Enemy] = Mathf.Min(accumulator, 2f);
        }

        private bool SpawnOne(
            EnemyDefinition definition,
            float healthMultiplier,
            float damageMultiplier,
            float speedMultiplier)
        {
            var enemy = _pool.Rent(definition, healthMultiplier, damageMultiplier, speedMultiplier);
            if (enemy == null)
            {
                return false;
            }

            enemy.transform.position = PlatformSpawnPositionCalculator.RandomOutsideView(
                Camera.main,
                _player.position,
                _spawnRadius,
                _mobileScreenMargin,
                _desktopScreenMargin);
            return true;
        }

        /// <summary>기획서의 2분 단위 접촉·투사체 피해 배율을 반환한다.</summary>
        public static float GetDamageMultiplier(float elapsed)
        {
            if (elapsed >= 840f) return 1.58f;
            if (elapsed >= 780f) return 1.48f;
            if (elapsed >= 690f) return 1.52f;
            if (elapsed >= 600f) return 1.46f;
            if (elapsed >= 540f) return 1.43f;
            if (elapsed >= 480f) return 1.4f;
            if (elapsed >= 420f) return 1.28f;
            if (elapsed >= 360f) return 1.18f;
            if (elapsed >= 270f) return 1.1f;
            if (elapsed >= 180f) return 1.05f;
            return 1f;
        }

        /// <summary>4분과 6분의 누적 이동 속도 보정을 반환한다.</summary>
        public static float GetSpeedMultiplier(float elapsed)
        {
            if (elapsed >= 840f) return 1.24f;
            if (elapsed >= 690f) return 1.22f;
            if (elapsed >= 540f) return 1.2f;
            if (elapsed >= 480f) return 1.18f;
            if (elapsed >= 420f) return 1.12f;
            if (elapsed >= 330f) return 1.07f;
            if (elapsed >= 240f) return 1.03f;
            return 1f;
        }
    }
}
