using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Afterlight.Combat;
using UnityEngine;
using UnityEngine.Profiling;

namespace Afterlight.Gameplay
{
    /// <summary>실기기 8분 플레이에서 수집한 성능과 풀 사용량의 직렬화 가능한 결과다.</summary>
    [Serializable]
    public sealed class DevicePerformanceReport
    {
        public string SessionId;
        public string StartedAtUtc;
        public string DeviceModel;
        public string OperatingSystem;
        public string GraphicsDevice;
        public int SystemMemoryMb;
        public int TargetFrameRate;
        public float Duration;
        public bool RunCompleted;
        public bool Victory;
        public int SampleCount;
        public float AverageFrameMs;
        public float P95FrameMs;
        public float P99FrameMs;
        public float MaximumFrameMs;
        public int FramesOver33Ms;
        public int FramesOver50Ms;
        public long PeakMonoMemoryBytes;
        public long PeakAllocatedMemoryBytes;
        public int PeakEnemies;
        public int PeakPlayerProjectiles;
        public int PeakEnemyProjectiles;
        public int PeakExperienceCells;
        public int PauseCount;
        public int ResumeCount;
    }

    /// <summary>
    /// Development Build에서만 프레임 시간, 메모리와 주요 오브젝트 풀 사용량을 표본화한다.
    /// 일반 출시 빌드에서는 즉시 비활성화되어 파일 기록이나 런타임 비용을 만들지 않는다.
    /// </summary>
    public sealed class DevicePerformanceRecorder : MonoBehaviour
    {
        [SerializeField] private RunEncounterDirector _runDirector;
        [SerializeField] private EnemyPool _enemyPool;
        [SerializeField] private ProjectilePool _projectilePool;
        [SerializeField] private EnemyProjectilePool _enemyProjectilePool;
        [SerializeField] private ExperienceCellPool _experienceCellPool;
        [SerializeField, Min(0.1f)] private float _sampleInterval = 0.5f;

        private readonly List<float> _frameTimes = new(30000);
        private DevicePerformanceReport _report;
        private float _nextSampleTime;
        private bool _saved;

        /// <summary>마지막으로 저장된 진단 리포트의 절대 경로다.</summary>
        public string LastSavedPath { get; private set; } = string.Empty;

        private void Awake()
        {
#if !DEVELOPMENT_BUILD && !UNITY_EDITOR
            enabled = false;
            return;
#endif
            _report = new DevicePerformanceReport
            {
                SessionId = Guid.NewGuid().ToString("N"),
                StartedAtUtc = DateTime.UtcNow.ToString("O"),
                DeviceModel = SystemInfo.deviceModel,
                OperatingSystem = SystemInfo.operatingSystem,
                GraphicsDevice = SystemInfo.graphicsDeviceName,
                SystemMemoryMb = SystemInfo.systemMemorySize,
                TargetFrameRate = Application.targetFrameRate
            };
        }

        private void OnEnable()
        {
            if (_runDirector != null) _runDirector.RunFinished += HandleRunFinished;
        }

        private void OnDisable()
        {
            if (_runDirector != null) _runDirector.RunFinished -= HandleRunFinished;
        }

        private void Update()
        {
            if (_report == null || _saved || Time.unscaledDeltaTime <= 0f) return;

            var frameMs = Time.unscaledDeltaTime * 1000f;
            _frameTimes.Add(frameMs);
            _report.MaximumFrameMs = Mathf.Max(_report.MaximumFrameMs, frameMs);
            if (frameMs > 33.34f) _report.FramesOver33Ms++;
            if (frameMs > 50f) _report.FramesOver50Ms++;

            if (Time.unscaledTime < _nextSampleTime) return;
            _nextSampleTime = Time.unscaledTime + _sampleInterval;
            SampleExpensiveMetrics();
        }

        private void SampleExpensiveMetrics()
        {
            _report.PeakMonoMemoryBytes = Math.Max(_report.PeakMonoMemoryBytes, Profiler.GetMonoUsedSizeLong());
            _report.PeakAllocatedMemoryBytes = Math.Max(
                _report.PeakAllocatedMemoryBytes, Profiler.GetTotalAllocatedMemoryLong());
            if (_enemyPool != null) _report.PeakEnemies = Math.Max(_report.PeakEnemies, _enemyPool.ActiveCount);
            if (_projectilePool != null)
                _report.PeakPlayerProjectiles = Math.Max(_report.PeakPlayerProjectiles, _projectilePool.ActiveCount);
            if (_enemyProjectilePool != null)
                _report.PeakEnemyProjectiles = Math.Max(_report.PeakEnemyProjectiles, _enemyProjectilePool.ActiveCount);
            if (_experienceCellPool != null)
                _report.PeakExperienceCells = Math.Max(_report.PeakExperienceCells, _experienceCellPool.ActiveCount);
        }

        private void OnApplicationPause(bool paused)
        {
            if (_report == null) return;
            if (paused) _report.PauseCount++;
            else _report.ResumeCount++;
        }

        private void HandleRunFinished(bool victory)
        {
            _report.RunCompleted = true;
            _report.Victory = victory;
            SaveReport();
        }

        private void OnApplicationQuit() => SaveReport();

        /// <summary>현재까지의 표본을 집계해 persistentDataPath/Diagnostics에 JSON으로 저장한다.</summary>
        public void SaveReport()
        {
            if (_report == null || _saved || _frameTimes.Count == 0) return;
            _saved = true;
            SampleExpensiveMetrics();
            _report.Duration = _runDirector != null ? _runDirector.ElapsedTime : Time.unscaledTime;
            _report.SampleCount = _frameTimes.Count;
            _report.AverageFrameMs = _frameTimes.Average();

            var sorted = _frameTimes.OrderBy(value => value).ToArray();
            _report.P95FrameMs = Percentile(sorted, 0.95f);
            _report.P99FrameMs = Percentile(sorted, 0.99f);

            try
            {
                var directory = Path.Combine(Application.persistentDataPath, "Diagnostics");
                Directory.CreateDirectory(directory);
                LastSavedPath = Path.Combine(directory, $"device-{_report.StartedAtUtc.Replace(':', '-')}.json");
                File.WriteAllText(LastSavedPath, JsonUtility.ToJson(_report, true));
                Debug.Log($"AFTERLIGHT_DEVICE_DIAGNOSTICS_SAVED: {LastSavedPath}");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Device diagnostics could not be saved. {exception.Message}");
            }
        }

        private static float Percentile(IReadOnlyList<float> sorted, float ratio)
        {
            if (sorted.Count == 0) return 0f;
            var index = Mathf.Clamp(Mathf.CeilToInt(sorted.Count * ratio) - 1, 0, sorted.Count - 1);
            return sorted[index];
        }
    }
}
