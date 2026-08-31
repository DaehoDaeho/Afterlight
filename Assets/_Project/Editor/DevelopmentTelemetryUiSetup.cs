using System;
using System.Linq;
using Afterlight.Gameplay;
using Afterlight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>런 결과 패널에 개발 환경 전용 텔레메트리 UGUI를 배치한다.</summary>
    public static class DevelopmentTelemetryUiSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        /// <summary>기존 개발 요약을 교체하고 로컬 기록기 참조를 직렬화한다.</summary>
        [MenuItem("Afterlight/Setup Development Telemetry UGUI")]
        public static void Setup()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var resultPanel = FindTransform(scene, "ResultPanel");
            var old = resultPanel.Find("DevelopmentTelemetrySummary");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var item = new GameObject("DevelopmentTelemetrySummary", typeof(RectTransform));
            var rect = (RectTransform)item.transform;
            rect.SetParent(resultPanel, false);
            rect.anchorMin = new Vector2(0.05f, 0.04f);
            rect.anchorMax = new Vector2(0.95f, 0.27f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = item.AddComponent<Text>();
            text.text = "DEV TELEMETRY";
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 16;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.35f, 0.95f, 1f);
            text.raycastTarget = false;
            var view = item.AddComponent<RunTelemetrySummaryView>();
            Assign(view, "_recorder", FindInScene<RunTelemetryRecorder>(scene));
            Assign(view, "_summaryText", text);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("AFTERLIGHT_DEV_TELEMETRY_UI_OK: development-only UGUI summary added.");
        }

        private static T FindInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).First();

        private static Transform FindTransform(Scene scene, string name) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .First(transform => transform.name == name);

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
