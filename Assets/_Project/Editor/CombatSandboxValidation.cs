using System;
using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using Afterlight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Android;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>
    /// 배치모드에서 전투 샌드박스 씬의 필수 객체와 직렬화 참조를 검사한다.
    /// 누락된 참조를 실행 중 NullReferenceException으로 발견하는 대신 제작 단계에서 중단한다.
    /// </summary>
    public static class CombatSandboxValidation
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        /// <summary>필수 컴포넌트, 누락 스크립트와 빌드 씬 등록을 검증한다.</summary>
        public static void Validate()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RequireComponent<PlayerActor>(scene);
            RequireComponent<PlayerProgression>(scene);
            RequireComponent<PlayerUpgradeController>(scene);
            RequireComponent<PlayerMovementController>(scene);
            RequireComponent<DirectionalSpriteAnimator>(scene);
            RequireComponent<FloatingJoystickView>(scene);
            RequireComponent<PlayerHudView>(scene);
            RequireComponent<ProgressionHudView>(scene);
            RequireComponent<LevelUpPanelView>(scene);
            RequireComponent<EnemyPool>(scene);
            RequireComponent<EnemyProjectilePool>(scene);
            RequireComponent<ExperienceCellPool>(scene);
            RequireComponent<ProjectilePool>(scene);
            RequireComponent<PulseNeedleWeapon>(scene);
            RequireComponent<OrbitCutterWeapon>(scene);
            RequireComponent<ArcRelayWeapon>(scene);
            RequireComponent<AfterglowMineWeapon>(scene);
            RequireComponent<AfterglowMinePool>(scene);
            var combatFeedback = RequireComponent<CombatFeedbackEmitter>(scene);
            foreach (var field in new[]
                     {
                         "_mineExplosionClip", "_mineFlashParticles", "_mineSparkParticles",
                         "_mineShockwaveParticles"
                     })
            {
                RequireObjectReference(combatFeedback, field);
            }
            RequireComponent<EnemySpawnDirector>(scene);
            RequireComponent<RunEncounterDirector>(scene);
            RequireComponent<RunTelemetryRecorder>(scene);
            RequireComponent<RunTelemetrySummaryView>(scene);
            RequireComponent<RunEncounterHudView>(scene);
            RequireComponent<DevelopmentDebugController>(scene);
            RequireComponent<DevelopmentDebugView>(scene);
            var gameFlow = RequireComponent<GameFlowController>(scene);
            RequireObjectReference(gameFlow, "_upgradeController");
            RequireComponent<GameShellView>(scene);
            RequireComponent<GamePersistenceController>(scene);
            RequireComponent<SettingsPanelView>(scene);
            var gameplayAudio = RequireComponent<GameAudioController>(scene);
            RequireObjectReference(gameplayAudio, "_experienceCollectedClip");
            RequireComponent<UiAudioView>(scene);
            RequireComponent<CombatPresentationView>(scene);
            RequireComponent<SafeAreaFitter>(scene);
            RequireComponent<MinimumTouchTarget>(scene);
            RequireComponent<FirstRunTutorialController>(scene);
            RequireComponent<FirstRunTutorialView>(scene);
            RequireComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(scene);
            ValidateSingleAudioListener(scene);
            ValidateTouchTargets(scene);

            var mainMenuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);
            RequireComponent<MainMenuController>(mainMenuScene);
            RequireComponent<MainMenuView>(mainMenuScene);
            RequireComponent<UnityEngine.UI.CanvasScaler>(mainMenuScene);
            RequireComponent<GamePersistenceController>(mainMenuScene);
            RequireComponent<SettingsPanelView>(mainMenuScene);
            var menuAudio = RequireComponent<GameAudioController>(mainMenuScene);
            RequireObjectReference(menuAudio, "_experienceCollectedClip");
            RequireComponent<UiAudioView>(mainMenuScene);
            RequireComponent<SafeAreaFitter>(mainMenuScene);
            RequireComponent<MinimumTouchTarget>(mainMenuScene);
            RequireComponent<MetaProgressionView>(mainMenuScene);
            RequireComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(mainMenuScene);
            ValidateSingleAudioListener(mainMenuScene);
            ValidateTouchTargets(mainMenuScene);
            if (mainMenuScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Any(transform => transform.name is "CreditsUI" or "CreditsButton" or "CreditsPanel"))
            {
                throw new InvalidOperationException("MainMenu must not contain the removed credits UI.");
            }
            if (mainMenuScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                .Any(text => text.text.Contains("VERTICAL SLICE")))
            {
                throw new InvalidOperationException("MainMenu에 수직 슬라이스 임시 표기가 남아 있습니다.");
            }
            var brandMark = mainMenuScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                .FirstOrDefault(image => image.name == "BrandMark");
            if (brandMark == null || brandMark.sprite == null || brandMark.raycastTarget)
                throw new InvalidOperationException(
                    "MainMenu BrandMark must use a serialized Sprite and ignore raycasts.");

            foreach (var menuButton in mainMenuScene.GetRootGameObjects()
                         .SelectMany(root => root.GetComponentsInChildren<UnityEngine.UI.Button>(true)))
            {
                var buttonImage = menuButton.GetComponent<UnityEngine.UI.Image>();
                if (buttonImage == null || buttonImage.sprite == null)
                    throw new InvalidOperationException($"{menuButton.name} must use a serialized UI sprite.");
                if (buttonImage.GetComponent<UnityEngine.UI.Outline>() == null ||
                    !buttonImage.GetComponents<UnityEngine.UI.Shadow>()
                        .Any(effect => effect.GetType() == typeof(UnityEngine.UI.Shadow)))
                    throw new InvalidOperationException($"{menuButton.name} visual effects are incomplete.");
            }

            foreach (var gameplayButton in scene.GetRootGameObjects()
                         .SelectMany(root => root.GetComponentsInChildren<UnityEngine.UI.Button>(true)))
            {
                var buttonImage = gameplayButton.GetComponent<UnityEngine.UI.Image>();
                if (buttonImage == null || buttonImage.sprite == null)
                    throw new InvalidOperationException($"{gameplayButton.name} must use a serialized UI sprite.");
                if (buttonImage.GetComponent<UnityEngine.UI.Outline>() == null ||
                    !buttonImage.GetComponents<UnityEngine.UI.Shadow>()
                        .Any(effect => effect.GetType() == typeof(UnityEngine.UI.Shadow)))
                    throw new InvalidOperationException($"{gameplayButton.name} visual effects are incomplete.");
            }

            var brandingTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Project/Art/Branding/AfterlightIconMaster.png");
            if (brandingTexture == null)
                throw new InvalidOperationException("Afterlight Android icon master is missing.");
            var legacyIcons = PlayerSettings.GetPlatformIcons(
                BuildTargetGroup.Android, AndroidPlatformIconKind.Legacy);
            var roundIcons = PlayerSettings.GetPlatformIcons(
                BuildTargetGroup.Android, AndroidPlatformIconKind.Round);
            if (legacyIcons.Length == 0 || legacyIcons.Any(icon => icon.GetTexture() == null) ||
                roundIcons.Length == 0 || roundIcons.Any(icon => icon.GetTexture() == null))
            {
                throw new InvalidOperationException(
                    "Every Android legacy and round icon slot must contain the branding texture.");
            }
            if (PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android) ==
                "com.sample.afterlight")
            {
                throw new InvalidOperationException(
                    "Android application identifier still uses the sample namespace.");
            }
            EditorSceneManager.CloseScene(mainMenuScene, true);

            RequireObjectReference(RequireComponent<EnemyPool>(scene), "_prefab");
            RequireObjectReference(RequireComponent<ProjectilePool>(scene), "_prefab");
            RequireObjectReference(RequireComponent<EnemyProjectilePool>(scene), "_prefab");
            RequireObjectReference(RequireComponent<ExperienceCellPool>(scene), "_prefab");
            RequireObjectReference(RequireComponent<AfterglowMinePool>(scene), "_prefab");
            ValidateEnemyProjectileReadability();
            var telemetry = RequireComponent<RunTelemetryRecorder>(scene);
            foreach (var field in new[]
                     {
                         "_runDirector", "_player", "_progression", "_upgradeController", "_enemyPool"
                     })
            {
                RequireObjectReference(telemetry, field);
            }
            var telemetrySummary = RequireComponent<RunTelemetrySummaryView>(scene);
            RequireObjectReference(telemetrySummary, "_recorder");
            RequireObjectReference(telemetrySummary, "_summaryText");
            var tutorialView = RequireComponent<FirstRunTutorialView>(scene);

            var environmentFloor = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .First(renderer => renderer.name == "EnvironmentFloor");
            if (RelativeLuminance(environmentFloor.color) > 0.28f)
                throw new InvalidOperationException(
                    "EnvironmentFloor is too bright for readable combat silhouettes.");
            foreach (var hudName in new[] { "Timer", "LevelText" })
            {
                var hudText = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                    .First(text => text.name == hudName);
                if (hudText.GetComponent<UnityEngine.UI.Shadow>() == null)
                    throw new InvalidOperationException($"{hudName} needs a contrast shadow.");
            }

            foreach (var barName in new[] { "HealthSlider", "ExperienceSlider" })
            {
                var bar = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<UnityEngine.UI.Slider>(true))
                    .First(slider => slider.name == barName);
                var background = bar.GetComponent<UnityEngine.UI.Image>();
                var fill = bar.fillRect != null
                    ? bar.fillRect.GetComponent<UnityEngine.UI.Image>()
                    : null;
                if (background == null || fill == null)
                    throw new InvalidOperationException($"{barName} graphics are incomplete.");
                if (RelativeLuminance(background.color) > 0.10f)
                    throw new InvalidOperationException($"{barName} background must remain dark.");
                if (RelativeLuminance(fill.color) - RelativeLuminance(background.color) < 0.35f)
                    throw new InvalidOperationException($"{barName} fill contrast is too low.");
                if (bar.GetComponent<UnityEngine.UI.Outline>() == null)
                    throw new InvalidOperationException($"{barName} needs a readable outline.");
            }

            var progressionHud = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .First(transform => transform.name == "ProgressionHud");
            if (progressionHud.GetComponent<SafeAreaFitter>() != null)
                throw new InvalidOperationException(
                    "ProgressionHud must not have a nested SafeAreaFitter because it expands the XP bar.");
            foreach (var field in new[]
                     {
                         "_controller", "_panel", "_title", "_description", "_progress",
                         "_nextLabel", "_nextButton", "_skipButton"
                     })
            {
                RequireObjectReference(tutorialView, field);
            }
            var developmentController = RequireComponent<DevelopmentDebugController>(scene);
            foreach (var field in new[]
                     {
                         "_encounterDirector", "_spawnDirector", "_upgradeController", "_gameFlow"
                     })
            {
                RequireObjectReference(developmentController, field);
            }
            ValidateProductionVisuals(scene);

            if (!scene.GetRootGameObjects().Any(root => root.name == "EnvironmentFloor"))
            {
                throw new InvalidOperationException("EnvironmentFloor가 Gameplay 씬에 없습니다.");
            }

            var schedule = AssetDatabase.LoadAssetAtPath<WaveSchedule>(
                "Assets/_Project/Data/VerticalSliceWaveSchedule.asset");
            if (schedule == null || schedule.Segments == null || schedule.Segments.Length != 17)
            {
                throw new InvalidOperationException("8분 웨이브 일정 17구간이 올바르게 생성되지 않았습니다.");
            }

            var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(
                "Assets/_Project/Audio/AfterlightAudio.mixer");
            if (mixer == null ||
                mixer.FindMatchingGroups("Music").Length == 0 ||
                mixer.FindMatchingGroups("Effects").Length == 0 ||
                mixer.FindMatchingGroups("UI").Length == 0)
            {
                throw new InvalidOperationException(
                    "Afterlight AudioMixer 또는 Music/Effects/UI 그룹이 올바르지 않습니다.");
            }

            if (AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/ThirdParty/SRG774_DarkSciFiAudio/License.txt") == null)
            {
                throw new InvalidOperationException("Dark Sci-Fi Audio Pack 라이선스 문서가 없습니다.");
            }

            foreach (var sourcePath in new[]
                     {
                         "Assets/ThirdParty/ArtManOil_BotsAndBolts_Player/SOURCE.md",
                         "Assets/ThirdParty/Petricake_CosmicLilac/SOURCE.md",
                         "Assets/ThirdParty/OpenGameArt_AlienSet/SOURCE.md",
                         "Assets/ThirdParty/Kenney_UI_SciFi/SOURCE.md",
                         "Assets/ThirdParty/Kenney_SciFi_Sounds/SOURCE.md",
                         "Assets/ThirdParty/Kenney_Particle_Pack/SOURCE.md",
                         "Assets/ThirdParty/SRG774_DarkSciFiAudio/SOURCE.md"
                     })
            {
                if (AssetDatabase.LoadAssetAtPath<TextAsset>(sourcePath) == null)
                    throw new InvalidOperationException($"무료 에셋 출처 문서가 없습니다: {sourcePath}");
            }

            foreach (var segment in schedule.Segments)
            {
                if (segment.Groups == null || segment.Groups.Any(group => group.Enemy == null))
                {
                    throw new InvalidOperationException("웨이브 구간에 누락된 적 정의가 있습니다.");
                }
            }

            var upgradeGuids = AssetDatabase.FindAssets(
                "t:UpgradeDefinition",
                new[] { "Assets/_Project/Data/Upgrades" });
            if (upgradeGuids.Length != 19)
            {
                throw new InvalidOperationException("강화 정의 자산 19개가 올바르게 생성되지 않았습니다.");
            }

            var upgradeDefinitions = upgradeGuids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<UpgradeDefinition>)
                .ToArray();
            if (upgradeDefinitions.Select(item => item.Kind).Distinct().Count() != 19 ||
                upgradeDefinitions.Any(item => item.MaximumRank < 1))
            {
                throw new InvalidOperationException(
                    "강화 종류가 중복되었거나 출시 최대 랭크가 올바르지 않습니다.");
            }

            var upgradeControllerData = new SerializedObject(
                RequireComponent<PlayerUpgradeController>(scene));
            var sceneCatalog = upgradeControllerData.FindProperty("_upgradeCatalog");
            var sceneCatalogKinds = Enumerable.Range(0, sceneCatalog.arraySize)
                .Select(index => sceneCatalog.GetArrayElementAtIndex(index).objectReferenceValue)
                .OfType<UpgradeDefinition>()
                .Select(item => item.Kind)
                .Distinct()
                .ToArray();
            if (sceneCatalog.arraySize != 19 || sceneCatalogKinds.Length != 19)
            {
                throw new InvalidOperationException(
                    "Gameplay PlayerUpgradeController에 강화 정의 19종이 모두 연결되지 않았습니다.");
            }

            foreach (var encounterName in new[] { "OverclockHusk", "RootNetworkCore" })
            {
                if (AssetDatabase.LoadAssetAtPath<EnemyDefinition>(
                        $"Assets/_Project/Data/Enemies/{encounterName}.asset") == null)
                {
                    throw new InvalidOperationException($"조우 적 정의가 없습니다: {encounterName}");
                }
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                var transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (var transform in transforms)
                {
                    var missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(
                        transform.gameObject);
                    if (missingCount > 0)
                    {
                        throw new InvalidOperationException(
                            $"누락 스크립트가 있습니다: {GetPath(transform)} ({missingCount})");
                    }
                }
            }

            var enabledScenes = EditorBuildSettings.scenes
                .Where(entry => entry.enabled)
                .Select(entry => entry.path)
                .ToArray();
            if (enabledScenes.Length < 2 ||
                enabledScenes[0] != MainMenuScenePath ||
                enabledScenes[1] != ScenePath)
            {
                throw new InvalidOperationException("Gameplay 씬이 빌드 설정에 등록되지 않았습니다.");
            }

            Debug.Log("AFTERLIGHT_VALIDATION_OK: Combat sandbox scene is valid.");
        }

        private static float RelativeLuminance(Color color) =>
            color.r * 0.2126f + color.g * 0.7152f + color.b * 0.0722f;

        /// <summary>씬 전환 후에도 실제 오디오 출력 지점이 정확히 하나 존재하는지 검사한다.</summary>
        private static void ValidateSingleAudioListener(Scene scene)
        {
            var listeners = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<AudioListener>(true))
                .ToArray();
            if (listeners.Length != 1 || !listeners[0].enabled || !listeners[0].gameObject.activeInHierarchy)
                throw new InvalidOperationException(
                    $"{scene.name} must contain exactly one active AudioListener; found {listeners.Length}.");
        }

        private static T RequireComponent<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var component = root.GetComponentInChildren<T>(true);
                if (component != null)
                {
                    return component;
                }
            }

            throw new InvalidOperationException($"필수 컴포넌트가 없습니다: {typeof(T).Name}");
        }

        private static void ValidateTouchTargets(Scene scene)
        {
            var buttons = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<UnityEngine.UI.Button>(true));
            foreach (var button in buttons)
            {
                if (button.GetComponent<MinimumTouchTarget>() == null)
                {
                    throw new InvalidOperationException(
                        $"최소 터치 영역 보정이 없는 버튼입니다: {GetPath(button.transform)}");
                }
            }
        }

        private static void RequireObjectReference(UnityEngine.Object target, string propertyName)
        {
            var property = new SerializedObject(target).FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null)
            {
                throw new InvalidOperationException(
                    $"필수 프리팹 참조가 없습니다: {target.GetType().Name}.{propertyName}");
            }
        }

        private static void ValidateProductionVisuals(Scene scene)
        {
            var player = RequireComponent<PlayerActor>(scene);
            var playerSprite = player.GetComponent<SpriteRenderer>()?.sprite;
            var playerPath = AssetDatabase.GetAssetPath(playerSprite);
            if (!playerPath.StartsWith("Assets/ThirdParty/ArtManOil_BotsAndBolts_Player/"))
            {
                throw new InvalidOperationException("플레이어가 승인된 정식 무료 에셋을 사용하지 않습니다.");
            }

            foreach (var prefabName in new[]
                     {
                         "AlienEnemy", "PulseNeedleProjectile", "EnemyEnergyProjectile",
                         "ExperienceCell", "AfterglowMine"
                     })
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"Assets/_Project/Prefabs/Combat/{prefabName}.prefab") == null)
                {
                    throw new InvalidOperationException($"정식 전투 프리팹이 없습니다: {prefabName}");
                }
            }
        }

        /// <summary>적 탄환이 모바일 화면에서 둥글게 보이고 회피 가능한 속도인지 검사한다.</summary>
        private static void ValidateEnemyProjectileReadability()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Combat/EnemyEnergyProjectile.prefab");
            var actor = prefab != null ? prefab.GetComponent<EnemyProjectileActor>() : null;
            var renderer = prefab != null ? prefab.GetComponent<SpriteRenderer>() : null;
            var halo = prefab != null ? prefab.transform.Find("WarningHalo") : null;
            if (actor == null || renderer == null || renderer.sprite == null || halo == null ||
                halo.GetComponent<SpriteRenderer>() == null)
                throw new InvalidOperationException("적 투사체의 원형 코어 또는 외곽광 구성이 누락되었습니다.");

            var rect = renderer.sprite.rect;
            if (Mathf.Abs(rect.width - rect.height) > 1f)
                throw new InvalidOperationException("적 투사체 스프라이트가 정사각형 원형 소스가 아닙니다.");
            var speed = new SerializedObject(actor).FindProperty("_speed").floatValue;
            if (speed > 3.25f)
                throw new InvalidOperationException($"적 투사체 속도가 회피 기준보다 빠릅니다: {speed}");
            if (renderer.color.r < 0.9f || renderer.color.g > 0.4f)
                throw new InvalidOperationException("적 투사체의 위험 색상 대비가 약합니다.");
        }

        private static string GetPath(Transform target)
        {
            var path = target.name;
            while (target.parent != null)
            {
                target = target.parent;
                path = target.name + "/" + path;
            }

            return path;
        }
    }
}
