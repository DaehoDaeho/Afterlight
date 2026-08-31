using Afterlight.UI;
using NUnit.Framework;
using UnityEngine;

namespace Afterlight.Tests.EditMode
{
    /// <summary>대표 Android 세로 화면의 Safe Area 앵커 계산을 검증한다.</summary>
    public sealed class SafeAreaTests
    {
        [Test]
        public void FullScreen_ReturnsFullAnchors()
        {
            var result = SafeAreaFitter.CalculateAnchors(new Rect(0f, 0f, 1080f, 1920f), 1080, 1920);
            Assert.That(result, Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
        }

        [Test]
        public void PortraitNotch_ConvertsPixelInsetsToNormalizedAnchors()
        {
            var result = SafeAreaFitter.CalculateAnchors(new Rect(0f, 96f, 1080f, 2208f), 1080, 2400);
            Assert.That(result.xMin, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(result.yMin, Is.EqualTo(0.04f).Within(0.0001f));
            Assert.That(result.xMax, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(result.yMax, Is.EqualTo(0.96f).Within(0.0001f));
        }

        [Test]
        public void InvalidScreenSize_ReturnsSafeDefault()
        {
            var result = SafeAreaFitter.CalculateAnchors(new Rect(10f, 10f, 100f, 100f), 0, 0);
            Assert.That(result, Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
        }

        [Test]
        public void OutOfBoundsSafeArea_IsClamped()
        {
            var result = SafeAreaFitter.CalculateAnchors(new Rect(-50f, -20f, 1200f, 2100f), 1080, 1920);
            Assert.That(result.xMin, Is.EqualTo(0f));
            Assert.That(result.yMin, Is.EqualTo(0f));
            Assert.That(result.xMax, Is.EqualTo(1f));
            Assert.That(result.yMax, Is.EqualTo(1f));
        }
    }
}
