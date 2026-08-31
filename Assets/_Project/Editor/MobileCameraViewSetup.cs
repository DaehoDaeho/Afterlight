using Afterlight.Gameplay;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>Gameplay 씬의 모바일 전용 초기 카메라 시야 값을 반복 적용 가능하게 저장한다.</summary>
    public static class MobileCameraViewSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        public const float MobileStartingSize = 7.25f;

        [MenuItem("Afterlight/Setup/Mobile Starting Camera View")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var follow = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<CameraFollowController>(true))
                .First();
            var data = new SerializedObject(follow);
            data.FindProperty("_mobileStartingOrthographicSize").floatValue = MobileStartingSize;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_MOBILE_CAMERA_OK: mobile starting orthographic size set to 7.25.");
        }
    }
}
