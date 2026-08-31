using System;
using System.Collections.Generic;
using System.Linq;

namespace Afterlight.Gameplay
{
    /// <summary>한 무기의 누적 이론 피해, 실제 피해와 두 값의 효율 비율이다.</summary>
    public sealed class WeaponEfficiencyMetric
    {
        public string Weapon;
        public float ExpectedDamage;
        public float ActualDamage;
        public float EfficiencyPercent => ExpectedDamage > 0f
            ? ActualDamage * 100f / ExpectedDamage
            : 0f;
    }

    /// <summary>텔레메트리 표본 전체의 예상 대비 실제 무기 효율 결과다.</summary>
    public sealed class TelemetryEfficiencyAnalysis
    {
        public int TotalReports;
        public int ReportsWithWeaponDamage;
        public List<WeaponEfficiencyMetric> Weapons = new();
    }

    /// <summary>
    /// 강화 선택 시점 사이의 이론 DPS를 적분하고 실제 무기별 피해와 비교한다.
    /// Pulse·Orbit은 단일 대상 이상값, Arc·Mine은 역할에 맞는 군집 이상값을 기준으로 한다.
    /// </summary>
    public sealed class TelemetryEfficiencyAnalyzer
    {
        private static readonly string[] WeaponNames = { "PULSE", "ORBIT", "ARC", "MINE" };
        private readonly WeaponBalanceSimulator _simulator = new();

        /// <summary>리포트별 기대 피해를 합산한 뒤 무기별 전체 효율을 계산한다.</summary>
        public TelemetryEfficiencyAnalysis Analyze(IEnumerable<RunTelemetryReport> reports)
        {
            if (reports == null) throw new ArgumentNullException(nameof(reports));
            var valid = reports.Where(report => report != null).ToArray();
            var expected = WeaponNames.ToDictionary(name => name, _ => 0f);
            var actual = WeaponNames.ToDictionary(name => name, _ => 0f);
            var result = new TelemetryEfficiencyAnalysis { TotalReports = valid.Length };

            foreach (var report in valid)
            {
                AccumulateExpectedDamage(report, expected);
                if (report.DamageByWeapon == null || report.DamageByWeapon.Count == 0) continue;
                result.ReportsWithWeaponDamage++;
                foreach (var entry in report.DamageByWeapon)
                {
                    if (entry != null && actual.ContainsKey(entry.Weapon))
                    {
                        actual[entry.Weapon] += Math.Max(0f, entry.Damage);
                    }
                }
            }

            foreach (var weapon in WeaponNames)
            {
                result.Weapons.Add(new WeaponEfficiencyMetric
                {
                    Weapon = weapon,
                    ExpectedDamage = expected[weapon],
                    ActualDamage = actual[weapon]
                });
            }
            return result;
        }

        private void AccumulateExpectedDamage(
            RunTelemetryReport report,
            IDictionary<string, float> destination)
        {
            var duration = Math.Max(0f, report.Duration);
            var build = new CombatBuildRanks { Name = "TELEMETRY" };
            var previousTime = 0f;
            var upgrades = report.UpgradeTimeline == null
                ? Array.Empty<UpgradeTelemetryEntry>()
                : report.UpgradeTimeline.Where(entry => entry != null)
                    .OrderBy(entry => entry.Time).ToArray();
            foreach (var entry in upgrades)
            {
                var eventTime = Math.Max(previousTime, Math.Min(duration, entry.Time));
                AccumulateInterval(build, eventTime - previousTime, destination);
                ApplyRank(build, entry);
                previousTime = eventTime;
                if (previousTime >= duration) break;
            }
            AccumulateInterval(build, duration - previousTime, destination);
        }

        private void AccumulateInterval(
            CombatBuildRanks build,
            float duration,
            IDictionary<string, float> destination)
        {
            if (duration <= 0f) return;
            var value = _simulator.Simulate(build);
            destination["PULSE"] += value.PulseIdealDps * duration;
            destination["ORBIT"] += value.OrbitIdealDps * duration;
            destination["ARC"] += value.ArcSwarmIdealDps * duration;
            destination["MINE"] += value.MineSwarmIdealDps * duration;
        }

        private static void ApplyRank(CombatBuildRanks build, UpgradeTelemetryEntry entry)
        {
            var rank = Math.Max(0, entry.Rank);
            if (!Enum.TryParse(entry.Kind, out UpgradeKind kind)) return;
            switch (kind)
            {
                case UpgradeKind.PulseDamage: build.PulseDamage = rank; break;
                case UpgradeKind.PulseCooling: build.PulseCooling = rank; break;
                case UpgradeKind.PulseProjectile: build.PulseProjectile = rank; break;
                case UpgradeKind.OrbitUnlock: build.OrbitUnlock = rank; break;
                case UpgradeKind.OrbitDamage: build.OrbitDamage = rank; break;
                case UpgradeKind.OrbitBlade: build.OrbitBlade = rank; break;
                case UpgradeKind.OrbitSpeed: build.OrbitSpeed = rank; break;
                case UpgradeKind.ArcUnlock: build.ArcUnlock = rank; break;
                case UpgradeKind.ArcDamage: build.ArcDamage = rank; break;
                case UpgradeKind.ArcCooling: build.ArcCooling = rank; break;
                case UpgradeKind.ArcChain: build.ArcChain = rank; break;
                case UpgradeKind.ArcShock: build.ArcShock = rank; break;
                case UpgradeKind.MineUnlock: build.MineUnlock = rank; break;
                case UpgradeKind.MineDamage: build.MineDamage = rank; break;
                case UpgradeKind.MineFrequency: build.MineFrequency = rank; break;
                case UpgradeKind.MineRadius: build.MineRadius = rank; break;
                case UpgradeKind.MineCapacity: build.MineCapacity = rank; break;
                case UpgradeKind.MineOverheat: build.MineOverheat = rank; break;
            }
        }
    }
}
