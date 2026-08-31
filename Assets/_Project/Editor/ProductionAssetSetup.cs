using System;
using System.Linq;
using Afterlight.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>
    /// 초기 TEMP 명칭을 정식 프리팹 명칭으로 변경하고 모든 전투 풀 참조를 복구한다.
    /// AssetDatabase.MoveAsset을 사용하여 GUID와 외부 참조를 보존한다.
    /// </summary>
    public static class ProductionAssetSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Combat/";

        [MenuItem("Afterlight/Finalize Production Assets")]
        public static void Setup()
        {
            MoveAsset("TEMP_Enemy.prefab", "AlienEnemy.prefab");
            MoveAsset("TEMP_PulseNeedle.prefab", "PulseNeedleProjectile.prefab");
            MoveAsset("TEMP_EnemyProjectile.prefab", "EnemyEnergyProjectile.prefab");
            RenamePrefabRoot("AlienEnemy.prefab", "AlienEnemy");
            RenamePrefabRoot("PulseNeedleProjectile.prefab", "PulseNeedleProjectile");
            RenamePrefabRoot("EnemyEnergyProjectile.prefab", "EnemyEnergyProjectile");

            DeleteUnusedPlaceholder("Assets/_Project/Art/Placeholders/TEMP_Player.asset");
            DeleteUnusedPlaceholder("Assets/_Project/Art/Placeholders/TEMP_Enemy.asset");
            DeleteUnusedPlaceholder("Assets/_Project/Art/Placeholders/TEMP_Projectile.asset");
            RepairPoolReferences();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_PRODUCTION_ASSETS_OK: production prefabs renamed and pool references repaired.");
        }

        private static void MoveAsset(string oldName, string newName)
        {
            var source = PrefabFolder + oldName;
            var destination = PrefabFolder + newName;
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(destination) != null) return;
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(source) == null)
                throw new InvalidOperationException($"Source prefab was not found: {source}");
            var error = AssetDatabase.MoveAsset(source, destination);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        }

        private static void RenamePrefabRoot(string fileName, string objectName)
        {
            var path = PrefabFolder + fileName;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = objectName;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void DeleteUnusedPlaceholder(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
                AssetDatabase.DeleteAsset(path);
        }

        private static void RepairPoolReferences()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assign(FindInScene<EnemyPool>(scene, "EnemyPool"), "_prefab",
                LoadComponent<EnemyActor>("AlienEnemy.prefab"));
            Assign(FindInScene<ProjectilePool>(scene, "ProjectilePool"), "_prefab",
                LoadComponent<ProjectileActor>("PulseNeedleProjectile.prefab"));
            Assign(FindInScene<EnemyProjectilePool>(scene, "EnemyProjectilePool"), "_prefab",
                LoadComponent<EnemyProjectileActor>("EnemyEnergyProjectile.prefab"));
            Assign(FindInScene<ExperienceCellPool>(scene, "ExperienceCellPool"), "_prefab",
                LoadComponent<ExperienceCellActor>("ExperienceCell.prefab"));
            Assign(FindInScene<AfterglowMinePool>(scene, "AfterglowMinePool"), "_prefab",
                LoadComponent<AfterglowMineActor>("AfterglowMine.prefab"));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static T LoadComponent<T>(string fileName) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + fileName);
            var component = prefab != null ? prefab.GetComponent<T>() : null;
            return component != null
                ? component
                : throw new InvalidOperationException($"Required prefab component is missing: {fileName}");
        }

        private static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == name);

        private static void Assign(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property) ??
                throw new InvalidOperationException($"Missing serialized field: {property}");
            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
