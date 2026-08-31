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

namespace Afterlight.Editor
{
    /// <summary>
    /// 적 5종의 정의 자산과 8분 웨이브 일정을 생성하고 Gameplay 씬에 직렬화한다.
    /// 수치 원본은 VerticalSlice 문서와 CSV이며 런타임 문자열 파싱은 수행하지 않는다.
    /// </summary>
    public static class EnemyWaveSetup
    {
        private const string DataFolder = "Assets/_Project/Data/Enemies";
        private const string WaveAssetPath = "Assets/_Project/Data/VerticalSliceWaveSchedule.asset";
        private const string GameplayScene = "Assets/_Project/Scenes/Gameplay.unity";
        private const string EnemyProjectilePrefab =
            "Assets/_Project/Prefabs/Combat/EnemyEnergyProjectile.prefab";
        private const string ProjectileSprite =
            "Assets/ThirdParty/Kenney_Particle_Pack/PNG (Transparent)/circle_05.png";

        /// <summary>적 정의, 웨이브, 적 탄환 풀을 생성하거나 최신 수치로 갱신한다.</summary>
        [MenuItem("Afterlight/Setup Five Enemies And Waves")]
        public static void Setup()
        {
            EnsureFolder(DataFolder);
            var definitions = CreateEnemyDefinitions();
            AssignReplicationDefinition(definitions[EnemyKind.PatchNode], definitions[EnemyKind.ScrapCrawler]);
            var schedule = CreateWaveSchedule(definitions);
            var projectilePrefab = CreateEnemyProjectilePrefab();
            ApplyScene(schedule, projectilePrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_ENEMY_WAVES_OK: 5 enemy definitions and 17 wave segments applied.");
        }

        /// <summary>
        /// 기존 아트와 프리팹을 다시 만들지 않고 초반 적 수치와 시간대별 웨이브 곡선만 갱신한다.
        /// 반복 밸런싱 과정에서 전투 표현이나 씬 참조가 우발적으로 변경되는 것을 방지한다.
        /// </summary>
        [MenuItem("Afterlight/Apply Accessible Difficulty Curve")]
        public static void ApplyDifficultyCurve()
        {
            var definitions = Enum.GetValues(typeof(EnemyKind)).Cast<EnemyKind>()
                .Where(kind => kind <= EnemyKind.PatchNode)
                .ToDictionary(
                    kind => kind,
                    kind => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataFolder}/{kind}.asset"));
            if (definitions.Values.Any(definition => definition == null))
                throw new InvalidOperationException("One or more base enemy definitions are missing.");

            var crawler = new SerializedObject(definitions[EnemyKind.ScrapCrawler]);
            crawler.FindProperty("_maximumHealth").floatValue = 10f;
            crawler.FindProperty("_moveSpeed").floatValue = 1.50f;
            crawler.FindProperty("_contactDamage").floatValue = 6f;
            crawler.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definitions[EnemyKind.ScrapCrawler]);

            var schedule = CreateWaveSchedule(definitions);
            EditorUtility.SetDirty(schedule);

            var scene = EditorSceneManager.OpenScene(GameplayScene, OpenSceneMode.Single);
            var pulse = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Afterlight.Combat.PulseNeedleWeapon>(true))
                .First();
            var pulseData = new SerializedObject(pulse);
            pulseData.FindProperty("_acquisitionRadius").floatValue = 5.2f;
            pulseData.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_DIFFICULTY_CURVE_OK: accessible 0-8 minute curve applied without rebuilding art.");
        }

