using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Afterlight.Editor
{
    /// <summary>기기 내부의 런 JSON을 읽어 Markdown 요약과 런별 CSV를 생성한다.</summary>
    public static class RunTelemetryAnalysisTool
    {
        private const string OutputFolder = "Logs";
        private const string SummaryPath = "Logs/TelemetryAnalysis.md";
        private const string CsvPath = "Logs/TelemetryRuns.csv";

        /// <summary>현재 에디터의 persistentDataPath에 저장된 모든 런을 분석한다.</summary>
        [MenuItem("Afterlight/Analyze Local Run Telemetry")]
        public static void Analyze()
        {
            var telemetryFolder = Path.Combine(Application.persistentDataPath, "Telemetry");
            var reports = LoadReports(telemetryFolder);
            var analysis = new RunTelemetryAnalyzer().Analyze(reports);
            Directory.CreateDirectory(OutputFolder);
            File.WriteAllText(SummaryPath, BuildMarkdown(analysis), new UTF8Encoding(false));
            File.WriteAllText(CsvPath, BuildCsv(reports), new UTF8Encoding(false));
            Debug.Log(
                $"AFTERLIGHT_TELEMETRY_ANALYSIS_OK: runs={analysis.RunCount}, " +
                $"summary={Path.GetFullPath(SummaryPath)}, csv={Path.GetFullPath(CsvPath)}");
        }

        private static List<RunTelemetryReport> LoadReports(string directoryPath)
        {
            var reports = new List<RunTelemetryReport>();
            if (!Directory.Exists(directoryPath)) return reports;
            foreach (var path in Directory.GetFiles(directoryPath, "run-*.json"))
            {
                try
                {
                    var report = JsonUtility.FromJson<RunTelemetryReport>(File.ReadAllText(path));
                    if (report != null) reports.Add(report);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Telemetry report skipped: {path}. {exception.Message}");
                }
            }
            return reports;
        }

        private static string BuildMarkdown(RunTelemetryAnalysis value)
        {
            var builder = new StringBuilder()
                .AppendLine("# Afterlight Telemetry Analysis")
                .AppendLine()
                .AppendLine($"- Runs: {value.RunCount}")
                .AppendLine($"- Victory rate: {value.VictoryRate:F1}%")
                .AppendLine($"- Elite reach rate: {value.EliteReachRate:F1}%")
                .AppendLine($"- Boss reach rate: {value.BossReachRate:F1}%")
                .AppendLine($"- Average duration: {value.AverageDuration:F1} sec")
                .AppendLine($"- Average final level: {value.AverageFinalLevel:F1}")
                .AppendLine($"- Average level at 30 sec: {value.AverageLevelAtThirtySeconds:F1}")
                .AppendLine($"- Average kills: {value.AverageKills:F1}")
                .AppendLine($"- Average damage taken: {value.AverageDamageTaken:F1}")
                .AppendLine()
                .AppendLine("## Weapon unlock selection rate");
            AppendRates(builder, value.UnlockSelections, value.RunCount);
            builder.AppendLine().AppendLine("## Final damage sources");
            AppendRates(builder, value.FinalDamageSources, value.RunCount);
            return builder.ToString();
        }

        private static void AppendRates(
            StringBuilder builder,
            IReadOnlyDictionary<string, int> values,
            int runCount)
        {
            if (values.Count == 0)
            {
                builder.AppendLine("- No data");
                return;
            }
            foreach (var pair in values.OrderByDescending(item => item.Value).ThenBy(item => item.Key))
            {
                var rate = runCount > 0 ? pair.Value * 100f / runCount : 0f;
                builder.AppendLine($"- {pair.Key}: {pair.Value} runs ({rate:F1}%)");
            }
        }

        private static string BuildCsv(IEnumerable<RunTelemetryReport> reports)
        {
            var builder = new StringBuilder(
                "session_id,started_at_utc,victory,duration,final_level,level_at_30_sec,total_kills,damage_taken,final_damage_source\n");
            foreach (var report in reports.OrderBy(item => item.StartedAtUtc))
            {
                builder.Append(Escape(report.SessionId)).Append(',')
                    .Append(Escape(report.StartedAtUtc)).Append(',')
                    .Append(report.Victory ? "1" : "0").Append(',')
                    .Append(report.Duration.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
                    .Append(report.FinalLevel).Append(',')
                    .Append(RunTelemetryAnalyzer.FindLevelAtTime(report.LevelTimeline, 30f)).Append(',')
                    .Append(report.TotalKills).Append(',')
                    .Append(report.DamageTaken.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
                    .Append(Escape(report.FinalDamageSource)).AppendLine();
            }
            return builder.ToString();
        }

        private static string Escape(string value) =>
            $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
    }
}
