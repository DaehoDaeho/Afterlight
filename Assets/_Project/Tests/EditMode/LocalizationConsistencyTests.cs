using System.Linq;
using Afterlight.Gameplay;
using NUnit.Framework;
using UnityEditor;

namespace Afterlight.Tests
{
    /// <summary>플레이어에게 표시되는 업그레이드 문구의 누락과 언어 혼용을 방지한다.</summary>
    public sealed class LocalizationConsistencyTests
    {
        /// <summary>모든 업그레이드가 읽을 수 있는 제목과 설명을 제공하는지 확인한다.</summary>
        [Test]
        public void UpgradeCatalog_HasCompletePlayerFacingText()
        {
            foreach (var definition in LoadDefinitions())
            {
                Assert.That(definition.Title, Is.Not.Null.And.Not.Empty, $"{definition.Kind} title");
                Assert.That(definition.Description, Is.Not.Null.And.Not.Empty, $"{definition.Kind} description");
                Assert.That(ContainsBrokenText(definition.Title), Is.False, $"{definition.Kind} title");
                Assert.That(ContainsBrokenText(definition.Description), Is.False, $"{definition.Kind} description");
            }
        }

        /// <summary>현재 영어 UI 정책에 맞춰 업그레이드 문구에 한글이 섞이지 않았는지 확인한다.</summary>
        [Test]
        public void UpgradeCatalog_ProvidesKoreanAndEnglishRuntimeText()
        {
            GameLocalization.SetLanguage(GameLanguage.Korean);
            foreach (var definition in LoadDefinitions())
            {
                Assert.That(ContainsHangul(definition.Title), Is.True, $"{definition.Kind} Korean title");
                Assert.That(ContainsHangul(definition.Description), Is.True, $"{definition.Kind} Korean description");
            }

            GameLocalization.SetLanguage(GameLanguage.English);
            foreach (var definition in LoadDefinitions())
            {
                Assert.That(ContainsHangul(definition.Title), Is.False, $"{definition.Kind} English title");
                Assert.That(ContainsHangul(definition.Description), Is.False, $"{definition.Kind} English description");
            }

            GameLocalization.SetLanguage(GameLanguage.System);
        }

        [Test]
        public void UnsupportedSystemLanguage_ResolvesToSupportedFallback()
        {
            var resolved = GameLocalization.Resolve(GameLanguage.System);
            Assert.That(resolved, Is.EqualTo(GameLanguage.Korean).Or.EqualTo(GameLanguage.English));
        }

        private static bool ContainsBrokenText(string value) =>
            value.Contains('\uFFFD') || value.Contains("????");

        private static bool ContainsHangul(string value) =>
            value.Any(character => character is >= '\uAC00' and <= '\uD7A3');

        private static UpgradeDefinition[] LoadDefinitions() =>
            AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { "Assets/_Project/Data/Upgrades" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<UpgradeDefinition>)
                .ToArray();
    }
}
