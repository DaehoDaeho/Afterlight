using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Android;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>
    /// 애프터라이트 원본 이미지를 Android 아이콘과 메인 메뉴 UGUI에 일관되게 적용한다.
    /// 원본 한 장을 기준으로 Unity가 기기별 아이콘 해상도를 생성하게 하여 중복을 피한다.
    /// </summary>
    public static class BrandingSetup
    {
        private const string IconPath = "Assets/_Project/Art/Branding/AfterlightIconMaster.png";
        private const string MainMenuPath = "Assets/_Project/Scenes/MainMenu.unity";

        /// <summary>브랜드 이미지 임포트, Android 설정 및 메인 메뉴 심볼을 구성한다.</summary>
        [MenuItem("Afterlight/Setup Android Branding")]
        public static void Setup()
        {
            ConfigureTextureImporter();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
            if (texture == null || sprite == null)
                throw new InvalidOperationException("브랜드 원본 이미지를 Texture2D와 Sprite로 불러올 수 없습니다.");

            ConfigurePlayerSettings(texture, sprite);
            ConfigureMainMenu(sprite);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_BRANDING_OK: Android icon and main-menu brand mark applied.");
        }

        /// <summary>아이콘과 UGUI 양쪽에서 사용할 수 있도록 고품질 Sprite로 임포트한다.</summary>
        private static void ConfigureTextureImporter()
        {
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("브랜드 이미지 TextureImporter를 찾을 수 없습니다.");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.sRGBTexture = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        /// <summary>Android 앱 식별 정보와 런처 아이콘 슬롯을 설정한다.</summary>
        private static void ConfigurePlayerSettings(Texture2D icon, Sprite splashLogo)
        {
            PlayerSettings.companyName = "Relayer Indie";
            PlayerSettings.productName = "Afterlight";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.relayer.afterlight");
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            AssignPlatformIcons(AndroidPlatformIconKind.Legacy, icon);
            AssignPlatformIcons(AndroidPlatformIconKind.Round, icon);

            PlayerSettings.SplashScreen.backgroundColor = new Color(0.008f, 0.012f, 0.035f, 1f);
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = true;
            PlayerSettings.SplashScreen.unityLogoStyle =
                PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
            PlayerSettings.SplashScreen.logos = new[]
            {
                PlayerSettings.SplashScreenLogo.Create(2f, splashLogo)
            };
        }

        /// <summary>지정한 Android 아이콘 종류의 모든 해상도 슬롯에 원본 이미지를 할당한다.</summary>
        private static void AssignPlatformIcons(PlatformIconKind kind, Texture2D texture)
        {
            var icons = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, kind);
            foreach (var platformIcon in icons)
                platformIcon.SetTexture(texture);
            PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android, kind, icons);
        }

        /// <summary>메인 메뉴 타이틀 아래에 동일한 브랜드 심볼을 UGUI Image로 배치한다.</summary>
        private static void ConfigureMainMenu(Sprite sprite)
        {
            var scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            var canvas = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Canvas>(true))
                .First(item => item.name == "UIRoot");
            var previous = canvas.transform.Find("BrandMark");
            if (previous != null)
                UnityEngine.Object.DestroyImmediate(previous.gameObject);

            var brandObject = new GameObject(
                "BrandMark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = brandObject.GetComponent<RectTransform>();
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = new Vector2(0.31f, 0.57f);
            rect.anchorMax = new Vector2(0.69f, 0.78f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = brandObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            brandObject.transform.SetSiblingIndex(2);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
