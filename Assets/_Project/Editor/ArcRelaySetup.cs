using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>아크 릴레이 표현 객체와 강화 정의를 생성해 기존 성장 카탈로그에 합친다.</summary>
    public static class ArcRelaySetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string UpgradeFolder = "Assets/_Project/Data/Upgrades";
        private const string ArcMaterialPath = "Assets/_Project/Art/Licensed/ArcRelayLine.mat";

        /// <summary>LineRenderer 7개와 아크 릴레이 강화 5종을 씬에 직렬화한다.</summary>
        [MenuItem("Afterlight/Setup Arc Relay")]
        public static void Setup()
        {
            CreateUpgrade(UpgradeKind.ArcUnlock, "ARC RELAY", "Unlock lightning that chains across 2 targets", 0f, 0.95f);
            CreateUpgrade(UpgradeKind.ArcDamage, "CONDUCTIVE BOOST", "Arc Relay damage +4", 4f, 1f);
            CreateUpgrade(UpgradeKind.ArcCooling, "RELAY COOLING", "Arc Relay cooldown -15%", 0.85f, 0.9f);
            CreateUpgrade(UpgradeKind.ArcChain, "CHAIN EXPANSION", "Arc Relay target +1 (maximum 7)", 1f, 0.9f);
            CreateUpgrade(UpgradeKind.ArcShock, "SHOCK CIRCUIT", "Hits shock for 2 sec, stacking up to 3", 0f, 0.8f);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = FindInScene<PlayerActor>(scene, "Player");
            var weapon = CreateWeapon(player.gameObject, FindInScene<EnemyTargetRegistry>(scene, "EnemyTargetRegistry"));
            var controller = player.GetComponent<PlayerUpgradeController>();
            Assign(controller, "_arcRelay", weapon);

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
            Debug.Log("AFTERLIGHT_ARC_RELAY_OK: chain lightning, shock status and 5 upgrades applied.");
        }

        private static ArcRelayWeapon CreateWeapon(GameObject player, EnemyTargetRegistry registry)
        {
            var oldRoot = player.transform.Find("ArcRelayLines");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot.gameObject);

            var root = new GameObject("ArcRelayLines");
            root.transform.SetParent(player.transform, false);
            var material = CreateLineMaterial();
            var lines = new LineRenderer[7];
            for (var index = 0; index < lines.Length; index++)
            {
                var lineObject = new GameObject($"ArcLine_{index + 1}");
                lineObject.transform.SetParent(root.transform, false);
                var line = lineObject.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.startWidth = 0.075f;
                line.endWidth = 0.025f;
                line.startColor = new Color(0.3f, 0.95f, 1f, 1f);
                line.endColor = new Color(0.75f, 0.45f, 1f, 0.8f);
                line.material = material;
                line.sortingOrder = 25;
                lineObject.SetActive(false);
                lines[index] = line;
            }

            var weapon = player.GetComponent<ArcRelayWeapon>() ??
                         player.AddComponent<ArcRelayWeapon>();
            Assign(weapon, "_targets", registry);
            AssignArray(weapon, "_arcLines", lines);
            return weapon;
        }

        private static Material CreateLineMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ArcMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"))
                {
                    name = "ArcRelayLine"
                };
                AssetDatabase.CreateAsset(material, ArcMaterialPath);
            }
            return material;
        }

        private static void CreateUpgrade(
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
        }

        private static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == name);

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
    }
}
