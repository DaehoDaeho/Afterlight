using System.IO;
using Afterlight.Gameplay;
using NUnit.Framework;

namespace Afterlight.Tests.EditMode
{
    /// <summary>설정 보정, 프로필 누적, JSON 저장소의 복구 동작을 검증한다.</summary>
    public sealed class PersistenceTests
    {
        private string _temporaryDirectory;

        [SetUp]
        public void SetUp()
        {
            _temporaryDirectory = Path.Combine(
                Path.GetTempPath(), "AfterlightTests", System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_temporaryDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_temporaryDirectory))
                Directory.Delete(_temporaryDirectory, true);
        }

        [Test]
        public void SettingsSanitize_ClampsValuesAndSelectsSupportedFrameRate()
        {
            var settings = new GameSettingsData
            {
                MasterVolume = 2f,
                MusicVolume = -1f,
                EffectsVolume = 0.5f,
                TargetFrameRate = 48,
                Language = (GameLanguage)99
            };

            settings.Sanitize();

            Assert.That(settings.MasterVolume, Is.EqualTo(1f));
            Assert.That(settings.MusicVolume, Is.EqualTo(0f));
            Assert.That(settings.EffectsVolume, Is.EqualTo(0.5f));
            Assert.That(settings.TargetFrameRate, Is.EqualTo(60));
            Assert.That(settings.Language, Is.EqualTo(GameLanguage.System));
        }

        [Test]
        public void RecordRun_AccumulatesRunsVictoriesAndBestTime()
        {
            var profile = new PlayerProfileData();
            profile.RecordRun(false, 120f);
            profile.RecordRun(true, 90f);

            Assert.That(profile.TotalRuns, Is.EqualTo(2));
            Assert.That(profile.Victories, Is.EqualTo(1));
            Assert.That(profile.BestSurvivalSeconds, Is.EqualTo(120f));
        }

        [Test]
        public void DetailedRun_AccumulatesMetaStatisticsAndDiscoveries()
        {
            var profile = new PlayerProfileData();
            profile.RecordRun(false, 210f, 65, 8, 1 << 0);
            profile.RecordRun(false, 330f, 45, 11, (1 << 1) | (1 << 5));

            Assert.That(profile.TotalEnemiesDefeated, Is.EqualTo(110));
            Assert.That(profile.BestLevel, Is.EqualTo(11));
            Assert.That(profile.DiscoveredEnemyMask, Is.EqualTo((1 << 0) | (1 << 1) | (1 << 5)));
        }

        [Test]
        public void AchievementRules_UnlockFromAccumulatedProfile()
        {
            var profile = new PlayerProfileData();
            profile.RecordRun(true, 480f, 100, 12, (1 << 5) | (1 << 6));
            var expected = MetaAchievement.FirstRun | MetaAchievement.Survivor |
                           MetaAchievement.Hunter | MetaAchievement.EliteBreaker |
                           MetaAchievement.NetworkRestored;

            Assert.That(profile.AchievementMask, Is.EqualTo((int)expected));
        }

        [Test]
        public void ProfileSanitize_RemovesUnsupportedFlagsAndNegativeValues()
        {
            var profile = new PlayerProfileData
            {
                TotalRuns = -3,
                Victories = 8,
                TotalEnemiesDefeated = -20,
                BestLevel = -2,
                DiscoveredEnemyMask = int.MaxValue,
                AchievementMask = int.MaxValue
            };

            profile.Sanitize();

            Assert.That(profile.TotalRuns, Is.Zero);
            Assert.That(profile.Victories, Is.Zero);
            Assert.That(profile.TotalEnemiesDefeated, Is.Zero);
            Assert.That(profile.BestLevel, Is.Zero);
            Assert.That(profile.DiscoveredEnemyMask, Is.EqualTo(0x7F));
            Assert.That(profile.AchievementMask, Is.EqualTo(0x1F));
        }

        [Test]
        public void Repository_SaveAndLoad_RoundTripsData()
        {
            var path = Path.Combine(_temporaryDirectory, "save.json");
            var repository = new JsonGameSaveRepository(path);
            var data = new GameSaveData();
            data.Profile.RecordRun(true, 480f);
            data.Settings.TargetFrameRate = 30;
            data.Profile.TutorialCompleted = true;

            repository.Save(data);
            var loaded = repository.Load();

            Assert.That(loaded.Profile.TotalRuns, Is.EqualTo(1));
            Assert.That(loaded.Profile.Victories, Is.EqualTo(1));
            Assert.That(loaded.Profile.BestSurvivalSeconds, Is.EqualTo(480f));
            Assert.That(loaded.Settings.TargetFrameRate, Is.EqualTo(30));
            Assert.That(loaded.Profile.TutorialCompleted, Is.True);
        }

        [Test]
        public void Repository_LoadCorruptFile_ReturnsDefaults()
        {
            var path = Path.Combine(_temporaryDirectory, "save.json");
            File.WriteAllText(path, "{not-valid-json");
            var repository = new JsonGameSaveRepository(path);

            var loaded = repository.Load();

            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.Version, Is.EqualTo(GameSaveData.CurrentVersion));
            Assert.That(loaded.Profile.TotalRuns, Is.Zero);
            Assert.That(loaded.Settings.TargetFrameRate, Is.EqualTo(60));
        }
    }
}
