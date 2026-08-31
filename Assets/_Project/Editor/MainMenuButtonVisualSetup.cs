using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>
    /// 모든 제작 씬의 UGUI 버튼에 Kenney UI Sci-Fi 이미지를 적용해 게임의 기계적인 분위기를 강화한다.
    /// 버튼 기능과 배치는 유지하고 Image, Button 상태색, 그림자만 편집 단계에서 구성한다.
    /// </summary>
    public static class MainMenuButtonVisualSetup
    {
        private static readonly string[] ScenePaths =
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/Gameplay.unity"
        };

        private const string WideButtonSpritePath =
            "Assets/ThirdParty/Kenney_UI_SciFi/PNG/Blue/Double/button_square_header_blade_rectangle.png";
        private const string SquareButtonSpritePath =
            "Assets/ThirdParty/Kenney_UI_SciFi/PNG/Blue/Double/button_square_header_blade_square.png";

        /// <summary>모든 씬의 직렬화된 UGUI 버튼에 일관된 이미지 스타일을 적용하고 씬을 저장한다.</summary>
        [MenuItem("Afterlight/Apply All UI Button Visuals")]
        public static void Apply()
        {
            var wideSprite = LoadSprite(WideButtonSpritePath);
            var squareSprite = LoadSprite(SquareButtonSpritePath);
            var styledCount = 0;
            foreach (var path in ScenePaths)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var buttons = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Button>(true))
                    .ToArray();
                foreach (var button in buttons)
                {
                    var rect = button.GetComponent<RectTransform>();
                    var sprite = rect != null && rect.rect.height > 0f && rect.rect.width / rect.rect.height < 1.45f
                        ? squareSprite
                        : wideSprite;
                    ApplyButton(button, sprite, ResolveTint(button.name));
                    styledCount++;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log($"AFTERLIGHT_ALL_BUTTON_VISUALS_OK: styled {styledCount} serialized UGUI buttons.");
        }

        /// <summary>이미지, 상호작용 상태색, 외곽선과 글자 그림자를 하나의 버튼에 함께 적용한다.</summary>
        private static void ApplyButton(Button button, Sprite sprite, Color tint)
        {
            var name = button.name;
            var image = button.GetComponent<Image>() ??
                        throw new InvalidOperationException($"Button image is missing: {name}");
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = tint;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
            colors.selectedColor = new Color(1.05f, 1.05f, 1.05f, 1f);
            colors.pressedColor = new Color(0.72f, 0.78f, 0.84f, 1f);
            colors.disabledColor = new Color(0.35f, 0.38f, 0.42f, 0.65f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = colors;

            var outline = image.GetComponent<Outline>() ?? image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.30f, 0.88f, 1f, 0.72f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;

            var shadow = image.GetComponents<Shadow>()
                             .FirstOrDefault(effect => effect.GetType() == typeof(Shadow)) ??
                         image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0.02f, 0.07f, 0.85f);
            shadow.effectDistance = new Vector2(0f, -6f);
            shadow.useGraphicAlpha = true;

            foreach (var label in button.GetComponentsInChildren<Text>(true))
            {
                label.color = Color.white;
                var textShadow = label.GetComponent<Shadow>() ?? label.gameObject.AddComponent<Shadow>();
                textShadow.effectColor = new Color(0f, 0.01f, 0.04f, 0.95f);
                textShadow.effectDistance = new Vector2(2f, -2f);
                textShadow.useGraphicAlpha = true;
            }
        }

        /// <summary>버튼 이름의 의미에 따라 진행, 보조, 위험 동작을 색으로 구분한다.</summary>
        private static Color ResolveTint(string name)
        {
            var normalized = name.ToLowerInvariant();
            if (normalized.Contains("quit") || normalized.Contains("close") ||
                normalized.Contains("skip") || normalized == "menubutton" ||
                normalized.Contains("resultmenu"))
                return new Color(0.68f, 0.32f, 0.40f, 1f);
            if (normalized.Contains("start") || normalized.Contains("resume") ||
                normalized.Contains("restart") || normalized.Contains("next"))
                return new Color(0.28f, 0.72f, 0.82f, 1f);
            if (normalized.Contains("record") || normalized.Contains("upgrade") ||
                normalized.Contains("option"))
                return new Color(0.42f, 0.48f, 0.80f, 1f);
            return new Color(0.34f, 0.54f, 0.68f, 1f);
        }

        private static Sprite LoadSprite(string path) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(path) ??
            throw new InvalidOperationException($"UI button sprite not found: {path}");

    }
}
