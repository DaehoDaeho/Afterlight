using System.IO;
using Afterlight.Combat;
using Afterlight.Gameplay;
using Afterlight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>
    /// 첫 전투 샌드박스에 필요한 placeholder 자산, 프리팹과 Gameplay 씬을 생성한다.
    /// 모든 런타임 의존성은 생성된 씬과 프리팹에 직렬화되며 Resources.Load를 사용하지 않는다.
    /// </summary>
    public static class CombatSandboxSetup
    {
        private const string Root = "Assets/_Project";
        private const string PlaceholderFolder = Root + "/Art/Placeholders";
        private const string PrefabFolder = Root + "/Prefabs/Combat";
        private const string SceneFolder = Root + "/Scenes";

        /// <summary>Unity 배치모드 또는 메뉴에서 전투 샌드박스를 재생성한다.</summary>
        [MenuItem("Afterlight/Setup Combat Sandbox")]
        public static void CreateCombatSandbox()
        {
            EnsureFolder(PlaceholderFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(SceneFolder);

            var playerSprite = CreateOrLoadSprite(
                PlaceholderFolder + "/Bootstrap_Player.asset",
                new Color(0.15f, 0.95f, 1f, 1f),
                Shape.Circle);
            var enemySprite = CreateOrLoadSprite(
                PlaceholderFolder + "/Bootstrap_Enemy.asset",
                new Color(1f, 0.28f, 0.22f, 1f),
                Shape.Circle);
            var projectileSprite = CreateOrLoadSprite(
                PlaceholderFolder + "/Bootstrap_Projectile.asset",
                new Color(1f, 0.95f, 0.3f, 1f),
                Shape.Diamond);

            var enemyPrefab = CreateEnemyPrefab(enemySprite);
            var projectilePrefab = CreateProjectilePrefab(projectileSprite);
            CreateGameplayScene(playerSprite, enemyPrefab, projectilePrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_SANDBOX_OK: Gameplay scene, UGUI and combat prefabs created.");
        }

        private static EnemyActor CreateEnemyPrefab(Sprite sprite)
        {
            var path = PrefabFolder + "/AlienEnemy.prefab";
            var root = new GameObject("AlienEnemy");
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 5;

            var collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.38f;

            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;

            root.AddComponent<EnemyActor>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<EnemyActor>();
        }

        private static ProjectileActor CreateProjectilePrefab(Sprite sprite)
        {
            var path = PrefabFolder + "/PulseNeedleProjectile.prefab";
            var root = new GameObject("PulseNeedleProjectile");
            root.transform.localScale = new Vector3(0.35f, 0.55f, 1f);

            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 10;

            var collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.35f;

            root.AddComponent<ProjectileActor>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ProjectileActor>();
        }

        private static void CreateGameplayScene(
            Sprite playerSprite,
            EnemyActor enemyPrefab,
            ProjectileActor projectilePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Gameplay";

            var camera = CreateCamera();
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            var canvas = CreateCanvas();
            var joystick = CreateJoystick(canvas.transform);
            var player = CreatePlayer(playerSprite, joystick);
            var follower = camera.gameObject.AddComponent<CameraFollowController>();
            Assign(follower, "_target", player.transform);
            var registry = new GameObject("EnemyTargetRegistry").AddComponent<EnemyTargetRegistry>();

            var poolRoot = new GameObject("PoolRoot");
            var enemyPoolObject = new GameObject("EnemyPool");
            enemyPoolObject.transform.SetParent(poolRoot.transform);
            var enemyPool = enemyPoolObject.AddComponent<EnemyPool>();
            Assign(enemyPool, "_prefab", enemyPrefab);
            Assign(enemyPool, "_player", player.transform);
            Assign(enemyPool, "_registry", registry);

            var projectilePoolObject = new GameObject("ProjectilePool");
            projectilePoolObject.transform.SetParent(poolRoot.transform);
            var projectilePool = projectilePoolObject.AddComponent<ProjectilePool>();
            Assign(projectilePool, "_prefab", projectilePrefab);

            var weapon = player.gameObject.AddComponent<PulseNeedleWeapon>();
            Assign(weapon, "_targets", registry);
            Assign(weapon, "_projectiles", projectilePool);

            var directorObject = new GameObject("EnemySpawnDirector");
            var director = directorObject.AddComponent<EnemySpawnDirector>();
            Assign(director, "_pool", enemyPool);
            Assign(director, "_player", player.transform);

            CreateHealthHud(canvas.transform, player);
            var scenePath = SceneFolder + "/Gameplay.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
        }

        private static Camera CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.5f;
            camera.backgroundColor = new Color(0.025f, 0.035f, 0.065f, 1f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            return camera;
        }

        private static Canvas CreateCanvas()
        {
            var canvasObject = new GameObject("UIRoot", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<GraphicRaycaster>();

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static FloatingJoystickView CreateJoystick(Transform canvas)
        {
            var inputZone = CreateUiObject("MovementInputZone", canvas);
            Stretch(inputZone);
            var zoneImage = inputZone.gameObject.AddComponent<Image>();
            zoneImage.color = new Color(0f, 0f, 0f, 0.001f);
            zoneImage.raycastTarget = true;

            var background = CreateUiObject("JoystickBackground", inputZone);
            background.sizeDelta = new Vector2(180f, 180f);
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = new Color(0.12f, 0.2f, 0.3f, 0.65f);
            backgroundImage.raycastTarget = false;

            var handle = CreateUiObject("JoystickHandle", background);
            handle.anchorMin = handle.anchorMax = new Vector2(0.5f, 0.5f);
            handle.sizeDelta = new Vector2(76f, 76f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = new Color(0.2f, 0.9f, 1f, 0.9f);
            handleImage.raycastTarget = false;

            var joystick = inputZone.gameObject.AddComponent<FloatingJoystickView>();
            Assign(joystick, "_background", background);
            Assign(joystick, "_handle", handle);
            return joystick;
        }

        private static PlayerActor CreatePlayer(Sprite sprite, FloatingJoystickView joystick)
        {
            var playerObject = new GameObject("Player");
            var renderer = playerObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 20;

            var collider = playerObject.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.42f;

            var body = playerObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;

            var player = playerObject.AddComponent<PlayerActor>();
            var movement = playerObject.AddComponent<PlayerMovementController>();
            Assign(movement, "_movementInputSource", joystick);
            return player;
        }

        private static void CreateHealthHud(Transform canvas, PlayerActor player)
        {
            var sliderObject = new GameObject("HealthSlider", typeof(RectTransform));
            sliderObject.transform.SetParent(canvas, false);
            var sliderRect = (RectTransform)sliderObject.transform;
            sliderRect.anchorMin = new Vector2(0.08f, 0.94f);
            sliderRect.anchorMax = new Vector2(0.62f, 0.975f);
            sliderRect.offsetMin = sliderRect.offsetMax = Vector2.zero;

            var background = sliderObject.AddComponent<Image>();
            background.color = new Color(0.05f, 0.08f, 0.12f, 0.9f);

            var fillArea = CreateUiObject("FillArea", sliderRect);
            Stretch(fillArea, 5f);
            var fill = CreateUiObject("Fill", fillArea);
            Stretch(fill);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(0.15f, 0.9f, 0.55f, 1f);

            var slider = sliderObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill;
            slider.targetGraphic = fillImage;
            slider.direction = Slider.Direction.LeftToRight;

            var hud = sliderObject.AddComponent<PlayerHudView>();
            Assign(hud, "_player", player);
            Assign(hud, "_healthSlider", slider);
        }

        private static Sprite CreateOrLoadSprite(string path, Color color, Shape shape)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = Path.GetFileNameWithoutExtension(path) + "_Texture",
                filterMode = FilterMode.Point
            };

            var pixels = new Color[size * size];
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var delta = new Vector2(x, y) - center;
                    var visible = shape == Shape.Circle
                        ? delta.sqrMagnitude <= 13f * 13f
                        : Mathf.Abs(delta.x) + Mathf.Abs(delta.y) <= 13f;
                    pixels[y * size + x] = visible ? color : Color.clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, path);

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                size);
            sprite.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.AddObjectToAsset(sprite, texture);
            AssetDatabase.SaveAssets();
            return sprite;
        }

        private static RectTransform CreateUiObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static void Assign(Object target, string propertyName, Object value)
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string fullPath)
        {
            var parts = fullPath.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }

        private enum Shape
        {
            Circle,
            Diamond
        }
    }
}
