using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>공통 원거리 사거리·시야 강화 자산과 런타임 참조를 재실행 가능하게 구성한다.</summary>
    public static class RangedReachUpgradeSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string UpgradePath = "Assets/_Project/Data/Upgrades/RangedReach.asset";

        [MenuItem("Afterlight/Setup Ranged Reach Upgrade")]
        public static void Setup()
        {
            var definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(UpgradePath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<UpgradeDefinition>();
                definition.name = UpgradeKind.RangedReach.ToString();
                AssetDatabase.CreateAsset(definition, UpgradePath);
            }

            var definitionData = new SerializedObject(definition);
            definitionData.FindProperty("_kind").enumValueIndex = (int)UpgradeKind.RangedReach;
            definitionData.FindProperty("_title").stringValue = "LONG-RANGE TARGETING";
            definitionData.FindProperty("_description").stringValue =
                "All ranged weapon reach +15% and vision +8% (maximum 3 ranks)";
            definitionData.FindProperty("_value").floatValue = 1.15f;
            definitionData.FindProperty("_weight").floatValue = 0.85f;
            definitionData.FindProperty("_maximumRank").intValue = 3;
            definitionData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var controller = FindInScene<PlayerUpgradeController>(scene);
            var player = controller.gameObject;
            var reach = player.GetComponent<RangedReachUpgradeController>() ??
                        player.AddComponent<RangedReachUpgradeController>();
            var camera = FindInScene<Camera>(scene);

            Assign(reach, "_pulseNeedle", player.GetComponent<PulseNeedleWeapon>());
            Assign(reach, "_arcRelay", player.GetComponent<ArcRelayWeapon>());
            Assign(reach, "_frostCore", player.GetComponent<FrostCoreWeapon>());
            Assign(reach, "_worldCamera", camera);
            Assign(controller, "_rangedReach", reach);

            // 폴더의 전체 제작 자산으로 카탈로그를 다시 만들어 새 카드의 누락과 중복을 방지한다.
            var catalog = AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { "Assets/_Project/Data/Upgrades" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<UpgradeDefinition>)
                .ToArray();
            var controllerData = new SerializedObject(controller);
            var catalogProperty = controllerData.FindProperty("_upgradeCatalog");
            catalogProperty.arraySize = catalog.Length;
            for (var index = 0; index < catalog.Length; index++)
                catalogProperty.GetArrayElementAtIndex(index).objectReferenceValue = catalog[index];
            controllerData.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_RANGED_REACH_OK: 3-rank global range and vision upgrade applied.");
        }

        private static T FindInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).First();

        private static void Assign(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
