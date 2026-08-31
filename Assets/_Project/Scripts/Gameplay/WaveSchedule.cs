using System;
using Afterlight.Combat;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>한 적 종류의 초당 생성률과 동시 활성 상한을 정의한다.</summary>
    [Serializable]
    public sealed class WaveSpawnGroup
    {
        [SerializeField] private EnemyDefinition _enemy;
        [SerializeField, Min(0f)] private float _ratePerSecond;
        [SerializeField, Min(0)] private int _activeLimit;

        public EnemyDefinition Enemy => _enemy;
        public float RatePerSecond => _ratePerSecond;
        public int ActiveLimit => _activeLimit;
    }

    /// <summary>특정 시간 구간의 적 조합과 능력치 배율을 정의한다.</summary>
    [Serializable]
    public sealed class WaveSegment
    {
        [SerializeField, Min(0f)] private float _startTime;
        [SerializeField, Min(0f)] private float _endTime = 30f;
        [SerializeField, Min(0.1f)] private float _healthMultiplier = 1f;
        [SerializeField] private WaveSpawnGroup[] _groups;

        public float StartTime => _startTime;
        public float EndTime => _endTime;
        public float HealthMultiplier => _healthMultiplier;
        public WaveSpawnGroup[] Groups => _groups;
        public bool Contains(float elapsed) => elapsed >= _startTime && elapsed < _endTime;
    }

    /// <summary>8분 수직 슬라이스 전체의 시간대별 생성 데이터를 보관한다.</summary>
    [CreateAssetMenu(menuName = "Afterlight/Gameplay/Wave Schedule")]
    public sealed class WaveSchedule : ScriptableObject
    {
        [SerializeField] private WaveSegment[] _segments;

        public WaveSegment[] Segments => _segments;

        /// <summary>경과 시간에 해당하는 구간을 찾아 반환한다.</summary>
        public WaveSegment FindSegment(float elapsed)
        {
            if (_segments == null || _segments.Length == 0)
            {
                return null;
            }

            for (var index = 0; index < _segments.Length; index++)
            {
                if (_segments[index].Contains(elapsed))
                {
                    return _segments[index];
                }
            }

            return elapsed >= _segments[^1].EndTime ? _segments[^1] : null;
        }
    }
}
