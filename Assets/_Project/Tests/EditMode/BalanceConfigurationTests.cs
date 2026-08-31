using System;
using System.Linq;
using Afterlight.Gameplay;
using NUnit.Framework;
using UnityEditor;

namespace Afterlight.Tests
{
    /// <summary>출시 밸런스 업그레이드 자산의 식별자와 최대 랭크를 검증한다.</summary>
    public sealed class BalanceConfigurationTests
    {
        [Test]
        public void UpgradeCatalog_HasExactlyOneAssetPerKind()
        {
            var definitions = LoadDefinitions();
            Assert.That(definitions.Length, Is.EqualTo(Enum.GetValues(typeof(UpgradeKind)).Length));
            Assert.That(definitions.Select(item => item.Kind).Distinct().Count(), Is.EqualTo(definitions.Length));
        }

        [Test]
        public void RepairAsset_UsesRepairKindAndRemainsRepeatable()
        {
            var repair = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(
                "Assets/_Project/Data/Upgrades/Repair.asset");
            Assert.That(repair.Kind, Is.EqualTo(UpgradeKind.Repair));
            Assert.That(repair.MaximumRank, Is.EqualTo(99));
        }

        [Test]
        public void PermanentUnlocks_HaveSingleRank()
        {
            var singleRankKinds = new[]
            {
                UpgradeKind.OrbitUnlock, UpgradeKind.ArcUnlock, UpgradeKind.ArcShock,
                UpgradeKind.MineUnlock, UpgradeKind.MineOverheat
            };
            var definitions = LoadDefinitions().ToDictionary(item => item.Kind);
            foreach (var kind in singleRankKinds)
                Assert.That(definitions[kind].MaximumRank, Is.EqualTo(1), kind.ToString());
        }

        [Test]
        public void ScalingUpgrades_HaveFiniteReleaseCaps()
        {
            foreach (var definition in LoadDefinitions())
            {
                if (definition.Kind == UpgradeKind.Repair) continue;
                Assert.That(definition.MaximumRank, Is.InRange(1, 5), definition.Kind.ToString());
            }
        }

        private static UpgradeDefinition[] LoadDefinitions() =>
            AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { "Assets/_Project/Data/Upgrades" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<UpgradeDefinition>)
                .ToArray();
    }
}
