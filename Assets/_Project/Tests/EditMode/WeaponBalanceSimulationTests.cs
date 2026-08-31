using System.Linq;
using Afterlight.Gameplay;
using NUnit.Framework;

namespace Afterlight.Tests
{
    /// <summary>무기 밸런스 시뮬레이터가 런타임 강화 공식과 상한을 따르는지 검증한다.</summary>
    public sealed class WeaponBalanceSimulationTests
    {
        [Test]
        public void StartingBuild_UsesBasePulseNeedleOnly()
        {
            var result = new WeaponBalanceSimulator().Simulate(new CombatBuildRanks
            {
                Name = "START"
            });

            Assert.That(result.PulseIdealDps, Is.EqualTo(10f / 0.75f).Within(0.01f));
            Assert.That(result.PulsePracticalDps, Is.EqualTo(10f / 0.75f * 0.85f).Within(0.01f));
            Assert.That(result.OrbitIdealDps, Is.Zero);
            Assert.That(result.ArcSingleIdealDps, Is.Zero);
            Assert.That(result.MineSingleIdealDps, Is.Zero);
        }

        [Test]
        public void MaximumPulseBuild_MatchesDamageCoolingAndProjectileCaps()
        {
            var result = new WeaponBalanceSimulator().Simulate(new CombatBuildRanks
            {
                PulseDamage = 99,
                PulseCooling = 99,
                PulseProjectile = 99
            });
            var expectedInterval = 0.75f * 0.78f * 0.78f * 0.78f * 0.78f;
            Assert.That(result.PulseIdealDps, Is.EqualTo(38f * 3f / expectedInterval).Within(0.01f));
        }

        [Test]
        public void MaximumArcBuild_SeparatesBossAndSwarmDps()
        {
            var result = new WeaponBalanceSimulator().Simulate(new CombatBuildRanks
            {
                ArcUnlock = 1, ArcDamage = 4, ArcCooling = 4, ArcChain = 5, ArcShock = 1
            });
            Assert.That(result.ArcSwarmIdealDps,
                Is.EqualTo(result.ArcSingleIdealDps * 7f).Within(0.01f));
            Assert.That(result.ArcSinglePracticalDps,
                Is.EqualTo(result.ArcSingleIdealDps * 0.9f).Within(0.01f));
        }

        [Test]
        public void BalancedReleaseBuild_UsesExactlyEighteenPicks()
        {
            var build = WeaponBalanceSimulator.CreateReleaseBuilds()
                .Single(item => item.Name == "BALANCED 18 PICKS");
            Assert.That(build.TotalRanks, Is.EqualTo(18));
            var result = new WeaponBalanceSimulator().Simulate(build);
            Assert.That(result.TotalBossPracticalDps, Is.GreaterThan(0f));
            Assert.That(result.EstimatedBossTimeToKill,
                Is.EqualTo(WeaponBalanceSimulator.BossHealth / result.TotalBossPracticalDps)
                    .Within(0.01f));
            Assert.That(result.EstimatedBossTimeToKill, Is.LessThan(60f),
                "균형 빌드는 90초 제한 중 회피 여유를 확보할 수 있어야 합니다.");
        }

        [Test]
        public void ReleaseBuildCatalog_ContainsAllSpecializations()
        {
            var names = WeaponBalanceSimulator.CreateReleaseBuilds().Select(item => item.Name).ToArray();
            CollectionAssert.IsSupersetOf(names, new[]
            {
                "PULSE SPECIALIST", "ORBIT SPECIALIST", "ARC SPECIALIST", "MINE SPECIALIST"
            });
        }
    }
}
