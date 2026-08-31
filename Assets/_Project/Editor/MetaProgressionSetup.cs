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
    /// <summary>런 결과 통계와 MainMenu 기록·업적·적 도감 UGUI를 구성한다.</summary>
    public static class MetaProgressionSetup
    {
        private const string MainMenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameplayScene = "Assets/_Project/Scenes/Gameplay.unity";

        [MenuItem("Afterlight/Setup Meta Progression")]
        public static void Setup()
        {
            ConfigureGameplayResult();
            ConfigureMainMenuMeta();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_META_OK: run statistics, achievements and bestiary applied.");
        }

        private static void ConfigureGameplayResult()
        {
            var scene = EditorSceneManager.OpenScene(GameplayScene, OpenSceneMode.Single);
            var director = FindInScene<RunEncounterDirector>(scene, "RunEncounterDirector");
            Assign(director, "_progression", FindInScene<PlayerProgression>(scene, "Player"));
            var resultPanel = FindTransform(scene, "ResultPanel");
            DestroyChild(resultPanel, "ResultStats");
            var stats = CreateText(
                "ResultStats", resultPanel, "TIME  00:00    KILLS  0    LEVEL  1", 20,
                TextAnchor.MiddleCenter);
            SetAnchors(stats.rectTransform, 0.05f, 0.31f, 0.95f, 0.43f);
            stats.color = new Color(0.65f, 0.9f, 1f);
            var view = FindInScene<RunEncounterHudView>(scene, "RunEncounterHud");
            Assign(view, "_resultStatsText", stats);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigureMainMenuMeta()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScene, OpenSceneMode.Single);
            var canvas = FindInScene<Canvas>(scene, "UIRoot");
            DestroyChild(canvas.transform, "MetaProgressionUI");
            var root = CreateRect("MetaProgressionUI", canvas.transform);
            Stretch(root);
            root.gameObject.AddComponent<SafeAreaFitter>();

            var open = CreateButton("RecordsButton", root, "RECORDS / ARCHIVE");
            SetAnchors(open.GetComponent<RectTransform>(), 0.2f, 0.49f, 0.8f, 0.57f);
            var panel = CreateImage("MetaPanel", root, new Color(0.012f, 0.025f, 0.07f, 0.99f));
            SetAnchors(panel.rectTransform, 0.04f, 0.05f, 0.96f, 0.95f);
            var title = CreateText("Title", panel.transform, "NETWORK ARCHIVE", 42, TextAnchor.MiddleCenter);
            SetAnchors(title.rectTransform, 0.05f, 0.89f, 0.95f, 0.98f);
            title.color = new Color(0.4f, 0.95f, 1f);
            var records = CreateText("Records", panel.transform, "NO RUN DATA", 23, TextAnchor.UpperLeft);
            SetAnchors(records.rectTransform, 0.08f, 0.72f, 0.92f, 0.87f);
            var achievements = CreateText(
                "Achievements", panel.transform, "ACHIEVEMENTS", 20, TextAnchor.UpperLeft);
            SetAnchors(achievements.rectTransform, 0.08f, 0.42f, 0.92f, 0.7f);
            var bestiary = CreateText(
                "Bestiary", panel.transform, "DISCOVERED HOSTILES", 19, TextAnchor.UpperLeft);
            SetAnchors(bestiary.rectTransform, 0.08f, 0.13f, 0.92f, 0.4f);
            var close = CreateButton("CloseButton", panel.transform, "CLOSE ARCHIVE");
            SetAnchors(close.GetComponent<RectTransform>(), 0.25f, 0.035f, 0.75f, 0.11f);
            open.gameObject.AddComponent<MinimumTouchTarget>();
            close.gameObject.AddComponent<MinimumTouchTarget>();

            var view = root.gameObject.AddComponent<MetaProgressionView>();
            Assign(view, "_panel", panel.gameObject);
            Assign(view, "_openButton", open);
            Assign(view, "_closeButton", close);
            Assign(view, "_recordsText", records);
            Assign(view, "_achievementsText", achievements);
            Assign(view, "_bestiaryText", bestiary);
            panel.gameObject.SetActive(false);

            var audioView = canvas.GetComponent<UiAudioView>();
            if (audioView != null) AssignButtonArray(
                audioView, "_buttons", canvas.GetComponentsInChildren<Button>(true));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Button CreateButton(string name, Transform parent, string label)
        {
            var image = CreateImage(name, parent, new Color(0.08f, 0.3f, 0.48f, 0.98f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = CreateText("Label", image.transform, label, 24, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 5f);
            return button;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(string name, Transform parent, string value, int size, TextAnchor anchor)
        {
            var rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = anchor;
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

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset;
        }

        private static void SetAnchors(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == name);

        private static Transform FindTransform(Scene scene, string name) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .First(transform => transform.name == name);

        private static void DestroyChild(Transform parent, string name)
        {
            var child = parent.Find(name); if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        private static void Assign(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property) ??
                throw new InvalidOperationException($"Missing serialized field: {property}");
            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignButtonArray(UnityEngine.Object target, string property, Button[] values)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            field.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
                field.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
