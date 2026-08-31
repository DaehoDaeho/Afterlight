using Afterlight.Combat;
using Afterlight.Gameplay;
using Afterlight.UI;
using NUnit.Framework;
using UnityEngine;

namespace Afterlight.Tests
{
    /// <summary>플랫폼별 화면 비율과 터치 입력 보정이 의도한 난이도 범위를 지키는지 검사한다.</summary>
    public sealed class CrossPlatformDifficultyTests
    {
        [Test]
        public void BalancedRange_BuffsPortraitAndCapsWideScreenAdvantage()
        {
            var mobile = PlatformWeaponRange.CalculateBalancedRadius(5.2f, 6.5f, 0.45f);
            var desktop = PlatformWeaponRange.CalculateBalancedRadius(5.2f, 6.5f, 16f / 9f);

            Assert.That(mobile, Is.EqualTo(5.84f).Within(0.03f));
            Assert.That(desktop, Is.EqualTo(8.58f).Within(0.01f));
            Assert.That(desktop, Is.LessThan(9f));
        }

        [Test]
        public void TouchJoystick_ReachesFullSpeedBeforeOuterEdge()
        {
            var halfDrag = FloatingJoystickView.CalculateTouchDirection(
                Vector2.right * 32.5f, 100f, 0.1f, 0.65f);
            var fullDrag = FloatingJoystickView.CalculateTouchDirection(
                Vector2.right * 65f, 100f, 0.1f, 0.65f);

            Assert.That(halfDrag.magnitude, Is.GreaterThan(0.4f));
            Assert.That(fullDrag.magnitude, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void SpawnMargins_KeepPlatformsCloseWithoutBeingIdentical()
        {
            Assert.That(PlatformSpawnPositionCalculator.SelectMargin(1.25f, 1.35f),
                Is.EqualTo(1.25f).Or.EqualTo(1.35f));
        }
    }
}
