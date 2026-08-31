using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>
    /// 검증된 서드파티 원본을 게임용 자산으로 변환하고 프리팹과 씬에 직렬화한다.
    /// 런타임 파일 탐색이나 Resources.Load 없이 에디터 제작 단계에서 모든 의존성을 확정한다.
    /// </summary>
    public static class ThirdPartyAssetSetup
    {
        private const string PlayerRoot =
            "Assets/ThirdParty/ArtManOil_BotsAndBolts_Player/Character";
        private const string AlienSource =
            "Assets/ThirdParty/OpenGameArt_AlienSet/Alien Sprites/alien1_g.png";
        private const string EnvironmentSource =
            "Assets/ThirdParty/Petricake_CosmicLilac/CosmicLilac_Tiles.png";
        private const string UiBackgroundSource =
            "Assets/ThirdParty/Kenney_UI_SciFi/PNG/Blue/Default/bar_round_large.png";
        private const string UiFillSource =
            "Assets/ThirdParty/Kenney_UI_SciFi/PNG/Green/Default/bar_round_large.png";
        private const string ParticleSource =
            "Assets/ThirdParty/Kenney_Particle_Pack/PNG (Transparent)/spark_03.png";
        private const string FireAudioSource =
            "Assets/ThirdParty/Kenney_SciFi_Sounds/Audio/laserSmall_001.ogg";
        private const string ImpactAudioSource =
            "Assets/ThirdParty/Kenney_SciFi_Sounds/Audio/impactMetal_002.ogg";
        private const string EnemySpriteAsset =
            "Assets/_Project/Art/Licensed/AlienSet_Enemy.asset";
        private const string FloorSpriteAsset =
            "Assets/_Project/Art/Licensed/CosmicLilac_Floor.asset";
        private const string ParticleMaterialAsset =
            "Assets/_Project/Art/Licensed/PulseNeedleParticle.mat";
        private const string EnemyPrefab =
            "Assets/_Project/Prefabs/Combat/AlienEnemy.prefab";
        private const string ProjectilePrefab =
            "Assets/_Project/Prefabs/Combat/PulseNeedleProjectile.prefab";
        private const string GameplayScene =
            "Assets/_Project/Scenes/Gameplay.unity";

        /// <summary>캐릭터, 배경, 애니메이션과 전투 피드백을 한 번에 적용한다.</summary>
        [MenuItem("Afterlight/Apply Verified Third-Party Assets")]
        public static void ApplyVerifiedAssets()
        {
            EnsureFolder("Assets/_Project/Art/Licensed");
            var playerFrames = LoadPlayerFrames();

            ConfigureTexture(AlienSource, true, 32f, FilterMode.Point);
            ConfigureTexture(EnvironmentSource, true, 16f, FilterMode.Point);
            ConfigureTexture(UiBackgroundSource, false, 100f, FilterMode.Bilinear);
            ConfigureTexture(UiFillSource, false, 100f, FilterMode.Bilinear);
            ConfigureTexture(ParticleSource, false, 128f, FilterMode.Bilinear);

            var enemyFrames = CreateGridSprites(
                AlienSource, EnemySpriteAsset, 32, 32, "AlienSet_Enemy");
            var floorSprite = CreateCroppedSprite(
                EnvironmentSource, FloorSpriteAsset, new RectInt(64, 80, 16, 16), 16f,
                "CosmicLilac_Floor");

            ApplyEnemyPrefab(enemyFrames);
            ApplyProjectilePrefab();
            ApplyGameplayScene(playerFrames, floorSprite);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "AFTERLIGHT_THIRD_PARTY_ASSETS_OK: player/enemy animation, floor, UGUI, VFX and audio applied.");
        }

        /// <summary>네 방향의 Idle 및 Walk 프레임을 이름 규칙에 따라 읽는다.</summary>
        private static Dictionary<string, Sprite[]> LoadPlayerFrames()
        {
            var result = new Dictionary<string, Sprite[]>();
            foreach (var direction in new[] { "Front", "Back", "Left", "Right" })
            {
                foreach (var state in new[] { "Idle", "Walk" })
                {
                    var folder = $"{PlayerRoot}/{direction}/Standing";
                    var pattern = $"{direction}_Standing_{state}_*.png";
                    var absoluteFolder = Path.Combine(
                        Directory.GetCurrentDirectory(), folder.Replace('/', Path.DirectorySeparatorChar));
                    var paths = Directory.GetFiles(absoluteFolder, pattern)
                        .Where(path => !Path.GetFileName(path).Contains("Carrying"))
                        .OrderBy(path => path, StringComparer.Ordinal)
                        .Select(ToAssetPath)
                        .ToArray();

                    if (paths.Length == 0)
                    {
                        throw new FileNotFoundException($"Player animation is missing: {direction}/{state}");
                    }

                    foreach (var path in paths)
                    {
                        ConfigureTexture(path, false, 32f, FilterMode.Point);
                    }

                    result[direction + state] = paths
                        .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                        .ToArray();
                }
            }

            return result;
        }

        /// <summary>텍스처를 Sprite로 가져오고 화풍과 해상도에 맞는 임포트 설정을 적용한다.</summary>
        private static void ConfigureTexture(
            string path,
            bool readable,
            float pixelsPerUnit,
            FilterMode filterMode)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new FileNotFoundException($"Texture importer was not found: {path}");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = readable;
            importer.filterMode = filterMode;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        /// <summary>격자 시트의 모든 프레임을 하나의 재사용 가능한 Native Asset으로 만든다.</summary>
        private static Sprite[] CreateGridSprites(
            string sourcePath,
            string destinationPath,
            int frameWidth,
            int frameHeight,
            string namePrefix)
        {
            AssetDatabase.DeleteAsset(destinationPath);
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
            if (source == null || source.width % frameWidth != 0 || source.height % frameHeight != 0)
            {
                throw new InvalidDataException($"Sprite sheet has an invalid grid: {sourcePath}");
            }

            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            {
                name = namePrefix + "_Texture",
                filterMode = FilterMode.Point
            };
            copy.SetPixels(source.GetPixels());
            copy.Apply();
            AssetDatabase.CreateAsset(copy, destinationPath);

            var frames = new List<Sprite>();
            for (var row = source.height / frameHeight - 1; row >= 0; row--)
            {
                for (var column = 0; column < source.width / frameWidth; column++)
                {
                    var sprite = Sprite.Create(
                        copy,
                        new Rect(column * frameWidth, row * frameHeight, frameWidth, frameHeight),
                        new Vector2(0.5f, 0.5f),
                        frameWidth);
                    sprite.name = $"{namePrefix}_{frames.Count:00}";
                    AssetDatabase.AddObjectToAsset(sprite, copy);
                    frames.Add(sprite);
                }
            }

            return frames.ToArray();
        }

        /// <summary>타일 시트에서 선택한 바닥 셀을 독립 Sprite 자산으로 복제한다.</summary>
        private static Sprite CreateCroppedSprite(
            string sourcePath,
            string destinationPath,
            RectInt sourceRect,
            float pixelsPerUnit,
            string assetName)
        {
            AssetDatabase.DeleteAsset(destinationPath);
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
            var copy = new Texture2D(sourceRect.width, sourceRect.height, TextureFormat.RGBA32, false)
            {
                name = assetName + "_Texture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            copy.SetPixels(source.GetPixels(
                sourceRect.x, sourceRect.y, sourceRect.width, sourceRect.height));
            copy.Apply();
            AssetDatabase.CreateAsset(copy, destinationPath);

            var sprite = Sprite.Create(
                copy,
                new Rect(0f, 0f, sourceRect.width, sourceRect.height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0u,
                SpriteMeshType.FullRect);
            sprite.name = assetName;
            AssetDatabase.AddObjectToAsset(sprite, copy);
            return sprite;
        }

        /// <summary>풀에서 생성되는 모든 적에게 동일한 루프 애니메이션을 저장한다.</summary>
        private static void ApplyEnemyPrefab(Sprite[] enemyFrames)
        {
            var root = PrefabUtility.LoadPrefabContents(EnemyPrefab);
            try
            {
                var renderer = root.GetComponent<SpriteRenderer>();
                renderer.sprite = enemyFrames[0];
                renderer.color = Color.white;
                root.name = "AlienEnemy";

                var animator = root.GetComponent<LoopingSpriteAnimator>() ??
                               root.AddComponent<LoopingSpriteAnimator>();
                AssignArray(animator, "_frames", enemyFrames);
                PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Kenney Spark 텍스처를 펄스 니들 투사체 프리팹에 연결한다.</summary>
        private static void ApplyProjectilePrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(ProjectilePrefab);
            try
            {
                root.GetComponent<SpriteRenderer>().sprite =
                    AssetDatabase.LoadAssetAtPath<Sprite>(ParticleSource);
                root.transform.localScale = new Vector3(0.28f, 0.42f, 1f);
                PrefabUtility.SaveAsPrefabAsset(root, ProjectilePrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>플레이어, 바닥, HUD 및 공유 전투 피드백 객체를 Gameplay 씬에 배치한다.</summary>
        private static void ApplyGameplayScene(
            IReadOnlyDictionary<string, Sprite[]> playerFrames,
            Sprite floorSprite)
        {
            var scene = EditorSceneManager.OpenScene(GameplayScene, OpenSceneMode.Single);
            ApplyHealthBar(scene);
            ApplyPlayerAnimation(scene, playerFrames);
            CreateFloor(scene, floorSprite);
            CreateCombatFeedback(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Kenney UI Sprite를 기존 UGUI Slider에 직렬화한다.</summary>
        private static void ApplyHealthBar(Scene scene)
        {
            var healthSlider = FindInScene<Slider>(scene, "HealthSlider");
            var background = healthSlider.GetComponent<Image>();
            background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiBackgroundSource);
            background.type = Image.Type.Sliced;
            background.color = Color.white;

            var fill = healthSlider.fillRect.GetComponent<Image>();
            fill.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiFillSource);
            fill.type = Image.Type.Sliced;
            fill.color = Color.white;
        }

        /// <summary>플레이어의 4방향 Idle/Walk 프레임을 애니메이터에 저장한다.</summary>
        private static void ApplyPlayerAnimation(
            Scene scene,
            IReadOnlyDictionary<string, Sprite[]> frames)
        {
            var movement = FindInScene<PlayerMovementController>(scene, "Player");
            var animator = movement.GetComponent<DirectionalSpriteAnimator>() ??
                           movement.gameObject.AddComponent<DirectionalSpriteAnimator>();
            movement.GetComponent<SpriteRenderer>().sprite = frames["FrontIdle"][0];

            var serialized = new SerializedObject(animator);
            foreach (var state in new[] { "Idle", "Walk" })
            {
                var group = serialized.FindProperty(state == "Idle" ? "_idleFrames" : "_walkFrames");
                foreach (var direction in new[] { "Front", "Back", "Left", "Right" })
                {
                    var target = group.FindPropertyRelative("_" + direction.ToLowerInvariant());
                    SetArray(target, frames[direction + state]);
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>카메라 밖까지 이어지는 반복 바닥을 한 개 SpriteRenderer로 구성한다.</summary>
        private static void CreateFloor(Scene scene, Sprite floorSprite)
        {
            DestroySceneObject(scene, "EnvironmentFloor");
            var floor = new GameObject("EnvironmentFloor");
            floor.transform.position = new Vector3(0f, 0f, 2f);
            var renderer = floor.AddComponent<SpriteRenderer>();
            renderer.sprite = floorSprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(50f, 50f);
            renderer.sortingOrder = -100;
        }

        /// <summary>공유 파티클과 AudioSource를 만들고 펄스 니들 무기에 주입한다.</summary>
        private static void CreateCombatFeedback(Scene scene)
        {
            DestroySceneObject(scene, "CombatFeedback");
            var feedbackObject = new GameObject("CombatFeedback");
            var audioSource = feedbackObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            var particles = feedbackObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.28f;
            main.startSpeed = 3.2f;
            main.startSize = 0.16f;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.25f, 0.95f, 1f), new Color(1f, 0.85f, 0.2f));
            var emission = particles.emission;
            emission.enabled = false;

            var particleRenderer = feedbackObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.material = CreateParticleMaterial();
            particleRenderer.sortingOrder = 30;

            var feedback = feedbackObject.AddComponent<CombatFeedbackEmitter>();
            Assign(feedback, "_fireClip", AssetDatabase.LoadAssetAtPath<AudioClip>(FireAudioSource));
            Assign(feedback, "_impactClip", AssetDatabase.LoadAssetAtPath<AudioClip>(ImpactAudioSource));
            AssignFloat(feedback, "_fireVolume", 0.65f);
            AssignFloat(feedback, "_impactVolume", 0.75f);
            var weapon = FindInScene<PulseNeedleWeapon>(scene, "Player");
            Assign(weapon, "_feedback", feedback);
        }

        /// <summary>투명 Spark 텍스처를 사용하는 파티클 재질을 생성하거나 갱신한다.</summary>
        private static Material CreateParticleMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialAsset);
            if (material == null)
            {
                var shader = Shader.Find("Sprites/Default");
                material = new Material(shader) { name = "PulseNeedleParticle" };
                AssetDatabase.CreateAsset(material, ParticleMaterialAsset);
            }

            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleSource);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>씬에서 지정한 이름의 기존 제작 객체를 제거해 재실행을 안전하게 만든다.</summary>
        private static void DestroySceneObject(Scene scene, string objectName)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == objectName)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    return;
                }
            }
        }

        /// <summary>씬 루트 전체에서 이름과 형식이 일치하는 컴포넌트를 찾는다.</summary>
        private static T FindInScene<T>(Scene scene, string objectName) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var component in root.GetComponentsInChildren<T>(true))
                {
                    if (component.gameObject.name == objectName)
                    {
                        return component;
                    }
                }
            }

            throw new MissingReferenceException($"Scene object was not found: {objectName}");
        }

        /// <summary>컴포넌트의 Unity 직렬화 배열에 Sprite 목록을 저장한다.</summary>
        private static void AssignArray(UnityEngine.Object target, string propertyName, Sprite[] values)
        {
            var serialized = new SerializedObject(target);
            SetArray(serialized.FindProperty(propertyName), values);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>SerializedProperty 배열의 크기와 각 참조를 정확히 갱신한다.</summary>
        private static void SetArray(SerializedProperty property, IReadOnlyList<Sprite> values)
        {
            property.arraySize = values.Count;
            for (var index = 0; index < values.Count; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            }
        }

        /// <summary>비공개 SerializeField에 에디터 단계의 명시적 참조를 저장한다.</summary>
        private static void Assign(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>직렬화된 실수 설정값을 에디터 제작 단계에서 안전하게 갱신한다.</summary>
        private static void AssignFloat(UnityEngine.Object target, string propertyName, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>절대 경로를 Unity AssetDatabase 형식의 상대 경로로 변환한다.</summary>
        private static string ToAssetPath(string absolutePath)
        {
            var projectRoot = Directory.GetCurrentDirectory().Replace('\\', '/').TrimEnd('/');
            return absolutePath.Replace('\\', '/').Substring(projectRoot.Length + 1);
        }

        /// <summary>AssetDatabase 규칙에 맞춰 중첩 폴더를 순서대로 만든다.</summary>
        private static void EnsureFolder(string fullPath)
        {
            var parts = fullPath.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }
    }
}
