using System.Collections.Generic;
using System.IO;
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
    /// <summary>5:30 정예, 7:00 보스와 승패 UGUI를 Gameplay 씬에 구성한다.</summary>
    public static class EncounterSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string DataFolder = "Assets/_Project/Data/Enemies";
        private const string AlienRoot =
            "Assets/ThirdParty/OpenGameArt_AlienSet/Alien Sprites/";

        [MenuItem("Afterlight/Setup Elite Boss And Run Result")]
        public static void Setup()
        {
            var patchNode = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataFolder}/PatchNode.asset");
            var elite = CreateDefinition(
                EnemyKind.OverclockHusk, "alien2_r.png", 620f, 1.25f, 16f, 25,
                new Vector2(1.6f, 1.6f), null);
            var boss = CreateDefinition(
                EnemyKind.RootNetworkCore, "alien1_p.png", 4800f, 0.75f, 18f, 100,
                new Vector2(3f, 3f), patchNode);
            SetFloat(boss, "_shotDamage", 10f);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            DestroyRoot(scene, "RunEncounterDirector");
            var directorObject = new GameObject("RunEncounterDirector");
            var director = directorObject.AddComponent<RunEncounterDirector>();
            var player = FindInScene<PlayerActor>(scene, "Player");
            Assign(director, "_enemyPool", FindInScene<EnemyPool>(scene, "EnemyPool"));
            Assign(director, "_player", player.transform);
            Assign(director, "_playerActor", player);
            Assign(director, "_progression", FindInScene<PlayerProgression>(scene, "Player"));
            Assign(director, "_eliteDefinition", elite);
            Assign(director, "_bossDefinition", boss);

            CreateHud(FindInScene<Canvas>(scene, "UIRoot"), director);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_ENCOUNTER_OK: elite, boss, timer, boss health and run result applied.");
        }

        private static EnemyDefinition CreateDefinition(
            EnemyKind kind, string sourceFile, float health, float speed, float contactDamage,
            int experience, Vector2 scale, EnemyDefinition replication)
        {
            var sourcePath = AlienRoot + sourceFile;
            ConfigureReadable(sourcePath);
            var frames = CreateGridSprites(sourcePath, $"{DataFolder}/{kind}_Sprites.asset", kind.ToString());
            var path = $"{DataFolder}/{kind}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                definition.name = kind.ToString();
                AssetDatabase.CreateAsset(definition, path);
            }
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_kind").enumValueIndex = (int)kind;
            serialized.FindProperty("_maximumHealth").floatValue = health;
            serialized.FindProperty("_moveSpeed").floatValue = speed;
            serialized.FindProperty("_contactDamage").floatValue = contactDamage;
            serialized.FindProperty("_experience").intValue = experience;
            serialized.FindProperty("_visualScale").vector2Value = scale;
            serialized.FindProperty("_replicationDefinition").objectReferenceValue = replication;
            SetArray(serialized.FindProperty("_animationFrames"), frames);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static void CreateHud(Canvas canvas, RunEncounterDirector director)
        {
            DestroyChild(canvas.transform, "RunEncounterHud");
            var root = CreateRect("RunEncounterHud", canvas.transform);
            Stretch(root);
            var timer = CreateText("Timer", root, "00:00", 38, TextAnchor.MiddleCenter);
            timer.rectTransform.anchorMin = new Vector2(0.38f, 0.93f);
            timer.rectTransform.anchorMax = new Vector2(0.62f, 0.99f);
            timer.rectTransform.offsetMin = timer.rectTransform.offsetMax = Vector2.zero;

            var bossPanel = CreateRect("BossPanel", root);
            bossPanel.anchorMin = new Vector2(0.08f, 0.82f);
            bossPanel.anchorMax = new Vector2(0.92f, 0.89f);
            bossPanel.offsetMin = bossPanel.offsetMax = Vector2.zero;
            var bossLabel = CreateText(
                "BossName", bossPanel, "ROOT NETWORK CORE", 26, TextAnchor.UpperCenter);
            Stretch(bossLabel.rectTransform);
            var sliderRoot = CreateRect("BossHealth", bossPanel);
            sliderRoot.anchorMin = new Vector2(0f, 0f);
            sliderRoot.anchorMax = new Vector2(1f, 0.45f);
            sliderRoot.offsetMin = sliderRoot.offsetMax = Vector2.zero;
            var background = sliderRoot.gameObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.03f, 0.08f, 0.95f);
            var fill = CreateRect("Fill", sliderRoot);
            Stretch(fill, 4f);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(0.95f, 0.15f, 0.3f);
            var bossSlider = sliderRoot.gameObject.AddComponent<Slider>();
            bossSlider.interactable = false;
            bossSlider.fillRect = fill;
            bossSlider.targetGraphic = fillImage;

            var resultPanel = CreateRect("ResultPanel", root);
            resultPanel.anchorMin = new Vector2(0.1f, 0.35f);
            resultPanel.anchorMax = new Vector2(0.9f, 0.65f);
            resultPanel.offsetMin = resultPanel.offsetMax = Vector2.zero;
            var resultBackground = resultPanel.gameObject.AddComponent<Image>();
            resultBackground.color = new Color(0.02f, 0.04f, 0.1f, 0.96f);
            var resultText = CreateText(
                "ResultText", resultPanel, "VICTORY", 52, TextAnchor.MiddleCenter);
            Stretch(resultText.rectTransform, 20f);
            var resultStats = CreateText(
                "ResultStats", resultPanel, "TIME  00:00    KILLS  0    LEVEL  1", 20,
                TextAnchor.MiddleCenter);
            resultStats.rectTransform.anchorMin = new Vector2(0.05f, 0.28f);
            resultStats.rectTransform.anchorMax = new Vector2(0.95f, 0.42f);
            resultStats.rectTransform.offsetMin = resultStats.rectTransform.offsetMax = Vector2.zero;

            var view = root.gameObject.AddComponent<RunEncounterHudView>();
            Assign(view, "_director", director);
            Assign(view, "_timerText", timer);
            Assign(view, "_bossPanel", bossPanel.gameObject);
            Assign(view, "_bossHealth", bossSlider);
            Assign(view, "_resultPanel", resultPanel.gameObject);
            Assign(view, "_resultText", resultText);
            Assign(view, "_resultStatsText", resultStats);
            bossPanel.gameObject.SetActive(false);
            resultPanel.gameObject.SetActive(false);
        }

        private static Sprite[] CreateGridSprites(string sourcePath, string destination, string prefix)
        {
            AssetDatabase.DeleteAsset(destination);
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
            const int size = 32;
            if (source == null || source.width % size != 0 || source.height % size != 0)
                throw new InvalidDataException(sourcePath);
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            { name = prefix + "_Texture", filterMode = FilterMode.Point };
            copy.SetPixels(source.GetPixels());
            copy.Apply();
            AssetDatabase.CreateAsset(copy, destination);
            var frames = new List<Sprite>();
            for (var row = source.height / size - 1; row >= 0; row--)
            for (var column = 0; column < source.width / size; column++)
            {
                var sprite = Sprite.Create(copy, new Rect(column * size, row * size, size, size),
                    new Vector2(0.5f, 0.5f), size);
                sprite.name = $"{prefix}_{frames.Count:00}";
                AssetDatabase.AddObjectToAsset(sprite, copy);
                frames.Add(sprite);
            }
            return frames.ToArray();
        }

        private static void ConfigureReadable(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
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
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset;
        }
        private static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == name);
        private static void DestroyRoot(Scene scene, string name)
        {
            var item = scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
            if (item != null) Object.DestroyImmediate(item);
        }
        private static void DestroyChild(Transform parent, string name)
        {
            var item = parent.Find(name); if (item != null) Object.DestroyImmediate(item.gameObject);
        }
        private static void Assign(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetFloat(Object target, string property, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetArray(SerializedProperty property, IReadOnlyList<Sprite> values)
        {
            property.arraySize = values.Count;
            for (var index = 0; index < values.Count; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }
    }
}
