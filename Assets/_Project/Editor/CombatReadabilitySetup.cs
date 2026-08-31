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
    /// 전투 배경의 채도와 밝기를 낮춰 캐릭터, 투사체 및 HUD가 먼저 읽히도록 시각 계층을 조정한다.
    /// 핵심 공격 색상은 유지하고 배경만 보정하여 무기와 적 종류의 색상 의미가 훼손되지 않게 한다.
    /// </summary>
    public static class CombatReadabilitySetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        /// <summary>배경 틴트와 전투 HUD 그림자를 적용하고 씬을 저장한다.</summary>
        [MenuItem("Afterlight/Apply Combat Readability Polish")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var floor = Find<SpriteRenderer>(scene, "EnvironmentFloor");
            floor.color = new Color(0.30f, 0.24f, 0.38f, 1f);

            var camera = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault();
            if (camera != null)
                camera.backgroundColor = new Color(0.008f, 0.015f, 0.045f, 1f);

            foreach (var name in new[] { "Timer", "LevelText" })
                AddReadableShadow(Find<Text>(scene, name));
            foreach (var damage in scene.GetRootGameObjects()
                         .SelectMany(root => root.GetComponentsInChildren<Text>(true))
                         .Where(text => text.name.StartsWith("Damage_")))
            {
                AddReadableShadow(damage);
            }

            ApplyStatusBarPalette(Find<Slider>(scene, "HealthSlider"),
                new Color(0.10f, 0.95f, 0.42f, 1f),
                new Color(0.48f, 1f, 0.70f, 0.90f));
            ApplyStatusBarPalette(Find<Slider>(scene, "ExperienceSlider"),
                new Color(0.05f, 0.76f, 1f, 1f),
                new Color(0.42f, 0.88f, 1f, 0.90f));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("AFTERLIGHT_COMBAT_READABILITY_OK: background, text, and status bar contrast polished.");
        }

        /// <summary>
        /// 상태 바의 빈 영역은 짙은 중립색으로 통일하고, 채움 영역과 외곽선만 상태별 강조색을 사용한다.
        /// 이렇게 하면 배경 타일의 보라색과 게이지가 섞이지 않으며 현재 수치도 즉시 구분된다.
        /// </summary>
        private static void ApplyStatusBarPalette(Slider slider, Color fillColor, Color outlineColor)
        {
            var background = slider.GetComponent<Image>();
            if (background == null || slider.fillRect == null)
                throw new InvalidOperationException($"Status bar graphics are incomplete: {slider.name}");

            background.color = new Color(0.025f, 0.04f, 0.075f, 0.98f);
            var fill = slider.fillRect.GetComponent<Image>();
            if (fill == null)
                throw new InvalidOperationException($"Status bar fill image is missing: {slider.name}");
            fill.color = fillColor;

            var outline = slider.GetComponent<Outline>() ?? slider.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;
        }

        private static void AddReadableShadow(Text text)
        {
            var shadow = text.GetComponent<Shadow>() ?? text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.005f, 0.01f, 0.03f, 0.92f);
            shadow.effectDistance = new Vector2(2f, -2f);
            shadow.useGraphicAlpha = true;
        }

        private static T Find<T>(Scene scene, string name) where T : Component
        {
            var component = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .FirstOrDefault(item => item.name == name);
            return component != null
                ? component
                : throw new InvalidOperationException($"Scene component not found: {name}");
        }
    }
}
