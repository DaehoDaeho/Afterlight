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
    /// 모바일 실기기에서 읽기 쉬운 크기, 색상, 외곽선 규칙을 모든 UGUI Text에 적용한다.
    /// 텍스트의 역할은 오브젝트 이름과 부모 UI를 기준으로 분류하므로 씬마다 같은 규칙을 유지할 수 있다.
    /// </summary>
    public static class TypographyPolishSetup
    {
        private static readonly string[] ScenePaths =
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/Gameplay.unity"
        };

        private static readonly Color Primary = new(0.92f, 0.98f, 1f, 1f);
        private static readonly Color Accent = new(0.30f, 0.94f, 1f, 1f);
        private static readonly Color Supporting = new(0.72f, 0.88f, 1f, 1f);
        private static readonly Color Positive = new(0.38f, 1f, 0.68f, 1f);
        private static readonly Color Warning = new(1f, 0.78f, 0.28f, 1f);
        private static readonly Color Danger = new(1f, 0.40f, 0.42f, 1f);
        private static readonly Color DarkEdge = new(0.005f, 0.01f, 0.035f, 0.98f);

        /// <summary>두 출시 씬의 모든 UGUI 텍스트를 모바일 가독성 규격으로 갱신하고 저장한다.</summary>
        [MenuItem("Afterlight/Apply Mobile Typography Polish")]
        public static void Apply()
        {
            var textCount = 0;
            foreach (var path in ScenePaths)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var text in scene.GetRootGameObjects()
                             .SelectMany(root => root.GetComponentsInChildren<Text>(true)))
                {
                    ApplyMobileStyle(text);
                    textCount++;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"AFTERLIGHT_TYPOGRAPHY_OK: styled {textCount} UGUI texts for mobile readability.");
        }

        private static void ApplyMobileStyle(Text text)
        {
            var name = text.name.ToUpperInvariant();
            var value = text.text?.ToUpperInvariant() ?? string.Empty;
            var button = text.GetComponentInParent<Button>(true);
            var supporting = ContainsAny(name, "DESCRIPTION", "CONTENT", "SUBTITLE", "RECORD", "STATS");

            if (button != null)
            {
                text.fontSize = supporting ? 34 : 38;
                text.color = supporting ? Supporting : Primary;
                ConfigureBestFit(text, supporting ? 30 : 34, text.fontSize);
            }
            else if (name == "VERSION")
            {
                text.fontSize = 28;
                text.color = Supporting;
                DisableBestFit(text);
            }
            else if (name.Contains("TITLE") || value == "AFTERLIGHT")
            {
                text.fontSize = value == "AFTERLIGHT" ? 76 : 48;
                text.color = Accent;
                DisableBestFit(text);
            }
            else if (name.Contains("TIMER"))
            {
                text.fontSize = 48;
                text.color = Warning;
                DisableBestFit(text);
                text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 76f);
            }
            else if (name.Contains("LEVEL") || name.StartsWith("DAMAGE_"))
            {
                text.fontSize = name.StartsWith("DAMAGE_") ? 36 : 40;
                text.color = name.StartsWith("DAMAGE_") ? Danger : Positive;
                DisableBestFit(text);

                // HUD의 레벨 표시는 기존 한 줄 박스가 작으므로 글자를 줄이지 않고 세로 영역을 확보한다.
                if (name.Contains("LEVEL"))
                    text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 68f);
            }
            else if (supporting || ContainsAny(name, "ACHIEVEMENT", "BESTIARY", "PROFILE"))
            {
                // 도감은 한 화면에 여러 행을 표시하므로 전용 본문 크기를 사용해 마지막 행이 잘리지 않게 한다.
                text.fontSize = name.Contains("BESTIARY") ? 28 : name.Contains("ACHIEVEMENT") ? 30 : 32;
                text.color = Supporting;
                ConfigureBestFit(text, name.Contains("BESTIARY") ? 26 : 28, text.fontSize);
            }
            else
            {
                text.fontSize = Mathf.Clamp(text.fontSize, 32, 48);
                text.color = Primary;
                ConfigureBestFit(text, 28, text.fontSize);
            }

            AddContrastEffects(text);
        }

        /// <summary>긴 번역문은 영역 안에서만 축소하되 실기기 가독성 하한 아래로 내려가지 않게 한다.</summary>
        private static void ConfigureBestFit(Text text, int minimum, int maximum)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minimum;
            text.resizeTextMaxSize = maximum;
        }

        private static void DisableBestFit(Text text)
        {
            text.resizeTextForBestFit = false;
            text.resizeTextMinSize = text.fontSize;
            text.resizeTextMaxSize = text.fontSize;
        }

        /// <summary>밝거나 복잡한 게임 배경 위에서도 글자 윤곽이 유지되도록 외곽선과 그림자를 함께 사용한다.</summary>
        private static void AddContrastEffects(Text text)
        {
            var outline = text.GetComponent<Outline>() ?? text.gameObject.AddComponent<Outline>();
            outline.effectColor = DarkEdge;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;

            var shadow = text.GetComponents<Shadow>()
                .FirstOrDefault(effect => effect.GetType() == typeof(Shadow)) ?? text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0.02f, 0.90f);
            shadow.effectDistance = new Vector2(3f, -3f);
            shadow.useGraphicAlpha = true;
        }

        private static bool ContainsAny(string value, params string[] candidates) =>
            candidates.Any(value.Contains);
    }
}
