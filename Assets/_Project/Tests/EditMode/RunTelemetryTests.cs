using System;
using System.IO;
using System.Linq;
using Afterlight.Gameplay;
using Afterlight.UI;
using NUnit.Framework;
using UnityEngine;

namespace Afterlight.Tests
{
    /// <summary>로컬 런 텔레메트리 데이터와 JSON 저장소의 계약을 검증한다.</summary>
    public sealed class RunTelemetryTests
    {
        private string _temporaryDirectory;

        [SetUp]
        public void SetUp()
        {
            _temporaryDirectory = Path.Combine(
                Path.GetTempPath(), "AfterlightTelemetryTests", Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_temporaryDirectory))
            {
                Directory.Delete(_temporaryDirectory, true);
            }
        }

        /// <summary>한 런의 핵심 지표가 손실 없이 JSON 파일로 저장되는지 확인한다.</summary>
        [Test]
        public void Repository_Save_WritesCompleteReadableReport()
        {
            var report = new RunTelemetryReport
            {
                SessionId = "test-session",
                StartedAtUtc = "2026-08-11T00:00:00.0000000Z",
                Victory = true,
                Duration = 472.5f,
                FinalLevel = 18,
                TotalKills = 321,
                DamageTaken = 44f,
                FinalDamageSource = "RootNetworkCore"
            };
            report.LevelTimeline.Add(new LevelTelemetryEntry { Level = 2, Time = 18f });
            report.UpgradeTimeline.Add(new UpgradeTelemetryEntry
            {
                Kind = UpgradeKind.PulseDamage.ToString(), Rank = 1, Time = 18f
            });
            report.KillsByEnemy.Add(new EnemyKillTelemetryEntry
            {
                Kind = "ScrapCrawler", Count = 250
            });
            report.DamageByWeapon.Add(new WeaponDamageTelemetryEntry
            {
                Weapon = "PULSE", Damage = 1234f
            });

            var repository = new JsonRunTelemetryRepository(_temporaryDirectory);
            var path = repository.Save(report);
            var loaded = JsonUtility.FromJson<RunTelemetryReport>(File.ReadAllText(path));

            Assert.That(File.Exists(path), Is.True);
            Assert.That(loaded.SchemaVersion, Is.EqualTo(RunTelemetryReport.CurrentSchemaVersion));
            Assert.That(loaded.Victory, Is.True);
            Assert.That(loaded.TotalKills, Is.EqualTo(321));
            Assert.That(loaded.LevelTimeline, Has.Count.EqualTo(1));
            Assert.That(loaded.UpgradeTimeline[0].Kind, Is.EqualTo("PulseDamage"));
            Assert.That(loaded.KillsByEnemy[0].Count, Is.EqualTo(250));
            Assert.That(loaded.DamageByWeapon[0].Damage, Is.EqualTo(1234f));
        }

        /// <summary>동일 세션을 다시 저장해도 임시 파일이 남지 않는지 확인한다.</summary>
        [Test]
        public void Repository_Save_ReplacesSessionAtomically()
        {
            var report = new RunTelemetryReport { SessionId = "replace-session", FinalLevel = 3 };
            var repository = new JsonRunTelemetryRepository(_temporaryDirectory);
            var path = repository.Save(report);
            report.FinalLevel = 7;
            repository.Save(report);

            var loaded = JsonUtility.FromJson<RunTelemetryReport>(File.ReadAllText(path));
            Assert.That(loaded.FinalLevel, Is.EqualTo(7));
            Assert.That(File.Exists(path + ".tmp"), Is.False);
        }

        /// <summary>여러 런의 도달률, 평균과 무기 해금 선택률이 정확히 집계되는지 확인한다.</summary>
        [Test]
        public void Analyzer_AggregatesReleaseBalanceMetrics()
        {
            var victory = CreateReport(true, 470f, 20, 300, 40f, "RootNetworkCore");
            victory.LevelTimeline.Add(new LevelTelemetryEntry { Level = 4, Time = 29f });
            victory.LevelTimeline.Add(new LevelTelemetryEntry { Level = 5, Time = 35f });
            victory.UpgradeTimeline.Add(new UpgradeTelemetryEntry
            {
                Kind = UpgradeKind.OrbitUnlock.ToString(), Rank = 1, Time = 24f
            });
            var earlyDefeat = CreateReport(false, 250f, 11, 100, 100f, "SparkSpitter");
            earlyDefeat.LevelTimeline.Add(new LevelTelemetryEntry { Level = 3, Time = 27f });

            var result = new RunTelemetryAnalyzer().Analyze(new[] { victory, earlyDefeat });

            Assert.That(result.RunCount, Is.EqualTo(2));
            Assert.That(result.VictoryRate, Is.EqualTo(50f));
            Assert.That(result.EliteReachRate, Is.EqualTo(50f));
            Assert.That(result.BossReachRate, Is.EqualTo(50f));
            Assert.That(result.AverageDuration, Is.EqualTo(360f));
            Assert.That(result.AverageFinalLevel, Is.EqualTo(15.5f));
            Assert.That(result.AverageLevelAtThirtySeconds, Is.EqualTo(3.5f));
            Assert.That(result.UnlockSelections[UpgradeKind.OrbitUnlock.ToString()], Is.EqualTo(1));
            Assert.That(result.FinalDamageSources.Values.Sum(), Is.EqualTo(2));
        }

