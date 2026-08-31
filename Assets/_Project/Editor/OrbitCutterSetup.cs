using System.Collections.Generic;
using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>궤도 절단기와 데이터 기반 강화 카탈로그를 Gameplay 씬에 구성한다.</summary>
    public static class OrbitCutterSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string UpgradeFolder = "Assets/_Project/Data/Upgrades";
        private const string BladeSpritePath =
            "Assets/ThirdParty/Kenney_Particle_Pack/PNG (Transparent)/star_05.png";

        /// <summary>사전 배치 칼날 3개와 8개 강화 자산을 생성하여 성장 시스템에 연결한다.</summary>
        [MenuItem("Afterlight/Setup Orbit Cutter And Upgrade Catalog")]
        public static void Setup()
        {
            EnsureFolder(UpgradeFolder);
            ConfigureSprite(BladeSpritePath);
            var catalog = CreateUpgradeCatalog();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = FindInScene<PlayerActor>(scene, "Player");
            var orbitCutter = CreateOrbitCutter(player.gameObject);
            var controller = player.GetComponent<PlayerUpgradeController>();
            Assign(controller, "_orbitCutter", orbitCutter);
            AssignArray(controller, "_upgradeCatalog", catalog);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_ORBIT_CUTTER_OK: orbit cutter and data-driven upgrade catalog applied.");
        }

        private static OrbitCutterWeapon CreateOrbitCutter(GameObject player)
        {
            var oldRoot = player.transform.Find("OrbitCutterBlades");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot.gameObject);

            var root = new GameObject("OrbitCutterBlades");
            root.transform.SetParent(player.transform, false);
            var blades = new OrbitBladeActor[3];
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BladeSpritePath);
            for (var index = 0; index < blades.Length; index++)
            {
                var blade = new GameObject($"OrbitBlade_{index + 1}");
                blade.transform.SetParent(root.transform, false);
                blade.transform.localScale = new Vector3(0.32f, 0.52f, 1f);
                var renderer = blade.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = new Color(0.25f, 0.95f, 1f);
                renderer.sortingOrder = 15;
                var collider = blade.AddComponent<CircleCollider2D>();
                collider.isTrigger = true;
                collider.radius = 0.38f;
                blades[index] = blade.AddComponent<OrbitBladeActor>();
                blade.SetActive(false);
            }

            var weapon = player.GetComponent<OrbitCutterWeapon>() ??
                         player.AddComponent<OrbitCutterWeapon>();
            AssignArray(weapon, "_blades", blades);
            return weapon;
        }

        private static UpgradeDefinition[] CreateUpgradeCatalog()
        {
            var definitions = new List<UpgradeDefinition>
            {
                CreateUpgrade(UpgradeKind.PulseDamage, "AMPLIFIED OUTPUT", "Pulse Needle damage +4", 4f, 1.2f),
                CreateUpgrade(UpgradeKind.PulseCooling, "COOLING ARRAY", "Pulse Needle cooldown -15%", 0.85f, 1f),
                CreateUpgrade(UpgradeKind.PulseProjectile, "DUPLICATION PORT", "Pulse Needle projectile +1", 1f, 0.8f),
                CreateUpgrade(UpgradeKind.OrbitUnlock, "ORBIT CUTTER", "Unlock a blade that circles the player", 0f, 1.1f),
                CreateUpgrade(UpgradeKind.OrbitDamage, "CUTTING OUTPUT", "Orbit Cutter damage +4", 4f, 1f),
                CreateUpgrade(UpgradeKind.OrbitBlade, "BLADE CLONE", "Orbit Cutter blade +1 (maximum 3)", 1f, 0.85f),
                CreateUpgrade(UpgradeKind.OrbitSpeed, "ROTATION DRIVE", "Orbit Cutter speed +40 degrees/sec", 40f, 0.9f),
                CreateUpgrade(UpgradeKind.Repair, "EMERGENCY REPAIR", "Fully restore player health", 0f, 0.65f)
            };
            return definitions.ToArray();
        }

        private static UpgradeDefinition CreateUpgrade(
            UpgradeKind kind,
            string title,
            string description,
            float value,
            float weight)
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
            return definition;
        }

        private static void ConfigureSprite(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 128f;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static T FindInScene<T>(Scene scene, string objectName) where T : Component =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == objectName);

        private static void Assign(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignArray<T>(Object target, string propertyName, T[] values)
            where T : Object
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            property.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
    }
}
