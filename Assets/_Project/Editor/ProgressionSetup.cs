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
    /// <summary>경험 셀 풀, 성장 컴포넌트와 레벨업 UGUI를 Gameplay 씬에 생성한다.</summary>
    public static class ProgressionSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string ExperiencePrefabPath =
            "Assets/_Project/Prefabs/Combat/ExperienceCell.prefab";
        private const string ExperienceSpritePath =
            "Assets/ThirdParty/Kenney_Particle_Pack/PNG (Transparent)/circle_02.png";
        private const string UiBackgroundPath =
            "Assets/ThirdParty/Kenney_UI_SciFi/PNG/Blue/Default/bar_round_large.png";
        private const string UiFillPath =
            "Assets/ThirdParty/Kenney_UI_SciFi/PNG/Green/Default/bar_round_large.png";

        /// <summary>성장 루프의 모든 제작 자산과 씬 참조를 한 번에 구성한다.</summary>
        [MenuItem("Afterlight/Setup Experience And Level Up")]
        public static void Setup()
        {
            ConfigureSprite(ExperienceSpritePath, 128f, FilterMode.Bilinear);
            var cellPrefab = CreateExperienceCellPrefab();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = FindInScene<PlayerActor>(scene, "Player");
            var progression = player.GetComponent<PlayerProgression>() ??
                              player.gameObject.AddComponent<PlayerProgression>();
            var upgrades = player.GetComponent<PlayerUpgradeController>() ??
                           player.gameObject.AddComponent<PlayerUpgradeController>();
            Assign(upgrades, "_progression", progression);
            Assign(upgrades, "_pulseNeedle", player.GetComponent<PulseNeedleWeapon>());
            Assign(upgrades, "_player", player);

            var cellPool = CreateExperiencePool(scene, cellPrefab, player.transform);
            Assign(FindInScene<EnemyPool>(scene, "EnemyPool"), "_experienceCellPool", cellPool);

            var canvas = FindInScene<Canvas>(scene, "UIRoot");
            CreateProgressionHud(canvas.transform, progression);
            CreateLevelUpPanel(canvas, upgrades);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_PROGRESSION_OK: XP drops, collection, HUD and UGUI level-up choices applied.");
        }

        private static ExperienceCellActor CreateExperienceCellPrefab()
        {
            var root = new GameObject("ExperienceCell");
            root.transform.localScale = Vector3.one * 0.22f;
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ExperienceSpritePath);
            renderer.color = new Color(0.25f, 1f, 0.65f);
            renderer.sortingOrder = 8;
            var collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.4f;
            var actor = root.AddComponent<ExperienceCellActor>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ExperiencePrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ExperienceCellActor>();
        }

        private static ExperienceCellPool CreateExperiencePool(
            Scene scene,
            ExperienceCellActor prefab,
            Transform player)
        {
            DestroyRoot(scene, "ExperienceCellPool");
            var root = new GameObject("ExperienceCellPool");
            var pool = root.AddComponent<ExperienceCellPool>();
            Assign(pool, "_prefab", prefab);
            Assign(pool, "_player", player);
            return pool;
        }

        private static void CreateProgressionHud(Transform canvas, PlayerProgression progression)
        {
            DestroyChild(canvas, "ProgressionHud");
            var root = CreateRect("ProgressionHud", canvas);
            root.anchorMin = new Vector2(0.08f, 0.895f);
            root.anchorMax = new Vector2(0.92f, 0.93f);
            root.offsetMin = root.offsetMax = Vector2.zero;

            var levelText = CreateText("LevelText", root, "LV 1", 30, TextAnchor.MiddleLeft);
            levelText.rectTransform.anchorMin = new Vector2(0f, 0f);
            levelText.rectTransform.anchorMax = new Vector2(0.18f, 1f);
            levelText.rectTransform.offsetMin = levelText.rectTransform.offsetMax = Vector2.zero;

            var sliderRoot = CreateRect("ExperienceSlider", root);
            sliderRoot.anchorMin = new Vector2(0.2f, 0.12f);
            sliderRoot.anchorMax = new Vector2(1f, 0.88f);
            sliderRoot.offsetMin = sliderRoot.offsetMax = Vector2.zero;
            var background = sliderRoot.gameObject.AddComponent<Image>();
            background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiBackgroundPath);
            background.type = Image.Type.Sliced;

            var fillArea = CreateRect("FillArea", sliderRoot);
            Stretch(fillArea, 5f);
            var fill = CreateRect("Fill", fillArea);
            Stretch(fill);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiFillPath);
            fillImage.type = Image.Type.Sliced;

            var slider = sliderRoot.gameObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill;
            slider.targetGraphic = fillImage;

            var view = root.gameObject.AddComponent<ProgressionHudView>();
            Assign(view, "_progression", progression);
            Assign(view, "_experienceSlider", slider);
            Assign(view, "_levelText", levelText);
        }

        private static void CreateLevelUpPanel(Canvas canvas, PlayerUpgradeController controller)
        {
            DestroyChild(canvas.transform, "LevelUpPanel");
            var existingView = canvas.GetComponent<LevelUpPanelView>();
            if (existingView != null) Object.DestroyImmediate(existingView);

            var panel = CreateRect("LevelUpPanel", canvas.transform);
            Stretch(panel);
            var overlay = panel.gameObject.AddComponent<Image>();
            overlay.color = new Color(0.015f, 0.025f, 0.06f, 0.94f);

            var heading = CreateText(
                "Heading", panel, "LEVEL UP — 회로 강화", 48, TextAnchor.MiddleCenter);
            heading.rectTransform.anchorMin = new Vector2(0.08f, 0.78f);
            heading.rectTransform.anchorMax = new Vector2(0.92f, 0.9f);
            heading.rectTransform.offsetMin = heading.rectTransform.offsetMax = Vector2.zero;

            var buttons = new Button[3];
            var titles = new Text[3];
            var descriptions = new Text[3];
            for (var index = 0; index < 3; index++)
            {
                var top = 0.72f - index * 0.2f;
                var buttonRect = CreateRect($"Choice{index + 1}", panel);
                buttonRect.anchorMin = new Vector2(0.1f, top - 0.16f);
                buttonRect.anchorMax = new Vector2(0.9f, top);
                buttonRect.offsetMin = buttonRect.offsetMax = Vector2.zero;
                var image = buttonRect.gameObject.AddComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiBackgroundPath);
                image.type = Image.Type.Sliced;
                image.color = new Color(0.55f, 0.85f, 1f);
                buttons[index] = buttonRect.gameObject.AddComponent<Button>();
                buttons[index].targetGraphic = image;

                titles[index] = CreateText(
                    "Title", buttonRect, "강화", 34, TextAnchor.MiddleLeft);
                titles[index].rectTransform.anchorMin = new Vector2(0.06f, 0.48f);
                titles[index].rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
                titles[index].rectTransform.offsetMin = titles[index].rectTransform.offsetMax = Vector2.zero;
                descriptions[index] = CreateText(
                    "Description", buttonRect, "설명", 24, TextAnchor.MiddleLeft);
                descriptions[index].color = new Color(0.12f, 0.2f, 0.3f);
                descriptions[index].rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
                descriptions[index].rectTransform.anchorMax = new Vector2(0.94f, 0.5f);
                descriptions[index].rectTransform.offsetMin = descriptions[index].rectTransform.offsetMax = Vector2.zero;
            }

            var view = canvas.gameObject.AddComponent<LevelUpPanelView>();
            Assign(view, "_controller", controller);
            Assign(view, "_panel", panel.gameObject);
            Assign(view, "_heading", heading);
            AssignArray(view, "_buttons", buttons);
            AssignArray(view, "_titles", titles);
            AssignArray(view, "_descriptions", descriptions);
            panel.gameObject.SetActive(false);
        }

        private static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            TextAnchor alignment)
        {
            var rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static void ConfigureSprite(string path, float pixelsPerUnit, FilterMode filterMode)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.filterMode = filterMode;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var root = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)root.transform;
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

        private static void DestroyRoot(Scene scene, string name)
        {
            var target = scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
            if (target != null) Object.DestroyImmediate(target);
        }

        private static void DestroyChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        private static T FindInScene<T>(Scene scene, string objectName) where T : Component =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == objectName);

        private static void Assign(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignArray<T>(Object target, string propertyName, T[] values)
            where T : Object
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            property.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
