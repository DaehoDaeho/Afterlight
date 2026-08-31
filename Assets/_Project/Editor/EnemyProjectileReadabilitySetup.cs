using Afterlight.Combat;
using UnityEditor;
using UnityEngine;

namespace Afterlight.Editor
{
    /// <summary>
    /// 기존 웨이브나 씬 구성을 재생성하지 않고 적 투사체의 회피성과 시인성만 안전하게 갱신한다.
    /// 원형 코어와 외곽광은 프리팹 내부에 미리 배치되어 런타임 할당을 만들지 않는다.
    /// </summary>
    public static class EnemyProjectileReadabilitySetup
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Combat/EnemyEnergyProjectile.prefab";
        private const string SpritePath =
            "Assets/ThirdParty/Kenney_Particle_Pack/PNG (Transparent)/circle_05.png";

        [MenuItem("Afterlight/Apply Enemy Projectile Readability")]
        public static void Apply()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (sprite == null) throw new UnityException($"원형 투사체 스프라이트가 없습니다: {SpritePath}");

            root.transform.localScale = Vector3.one * 0.20f;
            var renderer = root.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(1f, 0.24f, 0.06f, 1f);
            renderer.sortingOrder = 12;

            var haloTransform = root.transform.Find("WarningHalo");
            var halo = haloTransform != null ? haloTransform.gameObject : new GameObject("WarningHalo");
            halo.transform.SetParent(root.transform, false);
            halo.transform.localPosition = Vector3.zero;
            halo.transform.localRotation = Quaternion.identity;
            halo.transform.localScale = Vector3.one * 1.55f;
            var haloRenderer = halo.GetComponent<SpriteRenderer>();
            if (haloRenderer == null)
                haloRenderer = halo.AddComponent<SpriteRenderer>();
            haloRenderer.sprite = sprite;
            haloRenderer.color = new Color(1f, 0.72f, 0.12f, 0.28f);
            haloRenderer.sortingOrder = 11;

            var collider = root.GetComponent<CircleCollider2D>();
            collider.radius = 1.25f;
            var actor = root.GetComponent<EnemyProjectileActor>();
            var serialized = new SerializedObject(actor);
            serialized.FindProperty("_speed").floatValue = 3.25f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_ENEMY_PROJECTILE_READABILITY_OK: circular projectile speed=3.25.");
        }
    }
}
