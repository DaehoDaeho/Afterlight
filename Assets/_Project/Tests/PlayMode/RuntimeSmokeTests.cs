using System.Collections;
using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using Afterlight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Profiling;

namespace Afterlight.Tests.PlayMode
{
    /// <summary>
    /// 실제 런타임 씬을 열어 메뉴, 생성, 전투, 성장, 보스와 승패 흐름을 확인한다.
    /// 외부 기기 없이도 직렬화 누락과 초기화 순서 오류를 조기에 검출한다.
    /// </summary>
    public sealed class RuntimeSmokeTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GamePersistenceController.SuppressDiskWritesForTests = true;
            RunTelemetryRecorder.SuppressDiskWritesForTests = true;
            DevelopmentRunSession.SelectedPreset = DevelopmentRunPreset.Standard;
            DevelopmentRunSession.AutoRestartEnabled = false;
            FirstRunTutorialController.SuppressForTests = true;
            PlayerActor.SuppressDamageForTests = false;
            EnemyActor.SuppressBossDamageForTests = false;
            Time.timeScale = 1f;
            yield return DestroyPersistentServices();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return DestroyPersistentServices();
            GamePersistenceController.SuppressDiskWritesForTests = false;
            RunTelemetryRecorder.SuppressDiskWritesForTests = false;
            DevelopmentRunSession.SelectedPreset = DevelopmentRunPreset.Standard;
            DevelopmentRunSession.AutoRestartEnabled = false;
            FirstRunTutorialController.SuppressForTests = false;
            PlayerActor.SuppressDamageForTests = false;
            EnemyActor.SuppressBossDamageForTests = false;
        }

        [UnityTest]
        public IEnumerator MainMenu_BootsWithNavigationPersistenceAndMetaUi()
        {
            yield return LoadScene("MainMenu");

            Assert.That(Object.FindFirstObjectByType<MainMenuController>(), Is.Not.Null);
            Assert.That(Object.FindFirstObjectByType<GamePersistenceController>(), Is.Not.Null);
            Assert.That(Object.FindFirstObjectByType<GameAudioController>(), Is.Not.Null);
            Assert.That(Object.FindFirstObjectByType<MainMenuView>(), Is.Not.Null);
            Assert.That(Object.FindFirstObjectByType<MetaProgressionView>(), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Gameplay_SpawnsEnemiesAndPulseNeedleDamagesThem()
        {
            yield return LoadScene("Gameplay");
            var pool = Object.FindFirstObjectByType<EnemyPool>();
            Assert.That(Object.FindFirstObjectByType<RunTelemetryRecorder>(), Is.Not.Null,
                "로컬 런 텔레메트리 기록기가 Gameplay 씬에 없습니다.");
            Assert.That(Object.FindObjectsByType<RunTelemetrySummaryView>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(), Is.Not.Null,
                "개발 빌드용 텔레메트리 UGUI가 Gameplay 씬에 없습니다.");
            var damageObserved = false;
            pool.EnemyDamaged += (_, _, _, _) => damageObserved = true;

            // 반경 8에서 생성된 적이 세로 화면 안쪽의 자동 조준 반경까지 접근할 시간을 준다.
            yield return new WaitForSeconds(5f);

            // 접근성 곡선에서는 기본 적이 한 발에 죽으므로 특정 프레임에 살아 있는 적 수를 요구하지 않는다.
            // 피해 이벤트가 관찰되면 생성과 자동 공격 경로가 모두 실행된 것이다.
            Assert.That(damageObserved, Is.True, "첫 웨이브 생성 또는 펄스 니들 자동 공격이 발생하지 않았습니다.");
        }

        [UnityTest]
        public IEnumerator DeathShardUnlock_EnemyDeathLaunchesExactlyThreeShards()
        {
            yield return LoadScene("Gameplay");
            var upgrades = Object.FindFirstObjectByType<PlayerUpgradeController>();
            var weapon = Object.FindFirstObjectByType<DeathShardWeapon>();

            Assert.That(weapon, Is.Not.Null, "Gameplay 씬에 파열 파편 무기가 없습니다.");
            Assert.That(weapon.enabled, Is.True,
                "파열 파편 프리팹 참조가 누락되어 무기가 초기화되지 않았습니다.");
            Assert.That(upgrades.DebugApplyUpgrade(UpgradeKind.DeathShardUnlock), Is.True,
                "파열 파편 해금 카드가 실제 무기에 적용되지 않았습니다.");

            // 첫 웨이브의 실제 적을 기다린 뒤, 실기와 동일한 피해/사망/풀 반환 경로를 통과시킨다.
            EnemyActor victim = null;
            for (var frame = 0; frame < 180 && victim == null; frame++)
            {
                victim = Object.FindObjectsByType<EnemyActor>(
                        FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .FirstOrDefault(enemy => enemy.CurrentHealth > 0f);
                yield return null;
            }

            Assert.That(victim, Is.Not.Null, "파열 파편 통합 테스트용 적이 생성되지 않았습니다.");
            victim.TakeDamage(victim.MaximumHealth * 2f, weapon.gameObject);
            yield return null;

            Assert.That(weapon.ActiveShardCount, Is.EqualTo(DeathShardWeapon.ShardsPerDeath),
                "해금 후 적 한 마리가 사망하면 파편 세 개가 즉시 활성화되어야 합니다.");
            var lightningRoots = Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(item => item.name == "LightningVisuals").ToArray();
            Assert.That(lightningRoots.Length, Is.EqualTo(1),
                "LightningVisuals 루트가 중복 생성되면 안 됩니다.");
            var lightningRoot = lightningRoots[0];
            Assert.That(lightningRoot.GetComponentsInChildren<LineRenderer>(true)
                    .All(line => !line.enabled && !line.gameObject.activeSelf), Is.True,
                "파열 파편 해금 또는 발동이 낙뢰 라인을 활성화하면 안 됩니다.");
        }

        [UnityTest]
        public IEnumerator MineExplosionFeedback_EmitsFlashSparksAndShockwave()
        {
            yield return LoadScene("Gameplay");
            var feedback = Object.FindFirstObjectByType<CombatFeedbackEmitter>();
            Assert.That(feedback, Is.Not.Null, "전투 피드백 재생기가 Gameplay 씬에 없습니다.");

            // 실제 지뢰 폭발과 같은 공개 경로를 호출해 사전 배치된 세 겹의 효과가 모두 방출되는지 확인한다.
            feedback.PlayMineExplosion(Vector3.zero, 1.2f);
            yield return null;

            var mineParticles = feedback.GetComponentsInChildren<ParticleSystem>(true)
                .Where(system => system.name.StartsWith("Mine"))
                .ToArray();
            Assert.That(mineParticles.Length, Is.EqualTo(3), "지뢰 폭발 파티클 계층이 3개가 아닙니다.");
            Assert.That(mineParticles.All(system => system.particleCount > 0), Is.True,
                "섬광, 불꽃, 충격파 중 방출되지 않은 지뢰 효과가 있습니다.");
        }

        [UnityTest]
        public IEnumerator LightningStrike_EmitsStretchedSparksAndClearsBolt()
        {
            yield return LoadScene("Gameplay");
            var weapon = Object.FindFirstObjectByType<LightningStormWeapon>();
            weapon.DebugStrikeForTests(Vector2.zero);
            yield return null;

            var particles = Object.FindObjectsByType<ParticleSystem>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(system => system.name.StartsWith("Lightning"))
                .ToArray();
            Assert.That(particles.Length, Is.EqualTo(2));
            Assert.That(particles.All(system => system.particleCount > 0), Is.True,
                "낙뢰 지점에서 두 겹의 방사형 스파크가 방출되어야 합니다.");
            Assert.That(particles.All(system =>
                    system.GetComponent<ParticleSystemRenderer>().renderMode == ParticleSystemRenderMode.Stretch),
                Is.True, "낙뢰 파티클이 네모 빌보드가 아닌 늘어난 불꽃 형태여야 합니다.");

            var activeLine = Object.FindObjectsByType<LineRenderer>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(line => line.name.StartsWith("LightningBolt_") && line.enabled);
            Assert.That(activeLine, Is.Not.Null, "낙뢰 순간의 번개 줄기가 표시되지 않았습니다.");
            yield return new WaitForSeconds(0.2f);
            Assert.That(activeLine.enabled, Is.False, "낙뢰 줄기가 종료 후 점으로 남았습니다.");
            Assert.That(activeLine.positionCount, Is.Zero, "숨긴 낙뢰 라인의 정점이 초기화되지 않았습니다.");
        }

        [UnityTest]
        public IEnumerator ExperienceGain_OpensLevelUpUgui()
        {
            yield return LoadScene("Gameplay");
            var progression = Object.FindFirstObjectByType<PlayerProgression>();
            progression.ReceiveExperience(30);
            yield return null;

            var panel = FindObjectByName("LevelUpPanel");
            Assert.That(progression.Level, Is.GreaterThan(1));
            Assert.That(panel.activeSelf, Is.True, "레벨업 UGUI가 열리지 않았습니다.");
            Assert.That(Time.timeScale, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator ExperiencePool_ConsolidatesWithoutLosingValueAndKeepsNewDropVisible()
        {
            yield return LoadScene("Gameplay");
            var pool = Object.FindFirstObjectByType<ExperienceCellPool>();
            var initialValue = pool.ActiveExperienceValue;
            const int dropCount = 300;

            // 플레이어의 즉시 획득 반경 밖에 연속 드롭하여 필드 상한 상황을 재현한다.
            for (var index = 0; index < dropCount; index++)
            {
                var position = new Vector3(20f + index * 0.02f, 20f, 0f);
                pool.Spawn(position, 1);
            }

            Assert.That(pool.ActiveExperienceValue, Is.EqualTo(initialValue + dropCount),
                "구슬 병합 과정에서 경험치가 소실되었습니다.");
            Assert.That(pool.ActiveCount, Is.LessThanOrEqualTo(pool.SoftLimit),
                "병합 후 활성 구슬 수가 소프트 상한을 초과했습니다.");
            Assert.That(pool.CreatedCount, Is.LessThan(pool.HardLimit),
                "병합이 하드 상한 도달 전에 풀 공간을 확보하지 못했습니다.");

            var newestDrop = Object.FindObjectsByType<ExperienceCellActor>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Any(cell => Vector3.Distance(cell.transform.position,
                    new Vector3(20f + (dropCount - 1) * 0.02f, 20f, 0f)) < 0.01f);
            Assert.That(newestDrop, Is.True, "가장 최근 처치 위치에 새 경험치 구슬이 생성되지 않았습니다.");
        }

        [UnityTest]
        public IEnumerator LevelUpModal_BlocksPauseOverlayAndKeepsGameplayStopped()
        {
            yield return LoadScene("Gameplay");
            var progression = Object.FindFirstObjectByType<PlayerProgression>();
            var flow = Object.FindFirstObjectByType<GameFlowController>();
            progression.ReceiveExperience(30);
            yield return null;

            flow.Pause();
            yield return null;

            Assert.That(flow.IsPaused, Is.False,
                "강화 선택 중에는 일반 일시정지 화면이 열리면 안 됩니다.");
            Assert.That(FindObjectByName("LevelUpPanel").activeSelf, Is.True);
            Assert.That(FindObjectByName("PausePanel").activeSelf, Is.False);
            Assert.That(Time.timeScale, Is.Zero,
                "강화 선택이 끝나기 전에 게임 시간이 재개되면 안 됩니다.");
        }

        [UnityTest]
        public IEnumerator TutorialUgui_AdvancesFourStepsAndResumesRun()
        {
            yield return LoadScene("Gameplay");
            var tutorial = Object.FindFirstObjectByType<FirstRunTutorialController>();
            var panel = FindObjectByName("TutorialPanel");

            tutorial.Open();
            yield return null;
            Assert.That(tutorial.IsOpen, Is.True);
            Assert.That(panel.activeSelf, Is.True);
            Assert.That(Time.timeScale, Is.Zero);

            for (var index = 0; index < FirstRunTutorialController.StepCount; index++)
                tutorial.Next();
            yield return null;

            Assert.That(tutorial.IsOpen, Is.False);
            Assert.That(panel.activeSelf, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator BossCanSpawnAndBeDefeatedForVictory()
        {
            yield return LoadScene("Gameplay");
            var director = Object.FindFirstObjectByType<RunEncounterDirector>();
            bool? result = null;
            director.RunFinished += victory => result = victory;
            director.DebugSetElapsedTime(779.99f);
            yield return null;
            yield return null;

            var boss = Object.FindObjectsByType<EnemyActor>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(enemy => enemy.Kind == EnemyKind.RootNetworkCore);
            Assert.That(boss, Is.Not.Null, "보스가 지정 시각에 생성되지 않았습니다.");
            boss.TakeDamage(boss.MaximumHealth * 2f, boss.gameObject);
            yield return null;

            Assert.That(result, Is.True, "보스 처치가 승리로 연결되지 않았습니다.");
        }

        [UnityTest]
        public IEnumerator BossEncounter_AutomaticTargetingStillChoosesNearestEnemy()
        {
            yield return LoadScene("Gameplay");
            var director = Object.FindFirstObjectByType<RunEncounterDirector>();
            director.DebugSetElapsedTime(779.99f);
            yield return null;
            yield return null;

            var player = Object.FindFirstObjectByType<PlayerActor>();
            var registry = Object.FindFirstObjectByType<EnemyTargetRegistry>();
            var enemies = Object.FindObjectsByType<EnemyActor>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var boss = enemies.FirstOrDefault(enemy => enemy.Kind == EnemyKind.RootNetworkCore);
            var nearbyEnemy = enemies.FirstOrDefault(enemy => enemy.Kind != EnemyKind.RootNetworkCore);
            Assert.That(boss, Is.Not.Null);
            Assert.That(nearbyEnemy, Is.Not.Null);

            nearbyEnemy.transform.position = player.transform.position + Vector3.right;
            boss.transform.position = player.transform.position + Vector3.right * 5f;
            Assert.That(registry.TryGetNearest(player.transform.position, 10f, out var target), Is.True);
            Assert.That(target, Is.SameAs(nearbyEnemy),
                "보스가 사거리 안에 있어도 플레이어와 가장 가까운 적을 먼저 조준해야 합니다.");
        }

        [UnityTest]
        public IEnumerator PlayerDeathFinishesRunAsDefeat()
        {
            yield return LoadScene("Gameplay");
            var director = Object.FindFirstObjectByType<RunEncounterDirector>();
            var player = Object.FindFirstObjectByType<PlayerActor>();
            bool? result = null;
            director.RunFinished += victory => result = victory;
            player.TakeDamage(player.MaximumHealth * 2f, player.gameObject);
            yield return null;

            Assert.That(result, Is.False, "플레이어 사망이 패배로 연결되지 않았습니다.");
        }

        [UnityTest]
        public IEnumerator BossDevelopmentPreset_AppliesBuildAndMovesBothTimelines()
        {
            DevelopmentRunSession.SelectedPreset = DevelopmentRunPreset.Boss;
            yield return LoadScene("Gameplay");
            var run = Object.FindFirstObjectByType<RunEncounterDirector>();
            var waves = Object.FindFirstObjectByType<EnemySpawnDirector>();
            var upgrades = Object.FindFirstObjectByType<PlayerUpgradeController>();

            Assert.That(run.ElapsedTime, Is.GreaterThanOrEqualTo(419.5f));
            Assert.That(waves.ElapsedTime, Is.GreaterThanOrEqualTo(419.5f));
            Assert.That(upgrades.GetRank(UpgradeKind.OrbitUnlock), Is.EqualTo(1));
            Assert.That(upgrades.GetRank(UpgradeKind.ArcUnlock), Is.EqualTo(1));
            Assert.That(upgrades.GetRank(UpgradeKind.MineUnlock), Is.EqualTo(1));
            Assert.That(DevelopmentRunSession.GetBuild(DevelopmentRunPreset.Boss).Count,
                Is.EqualTo(18));
        }

        [UnityTest]
        public IEnumerator OrbitUnlock_ActivatesBladeAndCannotBeAppliedTwice()
        {
            yield return LoadScene("Gameplay");
            var upgrades = Object.FindFirstObjectByType<PlayerUpgradeController>();
            var orbit = Object.FindFirstObjectByType<OrbitCutterWeapon>();
            var blades = Object.FindObjectsByType<OrbitBladeActor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            Assert.That(orbit.IsUnlocked, Is.False);
            Assert.That(upgrades.DebugApplyUpgrade(UpgradeKind.OrbitUnlock), Is.True);
            yield return null;

            Assert.That(orbit.IsUnlocked, Is.True, "오비트 커터 해금 상태가 무기에 반영되어야 합니다.");
            Assert.That(blades.Count(blade => blade.gameObject.activeInHierarchy), Is.EqualTo(1),
                "해금 직후 첫 오비트 칼날 하나가 보여야 합니다.");
            Assert.That(upgrades.DebugApplyUpgrade(UpgradeKind.OrbitUnlock), Is.False,
                "영구 해금 카드는 두 번 적용될 수 없어야 합니다.");
        }

        [UnityTest]
        public IEnumerator SceneTransition_StopsPersistentTransientAudioAndChangesMusic()
        {
            yield return LoadScene("MainMenu");
            var audio = Object.FindFirstObjectByType<GameAudioController>();
            Assert.That(audio, Is.Not.Null);
            Assert.That(audio.CurrentMusicNameForTests, Is.EqualTo("title"));

            audio.PlayUiClick();
            Assert.That(audio.IsUiChannelPlayingForTests, Is.True,
                "전환 전 UI 클릭음이 실제로 재생되어야 테스트가 유효합니다.");
            Assert.That(audio.UiClickVolumeScale, Is.GreaterThanOrEqualTo(0.95f));
            Assert.That(audio.UiClickClipNameForTests, Is.EqualTo("UiClickStrong"),
                "낮은 피크의 기존 UI 음원 대신 전용 고음량 클릭음을 사용해야 합니다.");

            yield return LoadScene("Gameplay");
            audio = GameAudioController.Instance;
            Assert.That(audio.IsUiChannelPlayingForTests, Is.False,
                "이전 씬에서 시작된 UI 효과음은 Gameplay 진입 시 정지해야 합니다.");
            Assert.That(audio.IsEffectsChannelPlayingForTests, Is.False,
                "이전 씬의 일회성 효과음은 Gameplay 진입 시 남지 않아야 합니다.");
            Assert.That(audio.CurrentMusicNameForTests, Is.EqualTo("pulse"));

            audio.PlayUiClick();
            Assert.That(audio.IsUiChannelPlayingForTests, Is.True);
            yield return LoadScene("MainMenu");
            audio = GameAudioController.Instance;
            Assert.That(audio.IsUiChannelPlayingForTests, Is.False,
                "Gameplay에서 시작된 UI 효과음은 MainMenu 진입 시 정지해야 합니다.");
            Assert.That(audio.IsEffectsChannelPlayingForTests, Is.False);
            Assert.That(audio.CurrentMusicNameForTests, Is.EqualTo("title"));
        }

        [UnityTest]
        public IEnumerator HealthPickup_RestoresHealthAndPlaysItsAssignedEffect()
        {
            yield return LoadScene("Gameplay");
            var player = Object.FindFirstObjectByType<PlayerActor>();
            var spawner = Object.FindFirstObjectByType<HealthPickupSpawner>();
            var audio = GameAudioController.Instance;

            Assert.That(player, Is.Not.Null);
            Assert.That(spawner, Is.Not.Null);
            Assert.That(audio, Is.Not.Null);
            Assert.That(spawner.SpawnInterval, Is.EqualTo(30f).Within(0.001f),
                "회복 아이템은 30초 간격으로 생성되어야 합니다.");
            Assert.That(spawner.MaximumActive, Is.EqualTo(5),
                "회복 아이템 풀과 동시 활성 한도는 5개여야 합니다.");
            Assert.That(spawner.transform.childCount, Is.EqualTo(5),
                "런타임 생성·삭제 없이 재사용할 회복 아이템 5개가 사전 생성되어야 합니다.");

            player.TakeDamage(25f, player.gameObject);
            var damagedHealth = player.CurrentHealth;
            yield return new WaitForSecondsRealtime(0.6f);

            Assert.That(spawner.DebugSpawnNow(), Is.True, "테스트용 회복 아이템을 생성해야 합니다.");
            var pickup = Object.FindObjectsByType<HealthPickupActor>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault();
            Assert.That(pickup, Is.Not.Null);

            pickup.transform.position = player.transform.position;
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.That(player.CurrentHealth, Is.GreaterThan(damagedHealth),
                "회복 아이템 접촉 시 체력이 실제로 증가해야 합니다.");
            Assert.That(audio.LastEffectNameForTests, Is.EqualTo("forceField_002"),
                "회복 전용 효과음이 오디오 채널에 요청되어야 합니다.");
            Assert.That(audio.IsEffectsChannelPlayingForTests, Is.True,
                "회복 직후 효과음 채널이 실제 재생 중이어야 합니다.");

            // 첫 회복으로 최대 체력에 도달한 상태에서도 두 번째 아이템 획득음이 빠지지 않아야 한다.
            var requestCount = audio.HealthEffectRequestCountForTests;
            Assert.That(spawner.DebugSpawnNow(), Is.True);
            pickup = Object.FindObjectsByType<HealthPickupActor>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault();
            Assert.That(pickup, Is.Not.Null);
            pickup.transform.position = player.transform.position;
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.That(audio.HealthEffectRequestCountForTests, Is.EqualTo(requestCount + 1),
                "최대 체력 상태에서 아이템을 획득해도 회복음이 재생되어야 합니다.");
        }

        [UnityTest]
        public IEnumerator FrostCore_RequestsVolleySoundForTravelingShardEmission()
        {
            yield return LoadScene("Gameplay");
            var feedback = Object.FindFirstObjectByType<CombatFeedbackEmitter>();
            var core = Object.FindObjectsByType<FrostCoreActor>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault();
            Assert.That(feedback, Is.Not.Null);
            Assert.That(core, Is.Not.Null);

            var previousRequests = feedback.FrostVolleyRequestCountForTests;
            core.OnRent();
            core.Launch(Vector2.right, 1f, 3, feedback, (_, _, _, _) => { },
                actor => actor.gameObject.SetActive(false));
            core.gameObject.SetActive(true);
            yield return null;

            Assert.That(feedback.FrostVolleyRequestCountForTests, Is.EqualTo(previousRequests + 1),
                "코어가 이동 중 얼음 화살을 방사하는 순간 전용 효과음을 요청해야 합니다.");
            core.gameObject.SetActive(false);
        }

        [UnityTest]
        public IEnumerator CombatAudio_SeparatesPrioritiesAndThrottlesPulseImpacts()
        {
            yield return LoadScene("Gameplay");
            var feedback = Object.FindFirstObjectByType<CombatFeedbackEmitter>();
            var audio = GameAudioController.Instance;
            var pulseWeapon = Object.FindFirstObjectByType<PulseNeedleWeapon>();
            Assert.That(feedback, Is.Not.Null);
            Assert.That(audio, Is.Not.Null);
            Assert.That(feedback.SignatureSourcePriorityForTests,
                Is.LessThan(feedback.RepeatSourcePriorityForTests),
                "낙뢰·빙결 폭발 채널이 반복 적중음보다 높은 음성 우선순위를 가져야 합니다.");
            Assert.That(audio.CriticalEffectsPriorityForTests,
                Is.LessThan(audio.RepeatEffectsPriorityForTests),
                "피격·레벨업 채널이 반복 처치음보다 높은 음성 우선순위를 가져야 합니다.");

            // 자동 발사체가 테스트 구간에 새 적중음을 넣지 않도록 무기만 잠시 정지한다.
            if (pulseWeapon != null) pulseWeapon.enabled = false;
            yield return new WaitForSecondsRealtime(0.08f);
            var before = feedback.ImpactSoundRequestCountForTests;
            for (var index = 0; index < 12; index++)
                feedback.PlayImpact(Vector3.zero);
            Assert.That(feedback.ImpactSoundRequestCountForTests, Is.EqualTo(before + 1),
                "한 프레임의 다중 관통 적중은 하나의 충돌음으로 묶여야 합니다.");

            yield return new WaitForSecondsRealtime(0.065f);
            feedback.PlayImpact(Vector3.zero);
            Assert.That(feedback.ImpactSoundRequestCountForTests, Is.EqualTo(before + 2),
                "제한 간격 이후의 다음 적중음은 정상적으로 재생되어야 합니다.");
        }

        [UnityTest]
        public IEnumerator SignatureAudio_DucksMusicBrieflyAndRestoresIt()
        {
            yield return LoadScene("MainMenu");
            var audio = GameAudioController.Instance;
            Assert.That(audio, Is.Not.Null);

            audio.RequestSignatureDuckForTests(0.16f);
            yield return new WaitForSecondsRealtime(0.05f);
            Assert.That(audio.CurrentMusicDuckForTests, Is.LessThan(0.8f),
                "중요 효과음 시작 직후 BGM이 충분히 낮아져야 합니다.");

            yield return new WaitForSecondsRealtime(0.42f);
            Assert.That(audio.CurrentMusicDuckForTests, Is.GreaterThan(0.95f),
                "중요 효과음이 끝난 뒤 BGM이 부드럽게 원래 음량으로 복원되어야 합니다.");
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator EightMinuteSoak_CoversWavesAndStaysWithinPoolBudgets()
        {
            PlayerActor.SuppressDamageForTests = true;
            EnemyActor.SuppressBossDamageForTests = true;
            yield return LoadScene("Gameplay");
            var run = Object.FindFirstObjectByType<RunEncounterDirector>();
            var spawnDirector = Object.FindFirstObjectByType<EnemySpawnDirector>();
            var enemyPool = Object.FindFirstObjectByType<EnemyPool>();
            var projectilePool = Object.FindFirstObjectByType<ProjectilePool>();
            var enemyProjectilePool = Object.FindFirstObjectByType<EnemyProjectilePool>();
            var experiencePool = Object.FindFirstObjectByType<ExperienceCellPool>();
            var minePool = Object.FindFirstObjectByType<AfterglowMinePool>();
            var upgrades = Object.FindFirstObjectByType<PlayerUpgradeController>();
            upgrades.ChoicesPresented += (_, _) => upgrades.Select(0);

            System.GC.Collect();
            var initialMemory = Profiler.GetMonoUsedSizeLong();
            var peakMemory = initialMemory;
            var peakEnemies = 0;
            var peakProjectiles = 0;
            var peakEnemyProjectiles = 0;
            var seenKinds = new bool[7];
            var maximumFrameTime = 0f;
            var frameTimeSum = 0f;
            var sampledFrames = 0;
            var deadline = Time.realtimeSinceStartup + 50f;
            var segmentStarts = new[]
            {
                0f, 30f, 60f, 90f, 120f, 150f, 180f, 210f, 240f,
                270f, 300f, 330f, 360f, 390f, 420f, 450f, 480f,
                510f, 540f, 570f, 600f, 630f, 660f, 690f, 720f, 750f, 780f
            };
            for (var segmentIndex = 0;
                 segmentIndex < segmentStarts.Length && Time.realtimeSinceStartup < deadline;
                 segmentIndex++)
            {
                var start = segmentStarts[segmentIndex];
                run.DebugSetElapsedTime(start);
                spawnDirector.DebugSetElapsedTime(start);
                var simulationDuration = start == 180f ? 6f : start == 270f ? 13f : 1f;
                var target = start + simulationDuration;
                while (spawnDirector.ElapsedTime < target && Time.realtimeSinceStartup < deadline)
                {
                    if (Time.timeScale > 0f) Time.timeScale = 4f;
                    yield return null;
                    maximumFrameTime = Mathf.Max(maximumFrameTime, Time.unscaledDeltaTime);
                    frameTimeSum += Time.unscaledDeltaTime;
                    sampledFrames++;
                    peakEnemies = Mathf.Max(peakEnemies, enemyPool.ActiveCount);
                    peakProjectiles = Mathf.Max(peakProjectiles, projectilePool.ActiveCount);
                    peakEnemyProjectiles = Mathf.Max(peakEnemyProjectiles, enemyProjectilePool.ActiveCount);
                    peakMemory = System.Math.Max(peakMemory, Profiler.GetMonoUsedSizeLong());
                    for (var index = 0; index < seenKinds.Length; index++)
                        seenKinds[index] |= enemyPool.GetActiveCount((EnemyKind)index) > 0;
                }
            }

            Time.timeScale = 1f;
            var memoryGrowth = peakMemory - initialMemory;
            var averageFrameTime = sampledFrames > 0 ? frameTimeSum / sampledFrames : 0f;
            Debug.Log(
                $"AFTERLIGHT_SOAK_METRICS: elapsed={run.ElapsedTime:F1}s, " +
                $"frames={sampledFrames}, avgFrameMs={averageFrameTime * 1000f:F2}, " +
                $"maxFrameMs={maximumFrameTime * 1000f:F2}, peakEnemies={peakEnemies}, " +
                $"peakProjectiles={peakProjectiles}, peakEnemyProjectiles={peakEnemyProjectiles}, " +
                $"createdPools=[enemy:{enemyPool.CreatedCount}/{enemyPool.HardLimit}," +
                $"playerShot:{projectilePool.CreatedCount}/{projectilePool.HardLimit}," +
                $"enemyShot:{enemyProjectilePool.CreatedCount}/{enemyProjectilePool.HardLimit}," +
                $"xp:{experiencePool.CreatedCount}/{experiencePool.HardLimit}," +
                $"mine:{minePool.CreatedCount}/{minePool.HardLimit}], " +
                $"monoGrowthMB={memoryGrowth / (1024f * 1024f):F2}");

            Assert.That(run.ElapsedTime, Is.GreaterThanOrEqualTo(780f), "15분 런의 보스 시점까지 도달하지 못했습니다.");
            Assert.That(seenKinds.All(seen => seen), Is.True, "7종 적 또는 조우 개체가 모두 관찰되지 않았습니다.");
            Assert.That(enemyPool.CreatedCount, Is.LessThan(enemyPool.HardLimit));
            Assert.That(projectilePool.CreatedCount, Is.LessThan(projectilePool.HardLimit));
            Assert.That(enemyProjectilePool.CreatedCount, Is.LessThan(enemyProjectilePool.HardLimit));
            Assert.That(experiencePool.CreatedCount, Is.LessThan(experiencePool.HardLimit));
            Assert.That(minePool.CreatedCount, Is.LessThan(minePool.HardLimit));
            Assert.That(memoryGrowth, Is.LessThan(128L * 1024L * 1024L));
            Assert.That(maximumFrameTime, Is.LessThan(5f));
        }

        private static IEnumerator LoadScene(string sceneName)
        {
            var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (!operation.isDone) yield return null;
            yield return null;
        }

        private static GameObject FindObjectByName(string name)
        {
            return SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .First(transform => transform.name == name).gameObject;
        }

        private static IEnumerator DestroyPersistentServices()
        {
            foreach (var persistence in Object.FindObjectsByType<GamePersistenceController>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.Destroy(persistence.gameObject);
            foreach (var audio in Object.FindObjectsByType<GameAudioController>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (audio != null) Object.Destroy(audio.gameObject);
            yield return null;
        }
    }
}
