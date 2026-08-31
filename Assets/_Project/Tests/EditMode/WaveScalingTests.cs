using Afterlight.Gameplay;
using NUnit.Framework;

namespace Afterlight.Tests
{
    /// <summary>시간대 경계에서 적 피해와 이동 속도 배율이 기획 수치와 일치하는지 검사한다.</summary>
    public sealed class WaveScalingTests
    {
        [TestCase(0f, 1f)]
        [TestCase(179.99f, 1f)]
        [TestCase(180f, 1.05f)]
        [TestCase(270f, 1.1f)]
        [TestCase(360f, 1.18f)]
        [TestCase(420f, 1.28f)]
        [TestCase(480f, 1.4f)]
        public void DamageMultiplier_MatchesDesignBoundaries(float elapsed, float expected)
        {
            Assert.That(EnemySpawnDirector.GetDamageMultiplier(elapsed), Is.EqualTo(expected));
        }

        [TestCase(0f, 1f)]
        [TestCase(239.99f, 1f)]
        [TestCase(240f, 1.03f)]
        [TestCase(330f, 1.07f)]
        [TestCase(420f, 1.12f)]
        [TestCase(480f, 1.18f)]
        public void SpeedMultiplier_MatchesDesignBoundaries(float elapsed, float expected)
        {
            Assert.That(EnemySpawnDirector.GetSpeedMultiplier(elapsed), Is.EqualTo(expected));
        }
    }
}
