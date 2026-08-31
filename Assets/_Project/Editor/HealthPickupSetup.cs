using System.Linq;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>회복 아이템 프리팹과 주기 생성 스포너를 Gameplay 씬에 사전 배치한다.</summary>
    public static class HealthPickupSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
        private const string PrefabPath = "Assets/_Project/Prefabs/Gameplay/HealthPickup.prefab";
        private const string SpritePath =
            "Assets/ThirdParty/Kenney_Particle_Pack/PNG (Transparent)/circle_05.png";

        [MenuItem("Afterlight/Setup Health Pickups")]
        public static void Setup()
        {
            EnsureFolder("Assets/_Project/Prefabs/Gameplay");
            var prefab = CreatePrefab();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            DestroyRoot(scene, "HealthPickupSpawner");

            var root = new GameObject("HealthPickupSpawner");
            var spawner = root.AddComponent<HealthPickupSpawner>();
            Assign(spawner, "_player", FindInScene<PlayerActor>(scene, "Player"));
            Assign(spawner, "_prefab", prefab);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_HEALTH_PICKUP_OK: periodic pooled health pickups applied.");
        }

        private static GameObject CreatePrefab()
        {
            var root = new GameObject("HealthPickup");
            root.transform.localScale = Vector3.one * 0.42f;
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            renderer.color = new Color(0.2f, 1f, 0.45f, 1f);
            renderer.sortingOrder = 18;

            var collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.48f;
            root.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var actor = root.AddComponent<HealthPickupActor>();

            CreateCrossBar(root.transform, renderer.sprite, new Vector3(0.62f, 0.18f, 1f));
            CreateCrossBar(root.transform, renderer.sprite, new Vector3(0.18f, 0.62f, 1f));

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            // SaveAsPrefabAsset의 반환 객체가 임시 씬 객체와 연결된 상태로 남는 경우를 피하기 위해,
            // 저장이 끝난 프리팹 에셋을 경로에서 다시 읽어 씬 참조에 사용한다.
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        private static void CreateCrossBar(Transform parent, Sprite sprite, Vector3 scale)
        {
            var bar = new GameObject("CrossBar");
            bar.transform.SetParent(parent, false);
            bar.transform.localScale = scale;
            var renderer = bar.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = 19;
        }

        private static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First(component => component.gameObject.name == name);

        private static void DestroyRoot(Scene scene, string name)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(item => item.name == name);
            if (root != null) Object.DestroyImmediate(root);
        }

        private static void Assign(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>프리팹 저장 폴더가 없는 새 프로젝트에서도 설정 메뉴가 안전하게 동작하도록 생성한다.</summary>
        private static void EnsureFolder(string fullPath)
        {
            var parts = fullPath.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[index]);
                current = next;
            }
        }
    }
}
