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
    /// <summary>Gameplay 씬에 로컬 런 텔레메트리 기록기를 직렬화해 배치한다.</summary>
    public static class RunTelemetrySetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        /// <summary>기존 기록기를 교체하고 필요한 협력 객체를 씬 참조로 연결한다.</summary>
        [MenuItem("Afterlight/Setup Local Run Telemetry")]
        public static void Setup()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldRoot = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "RunTelemetry");
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot);

            var root = new GameObject("RunTelemetry");
            var recorder = root.AddComponent<RunTelemetryRecorder>();
            Assign(recorder, "_runDirector", FindInScene<RunEncounterDirector>(scene));
            Assign(recorder, "_player", FindInScene<PlayerActor>(scene));
            Assign(recorder, "_progression", FindInScene<PlayerProgression>(scene));
            Assign(recorder, "_upgradeController", FindInScene<PlayerUpgradeController>(scene));
            Assign(recorder, "_enemyPool", FindInScene<EnemyPool>(scene));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("AFTERLIGHT_TELEMETRY_SETUP_OK: local-only run recorder added to Gameplay scene.");
        }

        private static T FindInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First();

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
