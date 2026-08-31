using System;
using System.Collections.Generic;
using System.Linq;

namespace Afterlight.Gameplay
{
    /// <summary>여러 런 리포트에서 계산한 출시 밸런스 핵심 지표다.</summary>
    public sealed class RunTelemetryAnalysis
    {
        public int RunCount { get; internal set; }
        public int VictoryCount { get; internal set; }
        public int EliteReachCount { get; internal set; }
        public int BossReachCount { get; internal set; }
        public float AverageDuration { get; internal set; }
        public float AverageFinalLevel { get; internal set; }
        public float AverageKills { get; internal set; }
        public float AverageDamageTaken { get; internal set; }
        public float AverageLevelAtThirtySeconds { get; internal set; }
        public Dictionary<string, int> UnlockSelections { get; } = new();
        public Dictionary<string, int> FinalDamageSources { get; } = new();

        public float VictoryRate => CalculateRate(VictoryCount, RunCount);
        public float EliteReachRate => CalculateRate(EliteReachCount, RunCount);
        public float BossReachRate => CalculateRate(BossReachCount, RunCount);

        private static float CalculateRate(int count, int total) =>
            total > 0 ? count * 100f / total : 0f;
    }

    /// <summary>
    /// 로컬 런 리포트를 순수 계산으로 집계한다. 파일 탐색과 출력 표현을 소유하지 않아
    /// 에디터 도구와 자동 테스트가 동일한 계산 규칙을 공유할 수 있다.
    /// </summary>
    public sealed class RunTelemetryAnalyzer
    {
        private const float EliteTime = 330f;
        private const float BossTime = 420f;

        /// <summary>유효한 리포트만 집계해 평균과 비율을 반환한다.</summary>
        public RunTelemetryAnalysis Analyze(IEnumerable<RunTelemetryReport> reports)
        {
            if (reports == null) throw new ArgumentNullException(nameof(reports));
            var validReports = reports.Where(report => report != null).ToArray();
            var analysis = new RunTelemetryAnalysis { RunCount = validReports.Length };
            if (validReports.Length == 0) return analysis;

            var levelAtThirtySum = 0f;
            foreach (var report in validReports)
            {
                if (report.Victory) analysis.VictoryCount++;
                if (report.Duration >= EliteTime) analysis.EliteReachCount++;
                if (report.Duration >= BossTime) analysis.BossReachCount++;
                analysis.AverageDuration += Math.Max(0f, report.Duration);
                analysis.AverageFinalLevel += Math.Max(1, report.FinalLevel);
                analysis.AverageKills += Math.Max(0, report.TotalKills);
                analysis.AverageDamageTaken += Math.Max(0f, report.DamageTaken);
                levelAtThirtySum += FindLevelAtTime(report.LevelTimeline, 30f);
                CountUnlockSelections(report, analysis.UnlockSelections);
                Increment(analysis.FinalDamageSources,
                    string.IsNullOrWhiteSpace(report.FinalDamageSource)
                        ? "UNKNOWN"
                        : report.FinalDamageSource);
            }

            analysis.AverageDuration /= analysis.RunCount;
            analysis.AverageFinalLevel /= analysis.RunCount;
            analysis.AverageKills /= analysis.RunCount;
            analysis.AverageDamageTaken /= analysis.RunCount;
            analysis.AverageLevelAtThirtySeconds = levelAtThirtySum / analysis.RunCount;
            return analysis;
        }

        /// <summary>지정 시점까지 도달한 마지막 레벨을 찾으며 기록이 없으면 레벨 1을 반환한다.</summary>
        public static int FindLevelAtTime(IEnumerable<LevelTelemetryEntry> timeline, float time)
        {
            if (timeline == null) return 1;
            var level = 1;
            foreach (var entry in timeline)
            {
                if (entry != null && entry.Time <= time)
                {
                    level = Math.Max(level, entry.Level);
                }
            }
            return level;
        }

        private static void CountUnlockSelections(
            RunTelemetryReport report,
            IDictionary<string, int> destination)
        {
            if (report.UpgradeTimeline == null) return;
            var selectedUnlocks = new HashSet<string>();
            foreach (var entry in report.UpgradeTimeline)
            {
                if (entry == null || entry.Rank != 1 || !IsWeaponUnlock(entry.Kind)) continue;
                selectedUnlocks.Add(entry.Kind);
            }
            foreach (var kind in selectedUnlocks) Increment(destination, kind);
        }

        private static bool IsWeaponUnlock(string kind) =>
            kind == UpgradeKind.OrbitUnlock.ToString() ||
            kind == UpgradeKind.ArcUnlock.ToString() ||
            kind == UpgradeKind.MineUnlock.ToString();

        private static void Increment(IDictionary<string, int> values, string key)
        {
            values.TryGetValue(key, out var count);
            values[key] = count + 1;
        }
    }
}
