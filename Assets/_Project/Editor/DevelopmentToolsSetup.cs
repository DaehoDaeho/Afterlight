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
    /// <summary>개발 전용 UGUI 테스트 패널을 Gameplay 씬에 생성한다.</summary>
    public static class DevelopmentToolsSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        [MenuItem("Afterlight/Setup Development Test Panel")]
        public static void Setup()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            DestroyRoot(scene, "DevelopmentDebugController");
            var controllerObject = new GameObject("DevelopmentDebugController");
            var controller = controllerObject.AddComponent<DevelopmentDebugController>();
            Assign(controller, "_encounterDirector",
                FindInScene<RunEncounterDirector>(scene, "RunEncounterDirector"));
            Assign(controller, "_spawnDirector",
                FindInScene<EnemySpawnDirector>(scene, "EnemySpawnDirector"));
            Assign(controller, "_upgradeController",
                FindInScene<PlayerUpgradeController>(scene, "Player"));
            Assign(controller, "_gameFlow",
                FindInScene<GameFlowController>(scene, "GameFlowController"));

            var canvas = FindInScene<Canvas>(scene, "UIRoot");
            var oldPanel = canvas.transform.Find("DevelopmentDebugPanel");
            if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);
            var existingView = canvas.GetComponent<DevelopmentDebugView>();
            if (existingView != null) Object.DestroyImmediate(existingView);

            var panel = CreateRect("DevelopmentDebugPanel", canvas.transform);
            panel.anchorMin = new Vector2(0.60f, 0.57f);
            panel.anchorMax = new Vector2(0.98f, 0.84f);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            var background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(0.02f, 0.06f, 0.12f, 0.88f);

            var buttons = new Button[7];
            var labels = new[] { "x1", "x2", "x4", "STANDARD", "ELITE", "BOSS", "AUTO OFF" };
            for (var index = 0; index < buttons.Length; index++)
            {
                var row = index / 3;
                var column = index % 3;
                var rect = CreateRect(labels[index], panel);
                rect.anchorMin = new Vector2(0.04f + column * 0.32f, 0.66f - row * 0.30f);
                rect.anchorMax = new Vector2(0.32f + column * 0.32f, 0.92f - row * 0.30f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var image = rect.gameObject.AddComponent<Image>();
                image.color = row == 0
                    ? new Color(0.15f, 0.65f, 0.85f)
                    : new Color(0.85f, 0.35f, 0.2f);
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                rect.gameObject.AddComponent<MinimumTouchTarget>();
                var text = CreateText("Label", rect, labels[index]);
                Stretch(text.rectTransform);
                buttons[index] = button;
            }

            var status = CreateText("PresetStatus", panel, "PRESET: STANDARD");
            status.fontSize = 16;
            status.rectTransform.anchorMin = new Vector2(0.36f, 0.06f);
            status.rectTransform.anchorMax = new Vector2(0.96f, 0.30f);
            status.rectTransform.offsetMin = status.rectTransform.offsetMax = Vector2.zero;

            var view = canvas.gameObject.AddComponent<DevelopmentDebugView>();
            Assign(view, "_controller", controller);
            Assign(view, "_panel", panel.gameObject);
            Assign(view, "_normalSpeed", buttons[0]);
            Assign(view, "_doubleSpeed", buttons[1]);
            Assign(view, "_quadSpeed", buttons[2]);
            Assign(view, "_standardPreset", buttons[3]);
            Assign(view, "_elitePreset", buttons[4]);
            Assign(view, "_bossPreset", buttons[5]);
            Assign(view, "_autoRestart", buttons[6]);
            Assign(view, "_autoRestartLabel", buttons[6].GetComponentInChildren<Text>());
            Assign(view, "_statusText", status);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_DEVELOPMENT_UI_OK: UGUI presets and automatic restart applied.");
        }

        private static Text CreateText(string name, Transform parent, string value)
        {
            var rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }
        private static RectTransform CreateRect(string name, Transform parent)
        {
            var item = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)item.transform;
            rect.SetParent(parent, false);
            return rect;
        }
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == name);
        private static void DestroyRoot(Scene scene, string name)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(item => item.name == name);
            if (root != null) Object.DestroyImmediate(root);
        }
        private static void Assign(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
