using System.Linq;
using Afterlight.Gameplay;
using NUnit.Framework;

namespace Afterlight.Tests
{
    /// <summary>개발 테스트 런 프리셋의 강화 구성과 의존 순서를 검증한다.</summary>
    public sealed class DevelopmentRunPresetTests
    {
        [Test]
        public void StandardPreset_HasNoInjectedUpgrades()
        {
            Assert.That(DevelopmentRunSession.GetBuild(DevelopmentRunPreset.Standard), Is.Empty);
        }

        [Test]
        public void ElitePreset_ProvidesIntermediateCombatBuild()
        {
            var build = DevelopmentRunSession.GetBuild(DevelopmentRunPreset.Elite);
            Assert.That(build.Count, Is.EqualTo(11));
            CollectionAssert.Contains(build, UpgradeKind.OrbitUnlock);
            CollectionAssert.Contains(build, UpgradeKind.ArcUnlock);
            CollectionAssert.DoesNotContain(build, UpgradeKind.MineUnlock);
        }

        [Test]
        public void BossPreset_UsesBalancedEighteenPickBuild()
        {
            var build = DevelopmentRunSession.GetBuild(DevelopmentRunPreset.Boss);
            Assert.That(build.Count, Is.EqualTo(18));
            CollectionAssert.Contains(build, UpgradeKind.OrbitUnlock);
            CollectionAssert.Contains(build, UpgradeKind.ArcUnlock);
            CollectionAssert.Contains(build, UpgradeKind.MineUnlock);
        }

        [TestCase(DevelopmentRunPreset.Elite, UpgradeKind.OrbitUnlock, UpgradeKind.OrbitDamage)]
        [TestCase(DevelopmentRunPreset.Elite, UpgradeKind.ArcUnlock, UpgradeKind.ArcDamage)]
        [TestCase(DevelopmentRunPreset.Boss, UpgradeKind.MineUnlock, UpgradeKind.MineDamage)]
        public void Preset_UnlockAppearsBeforeDependentUpgrade(
            DevelopmentRunPreset preset,
            UpgradeKind unlock,
            UpgradeKind dependent)
        {
            var build = DevelopmentRunSession.GetBuild(preset).ToList();
            Assert.That(build.IndexOf(unlock), Is.LessThan(build.IndexOf(dependent)));
        }
    }
}
