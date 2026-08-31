using System;
using Afterlight.Core;
using NUnit.Framework;

namespace Afterlight.Tests
{
    /// <summary>체력 도메인 모델의 경계 조건과 상태 전이를 검증한다.</summary>
    public sealed class HealthTests
    {
        /// <summary>생성된 체력은 최대치에서 시작해야 한다.</summary>
        [Test]
        public void Constructor_StartsAtMaximumHealth()
        {
            var health = new Health(100f);

            Assert.That(health.Current, Is.EqualTo(100f));
            Assert.That(health.IsAlive, Is.True);
        }

        [Test]
        public void Restore_DoesNotExceedMaximum()
        {
            var health = new Health(100f);
            health.ApplyDamage(40f);

            var restored = health.Restore(80f);

            Assert.That(restored, Is.EqualTo(40f));
            Assert.That(health.Current, Is.EqualTo(100f));
        }

        /// <summary>최대 체력이 양수가 아니면 잘못된 콘텐츠로 간주한다.</summary>
        [TestCase(0f)]
        [TestCase(-1f)]
        public void Constructor_WithInvalidMaximum_Throws(float maximum)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Health(maximum));
        }

        /// <summary>초과 피해를 받아도 현재 체력은 음수가 되지 않아야 한다.</summary>
        [Test]
        public void ApplyDamage_ClampsAtZeroAndDies()
        {
            var health = new Health(10f);

            var applied = health.ApplyDamage(25f);

            Assert.That(applied, Is.EqualTo(10f));
            Assert.That(health.Current, Is.Zero);
            Assert.That(health.IsAlive, Is.False);
        }

        /// <summary>풀에서 다시 사용될 때 Reset은 초기 생존 상태를 복원해야 한다.</summary>
        [Test]
        public void Reset_AfterDeath_RestoresMaximumHealth()
        {
            var health = new Health(30f);
            health.ApplyDamage(30f);

            health.Reset();

            Assert.That(health.Current, Is.EqualTo(30f));
            Assert.That(health.IsAlive, Is.True);
        }
    }
}
