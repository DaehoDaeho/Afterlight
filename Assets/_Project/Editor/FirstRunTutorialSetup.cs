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
    /// <summary>Gameplay 씬에 최초 실행용 UGUI 튜토리얼을 직렬화해 배치한다.</summary>
    public static class FirstRunTutorialSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        /// <summary>공통 설정 UI를 갱신하고 네 단계 튜토리얼 패널을 생성한다.</summary>
        [MenuItem("Afterlight/Setup First Run Tutorial")]
        public static void Setup()
        {
            SettingsPersistenceSetup.Setup();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var canvas = FindInScene<Canvas>(scene, "UIRoot");
            var old = canvas.transform.Find("FirstRunTutorial");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var root = CreateRect("FirstRunTutorial", canvas.transform);
            Stretch(root);
            var controller = root.gameObject.AddComponent<FirstRunTutorialController>();
            var view = root.gameObject.AddComponent<FirstRunTutorialView>();
            var panel = CreateImage("TutorialPanel", root, new Color(0.01f, 0.025f, 0.07f, 0.985f));
            Stretch(panel.rectTransform);

            var eyebrow = CreateText("Eyebrow", panel.transform, "AFTERLIGHT // FIELD GUIDE", 22,
                TextAnchor.MiddleCenter, new Color(0.3f, 0.9f, 1f));
            SetAnchors(eyebrow.rectTransform, 0.08f, 0.82f, 0.92f, 0.9f);
            var title = CreateText("StepTitle", panel.transform, "MOVE", 52,
                TextAnchor.MiddleCenter, Color.white);
            SetAnchors(title.rectTransform, 0.08f, 0.63f, 0.92f, 0.8f);
            var description = CreateText("StepDescription", panel.transform, "DESCRIPTION", 28,
                TextAnchor.MiddleCenter, new Color(0.82f, 0.9f, 1f));
            SetAnchors(description.rectTransform, 0.1f, 0.35f, 0.9f, 0.62f);
            var progress = CreateText("Progress", panel.transform, "1 / 4", 22,
                TextAnchor.MiddleCenter, new Color(0.35f, 0.95f, 1f));
            SetAnchors(progress.rectTransform, 0.35f, 0.27f, 0.65f, 0.33f);
            var skip = CreateButton("SkipButton", panel.transform, "SKIP");
            SetAnchors(skip.GetComponent<RectTransform>(), 0.1f, 0.12f, 0.42f, 0.22f);
            var next = CreateButton("NextButton", panel.transform, "NEXT");
            SetAnchors(next.GetComponent<RectTransform>(), 0.58f, 0.12f, 0.9f, 0.22f);

            Assign(view, "_controller", controller);
            Assign(view, "_panel", panel.gameObject);
            Assign(view, "_title", title);
            Assign(view, "_description", description);
            Assign(view, "_progress", progress);
            Assign(view, "_nextLabel", next.GetComponentInChildren<Text>());
            Assign(view, "_nextButton", next);
            Assign(view, "_skipButton", skip);
            panel.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_TUTORIAL_OK: first-run and replay UGUI tutorial applied.");
        }

        private static Button CreateButton(string name, Transform parent, string label)
        {
            var image = CreateImage(name, parent, new Color(0.08f, 0.32f, 0.5f, 0.98f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            image.gameObject.AddComponent<MinimumTouchTarget>();
            var text = CreateText("Label", image.transform, label, 26, TextAnchor.MiddleCenter, Color.white);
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

        private static Text CreateText(
            string name, Transform parent, string value, int size, TextAnchor anchor, Color color)
        {
            var rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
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
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
        }

        private static void SetAnchors(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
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