        /// <summary>리포트가 없을 때 모든 비율과 평균이 안전하게 0인지 확인한다.</summary>
        [Test]
        public void Analyzer_EmptyInput_ReturnsZeroMetrics()
        {
            var result = new RunTelemetryAnalyzer().Analyze(System.Array.Empty<RunTelemetryReport>());
            Assert.That(result.RunCount, Is.Zero);
            Assert.That(result.VictoryRate, Is.Zero);
            Assert.That(result.AverageLevelAtThirtySeconds, Is.Zero);
        }

        /// <summary>정상적인 승리 런은 경고 없이 핵심 수치만 표시하는지 확인한다.</summary>
        [Test]
        public void SummaryFormatter_HealthyVictory_ShowsNoBalanceFlags()
        {
            var report = CreateReport(true, 470f, 18, 300, 45f, "RootNetworkCore");
            report.LevelTimeline.Add(new LevelTelemetryEntry { Level = 4, Time = 29f });
            report.UpgradeTimeline.Add(new UpgradeTelemetryEntry
            {
                Kind = UpgradeKind.OrbitUnlock.ToString(), Rank = 1, Time = 25f
            });

            var text = RunTelemetrySummaryFormatter.Format(report);

            StringAssert.Contains("LV30 4", text);
            StringAssert.Contains("WEAPONS ORBIT", text);
            StringAssert.Contains("BALANCE FLAGS: NONE", text);
        }

        /// <summary>초반 종료와 성장 부족, 높은 피격량이 각각 경고로 나타나는지 확인한다.</summary>
        [Test]
        public void SummaryFormatter_EarlyHighDamageDefeat_ShowsWarnings()
        {
            var report = CreateReport(false, 120f, 1, 20, 100f, "SparkSpitter");
            var text = RunTelemetrySummaryFormatter.Format(report);
            StringAssert.Contains("EARLY GROWTH LOW", text);
            StringAssert.Contains("ELITE NOT REACHED", text);
            StringAssert.Contains("HIGH DAMAGE", text);
        }

        /// <summary>보스에는 도달했지만 승리하지 못한 런을 별도 점검 대상으로 표시한다.</summary>
        [Test]
        public void SummaryFormatter_BossDefeat_ShowsBossCheck()
        {
            var report = CreateReport(false, 460f, 16, 250, 70f, "RootNetworkCore");
            report.LevelTimeline.Add(new LevelTelemetryEntry { Level = 3, Time = 25f });
            StringAssert.Contains("BOSS RUN FAILED", RunTelemetrySummaryFormatter.Format(report));
        }

        /// <summary>강화가 없는 Pulse 런의 실제 피해 비율을 정확하게 계산하는지 확인한다.</summary>
        [Test]
        public void EfficiencyAnalyzer_BasePulseRun_ComputesFiftyPercentEfficiency()
        {
            var report = CreateReport(false, 10f, 1, 0, 0f, "NONE");
            var expectedDamage = 10f / 0.75f * 10f;
            report.DamageByWeapon.Add(new WeaponDamageTelemetryEntry
            {
                Weapon = "PULSE", Damage = expectedDamage * 0.5f
            });

            var result = new TelemetryEfficiencyAnalyzer().Analyze(new[] { report });
            var pulse = result.Weapons.Single(item => item.Weapon == "PULSE");

            Assert.That(result.ReportsWithWeaponDamage, Is.EqualTo(1));
            Assert.That(pulse.ExpectedDamage, Is.EqualTo(expectedDamage).Within(0.01f));
            Assert.That(pulse.EfficiencyPercent, Is.EqualTo(50f).Within(0.01f));
        }

        /// <summary>무기 해금 이전 구간은 해당 무기의 예상 피해에 포함하지 않는지 확인한다.</summary>
        [Test]
        public void EfficiencyAnalyzer_UnlockAtFiveSeconds_IntegratesRemainingTimeOnly()
        {
            var report = CreateReport(false, 10f, 1, 0, 0f, "NONE");
            report.UpgradeTimeline.Add(new UpgradeTelemetryEntry
            {
                Kind = UpgradeKind.OrbitUnlock.ToString(), Rank = 1, Time = 5f
            });
            var result = new TelemetryEfficiencyAnalyzer().Analyze(new[] { report });
            var orbit = result.Weapons.Single(item => item.Weapon == "ORBIT");
            Assert.That(orbit.ExpectedDamage, Is.EqualTo(8f / 0.45f * 5f).Within(0.01f));
        }

        private static RunTelemetryReport CreateReport(
            bool victory,
            float duration,
            int level,
            int kills,
            float damage,
            string finalDamageSource) => new()
        {
            Victory = victory,
            Duration = duration,
            FinalLevel = level,
            TotalKills = kills,
            DamageTaken = damage,
            FinalDamageSource = finalDamageSource
        };
    }
}
