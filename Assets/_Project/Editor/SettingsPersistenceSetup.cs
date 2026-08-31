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
    /// <summary>
    /// MainMenu와 Gameplay에 영속 저장 서비스 및 공통 UGUI 설정 패널을 배치한다.
    /// 런타임 리소스 검색 없이 모든 UI 참조를 씬에 직렬화한다.
    /// </summary>
    public static class SettingsPersistenceSetup
    {
        private const string MainMenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameplayScene = "Assets/_Project/Scenes/Gameplay.unity";
        private const string KoreanFontPath = "Assets/_Project/Art/Fonts/NotoSansKR/NotoSansKR.ttf";

        [MenuItem("Afterlight/Setup Settings And Persistence")]
        public static void Setup()
        {
            SetupScene(MainMenuScene, true);
            SetupScene(GameplayScene, false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_PERSISTENCE_OK: settings, profile and JSON persistence applied.");
        }

        private static void SetupScene(string path, bool isMainMenu)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var serviceRoot = scene.GetRootGameObjects()
                .FirstOrDefault(root => root.name == "GamePersistenceController");
            if (serviceRoot == null) serviceRoot = new GameObject("GamePersistenceController");
            if (serviceRoot.GetComponent<GamePersistenceController>() == null)
                serviceRoot.AddComponent<GamePersistenceController>();

            var canvas = FindInScene<Canvas>(scene, "UIRoot");
            DestroyChild(canvas.transform, "SettingsUI");
            var root = CreateRect("SettingsUI", canvas.transform);
            Stretch(root);

            var openButtonParent = isMainMenu
                ? (Transform)root
                : FindInScene<Transform>(scene, "PausePanel");
            if (!isMainMenu) DestroyChild(openButtonParent, "SettingsButton");
            var openButton = CreateButton("SettingsButton", openButtonParent, "SETTINGS");
            if (isMainMenu)
                SetAnchors(openButton.GetComponent<RectTransform>(), 0.2f, 0.10f, 0.8f, 0.18f);
            else
                SetAnchors(openButton.GetComponent<RectTransform>(), 0.2f, 0.09f, 0.8f, 0.19f);

            var panel = CreateImage("SettingsPanel", root, new Color(0.015f, 0.025f, 0.07f, 0.985f));
            SetAnchors(panel.rectTransform, 0.06f, 0.12f, 0.94f, 0.9f);
            var title = CreateText("Title", panel.transform, "SETTINGS", 46, TextAnchor.MiddleCenter);
            SetAnchors(title.rectTransform, 0.08f, 0.86f, 0.92f, 0.97f);

            var master = CreateSliderRow(panel.transform, "MASTER VOLUME", 0.72f);
            var music = CreateSliderRow(panel.transform, "MUSIC VOLUME", 0.58f);
            var effects = CreateSliderRow(panel.transform, "EFFECTS VOLUME", 0.44f);
            var vibration = CreateToggleRow(panel.transform, "VIBRATION", 0.33f);
            var frameRate = CreateToggleRow(panel.transform, "60 FPS", 0.24f);
            var language = CreateDropdownRow(panel.transform, "LANGUAGE", 0.15f);
            var profile = CreateText("Profile", panel.transform, "RUNS  0\nVICTORIES  0\nBEST  00:00", 21,
                TextAnchor.MiddleLeft);
            SetAnchors(profile.rectTransform, 0.1f, 0.015f, 0.32f, 0.12f);
            var tutorial = CreateButton("TutorialButton", panel.transform, "REPLAY TUTORIAL");
            SetAnchors(tutorial.GetComponent<RectTransform>(), 0.34f, 0.02f, 0.59f, 0.11f);
            var close = CreateButton("CloseButton", panel.transform, "CLOSE");
            SetAnchors(close.GetComponent<RectTransform>(), 0.62f, 0.02f, 0.9f, 0.11f);

            var view = root.gameObject.AddComponent<SettingsPanelView>();
            Assign(view, "_panel", panel.gameObject);
            Assign(view, "_openButton", openButton);
            Assign(view, "_closeButton", close);
            Assign(view, "_masterSlider", master);
            Assign(view, "_musicSlider", music);
            Assign(view, "_effectsSlider", effects);
            Assign(view, "_vibrationToggle", vibration);
            Assign(view, "_sixtyFpsToggle", frameRate);
            Assign(view, "_profileText", profile);
            Assign(view, "_tutorialButton", tutorial);
            Assign(view, "_tutorialButtonLabel", tutorial.GetComponentInChildren<Text>());
            Assign(view, "_languageDropdown", language);
            AttachLocalizedTexts(scene);
            panel.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Slider CreateSliderRow(Transform parent, string label, float y)
        {
            var text = CreateText(label.Replace(" ", string.Empty), parent, label, 22, TextAnchor.MiddleLeft);
            SetAnchors(text.rectTransform, 0.1f, y + 0.055f, 0.9f, y + 0.11f);
            var root = CreateImage(label + "Slider", parent, new Color(0.06f, 0.09f, 0.16f));
            SetAnchors(root.rectTransform, 0.1f, y, 0.9f, y + 0.045f);
            var fill = CreateImage("Fill", root.transform, new Color(0.18f, 0.75f, 0.9f));
            Stretch(fill.rectTransform, 4f);
            var handle = CreateImage("Handle", root.transform, new Color(0.8f, 1f, 1f));
            var handleRect = handle.rectTransform;
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.sizeDelta = new Vector2(34f, 58f);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
            return slider;
        }

        private static Toggle CreateToggleRow(Transform parent, string label, float y)
        {
            var text = CreateText(label.Replace(" ", string.Empty), parent, label, 23, TextAnchor.MiddleLeft);
            SetAnchors(text.rectTransform, 0.1f, y, 0.65f, y + 0.07f);
            var background = CreateImage(label + "Toggle", parent, new Color(0.06f, 0.09f, 0.16f));
            SetAnchors(background.rectTransform, 0.75f, y, 0.88f, y + 0.07f);
            var checkmark = CreateImage("Checkmark", background.transform, new Color(0.2f, 0.9f, 0.75f));
            Stretch(checkmark.rectTransform, 8f);
            var toggle = background.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            toggle.graphic = checkmark;
            toggle.isOn = true;
            return toggle;
        }

        private static Dropdown CreateDropdownRow(Transform parent, string label, float y)
        {
            var title = CreateText("LanguageLabel", parent, "LANGUAGE", 23, TextAnchor.MiddleLeft);
            SetAnchors(title.rectTransform, 0.1f, y, 0.4f, y + 0.07f);
            var root = CreateImage("LanguageDropdown", parent, new Color(0.06f, 0.09f, 0.16f));
            SetAnchors(root.rectTransform, 0.43f, y, 0.88f, y + 0.07f);
            var caption = CreateText("Label", root.transform, "System", 22, TextAnchor.MiddleCenter);
            Stretch(caption.rectTransform, 5f);
            var template = CreateRect("Template", root.transform);
            SetAnchors(template, 0f, -3f, 1f, 0f);
            var templateImage = template.gameObject.AddComponent<Image>();
            templateImage.color = new Color(0.04f, 0.07f, 0.13f, 0.99f);
            var viewport = CreateRect("Viewport", template);
            Stretch(viewport);
            var content = CreateRect("Content", viewport);
            Stretch(content);
            var item = CreateRect("Item", content);
            SetAnchors(item, 0f, 0.66f, 1f, 1f);
            var itemToggle = item.gameObject.AddComponent<Toggle>();
            var itemBackground = CreateImage("Item Background", item, new Color(0.08f, 0.18f, 0.28f));
            Stretch(itemBackground.rectTransform);
            var itemCheckmark = CreateImage("Item Checkmark", itemBackground.transform, new Color(0.15f, 0.65f, 0.8f, 0.4f));
            Stretch(itemCheckmark.rectTransform, 3f);
            var itemLabel = CreateText("Item Label", item, "System", 21, TextAnchor.MiddleCenter);
            Stretch(itemLabel.rectTransform, 3f);
            itemToggle.targetGraphic = itemBackground;
            itemToggle.graphic = itemCheckmark;
            var dropdown = root.gameObject.AddComponent<Dropdown>();
            dropdown.targetGraphic = root;
            dropdown.template = template;
            dropdown.captionText = caption;
            dropdown.itemText = itemLabel;
            dropdown.options.Add(new Dropdown.OptionData("System"));
            template.gameObject.SetActive(false);
            return dropdown;
        }

        private static void AttachLocalizedTexts(Scene scene)
        {
            var koreanFont = AssetDatabase.LoadAssetAtPath<Font>(KoreanFontPath);
            foreach (var label in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Text>(true)))
            {
                if (koreanFont != null) label.font = koreanFont;
                var localized = label.GetComponent<LocalizedText>();
                if (IsDynamicText(label))
                {
                    if (localized != null) UnityEngine.Object.DestroyImmediate(localized);
                }
                else if (localized == null)
                {
                    label.gameObject.AddComponent<LocalizedText>();
                }
            }
        }

        /// <summary>전용 뷰가 런타임에 내용을 조합하는 Text는 정적 번역 컴포넌트에서 제외한다.</summary>
        private static bool IsDynamicText(Text label)
        {
            var name = label.gameObject.name;
            return name == "Heading" || name == "Title" && label.transform.parent.name.StartsWith("Choice") ||
                   name == "Description" || name == "Profile" || name == "Records" ||
                   name == "Achievements" || name == "Bestiary" || name == "Timer" ||
                   name == "ResultText" || name == "ResultStats" || name == "BossBannerText" ||
                   name == "LevelText" || name == "Progress" || name == "StepTitle" ||
                   name == "StepDescription" || name == "PresetStatus" || name == "Summary";
        }

        private static Button CreateButton(string name, Transform parent, string label)
        {
            var image = CreateImage(name, parent, new Color(0.08f, 0.3f, 0.48f, 0.98f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            image.gameObject.AddComponent<MinimumTouchTarget>();
            var text = CreateText("Label", image.transform, label, 25, TextAnchor.MiddleCenter);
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

        private static void DestroyRoot(Scene scene, string name)
        {
            var item = scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
            if (item != null) UnityEngine.Object.DestroyImmediate(item);
        }

        private static void DestroyChild(Transform parent, string name)
        {
            var item = parent.Find(name);
            if (item != null) UnityEngine.Object.DestroyImmediate(item.gameObject);
        }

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
