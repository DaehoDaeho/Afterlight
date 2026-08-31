using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>MainMenu EventSystem을 프로젝트의 새 Input System 전용 설정과 일치시킨다.</summary>
    public static class InputSystemCompatibilitySetup
    {
        private const string MainMenuScene = "Assets/_Project/Scenes/MainMenu.unity";

        [MenuItem("Afterlight/Fix Input System Compatibility")]
        public static void Setup()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScene, OpenSceneMode.Single);
            var eventSystem = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<EventSystem>(true))
                .First();
            var legacy = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacy != null) Object.DestroyImmediate(legacy);
            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_INPUT_SYSTEM_OK: legacy input references replaced.");
        }
    }
}
