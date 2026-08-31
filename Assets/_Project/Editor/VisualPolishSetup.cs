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
    /// 세로형 Android 화면의 시각 플레이 테스트에서 발견된 로고, 모달 및 조이스틱 크기 문제를 보정한다.
    /// 씬 직렬화 값을 한 곳에서 재현 가능하게 관리하여 이후 씬 재생성 시에도 같은 품질 기준을 적용한다.
    /// </summary>
    public static class VisualPolishSetup
    {
        private const string MainMenuPath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameplayPath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string JoystickRingPath =
            "Assets/ThirdParty/Kenney_UI_SciFi/PNG/Blue/Default/bar_round_large_square.png";
        private const string JoystickKnobPath =
            "Assets/ThirdParty/Kenney_UI_SciFi/PNG/Blue/Default/bar_round_gloss_large_square.png";

        /// <summary>메인 메뉴와 Gameplay 씬의 시각 배치 보정을 적용하고 저장한다.</summary>
        [MenuItem("Afterlight/Apply Visual Playtest Fixes")]
        public static void Apply()
        {
            ApplyMainMenuFixes();
            ApplyGameplayFixes();
            Debug.Log("AFTERLIGHT_VISUAL_POLISH_OK: visual playtest fixes applied.");
        }

        private static void ApplyMainMenuFixes()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            var brand = Find(scene, "BrandMark").GetComponent<RectTransform>();
            // 로고는 제목/부제/기록 버튼 사이의 좁은 중앙 열을 피하고 제목 우측에 둔다.
            SetAnchors(brand, 0.78f, 0.735f, 0.9f, 0.805f);

            var version = Find(scene, "Version").GetComponent<Text>();
            SetAnchors(version.rectTransform, 0.25f, 0.025f, 0.75f, 0.065f);
            version.color = new Color(0.55f, 0.68f, 0.85f, 1f);

            foreach (var panelName in new[] { "SettingsPanel", "MetaPanel" })
            {
                var panel = Find(scene, panelName);
                var rect = panel.GetComponent<RectTransform>();
                SetAnchors(rect, 0f, 0f, 1f, 1f);
                var image = panel.GetComponent<Image>();
                if (image != null)
                {
                    var color = image.color;
                    color.a = 1f;
                    image.color = color;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ApplyGameplayFixes()
        {
            var scene = EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Single);
            var joystickBackground = Find(scene, "JoystickBackground").GetComponent<RectTransform>();
            joystickBackground.sizeDelta = new Vector2(108f, 108f);
            var joystickHandle = Find(scene, "JoystickHandle").GetComponent<RectTransform>();
            joystickHandle.sizeDelta = new Vector2(46f, 46f);

            // Kenney CC0의 원형 Sci-Fi UI를 사용해 표시 요소만 원형으로 만든다.
            // 전체 화면 MovementInputZone은 그대로 유지하므로 터치 조작 범위는 줄어들지 않는다.
            var ringSprite = LoadFirstSprite(JoystickRingPath);
            var knobSprite = LoadFirstSprite(JoystickKnobPath);
            var backgroundImage = joystickBackground.GetComponent<Image>();
            backgroundImage.sprite = ringSprite;
            backgroundImage.color = new Color(0.45f, 0.85f, 1f, 0.72f);
            backgroundImage.preserveAspect = true;
            var handleImage = joystickHandle.GetComponent<Image>();
            handleImage.sprite = knobSprite;
            handleImage.color = new Color(0.85f, 0.98f, 1f, 0.96f);
            handleImage.preserveAspect = true;

            var joystick = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Afterlight.UI.FloatingJoystickView>(true))
                .First();
            var serialized = new SerializedObject(joystick);
            serialized.FindProperty("_radius").floatValue = 54f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var levelText = Find(scene, "LevelText").GetComponent<RectTransform>();
            levelText.offsetMin = new Vector2(8f, levelText.offsetMin.y);

            // 상단 1행: 체력(좌), 타이머(중앙), 일시정지(우)를 서로 겹치지 않게 분리한다.
            SetAnchors(Find(scene, "HealthSlider").GetComponent<RectTransform>(),
                0.06f, 0.947f, 0.34f, 0.977f);
            SetAnchors(Find(scene, "Timer").GetComponent<RectTransform>(),
                0.4f, 0.947f, 0.6f, 0.985f);
            SetAnchors(Find(scene, "PauseButton").GetComponent<RectTransform>(),
                0.88f, 0.925f, 0.97f, 0.98f);

            // 상단 2행: 레벨 레이블과 경험치 바를 같은 기준선에 정렬한다.
            var progression = Find(scene, "ProgressionHud").GetComponent<RectTransform>();
            // 외곽선과 터치 영역까지 고려해 일시정지 버튼 앞에 화면 너비 4%의 여백을 둔다.
            SetAnchors(progression, 0.06f, 0.895f, 0.82f, 0.928f);
            SetAnchors(levelText, 0f, 0f, 0.16f, 1f);
            SetAnchors(Find(scene, "ExperienceSlider").GetComponent<RectTransform>(),
                0.18f, 0.18f, 1f, 0.82f);

            // ProgressionHud는 이미 Safe Area 루트의 자식이므로 자체 피터를 가지면
            // 원래의 얇은 경험치 바 앵커가 전체 화면으로 덮어써진다.
            var progressionHud = Find(scene, "ProgressionHud");
            var nestedSafeArea = progressionHud.GetComponent<Afterlight.UI.SafeAreaFitter>();
            if (nestedSafeArea != null)
                UnityEngine.Object.DestroyImmediate(nestedSafeArea);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject Find(Scene scene, string name)
        {
            var result = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(transform => transform.name == name);
            return result != null
                ? result.gameObject
                : throw new InvalidOperationException($"Scene object not found: {name}");
        }

        /// <summary>Multiple Sprite 모드로 임포트된 무료 UI 텍스처의 첫 Sprite를 반환한다.</summary>
        private static Sprite LoadFirstSprite(string path)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            return sprite != null
                ? sprite
                : throw new InvalidOperationException($"Joystick sprite not found: {path}");
        }

        private static void SetAnchors(
            RectTransform rect, float xMin, float yMin, float xMax, float yMax)
        {
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
