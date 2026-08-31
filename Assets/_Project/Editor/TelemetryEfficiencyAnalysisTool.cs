using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Afterlight.Editor
{
    /// <summary>로컬 텔레메트리의 실제 무기 피해를 시뮬레이션 예상치와 비교한다.</summary>
    public static class TelemetryEfficiencyAnalysisTool
    {
        private const string MarkdownPath = "Logs/TelemetryVsSimulation.md";
        private const string CsvPath = "Logs/TelemetryVsSimulation.csv";

        /// <summary>모든 로컬 런을 집계해 무기별 실제 효율 리포트를 생성한다.</summary>
        [MenuItem("Afterlight/Compare Telemetry With Simulation")]
        public static void Analyze()
        {
            var reports = LoadReports(Path.Combine(Application.persistentDataPath, "Telemetry"));
            var result = new TelemetryEfficiencyAnalyzer().Analyze(reports);
            Directory.CreateDirectory("Logs");
            File.WriteAllText(MarkdownPath, BuildMarkdown(result), new UTF8Encoding(false));
            File.WriteAllText(CsvPath, BuildCsv(result), new UTF8Encoding(false));
            Debug.Log(
                $"AFTERLIGHT_EFFICIENCY_ANALYSIS_OK: reports={result.TotalReports}, " +
                $"damageReports={result.ReportsWithWeaponDamage}, report={Path.GetFullPath(MarkdownPath)}");
        }

        private static List<RunTelemetryReport> LoadReports(string directory)
        {
            var reports = new List<RunTelemetryReport>();
            if (!Directory.Exists(directory)) return reports;
            foreach (var path in Directory.GetFiles(directory, "run-*.json"))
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

        private static string BuildMarkdown(TelemetryEfficiencyAnalysis result)
        {
            var builder = new StringBuilder()
                .AppendLine("# Afterlight Telemetry vs Simulation")
                .AppendLine()
                .AppendLine($"- Total reports: {result.TotalReports}")
                .AppendLine($"- Reports with weapon damage: {result.ReportsWithWeaponDamage}")
                .AppendLine()
                .AppendLine("| Weapon | Expected ideal damage | Actual damage | Efficiency |")
                .AppendLine("|---|---:|---:|---:|");
            foreach (var weapon in result.Weapons)
            {
                builder.AppendFormat(CultureInfo.InvariantCulture,
                    "| {0} | {1:F1} | {2:F1} | {3:F1}% |\n",
                    weapon.Weapon, weapon.ExpectedDamage, weapon.ActualDamage, weapon.EfficiencyPercent);
            }
            builder.AppendLine()
                .AppendLine("Pulse and Orbit use single-target ideal damage. Arc and Mine use swarm ideal damage.")
                .AppendLine("Use at least 10 completed runs before changing balance from these ratios.");
            return builder.ToString();
        }

        private static string BuildCsv(TelemetryEfficiencyAnalysis result)
        {
            var builder = new StringBuilder("weapon,expected_damage,actual_damage,efficiency_percent\n");
            foreach (var weapon in result.Weapons)
            {
                builder.Append(weapon.Weapon).Append(',')
                    .Append(weapon.ExpectedDamage.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
                    .Append(weapon.ActualDamage.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
                    .Append(weapon.EfficiencyPercent.ToString("F2", CultureInfo.InvariantCulture))
                    .AppendLine();
            }
            return builder.ToString();
        }
    }
}
