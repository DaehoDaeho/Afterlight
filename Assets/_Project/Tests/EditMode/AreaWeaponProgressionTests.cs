using Afterlight.Gameplay;
using NUnit.Framework;

namespace Afterlight.Tests.EditMode
{
    /// <summary>15분 런 후반부가 갑자기 치솟지 않고 단계적으로 상승하는지 검증한다.</summary>
    public sealed class AreaWeaponProgressionTests
    {
        [Test]
        public void LateRunDamageCurve_StaysWithinPlayableCeiling()
        {
            Assert.That(EnemySpawnDirector.GetDamageMultiplier(540f), Is.EqualTo(1.43f));
            Assert.That(EnemySpawnDirector.GetDamageMultiplier(780f), Is.EqualTo(1.48f));
            Assert.That(EnemySpawnDirector.GetDamageMultiplier(899f), Is.EqualTo(1.58f));
        }

        [Test]
        public void LateRunSpeedCurve_UsesSmallSteps()
        {
            Assert.That(EnemySpawnDirector.GetSpeedMultiplier(540f), Is.EqualTo(1.2f));
            Assert.That(EnemySpawnDirector.GetSpeedMultiplier(700f), Is.EqualTo(1.22f));
            Assert.That(EnemySpawnDirector.GetSpeedMultiplier(899f), Is.EqualTo(1.24f));
        }

        [Test]
        public void NewUnlockMilestones_AreInclusive()
        {
            Assert.That(PlayerUpgradeController.IsWithinUnlockMilestone(16, 16, 20), Is.True);
            Assert.That(PlayerUpgradeController.IsWithinUnlockMilestone(26, 21, 26), Is.True);
            Assert.That(PlayerUpgradeController.IsWithinUnlockMilestone(27, 21, 26), Is.False);
        }
    }
}
