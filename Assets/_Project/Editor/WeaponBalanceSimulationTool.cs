using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Afterlight.Editor
{
    /// <summary>대표 출시 빌드의 무기 DPS와 보스 TTK를 Markdown 및 CSV로 출력한다.</summary>
    public static class WeaponBalanceSimulationTool
    {
        private const string MarkdownPath = "Logs/WeaponBalanceSimulation.md";
        private const string CsvPath = "Logs/WeaponBalanceSimulation.csv";

        /// <summary>출시 대표 빌드를 계산하고 사람이 읽는 요약과 원시 표를 생성한다.</summary>
        [MenuItem("Afterlight/Simulate Weapon Balance")]
        public static void Simulate()
        {
            var simulator = new WeaponBalanceSimulator();
            var results = WeaponBalanceSimulator.CreateReleaseBuilds()
                .Select(simulator.Simulate)
                .ToArray();
            Directory.CreateDirectory("Logs");
            File.WriteAllText(MarkdownPath, BuildMarkdown(results), new UTF8Encoding(false));
            File.WriteAllText(CsvPath, BuildCsv(results), new UTF8Encoding(false));
            Debug.Log(
                $"AFTERLIGHT_WEAPON_SIMULATION_OK: builds={results.Length}, " +
                $"report={Path.GetFullPath(MarkdownPath)}");
        }

        private static string BuildMarkdown(WeaponBalanceResult[] results)
        {
            var builder = new StringBuilder()
                .AppendLine("# Afterlight Weapon Balance Simulation")
                .AppendLine()
                .AppendLine("Boss HP: 4800")
                .AppendLine()
                .AppendLine("| Build | Picks | Pulse practical | Orbit practical | Arc boss | Arc swarm | Mine boss | Mine swarm | Total boss DPS | Boss TTK |")
                .AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
            foreach (var value in results)
            {
                builder.Append("| ").Append(value.BuildName).Append(" | ")
                    .Append(value.TotalRanks).Append(" | ")
                    .AppendFormat(CultureInfo.InvariantCulture, "{0:F1} | {1:F1} | {2:F1} | {3:F1} | {4:F1} | {5:F1} | {6:F1} | {7:F1}s |\n",
                        value.PulsePracticalDps, value.OrbitPracticalDps,
                        value.ArcSinglePracticalDps, value.ArcSwarmIdealDps,
                        value.MineSinglePracticalDps, value.MineSwarmIdealDps,
                        value.TotalBossPracticalDps, value.EstimatedBossTimeToKill);
            }
            builder.AppendLine()
                .AppendLine("## Assumptions")
                .AppendLine()
                .AppendLine("- Pulse practical accuracy: 85%")
                .AppendLine("- Orbit contact uptime: 55%, +5% per speed rank, maximum 75%")
                .AppendLine("- Arc practical single-target efficiency: 90%; shock steady-state multiplier: 1.24")
                .AppendLine("- Mine trigger efficiency: 55%; deployment rate uses 3.8 units/sec movement")
                .AppendLine("- TTK excludes approach time, invulnerable phases, adds and player evasion loss")
                .AppendLine()
                .AppendLine("These values compare builds; they do not replace real-play telemetry.");
            return builder.ToString();
        }

        private static string BuildCsv(WeaponBalanceResult[] results)
        {
            var builder = new StringBuilder(
                "build,picks,pulse_ideal,pulse_practical,orbit_ideal,orbit_practical,arc_single_ideal,arc_single_practical,arc_swarm_ideal,mine_single_ideal,mine_single_practical,mine_swarm_ideal,total_boss_practical,boss_ttk_sec\n");
            foreach (var value in results)
            {
                builder.Append(Escape(value.BuildName)).Append(',').Append(value.TotalRanks);
                Append(builder, value.PulseIdealDps);
                Append(builder, value.PulsePracticalDps);
                Append(builder, value.OrbitIdealDps);
                Append(builder, value.OrbitPracticalDps);
                Append(builder, value.ArcSingleIdealDps);
                Append(builder, value.ArcSinglePracticalDps);
                Append(builder, value.ArcSwarmIdealDps);
                Append(builder, value.MineSingleIdealDps);
                Append(builder, value.MineSinglePracticalDps);
                Append(builder, value.MineSwarmIdealDps);
                Append(builder, value.TotalBossPracticalDps);
                Append(builder, value.EstimatedBossTimeToKill);
                builder.AppendLine();
            }
            return builder.ToString();
        }

        private static void Append(StringBuilder builder, float value) =>
            builder.Append(',').Append(value.ToString("F2", CultureInfo.InvariantCulture));

        private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
