using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using NUnit.Framework;
using UnityEditor;

namespace Afterlight.Tests
{
    /// <summary>초반 학습 구간과 적 역할 도입 시점이 접근성 기준을 계속 만족하는지 검증한다.</summary>
    public sealed class DifficultyCurveTests
    {
        private const string SchedulePath = "Assets/_Project/Data/VerticalSliceWaveSchedule.asset";
        private const string CrawlerPath = "Assets/_Project/Data/Enemies/ScrapCrawler.asset";

        [Test]
        public void OpeningCrawler_IsDefeatedByOneBasePulseAndDealsForgivingDamage()
        {
            var crawler = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(CrawlerPath);
            Assert.That(crawler.MaximumHealth, Is.LessThanOrEqualTo(10f));
            Assert.That(crawler.ContactDamage, Is.LessThanOrEqualTo(6f));
        }

        [Test]
        public void FirstMinute_SpawnRateStaysBelowBasePulseFireRate()
        {
            var schedule = AssetDatabase.LoadAssetAtPath<WaveSchedule>(SchedulePath);
            foreach (var segment in schedule.Segments.Where(segment => segment.EndTime <= 60f))
            {
                Assert.That(segment.Groups.Sum(group => group.RatePerSecond), Is.LessThan(1.34f),
                    $"Opening spawn rate is too high at {segment.StartTime}-{segment.EndTime}s.");
            }
        }

        [Test]
        public void EnemyRoles_AreIntroducedInReadableOrder()
        {
            var schedule = AssetDatabase.LoadAssetAtPath<WaveSchedule>(SchedulePath);
            Assert.That(FirstAppearance(schedule, EnemyKind.RustRunner), Is.EqualTo(60f));
            Assert.That(FirstAppearance(schedule, EnemyKind.ShieldHusk), Is.EqualTo(120f));
            Assert.That(FirstAppearance(schedule, EnemyKind.SparkSpitter), Is.EqualTo(180f));
            Assert.That(FirstAppearance(schedule, EnemyKind.PatchNode), Is.EqualTo(270f));
        }

        private static float FirstAppearance(WaveSchedule schedule, EnemyKind kind) => schedule.Segments
            .Where(segment => segment.Groups.Any(group => group.Enemy.Kind == kind && group.RatePerSecond > 0f))
            .Min(segment => segment.StartTime);
    }
}
