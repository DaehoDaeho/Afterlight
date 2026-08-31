using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>두 광역 무기, 강화 자산, 15분 런 설정을 반복 실행 가능하게 구성한다.</summary>
    public static class AreaWeaponUpgradeSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string UpgradeDirectory = "Assets/_Project/Data/Upgrades/";
        private const string PrefabPath = "Assets/_Project/Prefabs/DeathShard.prefab";
        private const string LineMaterialPath = "Assets/_Project/Art/AreaWeaponLine.mat";
        private static Material _lineMaterial;

        public static void Setup()
        {
            _lineMaterial = GetOrCreateLineMaterial();
            CreateUpgrade("DeathShardUnlock", UpgradeKind.DeathShardUnlock, "DEATH SHARDS",
                "Defeated enemies fire shards in three directions.", 0f, 1.15f, 1);
            CreateUpgrade("DeathShardDamage", UpgradeKind.DeathShardDamage, "SHARD AMPLIFIER",
                "Death shard damage +8.", 8f, 0.95f, 5);
            CreateUpgrade("DeathShardRange", UpgradeKind.DeathShardRange, "SHARD PROPULSION",
                "Death shard travel distance +25%.", 1.25f, 0.75f, 3);
            CreateUpgrade("LightningUnlock", UpgradeKind.LightningUnlock, "LIGHTNING STORM",
                "Periodically strike enemy groups around the player.", 0f, 1.15f, 1);
            CreateUpgrade("LightningDamage", UpgradeKind.LightningDamage, "LIGHTNING OVERCHARGE",
                "Lightning damage +12.", 12f, 0.95f, 5);
            CreateUpgrade("LightningCooling", UpgradeKind.LightningCooling, "STORM CAPACITOR",
                "Lightning interval -20%.", 0.8f, 0.85f, 4);
            CreateUpgrade("LightningRadius", UpgradeKind.LightningRadius, "CONDUCTIVE FIELD",
                "Lightning impact radius +0.35.", 0.35f, 0.8f, 4);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var controller = FindInScene<PlayerUpgradeController>(scene);
            var player = controller.gameObject;
            var enemyPool = FindInScene<EnemyPool>(scene);
            var targets = FindInScene<EnemyTargetRegistry>(scene);
            var feedback = FindInScene<CombatFeedbackEmitter>(scene);
            var shardPrefab = EnsureShardTemplate(player.transform);

            var shards = player.GetComponent<DeathShardWeapon>() ?? player.AddComponent<DeathShardWeapon>();
            Assign(shards, "_enemyPool", enemyPool);
            Assign(shards, "_targets", targets);
            Assign(shards, "_shardPrefab", shardPrefab);
            Assign(shards, "_feedback", feedback);
            var shardCheck = new SerializedObject(shards).FindProperty("_shardPrefab").objectReferenceValue;
            if (shardCheck == null)
                throw new System.InvalidOperationException(
                    $"DeathShard prefab assignment failed. Loaded actor: {shardPrefab}");

            var lightning = player.GetComponent<LightningStormWeapon>() ?? player.AddComponent<LightningStormWeapon>();
            Assign(lightning, "_targets", targets);
            Assign(lightning, "_feedback", feedback);
            var bolts = EnsureLightningLines(player.transform);
            var impactParticles = EnsureLightningImpactParticles(player.transform);
            var lightningData = new SerializedObject(lightning);
            var linesProperty = lightningData.FindProperty("_boltLines");
            linesProperty.arraySize = bolts.Length;
            for (var index = 0; index < bolts.Length; index++)
                linesProperty.GetArrayElementAtIndex(index).objectReferenceValue = bolts[index];
            lightningData.ApplyModifiedPropertiesWithoutUndo();
            Assign(lightning, "_strikeFlashParticles", impactParticles[0]);
            Assign(lightning, "_strikeSparkParticles", impactParticles[1]);
            SetFloat(lightning, "_activationInterval", 1.75f);
            SetFloat(lightning, "_placementRadius", 3.8f);

            Assign(controller, "_deathShard", shards);
            Assign(controller, "_lightningStorm", lightning);
            RebuildCatalog(controller);

            var run = FindInScene<RunEncounterDirector>(scene);
            SetFloat(run, "_eliteSpawnTime", 480f);
            SetFloat(run, "_bossSpawnTime", 780f);
            SetFloat(run, "_failureTime", 900f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_AREA_WEAPONS_OK: death shards, lightning storm and 15-minute run configured.");
        }

        private static UpgradeDefinition CreateUpgrade(string fileName, UpgradeKind kind, string title,
            string description, float value, float weight, int maximumRank)
        {
            var path = UpgradeDirectory + fileName + ".asset";
            var definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<UpgradeDefinition>();
                definition.name = fileName;
                AssetDatabase.CreateAsset(definition, path);
            }
            var data = new SerializedObject(definition);
            data.FindProperty("_kind").enumValueIndex = (int)kind;
            data.FindProperty("_title").stringValue = title;
            data.FindProperty("_description").stringValue = description;
            data.FindProperty("_value").floatValue = value;
            data.FindProperty("_weight").floatValue = weight;
            data.FindProperty("_maximumRank").intValue = maximumRank;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static DeathShardActor CreateShardPrefab()
        {
            // 프리팹의 메인 자산은 GameObject다. 컴포넌트 형식으로 직접 로드하면 Unity 6에서
            // null이 반환되어 씬의 DeathShardWeapon 참조가 비어 버릴 수 있으므로 반드시
            // GameObject를 로드한 뒤 필요한 컴포넌트를 가져온다.
            var prefabObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefabObject != null)
            {
                // 일부 Unity 6 임포트 상태에서는 프리팹 메인 자산의 GetComponent가 null을
                // 반환한다. 격리된 프리팹 내용을 열어 컴포넌트를 확정하고, 저장 API가 돌려준
                // 영속 자산의 컴포넌트를 씬에 연결한다.
                var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                var actor = contents.GetComponent<DeathShardActor>();
                if (actor == null) actor = contents.AddComponent<DeathShardActor>();
                ConfigureLine(contents.GetComponent<LineRenderer>(), new Color(1f, 0.62f, 0.14f, 1f), 0.14f);
                var savedRoot = PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                var savedActor = savedRoot.GetComponent<DeathShardActor>();
                PrefabUtility.UnloadPrefabContents(contents);
                return savedActor;
            }

            var temporary = new GameObject("DeathShard");
            var line = temporary.AddComponent<LineRenderer>();
            ConfigureLine(line, new Color(1f, 0.62f, 0.14f, 1f), 0.14f);
            temporary.AddComponent<DeathShardActor>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(temporary, PrefabPath).GetComponent<DeathShardActor>();
            Object.DestroyImmediate(temporary);
            return prefab;
        }

        /// <summary>
        /// 파열 파편 원본을 Gameplay 씬에 명시적으로 배치한다. Unity 6에서 외부 프리팹의
        /// 스크립트 컴포넌트 참조가 임포트 직후 null로 해석되는 경우에도 런타임 연결이 유지된다.
        /// </summary>
        private static DeathShardActor EnsureShardTemplate(Transform player)
        {
            var child = player.Find("DeathShardTemplate");
            if (child == null)
            {
                child = new GameObject("DeathShardTemplate").transform;
                child.SetParent(player, false);
            }

            var line = child.GetComponent<LineRenderer>();
            if (line == null) line = child.gameObject.AddComponent<LineRenderer>();
            ConfigureLine(line, new Color(1f, 0.62f, 0.14f, 1f), 0.14f);
            var actor = child.GetComponent<DeathShardActor>();
            if (actor == null) actor = child.gameObject.AddComponent<DeathShardActor>();
            child.gameObject.SetActive(false);
            return actor;
        }

        private static LineRenderer[] EnsureLightningLines(Transform player)
        {
            var container = player.parent != null ? player.parent : player;
            Transform root = null;
            // 이전 구현은 형제로 배치한 루트를 자식에서 검색해 실행할 때마다 중복 생성했다.
            // 과거 실행에서 여러 계층에 흩어진 동명 루트까지 씬 전체에서 찾아 하나만 남긴다.
            var existingRoots = Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(candidate => candidate.name == "LightningVisuals")
                .ToArray();
            for (var index = 0; index < existingRoots.Length; index++)
            {
                if (root == null) root = existingRoots[index];
                else Object.DestroyImmediate(existingRoots[index].gameObject);
            }
            if (root == null) root = new GameObject("LightningVisuals").transform;
            root.SetParent(container, false);
            var result = new LineRenderer[3];
            for (var index = 0; index < result.Length; index++)
            {
                var child = root.Find($"LightningBolt_{index}");
                if (child == null)
                {
                    child = new GameObject($"LightningBolt_{index}").transform;
                    child.SetParent(root, false);
                }
                result[index] = child.GetComponent<LineRenderer>();
                // Unity의 제거된 컴포넌트는 CLR null이 아니므로 ?? 대신 Unity null 판정을 사용한다.
                if (result[index] == null) result[index] = child.gameObject.AddComponent<LineRenderer>();
                ConfigureLine(result[index], new Color(0.35f, 0.9f, 1f, 1f), 0.16f);
                result[index].positionCount = 0;
                result[index].enabled = false;
                child.gameObject.SetActive(false);
            }
            return result;
        }

        private static ParticleSystem[] EnsureLightningImpactParticles(Transform player)
        {
            var root = player.Find("LightningImpactParticles");
            if (root == null)
            {
                root = new GameObject("LightningImpactParticles").transform;
                root.SetParent(player, false);
            }

            var flash = EnsureParticleSystem(root, "LightningFlash");
            ConfigureFlash(flash);
            var sparks = EnsureParticleSystem(root, "LightningSparks");
            ConfigureSparks(sparks);
            return new[] { flash, sparks };
        }

        private static ParticleSystem EnsureParticleSystem(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            var particles = child.GetComponent<ParticleSystem>();
            if (particles == null) particles = child.gameObject.AddComponent<ParticleSystem>();
            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _lineMaterial;
            renderer.sortingOrder = 23;
            // 텍스처 없는 일반 빌보드는 사각형으로 보인다. 속도 방향으로 길게 늘려
            // 전기 불꽃이 방사형으로 튀는 가느다란 스파크 형태로 렌더링한다.
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.cameraVelocityScale = 0f;
            renderer.velocityScale = 0.12f;
            renderer.lengthScale = 3.2f;
            return particles;
        }

        private static void ConfigureFlash(ParticleSystem particles)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.82f, 1f, 1f, 0.95f), new Color(0.18f, 0.82f, 1f, 0.75f));
            main.maxParticles = 32;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;
        }

        private static void ConfigureSparks(ParticleSystem particles)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.8f, 7.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.9f, 1f, 1f, 1f), new Color(0.15f, 0.72f, 1f, 0.85f));
            main.gravityModifier = 0.18f;
            main.maxParticles = 96;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.28f;
        }

        private static void ConfigureLine(LineRenderer line, Color color, float width)
        {
            line.useWorldSpace = true;
            line.sharedMaterial = _lineMaterial;
            line.startColor = Color.white;
            line.endColor = color;
            line.startWidth = width * 0.55f;
            line.endWidth = width;
            line.sortingOrder = 24;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
        }

        private static Material GetOrCreateLineMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(LineMaterialPath);
            if (material != null) return material;
            material = new Material(Shader.Find("Sprites/Default")) { name = "AreaWeaponLine" };
            AssetDatabase.CreateAsset(material, LineMaterialPath);
            return material;
        }

        private static void RebuildCatalog(PlayerUpgradeController controller)
        {
            var catalog = AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { UpgradeDirectory })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<UpgradeDefinition>).ToArray();
            var data = new SerializedObject(controller);
            var property = data.FindProperty("_upgradeCatalog");
            property.arraySize = catalog.Length;
            for (var index = 0; index < catalog.Length; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = catalog[index];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T FindInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).First();

        private static void Assign(Object target, string propertyName, Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(propertyName).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string propertyName, float value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(propertyName).floatValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
