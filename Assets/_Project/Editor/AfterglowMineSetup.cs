using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>잔광 지뢰 프리팹·풀과 강화 정의를 Gameplay 씬에 구성한다.</summary>
    public static class AfterglowMineSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string UpgradeFolder = "Assets/_Project/Data/Upgrades";
        private const string PrefabPath = "Assets/_Project/Prefabs/Combat/AfterglowMine.prefab";
        private const string SpritePath =
            "Assets/ThirdParty/Kenney_Particle_Pack/PNG (Transparent)/circle_05.png";

        [MenuItem("Afterlight/Setup Afterglow Mine")]
        public static void Setup()
        {
            ConfigureSprite();
            CreateUpgrade(UpgradeKind.MineUnlock, "AFTERGLOW MINE", "Drop area mines along your movement path", 0f, 0.9f);
            CreateUpgrade(UpgradeKind.MineDamage, "BLAST AMPLIFIER", "Afterglow Mine damage +8", 8f, 1f);
            CreateUpgrade(UpgradeKind.MineFrequency, "RAPID DEPLOYMENT", "Mine placement distance -0.5", 0.5f, 0.9f);
            CreateUpgrade(UpgradeKind.MineRadius, "AFTERGLOW EXPANSION", "Mine blast radius +0.3", 0.3f, 0.9f);
            CreateUpgrade(UpgradeKind.MineCapacity, "CAPACITOR SLOT", "Active mine limit +1", 1f, 0.8f);
            CreateUpgrade(UpgradeKind.MineOverheat, "LINGERING HEAT", "Blasts apply overheat for 3 sec", 0f, 0.75f);

            var prefab = CreatePrefab();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            DestroyRoot(scene, "AfterglowMinePool");
            var poolObject = new GameObject("AfterglowMinePool");
            var pool = poolObject.AddComponent<AfterglowMinePool>();
            Assign(pool, "_prefab", prefab);
            Assign(pool, "_registry", FindInScene<EnemyTargetRegistry>(scene, "EnemyTargetRegistry"));
            Assign(pool, "_feedback", FindInScene<CombatFeedbackEmitter>(scene, "CombatFeedback"));

            var player = FindInScene<PlayerActor>(scene, "Player");
            var weapon = player.GetComponent<AfterglowMineWeapon>() ??
                         player.gameObject.AddComponent<AfterglowMineWeapon>();
            Assign(weapon, "_pool", pool);
            var controller = player.GetComponent<PlayerUpgradeController>();
            Assign(controller, "_afterglowMine", weapon);
            var catalog = AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { UpgradeFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<UpgradeDefinition>)
                .ToArray();
            AssignArray(controller, "_upgradeCatalog", catalog);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_MINE_OK: pooled mines, overheat status and 6 upgrades applied.");
        }

        private static AfterglowMineActor CreatePrefab()
        {
            var root = new GameObject("AfterglowMine");
            root.transform.localScale = Vector3.one * 0.3f;
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            renderer.color = new Color(1f, 0.55f, 0.18f);
            renderer.sortingOrder = 7;
            var collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.42f;
            root.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var actor = root.AddComponent<AfterglowMineActor>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<AfterglowMineActor>();
        }

        private static void CreateUpgrade(
            UpgradeKind kind, string title, string description, float value, float weight)
        {
            var path = $"{UpgradeFolder}/{kind}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<UpgradeDefinition>();
                definition.name = kind.ToString();
                AssetDatabase.CreateAsset(definition, path);
            }
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_kind").enumValueIndex = (int)kind;
            serialized.FindProperty("_title").stringValue = title;
            serialized.FindProperty("_description").stringValue = description;
            serialized.FindProperty("_value").floatValue = value;
            serialized.FindProperty("_weight").floatValue = weight;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureSprite()
        {
            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 128f;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == name);

        private static void DestroyRoot(Scene scene, string name)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(item => item.name == name);
            if (root != null) Object.DestroyImmediate(root);
        }

        private static void Assign(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignArray<T>(Object target, string propertyName, T[] values) where T : Object
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            property.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
