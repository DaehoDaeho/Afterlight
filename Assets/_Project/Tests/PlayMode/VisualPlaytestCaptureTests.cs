using System.Collections;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Afterlight.Combat;
using Afterlight.Gameplay;
using Afterlight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Afterlight.Tests.PlayMode
{
    /// <summary>
    /// 주요 사용자 화면을 실제 렌더링하여 시각 회귀 검토용 PNG로 저장한다.
    /// 기능 테스트가 놓치기 쉬운 잘림, 겹침, 정렬, 대비 및 화면비 문제를 사람이 확인할 수 있게 한다.
    /// </summary>
    public sealed class VisualPlaytestCaptureTests
    {
        private string _outputDirectory;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GamePersistenceController.SuppressDiskWritesForTests = true;
            RunTelemetryRecorder.SuppressDiskWritesForTests = true;
            FirstRunTutorialController.SuppressForTests = true;
            Time.timeScale = 1f;
            _outputDirectory = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Logs", "VisualPlaytest"));
            Directory.CreateDirectory(_outputDirectory);
            Screen.SetResolution(1080, 1920, false);
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            FirstRunTutorialController.SuppressForTests = false;
            GamePersistenceController.SuppressDiskWritesForTests = false;
            RunTelemetryRecorder.SuppressDiskWritesForTests = false;
            yield return null;
        }

        /// <summary>메뉴와 모든 전면 패널을 차례로 촬영한다.</summary>
        [UnityTest]
        public IEnumerator MainMenu_AllPrimaryPanels_RenderForPortraitReview()
        {
            yield return LoadScene("MainMenu");
            yield return Capture("01_MainMenu");

            Object.FindFirstObjectByType<SettingsPanelView>().Open();
            yield return Capture("02_Settings");
            Object.FindFirstObjectByType<SettingsPanelView>().Close();

            Object.FindFirstObjectByType<MetaProgressionView>().Open();
            yield return Capture("03_MetaProgression");
            Object.FindFirstObjectByType<MetaProgressionView>().Close();

        }

        /// <summary>전투 HUD와 게임 흐름을 가리는 주요 모달 화면을 차례로 촬영한다.</summary>
        [UnityTest]
        public IEnumerator Gameplay_PrimaryStates_RenderForPortraitReview()
        {
            yield return LoadScene("Gameplay");
            yield return new WaitForSeconds(2f);
            LogLargeVisuals();
            AuditGameplayHudAlignment();
            yield return Capture("05_GameplayEarly");

            // 두 게이지가 모두 부분적으로 채워진 상태를 만들어 빈 영역과 채움 영역의 대비를 검토한다.
            var healthSlider = FindRect("HealthSlider").GetComponent<Slider>();
            var experienceSlider = FindRect("ExperienceSlider").GetComponent<Slider>();
            var originalHealth = healthSlider.value;
            var originalExperience = experienceSlider.value;
            healthSlider.normalizedValue = 0.62f;
            experienceSlider.normalizedValue = 0.48f;
            yield return Capture("05a_StatusBarContrast");
            healthSlider.value = originalHealth;
            experienceSlider.value = originalExperience;

            // 터치 중에만 나타나는 조이스틱을 시각 검토할 수 있도록 표시 상태를 별도 촬영한다.
            var joystickBackground = FindRect("JoystickBackground").gameObject;
            joystickBackground.SetActive(true);
            yield return Capture("05b_JoystickVisible");
            joystickBackground.SetActive(false);

            var tutorial = Object.FindFirstObjectByType<FirstRunTutorialController>();
            tutorial.Open();
            yield return Capture("06_Tutorial");
            tutorial.Skip();

            Object.FindFirstObjectByType<PlayerProgression>().ReceiveExperience(30);
            yield return Capture("07_LevelUp");

            yield return LoadScene("Gameplay");
            Object.FindFirstObjectByType<GameFlowController>().Pause();
            yield return Capture("08_Pause");

            Time.timeScale = 1f;
            yield return LoadScene("Gameplay");
            var run = Object.FindFirstObjectByType<RunEncounterDirector>();
            var waves = Object.FindFirstObjectByType<EnemySpawnDirector>();
            run.DebugSetElapsedTime(419.99f);
            waves.DebugSetElapsedTime(419.99f);
            yield return null;
            yield return Capture("09_Boss");

            // 보스 경고가 사라진 뒤 결과 패널만 남는지 확인한다.
            yield return new WaitForSecondsRealtime(2.3f);
            var player = Object.FindFirstObjectByType<PlayerActor>();
            player.TakeDamage(player.MaximumHealth * 2f, player.gameObject);
            yield return Capture("10_DefeatResult");
        }

        /// <summary>긴 Android 화면비에서도 메뉴와 핵심 전투 HUD의 잘림 및 중첩이 없는지 검사한다.</summary>
        [UnityTest]
        public IEnumerator TallAndroidAspect_PrimaryLayoutsPassAudit()
        {
            Screen.SetResolution(720, 1600, false);
            yield return null;
            yield return null;
            yield return LoadScene("MainMenu");
            Canvas.ForceUpdateCanvases();
            AuditVisibleLayout("Tall_MainMenu_720x1600");

            Object.FindFirstObjectByType<SettingsPanelView>().Open();
            Canvas.ForceUpdateCanvases();
            AuditVisibleLayout("Tall_Settings_720x1600");
            GameLocalization.SetLanguage(GameLanguage.English);
            Canvas.ForceUpdateCanvases();
            AuditVisibleLayout("Tall_Settings_English_720x1600");

            yield return LoadScene("Gameplay");
            yield return new WaitForSeconds(1f);
            Canvas.ForceUpdateCanvases();
            AuditVisibleLayout("Tall_Gameplay_720x1600");

            Object.FindFirstObjectByType<PlayerProgression>().ReceiveExperience(30);
            Canvas.ForceUpdateCanvases();
            AuditVisibleLayout("Tall_LevelUp_720x1600");
            GameLocalization.SetLanguage(GameLanguage.Korean);
            Canvas.ForceUpdateCanvases();
            AuditVisibleLayout("Tall_LevelUp_Korean_720x1600");
            GameLocalization.SetLanguage(GameLanguage.System);
        }

        /// <summary>GPU 프레임이 파일에 반영될 때까지 기다려 지정한 이름으로 PNG를 저장한다.</summary>
        private IEnumerator Capture(string name)
        {
            Canvas.ForceUpdateCanvases();
            // Unity 6.3의 배치 PlayMode에서는 WaitForEndOfFrame이 Game 뷰 포커스를 기다리며
            // 영구 정지할 수 있다. 한 프레임 렌더링을 허용한 뒤 ScreenCapture API로 읽는다.
            yield return null;
            AuditVisibleLayout(name);
            // 배치 모드의 Null 그래픽 장치에서 URP 카메라를 강제 렌더링하면 Unity 6.3이
            // 네이티브 크래시를 일으킨다. 배치 CI에서는 구조 감사를 수행하고 PNG는 일반 Editor 실행에서만 만든다.
            if (Application.isBatchMode) yield break;
            const int captureWidth = 1080;
            const int captureHeight = 1920;
            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null, $"시각 테스트용 Main Camera가 없습니다: {name}");
            var canvases = Object.FindObjectsByType<Canvas>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var originalModes = canvases.Select(canvas => canvas.renderMode).ToArray();
            var originalCameras = canvases.Select(canvas => canvas.worldCamera).ToArray();
            var originalTarget = camera.targetTexture;
            var renderTexture = RenderTexture.GetTemporary(
                captureWidth, captureHeight, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = renderTexture;
            for (var index = 0; index < canvases.Length; index++)
            {
                if (canvases[index].renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvases[index].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[index].worldCamera = camera;
                canvases[index].planeDistance = 1f;
            }
            Canvas.ForceUpdateCanvases();
            yield return null;
            camera.Render();
            var previousActive = RenderTexture.active;
            RenderTexture.active = renderTexture;
            var capture = new Texture2D(captureWidth, captureHeight, TextureFormat.RGB24, false);
            capture.ReadPixels(new Rect(0f, 0f, captureWidth, captureHeight), 0, 0);
            capture.Apply(false, false);
            RenderTexture.active = previousActive;
            camera.targetTexture = originalTarget;
            for (var index = 0; index < canvases.Length; index++)
            {
                canvases[index].renderMode = originalModes[index];
                canvases[index].worldCamera = originalCameras[index];
            }
            RenderTexture.ReleaseTemporary(renderTexture);
            var path = Path.Combine(_outputDirectory, $"{name}_{captureWidth}x{captureHeight}.png");
            File.WriteAllBytes(path, capture.EncodeToPNG());
            Object.Destroy(capture);
            Assert.That(File.Exists(path), Is.True, $"시각 테스트 캡처가 생성되지 않았습니다: {path}");
        }

        /// <summary>
        /// 활성 텍스트가 화면 밖으로 잘리거나 자신의 RectTransform보다 커지거나,
        /// 관계없는 버튼 영역에 가려지는 문제를 화면 좌표 기준으로 검출한다.
        /// </summary>
        private static void AuditVisibleLayout(string stateName)
        {
            var problems = new List<string>();
            var scope = FindTopOpaquePanel();
            var texts = Object.FindObjectsByType<Text>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(text => text.enabled && text.canvasRenderer.GetAlpha() > 0.02f &&
                               !string.IsNullOrWhiteSpace(text.text) &&
                               !text.name.StartsWith("Damage_") &&
                               (scope == null || text.transform.IsChildOf(scope)))
                .ToArray();
            var selectables = Object.FindObjectsByType<Selectable>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(selectable => selectable.IsActive() && selectable.IsInteractable() &&
                                     (scope == null || selectable.transform.IsChildOf(scope)))
                .ToArray();

            foreach (var text in texts)
            {
                var rect = ScreenRect(text.rectTransform);
                if (rect.xMin < -1f || rect.yMin < -1f ||
                    rect.xMax > Screen.width + 1f || rect.yMax > Screen.height + 1f)
                {
                    problems.Add($"{text.name} is outside screen: {rect}");
                }

                // Wrap/overflow가 아닌 일반 레이블은 실제 글자 높이가 할당 영역을 넘으면 잘린다.
                if (text.preferredHeight > text.rectTransform.rect.height + 2f)
                {
                    problems.Add(
                        $"{text.name} text height {text.preferredHeight:F1} exceeds rect " +
                        $"{text.rectTransform.rect.height:F1}");
                }

                AuditTextSize(text, stateName, problems);

                foreach (var selectable in selectables)
                {
                    if (text.transform.IsChildOf(selectable.transform) ||
                        selectable.transform.IsChildOf(text.transform))
                        continue;
                    var overlap = IntersectionArea(rect, ScreenRect(selectable.transform as RectTransform));
                    var textArea = Mathf.Max(1f, rect.width * rect.height);
                    if (overlap / textArea > 0.15f)
                    {
                        problems.Add(
                            $"{text.name} overlaps unrelated selectable {selectable.name} " +
                            $"by {overlap / textArea:P0}");
                    }
                }
            }

            Assert.That(problems, Is.Empty,
                $"UI layout audit failed in {stateName}:\n{string.Join("\n", problems.Distinct())}");
        }

        /// <summary>Canvas 배율을 반영한 실제 픽셀 글자 크기가 용도별 가독성 범위인지 검사한다.</summary>
        private static void AuditTextSize(Text text, string stateName, ICollection<string> problems)
        {
            // 배치 Editor의 Game 뷰는 Screen.SetResolution을 무시하고 640x480으로 고정될 수 있다.
            // CanvasScaler의 일시적인 축소율 대신 1080x1920 기준 디자인 글꼴 크기를 검사한다.
            var effectiveSize = (float)text.fontSize;
            var isButtonLabel = text.GetComponentInParent<Button>() != null;
            var isVersion = text.name == "Version";
            var isDamage = text.name.StartsWith("Damage_");
            var minimum = isVersion ? 28f : isButtonLabel ? 34f : isDamage ? 36f : 28f;
            var maximum = text.text == "AFTERLIGHT" ? 82f : isButtonLabel ? 48f : 64f;

            if (effectiveSize < minimum - 0.5f)
                problems.Add(
                    $"{text.name} is too small in {stateName}: {effectiveSize:F1}px < {minimum:F0}px");
            if (effectiveSize > maximum + 0.5f)
                problems.Add(
                    $"{text.name} is too large in {stateName}: {effectiveSize:F1}px > {maximum:F0}px");
        }

        /// <summary>
        /// 화면 대부분을 덮는 불투명 모달이 있으면 그 최상위 패널만 감사 대상으로 정한다.
        /// 가려진 하위 화면의 RectTransform을 실제 보이는 요소로 오판하지 않기 위함이다.
        /// </summary>
        private static Transform FindTopOpaquePanel()
        {
            return Object.FindObjectsByType<Image>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(image => image.color.a >= 0.95f)
                .Select(image => new
                {
                    Image = image,
                    Rect = ScreenRect(image.rectTransform)
                })
                .Where(item => item.Rect.width * item.Rect.height >=
                               Screen.width * Screen.height * 0.85f)
                .OrderBy(item => item.Image.transform.GetSiblingIndex())
                .Select(item => item.Image.transform)
                .LastOrDefault();
        }

        private static Rect ScreenRect(RectTransform rectTransform)
        {
            if (rectTransform == null) return Rect.zero;
            var corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static float IntersectionArea(Rect left, Rect right)
        {
            var width = Mathf.Max(0f, Mathf.Min(left.xMax, right.xMax) - Mathf.Max(left.xMin, right.xMin));
            var height = Mathf.Max(0f, Mathf.Min(left.yMax, right.yMax) - Mathf.Max(left.yMin, right.yMin));
            return width * height;
        }

        /// <summary>
        /// 상단 HUD가 체력/시간/일시정지 1행과 레벨/경험치 2행으로 정렬되었는지 검사한다.
        /// 단순히 겹치지 않는 것뿐 아니라 행 간격과 중앙 정렬까지 보장한다.
        /// </summary>
        private static void AuditGameplayHudAlignment()
        {
            var health = ScreenRect(FindRect("HealthSlider"));
            var timer = ScreenRect(FindRect("Timer"));
            var pause = ScreenRect(FindRect("PauseButton"));
            var level = ScreenRect(FindRect("LevelText"));
            var experience = ScreenRect(FindRect("ExperienceSlider"));
            var joystickBackground = FindRect("JoystickBackground");
            var joystickHandle = FindRect("JoystickHandle");

            Assert.That(IntersectionArea(health, timer), Is.Zero, "체력 바와 타이머가 겹칩니다.");
            Assert.That(IntersectionArea(timer, pause), Is.Zero, "타이머와 일시정지 버튼이 겹칩니다.");
            Assert.That(IntersectionArea(experience, pause), Is.Zero,
                "Experience gauge overlaps the pause button.");
            Assert.That(pause.xMin - experience.xMax, Is.GreaterThanOrEqualTo(Screen.width * 0.035f),
                "Experience gauge needs a safe visual and touch gap before the pause button.");
            Assert.That(Mathf.Abs(timer.center.x - Screen.width * 0.5f), Is.LessThan(3f),
                "타이머가 화면 중앙에 정렬되지 않았습니다.");
            Assert.That(Mathf.Abs(level.center.y - experience.center.y), Is.LessThan(3f),
                "레벨 레이블과 경험치 바의 기준선이 다릅니다.");
            Assert.That(level.yMax, Is.LessThanOrEqualTo(health.yMin + 2f),
                "레벨/경험치 행이 체력 행을 침범합니다.");
            AssertCircularJoystickImage(joystickBackground, "조이스틱 배경");
            AssertCircularJoystickImage(joystickHandle, "조이스틱 레버");
        }

        private static void AssertCircularJoystickImage(RectTransform rect, string label)
        {
            var image = rect.GetComponent<Image>();
            Assert.That(image.sprite, Is.Not.Null, $"{label}에 원형 Sprite가 없습니다.");
            Assert.That(image.sprite.name.ToLowerInvariant(), Does.Contain("round"),
                $"{label}이 원형 무료 UI Sprite를 사용하지 않습니다.");
            Assert.That(Mathf.Abs(rect.rect.width - rect.rect.height), Is.LessThan(1f),
                $"{label}의 표시 영역이 정사각형이 아니어서 원이 찌그러집니다.");
            Assert.That(image.preserveAspect, Is.True, $"{label}의 종횡비 보존이 꺼져 있습니다.");
        }

        private static RectTransform FindRect(string objectName)
        {
            return SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<RectTransform>(true))
                .First(rect => rect.name == objectName);
        }

        private static IEnumerator LoadScene(string sceneName)
        {
            var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (!operation.isDone) yield return null;
            yield return null;
        }

        /// <summary>화면을 과도하게 점유하는 UI 또는 월드 스프라이트의 이름과 크기를 진단 로그에 남긴다.</summary>
        private static void LogLargeVisuals()
        {
            foreach (var image in Object.FindObjectsByType<Image>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var corners = new Vector3[4];
                image.rectTransform.GetWorldCorners(corners);
                var area = Mathf.Abs((corners[2].x - corners[0].x) * (corners[2].y - corners[0].y));
                if (area > Screen.width * Screen.height * 0.2f)
                    Debug.Log($"AFTERLIGHT_LARGE_UI: {image.name}, area={area:F0}, color={image.color}");
            }

            foreach (var sprite in Object.FindObjectsByType<SpriteRenderer>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var viewportMin = Camera.main.WorldToViewportPoint(sprite.bounds.min);
                var viewportMax = Camera.main.WorldToViewportPoint(sprite.bounds.max);
                var area = Mathf.Abs((viewportMax.x - viewportMin.x) * (viewportMax.y - viewportMin.y));
                if (area > 0.2f)
                    Debug.Log($"AFTERLIGHT_LARGE_SPRITE: {sprite.name}, viewportArea={area:F2}, " +
                              $"bounds={sprite.bounds.size}, sprite={sprite.sprite?.name}");
            }
        }
    }
}
