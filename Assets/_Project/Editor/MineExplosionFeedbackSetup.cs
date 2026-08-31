using System.Linq;
using Afterlight.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>공유 전투 피드백에 풀링 친화적인 지뢰 폭발 파티클과 무료 효과음을 연결한다.</summary>
    public static class MineExplosionFeedbackSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string ExplosionClipPath =
            "Assets/ThirdParty/Kenney_SciFi_Sounds/Audio/explosionCrunch_000.ogg";
        private const string CircleTexturePath =
            "Assets/ThirdParty/Kenney_Particle_Pack/PNG (Transparent)/circle_05.png";
        private const string SparkMaterialPath = "Assets/_Project/Art/Licensed/PulseNeedleParticle.mat";
        private const string ExplosionMaterialPath = "Assets/_Project/Art/Licensed/MineExplosionParticle.mat";

        [MenuItem("Afterlight/Setup Mine Explosion Feedback")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var feedback = Find<CombatFeedbackEmitter>(scene);
            var root = feedback.transform;
            DestroyChild(root, "MineFlashParticles");
            DestroyChild(root, "MineSparkParticles");
            DestroyChild(root, "MineShockwaveParticles");

            var circleMaterial = CreateCircleMaterial();
            var sparkMaterial = AssetDatabase.LoadAssetAtPath<Material>(SparkMaterialPath);
            var flash = CreateParticles(root, "MineFlashParticles", circleMaterial,
                0.14f, 0f, new Color(1f, 0.88f, 0.30f, 0.92f), 34);
            var sparks = CreateParticles(root, "MineSparkParticles", sparkMaterial,
                0.38f, 4.8f, new Color(1f, 0.34f, 0.08f, 1f), 35);
            var shockwave = CreateParticles(root, "MineShockwaveParticles", circleMaterial,
                0.32f, 0f, new Color(0.35f, 0.90f, 1f, 0.58f), 33);

            ConfigureFade(flash, 1f, 0f);
            ConfigureFade(sparks, 1f, 0f);
            ConfigureFade(shockwave, 0.65f, 0f);
            ConfigureShockwaveGrowth(shockwave);

            var data = new SerializedObject(feedback);
            data.FindProperty("_mineExplosionClip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>(ExplosionClipPath);
            data.FindProperty("_mineExplosionVolume").floatValue = 0.42f;
            data.FindProperty("_mineFlashParticles").objectReferenceValue = flash;
            data.FindProperty("_mineSparkParticles").objectReferenceValue = sparks;
            data.FindProperty("_mineShockwaveParticles").objectReferenceValue = shockwave;
            data.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_MINE_EXPLOSION_FEEDBACK_OK: flash, sparks, shockwave and quiet explosion audio configured.");
        }

        private static ParticleSystem CreateParticles(
            Transform parent, string name, Material material, float lifetime,
            float speed, Color color, int sortingOrder)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            var particles = item.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = 0.2f;
            main.startColor = color;
            main.maxParticles = 96;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = speed > 0f;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;
            var renderer = item.GetComponent<ParticleSystemRenderer>();
            renderer.material = material;
            renderer.sortingOrder = sortingOrder;
            return particles;
        }

        private static void ConfigureFade(ParticleSystem particles, float startAlpha, float endAlpha)
        {
            var module = particles.colorOverLifetime;
            module.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(endAlpha, 1f) });
            module.color = gradient;
        }

        private static void ConfigureShockwaveGrowth(ParticleSystem particles)
        {
            var module = particles.sizeOverLifetime;
            module.enabled = true;
            module.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.18f), new Keyframe(1f, 1f)));
        }

        private static Material CreateCircleMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ExplosionMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default")) { name = "MineExplosionParticle" };
                AssetDatabase.CreateAsset(material, ExplosionMaterialPath);
            }
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(CircleTexturePath);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).First();

        private static void DestroyChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }
    }
}
