using Afterlight.Gameplay;
using NUnit.Framework;

namespace Afterlight.Tests
{
    /// <summary>레벨별 필요 경험치가 기획 공식과 대표 경계값에서 일치하는지 확인한다.</summary>
    public sealed class ProgressionTests
    {
        [Test]
        public void CombinedMovementInput_NormalizesDiagonalAndOpposingDirections()
        {
            var diagonal = PlayerMovementController.NormalizeCombinedDirection(
                new UnityEngine.Vector2(1f, 1f));
            var opposing = PlayerMovementController.NormalizeCombinedDirection(UnityEngine.Vector2.zero);

            Assert.That(diagonal.magnitude, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(diagonal.x, Is.EqualTo(diagonal.y).Within(0.0001f));
            Assert.That(opposing, Is.EqualTo(UnityEngine.Vector2.zero));
        }

        [TestCase(0f, 0f, 0f, 0f)]
        [TestCase(27f, -26f, 30f, -30f)]
        [TestCase(1003f, -998f, 1000f, -1000f)]
        public void RepeatingFloor_SnapsNearPlayerAtAnyDistance(
            float x, float y, float expectedX, float expectedY)
        {
            var center = CameraFollowController.CalculateFloorCenter(
                new UnityEngine.Vector3(x, y, 0f), 10f);
            Assert.That(center.x, Is.EqualTo(expectedX));
            Assert.That(center.y, Is.EqualTo(expectedY));
            Assert.That(UnityEngine.Mathf.Abs(center.x - x), Is.LessThanOrEqualTo(5f));
            Assert.That(UnityEngine.Mathf.Abs(center.y - y), Is.LessThanOrEqualTo(5f));
        }

        [Test]
        public void CameraStartingView_WidensOnlyOnMobile()
        {
            const float sceneSize = 6.5f;
            const float mobileSize = 7.25f;
            Assert.That(CameraFollowController.CalculateStartingOrthographicSize(
                sceneSize, false, mobileSize), Is.EqualTo(sceneSize));
            Assert.That(CameraFollowController.CalculateStartingOrthographicSize(
                sceneSize, true, mobileSize), Is.EqualTo(mobileSize));
            Assert.That(CameraFollowController.CalculateStartingOrthographicSize(
                7.8f, true, mobileSize), Is.EqualTo(7.8f),
                "씬에 더 넓은 시야가 지정되어 있으면 모바일 정책이 이를 축소하면 안 됩니다.");
        }

        [TestCase(1, 8)]
        [TestCase(2, 11)]
        [TestCase(5, 26)]
        [TestCase(10, 65)]
        [TestCase(30, 413)]
        public void RequiredExperience_MatchesFormula(int level, int expected)
        {
            Assert.That(PlayerProgression.CalculateRequiredExperience(level), Is.EqualTo(expected));
        }

        /// <summary>각 무기의 확정 해금 구간이 경계 레벨을 포함하는지 검증한다.</summary>
        [TestCase(2, 3, 5, false)]
        [TestCase(3, 3, 5, true)]
        [TestCase(5, 3, 5, true)]
        [TestCase(6, 3, 5, false)]
        [TestCase(6, 6, 8, true)]
        [TestCase(9, 9, 11, true)]
        [TestCase(12, 9, 11, false)]
        public void UnlockMilestone_IncludesOnlyConfiguredLevelRange(
            int level,
            int minimumLevel,
            int maximumLevel,
            bool expected)
        {
            Assert.That(
                PlayerUpgradeController.IsWithinUnlockMilestone(level, minimumLevel, maximumLevel),
                Is.EqualTo(expected));
        }

        /// <summary>잘못된 구간 설정은 어떤 레벨에서도 활성화되지 않아야 한다.</summary>
        [Test]
        public void UnlockMilestone_RejectsInvalidRanges()
        {
            Assert.That(PlayerUpgradeController.IsWithinUnlockMilestone(3, 0, 5), Is.False);
            Assert.That(PlayerUpgradeController.IsWithinUnlockMilestone(5, 7, 6), Is.False);
        }

        /// <summary>회복 카드는 실제로 잃은 체력이 있을 때만 후보가 되는지 검증한다.</summary>
        [TestCase(100f, 100f, false)]
        [TestCase(99.995f, 100f, false)]
        [TestCase(99f, 100f, true)]
        [TestCase(1f, 100f, true)]
        [TestCase(-1f, 100f, false)]
        [TestCase(50f, 0f, false)]
        public void RepairEligibility_RequiresMeaningfulMissingHealth(
            float currentHealth,
            float maximumHealth,
            bool expected)
        {
            Assert.That(
                PlayerUpgradeController.CanOfferRepair(currentHealth, maximumHealth),
                Is.EqualTo(expected));
        }
    }
}
