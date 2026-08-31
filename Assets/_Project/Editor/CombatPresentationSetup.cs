using System;
using System.Linq;
using Afterlight.Combat;
using Afterlight.Gameplay;
using Afterlight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>Gameplay 씬에 풀링된 UGUI 피해 숫자와 전투 화면 연출을 구성한다.</summary>
    public static class CombatPresentationSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const int DamageLabelCount = 32;

        [MenuItem("Afterlight/Setup Combat Presentation")]
        public static void Setup()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var canvas = FindInScene<Canvas>(scene, "UIRoot");
            DestroyChild(canvas.transform, "CombatPresentation");
            var root = CreateRect("CombatPresentation", canvas.transform);
            Stretch(root);

            var hitOverlay = CreateImage("PlayerHitOverlay", root, Color.clear);
            Stretch(hitOverlay.rectTransform);
            hitOverlay.raycastTarget = false;

            var damageRoot = CreateRect("DamageNumbers", root);
            Stretch(damageRoot);
            var labels = new Text[DamageLabelCount];
            for (var index = 0; index < labels.Length; index++)
            {
                labels[index] = CreateText(
                    $"Damage_{index:00}", damageRoot, "0", 28, TextAnchor.MiddleCenter);
                labels[index].fontStyle = FontStyle.Bold;
                labels[index].rectTransform.sizeDelta = new Vector2(140f, 60f);
                labels[index].gameObject.SetActive(false);
            }

            var banner = CreateImage(
                "BossWarningBanner", root, new Color(0.16f, 0.01f, 0.025f, 0.30f));
            // 중앙 전투 영역을 과도하게 덮지 않도록 높이를 화면의 10%로 제한한다.
            SetAnchors(banner.rectTransform, 0f, 0.45f, 1f, 0.55f);
            banner.raycastTarget = false;
            var bannerText = CreateText(
                "BossWarningText", banner.transform, "WARNING", 44, TextAnchor.MiddleCenter);
            bannerText.color = new Color(1f, 0.25f, 0.25f);
            Stretch(bannerText.rectTransform, 14f);
            banner.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<CombatPresentationView>();
            Assign(view, "_enemyPool", FindInScene<EnemyPool>(scene, "EnemyPool"));
            Assign(view, "_player", FindInScene<PlayerActor>(scene, "Player"));
            Assign(view, "_runDirector", FindInScene<RunEncounterDirector>(scene, "RunEncounterDirector"));
            Assign(view, "_cameraFollow", FindInScene<CameraFollowController>(scene, "Main Camera"));
            Assign(view, "_worldCamera", FindInScene<Camera>(scene, "Main Camera"));
            Assign(view, "_playerHitOverlay", hitOverlay);
            Assign(view, "_bossBanner", banner.gameObject);
            Assign(view, "_bossBannerText", bannerText);
            AssignArray(view, "_damageLabels", labels);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_PRESENTATION_OK: damage numbers, shake, hit stop and boss warning applied.");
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

        private static void AssignArray(UnityEngine.Object target, string property, Text[] values)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property) ??
                throw new InvalidOperationException($"Missing serialized field: {property}");
            field.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
                field.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
