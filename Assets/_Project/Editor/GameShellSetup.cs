using System;
using System.Linq;
using Afterlight.Gameplay;
using Afterlight.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>
    /// 메인 메뉴 장면과 Gameplay 장면의 일시정지·재시작·메뉴 이동 UGUI를 생성한다.
    /// 생성 작업은 반복 실행해도 같은 이름의 기존 게임 셸을 교체하도록 구성한다.
    /// </summary>
    public static class GameShellSetup
    {
        private const string MainMenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameplayScene = "Assets/_Project/Scenes/Gameplay.unity";

        [MenuItem("Afterlight/Setup Game Shell")]
        public static void Setup()
        {
            CreateMainMenuScene();
            AddGameplayShell();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScene, true),
                new EditorBuildSettingsScene(GameplayScene, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_GAME_SHELL_OK: main menu, pause, restart and navigation applied.");
        }

        /// <summary>기존 Gameplay UI를 재생성하지 않고 일시정지와 강화 선택 상태 의존성만 연결한다.</summary>
        [MenuItem("Afterlight/Bind Pause Modal Dependencies")]
        public static void BindPauseModalDependencies()
        {
            var scene = EditorSceneManager.OpenScene(GameplayScene, OpenSceneMode.Single);
            var flow = FindInScene<GameFlowController>(scene, "GameFlowController");
            var upgrades = FindFirstInScene<PlayerUpgradeController>(scene);
            Assign(flow, "_upgradeController", upgrades);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("AFTERLIGHT_PAUSE_MODAL_BINDING_OK: pause respects upgrade selection modal.");
        }

        private static void CreateMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            cameraObject.GetComponent<Camera>().backgroundColor = new Color(0.015f, 0.02f, 0.06f);

            var controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();
            var canvas = CreateCanvas("UIRoot");
            var background = CreateImage("Background", canvas.transform, new Color(0.02f, 0.035f, 0.09f));
            Stretch(background.rectTransform);

            var title = CreateText("Title", background.transform, "AFTERLIGHT", 76, TextAnchor.MiddleCenter);
            SetAnchors(title.rectTransform, 0.08f, 0.66f, 0.92f, 0.82f);
            title.color = new Color(0.45f, 0.95f, 1f);
            var subtitle = CreateText(
                "Subtitle", background.transform, "RESTORE THE FALLEN NETWORK", 24, TextAnchor.MiddleCenter);
            SetAnchors(subtitle.rectTransform, 0.08f, 0.57f, 0.92f, 0.65f);
            subtitle.color = new Color(0.65f, 0.72f, 0.9f);

            var start = CreateButton("StartButton", background.transform, "START RUN");
            SetAnchors(start.GetComponent<RectTransform>(), 0.2f, 0.36f, 0.8f, 0.46f);
            var quit = CreateButton("QuitButton", background.transform, "QUIT");
            SetAnchors(quit.GetComponent<RectTransform>(), 0.2f, 0.23f, 0.8f, 0.33f);
            var version = CreateText("Version", background.transform, "VERSION 1.0", 18, TextAnchor.MiddleCenter);
            SetAnchors(version.rectTransform, 0.2f, 0.08f, 0.8f, 0.13f);
            version.color = new Color(0.4f, 0.48f, 0.65f);

            var view = canvas.gameObject.AddComponent<MainMenuView>();
            Assign(view, "_controller", controller);
            Assign(view, "_startButton", start);
            Assign(view, "_quitButton", quit);
            CreateEventSystem();
            EditorSceneManager.SaveScene(scene, MainMenuScene);
        }

        private static void AddGameplayShell()
        {
            var scene = EditorSceneManager.OpenScene(GameplayScene, OpenSceneMode.Single);
            DestroyRoot(scene, "GameFlowController");
            var canvas = FindInScene<Canvas>(scene, "UIRoot");
            DestroyChild(canvas.transform, "GameShell");

            var director = FindInScene<RunEncounterDirector>(scene, "RunEncounterDirector");
            var controller = new GameObject("GameFlowController").AddComponent<GameFlowController>();
            Assign(controller, "_runDirector", director);
            Assign(controller, "_upgradeController", FindFirstInScene<PlayerUpgradeController>(scene));

            var shell = CreateRect("GameShell", canvas.transform);
            Stretch(shell);
            var pauseButton = CreateButton("PauseButton", shell, "II");
            SetAnchors(pauseButton.GetComponent<RectTransform>(), 0.86f, 0.91f, 0.97f, 0.98f);

            var pausePanel = CreateImage("PausePanel", shell, new Color(0.01f, 0.02f, 0.06f, 0.96f));
            Stretch(pausePanel.rectTransform);
            var paused = CreateText("PausedTitle", pausePanel.transform, "PAUSED", 58, TextAnchor.MiddleCenter);
            SetAnchors(paused.rectTransform, 0.1f, 0.67f, 0.9f, 0.79f);
            var resume = CreateButton("ResumeButton", pausePanel.transform, "RESUME");
            SetAnchors(resume.GetComponent<RectTransform>(), 0.2f, 0.48f, 0.8f, 0.58f);
            var restart = CreateButton("RestartButton", pausePanel.transform, "RESTART RUN");
            SetAnchors(restart.GetComponent<RectTransform>(), 0.2f, 0.35f, 0.8f, 0.45f);
            var menu = CreateButton("MenuButton", pausePanel.transform, "MAIN MENU");
            SetAnchors(menu.GetComponent<RectTransform>(), 0.2f, 0.22f, 0.8f, 0.32f);

            var resultPanel = FindTransform(scene, "ResultPanel");
            var resultText = resultPanel.Find("ResultText") as RectTransform;
            if (resultText != null)
            {
                resultText.anchorMin = new Vector2(0f, 0.38f);
                resultText.anchorMax = Vector2.one;
                resultText.offsetMin = new Vector2(20f, 0f);
                resultText.offsetMax = new Vector2(-20f, -10f);
            }
            var resultRestart = CreateButton("ResultRestartButton", resultPanel, "PLAY AGAIN");
            SetAnchors(resultRestart.GetComponent<RectTransform>(), 0.08f, 0.08f, 0.48f, 0.33f);
            var resultMenu = CreateButton("ResultMenuButton", resultPanel, "MAIN MENU");
            SetAnchors(resultMenu.GetComponent<RectTransform>(), 0.52f, 0.08f, 0.92f, 0.33f);

            var view = shell.gameObject.AddComponent<GameShellView>();
            Assign(view, "_controller", controller);
            Assign(view, "_pausePanel", pausePanel.gameObject);
            Assign(view, "_pauseButton", pauseButton);
            Assign(view, "_resumeButton", resume);
            Assign(view, "_restartButton", restart);
            Assign(view, "_menuButton", menu);
            Assign(view, "_resultRestartButton", resultRestart);
            Assign(view, "_resultMenuButton", resultMenu);
            pausePanel.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Canvas CreateCanvas(string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static Button CreateButton(string name, Transform parent, string label)
        {
            var image = CreateImage(name, parent, new Color(0.08f, 0.3f, 0.48f, 0.96f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = CreateText("Label", image.transform, label, 27, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 6f);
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

        private static T FindFirstInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First();

        private static Transform FindTransform(Scene scene, string name) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .First(transform => transform.name == name);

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
