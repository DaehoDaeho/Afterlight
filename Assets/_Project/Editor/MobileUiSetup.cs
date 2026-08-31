using System;
using System.Linq;
using Afterlight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>
    /// 세로형 Android 화면의 Safe Area와 최소 터치 영역을 두 런타임 씬에 적용한다.
    /// 배경 및 전투 화면 플래시는 전체 화면에 유지하고 조작 가능한 UI만 안전 영역에 둔다.
    /// </summary>
    public static class MobileUiSetup
    {
        private const string MainMenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameplayScene = "Assets/_Project/Scenes/Gameplay.unity";

        [MenuItem("Afterlight/Setup Mobile Safe Area")]
        public static void Setup()
        {
            ConfigureScene(MainMenuScene, new[] { "Background", "SettingsUI" });
            ConfigureScene(GameplayScene, new[]
            {
                "RunEncounterHud", "ProgressionHud", "GameShell", "SettingsUI",
                "LevelUpPanel", "DevelopmentDebugPanel"
            });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_MOBILE_UI_OK: safe areas and minimum touch targets applied.");
        }

        private static void ConfigureScene(string path, string[] safeAreaObjectNames)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var canvas = FindInScene<Canvas>(scene, "UIRoot");
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            foreach (var objectName in safeAreaObjectNames)
            {
                var target = FindTransform(scene, objectName);
                if (target.GetComponent<SafeAreaFitter>() == null)
                    target.gameObject.AddComponent<SafeAreaFitter>();
            }

            var joystick = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<FloatingJoystickView>(true))
                .FirstOrDefault();
            if (joystick != null && joystick.GetComponent<SafeAreaFitter>() == null)
                joystick.gameObject.AddComponent<SafeAreaFitter>();

            foreach (var button in canvas.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponent<MinimumTouchTarget>() == null)
                    button.gameObject.AddComponent<MinimumTouchTarget>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == name);

        private static Transform FindTransform(Scene scene, string name) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(transform => transform.name == name) ??
            throw new InvalidOperationException($"Mobile UI target was not found: {name}");
    }
}
