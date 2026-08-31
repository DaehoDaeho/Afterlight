using System;
using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>Gameplay 씬에 개발 빌드 전용 실기기 성능 기록기를 배치하고 참조를 연결한다.</summary>
    public static class DeviceDiagnosticsSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        [MenuItem("Afterlight/Setup Device Performance Diagnostics")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var recorder = FindOptional<DevicePerformanceRecorder>(scene);
            if (recorder == null)
            {
                var root = new GameObject("DevicePerformanceDiagnostics");
                SceneManager.MoveGameObjectToScene(root, scene);
                recorder = root.AddComponent<DevicePerformanceRecorder>();
            }

            var serialized = new SerializedObject(recorder);
            Assign(serialized, "_runDirector", Find<RunEncounterDirector>(scene));
            Assign(serialized, "_enemyPool", Find<EnemyPool>(scene));
            Assign(serialized, "_projectilePool", Find<ProjectilePool>(scene));
            Assign(serialized, "_enemyProjectilePool", Find<EnemyProjectilePool>(scene));
            Assign(serialized, "_experienceCellPool", Find<ExperienceCellPool>(scene));
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("AFTERLIGHT_DEVICE_DIAGNOSTICS_OK: development-only recorder configured.");
        }

        private static void Assign(SerializedObject owner, string propertyName, UnityEngine.Object value) =>
            owner.FindProperty(propertyName).objectReferenceValue = value;

        private static T Find<T>(Scene scene) where T : Component => FindOptional<T>(scene) ??
            throw new InvalidOperationException($"Scene component not found: {typeof(T).Name}");

        private static T FindOptional<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();
    }
}
