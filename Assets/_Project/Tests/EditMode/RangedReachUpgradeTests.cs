using Afterlight.Combat;
using Afterlight.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Afterlight.Tests
{
    /// <summary>공통 원거리 강화가 무기와 시야에 함께 적용되고 카메라 상한을 지키는지 검사한다.</summary>
    public sealed class RangedReachUpgradeTests
    {
        [Test]
        public void Apply_ExpandsAllRangedWeaponsAndCapsVision()
        {
            var root = new GameObject("RangedReachUpgradeTest");
            var camera = root.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.5f;
            var pulse = root.AddComponent<PulseNeedleWeapon>();
            var arc = root.AddComponent<ArcRelayWeapon>();
            var frost = root.AddComponent<FrostCoreWeapon>();
            var controller = root.AddComponent<RangedReachUpgradeController>();

            SetReference(controller, "_pulseNeedle", pulse);
            SetReference(controller, "_arcRelay", arc);
            SetReference(controller, "_frostCore", frost);
            SetReference(controller, "_worldCamera", camera);
            for (var index = 0; index < 3; index++) controller.Apply(1.15f);

            Assert.That(pulse.AcquisitionRadius, Is.EqualTo(7.91f).Within(0.02f));
            Assert.That(arc.AcquisitionRadius, Is.EqualTo(7.91f).Within(0.02f));
            Assert.That(frost.AcquisitionRadius, Is.EqualTo(10.65f).Within(0.02f));
            Assert.That(camera.orthographicSize, Is.EqualTo(8f).Within(0.001f));
            Object.DestroyImmediate(root);
        }

        private static void SetReference(Object target, string fieldName, Object value)
        {
            var field = target.GetType().GetField(
                fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field.SetValue(target, value);
        }
    }
}
