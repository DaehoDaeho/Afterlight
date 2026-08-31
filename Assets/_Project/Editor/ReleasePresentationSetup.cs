using System.Linq;
using Afterlight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>메인 메뉴의 출시 버전 표기와 하단 버튼 배치를 구성한다.</summary>
    public static class ReleasePresentationSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        /// <summary>크레딧 UI를 제거하고 설정 버튼과 버전을 중앙 정렬한다.</summary>
        [MenuItem("Afterlight/Setup Release Presentation")]
        public static void Setup()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var canvas = FindInScene<Canvas>(scene, "UIRoot");
            var version = FindTransform(scene, "Version").GetComponent<Text>();
            version.text = "VERSION 1.0";
            SetAnchors(version.rectTransform, 0.25f, 0.025f, 0.75f, 0.065f);

            var settings = FindTransform(scene, "SettingsButton").GetComponent<Button>();
            SetAnchors(settings.GetComponent<RectTransform>(), 0.3f, 0.10f, 0.7f, 0.18f);

            var credits = canvas.transform.Find("CreditsUI");
            if (credits != null)
                Object.DestroyImmediate(credits.gameObject);

            var audioView = canvas.GetComponent<UiAudioView>();
            if (audioView != null)
            {
                var serialized = new SerializedObject(audioView);
                var buttons = serialized.FindProperty("_buttons");
                var activeButtons = canvas.GetComponentsInChildren<Button>(true);
                buttons.arraySize = activeButtons.Length;
                for (var index = 0; index < activeButtons.Length; index++)
                    buttons.GetArrayElementAtIndex(index).objectReferenceValue = activeButtons[index];
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("AFTERLIGHT_RELEASE_PRESENTATION_OK: credits removed and footer reflowed.");
        }

        private static void SetAnchors(
            RectTransform rect, float xMin, float yMin, float xMax, float yMax)
        {
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == name);

        private static Transform FindTransform(Scene scene, string name) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .First(transform => transform.name == name);
    }
}