        /// <summary>기획 수치와 서로 다른 Alien Set 색·형태를 EnemyDefinition으로 만든다.</summary>
        private static Dictionary<EnemyKind, EnemyDefinition> CreateEnemyDefinitions()
        {
            var result = new Dictionary<EnemyKind, EnemyDefinition>();
            result[EnemyKind.ScrapCrawler] = CreateDefinition(
                EnemyKind.ScrapCrawler, "alien1_g.png", 10f, 1.50f, 6f, 1);
            result[EnemyKind.RustRunner] = CreateDefinition(
                EnemyKind.RustRunner, "alien3_r.png", 12f, 2.75f, 7f, 1);
            result[EnemyKind.ShieldHusk] = CreateDefinition(
                EnemyKind.ShieldHusk, "alien2_p.png", 55f, 1.05f, 12f, 3);
            result[EnemyKind.SparkSpitter] = CreateDefinition(
                EnemyKind.SparkSpitter, "alien3_y.png", 30f, 1.2f, 6f, 2);
            result[EnemyKind.PatchNode] = CreateDefinition(
                EnemyKind.PatchNode, "alien2_g.png", 75f, 0.8f, 10f, 5);
            return result;
        }

        private static EnemyDefinition CreateDefinition(
            EnemyKind kind,
            string sourceFile,
            float health,
            float speed,
            float contactDamage,
            int experience)
        {
            var sourcePath = "Assets/ThirdParty/OpenGameArt_AlienSet/Alien Sprites/" + sourceFile;
            ConfigureReadableSprite(sourcePath);
            var frames = CreateGridSprites(sourcePath, $"{DataFolder}/{kind}_Sprites.asset", kind.ToString());
            var path = $"{DataFolder}/{kind}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                definition.name = kind.ToString();
                AssetDatabase.CreateAsset(definition, path);
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_kind").enumValueIndex = (int)kind;
            serialized.FindProperty("_maximumHealth").floatValue = health;
            serialized.FindProperty("_moveSpeed").floatValue = speed;
            serialized.FindProperty("_contactDamage").floatValue = contactDamage;
            serialized.FindProperty("_experience").intValue = experience;
            SetArray(serialized.FindProperty("_animationFrames"), frames);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        /// <summary>패치 노드가 증식할 크롤러 정의를 자산 참조로 저장한다.</summary>
        private static void AssignReplicationDefinition(
            EnemyDefinition node,
            EnemyDefinition crawler)
        {
            var serialized = new SerializedObject(node);
            serialized.FindProperty("_replicationDefinition").objectReferenceValue = crawler;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>CSV와 동일한 17개 시간 구간과 종류별 생성률·상한을 생성한다.</summary>
        private static WaveSchedule CreateWaveSchedule(
            IReadOnlyDictionary<EnemyKind, EnemyDefinition> definitions)
        {
            var rows = new[]
            {
                Row(0,30,1.00f, G(EnemyKind.ScrapCrawler,0.75f,18)),
                Row(30,60,1.00f, G(EnemyKind.ScrapCrawler,1.05f,26)),
                Row(60,90,1.00f, G(EnemyKind.ScrapCrawler,1.20f,30), G(EnemyKind.RustRunner,0.18f,5)),
                Row(90,120,1.05f, G(EnemyKind.ScrapCrawler,1.45f,38), G(EnemyKind.RustRunner,0.28f,8)),
                Row(120,150,1.08f, G(EnemyKind.ScrapCrawler,1.55f,42), G(EnemyKind.ShieldHusk,0.14f,5)),
                Row(150,180,1.12f, G(EnemyKind.RustRunner,0.55f,14), G(EnemyKind.ShieldHusk,0.22f,7)),
                Row(180,210,1.16f, G(EnemyKind.ScrapCrawler,1.80f,52), G(EnemyKind.SparkSpitter,0.10f,3)),
                Row(210,240,1.20f, G(EnemyKind.ScrapCrawler,2.00f,58), G(EnemyKind.RustRunner,0.38f,12), G(EnemyKind.SparkSpitter,0.14f,4)),
                Row(240,270,1.25f, G(EnemyKind.ShieldHusk,0.35f,11), G(EnemyKind.SparkSpitter,0.20f,6)),
                Row(270,300,1.30f, G(EnemyKind.ScrapCrawler,2.30f,72), G(EnemyKind.PatchNode,0.06f,2)),
                Row(300,330,1.36f, G(EnemyKind.ScrapCrawler,2.25f,82), G(EnemyKind.RustRunner,0.42f,15), G(EnemyKind.ShieldHusk,0.22f,10), G(EnemyKind.SparkSpitter,0.16f,7), G(EnemyKind.PatchNode,0.05f,2)),
                Row(330,360,1.42f, G(EnemyKind.ScrapCrawler,3.00f,100), G(EnemyKind.RustRunner,0.65f,20)),
                Row(360,390,1.50f, G(EnemyKind.ShieldHusk,0.55f,18), G(EnemyKind.SparkSpitter,0.30f,11), G(EnemyKind.PatchNode,0.08f,3)),
                Row(390,420,1.58f, G(EnemyKind.ScrapCrawler,3.00f,118), G(EnemyKind.RustRunner,0.75f,26), G(EnemyKind.ShieldHusk,0.38f,19), G(EnemyKind.SparkSpitter,0.28f,12), G(EnemyKind.PatchNode,0.10f,4)),
                Row(420,450,1.55f, G(EnemyKind.ScrapCrawler,1.40f,46), G(EnemyKind.RustRunner,0.22f,8)),
                Row(450,480,1.65f, G(EnemyKind.ScrapCrawler,1.80f,58), G(EnemyKind.SparkSpitter,0.15f,5)),
                Row(480,510,1.80f, G(EnemyKind.ScrapCrawler,2.70f,70), G(EnemyKind.SparkSpitter,0.24f,7))
            };

            var schedule = AssetDatabase.LoadAssetAtPath<WaveSchedule>(WaveAssetPath);
            if (schedule == null)
            {
                schedule = ScriptableObject.CreateInstance<WaveSchedule>();
                schedule.name = "VerticalSliceWaveSchedule";
                AssetDatabase.CreateAsset(schedule, WaveAssetPath);
            }

            var serialized = new SerializedObject(schedule);
            var segments = serialized.FindProperty("_segments");
            segments.arraySize = rows.Length;
            for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                var row = rows[rowIndex];
                var segment = segments.GetArrayElementAtIndex(rowIndex);
                segment.FindPropertyRelative("_startTime").floatValue = row.Start;
                segment.FindPropertyRelative("_endTime").floatValue = row.End;
                segment.FindPropertyRelative("_healthMultiplier").floatValue = row.Health;
                var groups = segment.FindPropertyRelative("_groups");
                groups.arraySize = row.Groups.Length;
                for (var groupIndex = 0; groupIndex < row.Groups.Length; groupIndex++)
                {
                    var source = row.Groups[groupIndex];
                    var group = groups.GetArrayElementAtIndex(groupIndex);
                    group.FindPropertyRelative("_enemy").objectReferenceValue = definitions[source.Kind];
                    group.FindPropertyRelative("_ratePerSecond").floatValue = source.Rate;
                    group.FindPropertyRelative("_activeLimit").intValue = source.Limit;
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return schedule;
        }

        /// <summary>스피터 탄환 프리팹을 생성하여 풀링에 적합한 충돌 설정을 적용한다.</summary>
        private static EnemyProjectileActor CreateEnemyProjectilePrefab()
        {
            ConfigureReadableSprite(ProjectileSprite, false, 128f, FilterMode.Bilinear);
            var root = new GameObject("EnemySparkProjectile");
            root.transform.localScale = Vector3.one * 0.20f;
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProjectileSprite);
            renderer.color = new Color(1f, 0.24f, 0.06f, 1f);
            renderer.sortingOrder = 12;
            var halo = new GameObject("WarningHalo");
            halo.transform.SetParent(root.transform, false);
            halo.transform.localScale = Vector3.one * 1.55f;
            var haloRenderer = halo.AddComponent<SpriteRenderer>();
            haloRenderer.sprite = renderer.sprite;
            haloRenderer.color = new Color(1f, 0.72f, 0.12f, 0.28f);
            haloRenderer.sortingOrder = 11;
            var collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 1.25f;
            var actor = root.AddComponent<EnemyProjectileActor>();
            var actorData = new SerializedObject(actor);
            actorData.FindProperty("_speed").floatValue = 3.25f;
            actorData.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, EnemyProjectilePrefab);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab.GetComponent<EnemyProjectileActor>();
        }

        /// <summary>적 탄환 풀과 웨이브 자산을 기존 Gameplay 씬 객체에 연결한다.</summary>
        private static void ApplyScene(WaveSchedule schedule, EnemyProjectileActor projectilePrefab)
        {
            var scene = EditorSceneManager.OpenScene(GameplayScene, OpenSceneMode.Single);
            DestroySceneObject(scene, "EnemyProjectilePool");
            var poolObject = new GameObject("EnemyProjectilePool");
            var projectilePool = poolObject.AddComponent<EnemyProjectilePool>();
            Assign(projectilePool, "_prefab", projectilePrefab);

            var enemyPool = FindInScene<EnemyPool>(scene, "EnemyPool");
            Assign(enemyPool, "_projectilePool", projectilePool);
            var director = FindInScene<EnemySpawnDirector>(scene, "EnemySpawnDirector");
            Assign(director, "_schedule", schedule);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Sprite[] CreateGridSprites(string sourcePath, string destinationPath, string prefix)
        {
            AssetDatabase.DeleteAsset(destinationPath);
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
            const int frameSize = 32;
            if (source == null || source.width % frameSize != 0 || source.height % frameSize != 0)
            {
                throw new InvalidDataException($"Invalid 32px sprite sheet: {sourcePath}");
            }

            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            {
                name = prefix + "_Texture",
                filterMode = FilterMode.Point
            };
            copy.SetPixels(source.GetPixels());
            copy.Apply();
            AssetDatabase.CreateAsset(copy, destinationPath);
            var frames = new List<Sprite>();
            for (var row = source.height / frameSize - 1; row >= 0; row--)
            {
                for (var column = 0; column < source.width / frameSize; column++)
                {
                    var sprite = Sprite.Create(
                        copy,
                        new Rect(column * frameSize, row * frameSize, frameSize, frameSize),
                        new Vector2(0.5f, 0.5f), frameSize);
                    sprite.name = $"{prefix}_{frames.Count:00}";
                    AssetDatabase.AddObjectToAsset(sprite, copy);
                    frames.Add(sprite);
                }
            }

            return frames.ToArray();
        }

        private static void ConfigureReadableSprite(
            string path,
            bool readable = true,
            float pixelsPerUnit = 32f,
            FilterMode filterMode = FilterMode.Point)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.isReadable = readable;
            importer.filterMode = filterMode;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void SetArray(SerializedProperty property, IReadOnlyList<Sprite> values)
        {
            property.arraySize = values.Count;
            for (var index = 0; index < values.Count; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            }
        }

        private static void Assign(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T FindInScene<T>(Scene scene, string objectName) where T : Component
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == objectName);
        }

        private static void DestroySceneObject(Scene scene, string objectName)
        {
            var target = scene.GetRootGameObjects().FirstOrDefault(root => root.name == objectName);
            if (target != null) UnityEngine.Object.DestroyImmediate(target);
        }

        private static void EnsureFolder(string fullPath)
        {
            var parts = fullPath.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[index]);
                current = next;
            }
        }

        private static WaveRow Row(float start, float end, float health, params SpawnGroup[] groups) =>
            new(start, end, health, groups);

        private static SpawnGroup G(EnemyKind kind, float rate, int limit) => new(kind, rate, limit);

        private readonly struct SpawnGroup
        {
            public SpawnGroup(EnemyKind kind, float rate, int limit)
            {
                Kind = kind;
                Rate = rate;
                Limit = limit;
            }

            public EnemyKind Kind { get; }
            public float Rate { get; }
            public int Limit { get; }
        }

        private readonly struct WaveRow
        {
            public WaveRow(float start, float end, float health, SpawnGroup[] groups)
            {
                Start = start;
                End = end;
                Health = health;
                Groups = groups;
            }

            public float Start { get; }
            public float End { get; }
            public float Health { get; }
            public SpawnGroup[] Groups { get; }
        }
    }
}
