using Afterlight.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Afterlight.Tests
{
    /// <summary>레벨업 명령이 펄스 니들의 실제 런타임 수치를 안전한 범위로 변경하는지 검사한다.</summary>
    public sealed class WeaponUpgradeTests
    {
        [Test]
        public void FrostCoreUpgrades_RespectReleaseCaps()
        {
            var root = new GameObject("FrostCoreTest");
            var weapon = root.AddComponent<FrostCoreWeapon>();
            weapon.Unlock();
            for (var index = 0; index < 8; index++) weapon.UpgradeShardCount();
            for (var index = 0; index < 8; index++) weapon.UpgradeCooling(0.85f);

            Assert.That(weapon.IsUnlocked, Is.True);
            Assert.That(weapon.ShardCount, Is.EqualTo(7));
            Assert.That(weapon.FireInterval, Is.EqualTo(1.5f).Within(0.001f));
            Object.DestroyImmediate(root);
        }
        [Test]
        public void PulseDamageUpgrade_IncreasesDamage()
        {
            var root = new GameObject("PulseTest");
            var weapon = root.AddComponent<PulseNeedleWeapon>();

            weapon.UpgradeDamage(3f);

            Assert.That(weapon.Damage, Is.EqualTo(13f));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void PulseProjectileUpgrade_StopsAtThree()
        {
            var root = new GameObject("PulseTest");
            var weapon = root.AddComponent<PulseNeedleWeapon>();

            for (var index = 0; index < 5; index++) weapon.UpgradeProjectileCount();

            Assert.That(weapon.ProjectileCount, Is.EqualTo(3));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void PulseCoolingUpgrade_StopsAtMinimumInterval()
        {
            var root = new GameObject("PulseTest");
            var weapon = root.AddComponent<PulseNeedleWeapon>();

            for (var index = 0; index < 20; index++) weapon.UpgradeCooling(0.5f);

            Assert.That(weapon.FireInterval, Is.EqualTo(0.25f));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void PulsePiercingUpgrade_StopsAtThreeAdditionalEnemies()
        {
            var root = new GameObject("PulseTest");
            var weapon = root.AddComponent<PulseNeedleWeapon>();

            for (var index = 0; index < 6; index++) weapon.UpgradePiercing();

            Assert.That(weapon.PierceCount, Is.EqualTo(3));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void RangedRangeUpgrade_IncreasesEveryRangedWeapon()
        {
            var root = new GameObject("RangedRangeTest");
            var pulse = root.AddComponent<PulseNeedleWeapon>();
            var arc = root.AddComponent<ArcRelayWeapon>();
            var frost = root.AddComponent<FrostCoreWeapon>();

            pulse.UpgradeRange(1.15f);
            arc.UpgradeRange(1.15f);
            frost.UpgradeRange(1.15f);

            Assert.That(pulse.AcquisitionRadius, Is.EqualTo(5.98f).Within(0.01f));
            Assert.That(arc.AcquisitionRadius, Is.EqualTo(5.98f).Within(0.01f));
            Assert.That(frost.AcquisitionRadius, Is.EqualTo(8.05f).Within(0.01f));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void ArcChainUpgrade_StopsAtSevenTargets()
        {
            var root = new GameObject("ArcTest");
            var weapon = root.AddComponent<ArcRelayWeapon>();

            for (var index = 0; index < 10; index++) weapon.UpgradeChainCount();

            Assert.That(weapon.ChainTargetCount, Is.EqualTo(7));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void ArcCoolingUpgrade_StopsAtMinimumInterval()
        {
            var root = new GameObject("ArcTest");
            var weapon = root.AddComponent<ArcRelayWeapon>();

            for (var index = 0; index < 20; index++) weapon.UpgradeCooling(0.5f);

            Assert.That(weapon.ActivationInterval, Is.EqualTo(0.45f));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void ArcShockUpgrade_IsIdempotent()
        {
            var root = new GameObject("ArcTest");
            var weapon = root.AddComponent<ArcRelayWeapon>();

            weapon.EnableShock();
            weapon.EnableShock();

            Assert.That(weapon.ShockEnabled, Is.True);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void OrbitSpeedUpgrade_AppliesAllFourReleaseRanks()
        {
            var root = new GameObject("OrbitTest");
            var weapon = root.AddComponent<OrbitCutterWeapon>();

            for (var index = 0; index < 4; index++) weapon.UpgradeRotationSpeed(40f);

            Assert.That(weapon.RotationSpeed, Is.EqualTo(310f));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void MineFrequencyUpgrade_StopsAtMinimumDistance()
        {
            var root = new GameObject("MineTest");
            var weapon = root.AddComponent<AfterglowMineWeapon>();

            for (var index = 0; index < 10; index++) weapon.UpgradeFrequency(0.5f);

            Assert.That(weapon.InstallationDistance, Is.EqualTo(1.1f).Within(0.001f));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void MineCapacityUpgrade_StopsAtEight()
        {
            var root = new GameObject("MineTest");
            var weapon = root.AddComponent<AfterglowMineWeapon>();

            for (var index = 0; index < 10; index++) weapon.UpgradeActiveLimit(1);

            Assert.That(weapon.ActiveLimit, Is.EqualTo(8));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void MineRadiusUpgrade_AppliesAllFourReleaseRanks()
        {
            var root = new GameObject("MineTest");
            var weapon = root.AddComponent<AfterglowMineWeapon>();

            for (var index = 0; index < 4; index++) weapon.UpgradeRadius(0.3f);

            Assert.That(weapon.ExplosionRadius, Is.EqualTo(2.4f).Within(0.001f));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void MineOverheatUpgrade_IsIdempotent()
        {
            var root = new GameObject("MineTest");
            var weapon = root.AddComponent<AfterglowMineWeapon>();

            weapon.EnableOverheat();
            weapon.EnableOverheat();

            Assert.That(weapon.OverheatEnabled, Is.True);
            Object.DestroyImmediate(root);
        }
    }
}
