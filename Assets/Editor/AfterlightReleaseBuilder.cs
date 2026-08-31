using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Afterlight.EditorTools
{
    /// <summary>
    /// Google Play 배포용 AAB와 실기기 테스트용 APK를 동일한 설정으로 반복 생성하는 편집기 도구입니다.
    /// 서명 비밀번호는 코드나 파일에 기록하지 않고 Unity의 현재 세션 입력값만 사용합니다.
    /// </summary>
    public static class AfterlightReleaseBuilder
    {
        private const string OutputDirectory = "Builds";
        private const string ReleaseVersion = "1.0.3";
        private const int ReleaseVersionCode = 4;
        private const string AabOutputFileName = "Afterlight-1.0.3.aab";
        // 실기기 전달 경로가 매 빌드마다 달라지지 않도록 APK는 항상 같은 파일을 갱신한다.
        private const string ApkOutputFileName = "Afterlight.apk";
        private const string PcOutputDirectory = "BuildPC";
        private const string PcExecutableName = "Afterlight.exe";

        /// <summary>
        /// Shift+Alt+B로 실행할 수 있는 릴리스 빌드 명령입니다.
        /// </summary>
        [MenuItem("Tools/Build/Build Signed AAB #&b")]
        public static void BuildSignedAab() => BuildAndroid(true, AabOutputFileName, "AAB");

        /// <summary>
        /// Shift+Alt+A로 실행할 수 있는 서명된 실기기 테스트 APK 빌드 명령입니다.
        /// </summary>
        [MenuItem("Tools/Build/Build Signed APK #&a")]
        public static void BuildSignedApk() => BuildAndroid(false, ApkOutputFileName, "APK");

        /// <summary>Windows 64비트용 실행 파일을 프로젝트의 BuildPC 폴더에 생성합니다.</summary>
        [MenuItem("Tools/Build/Build Windows PC #&p")]
        public static void BuildWindowsPc()
        {
            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            string outputDirectory = Path.Combine(projectRoot, PcOutputDirectory);
            string outputPath = Path.Combine(outputDirectory, PcExecutableName);
            Directory.CreateDirectory(outputDirectory);

            // 플랫폼별 PlayerSettings를 명시적으로 적용해 Android 설정과 서로 덮어쓰지 않게 한다.
            PlayerSettings.bundleVersion = ReleaseVersion;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });

            if (report.summary.result == BuildResult.Succeeded)
            {
                // Burst가 만드는 배포 불필요 디버그 심볼 폴더를 성공 직후 제거해 BuildPC를 실행 파일 묶음만 유지한다.
                string burstDebugDirectory = Path.Combine(
                    outputDirectory, "Afterlight_BurstDebugInformation_DoNotShip");
                if (Directory.Exists(burstDebugDirectory)) Directory.Delete(burstDebugDirectory, true);
                Debug.Log($"Afterlight Windows build succeeded: {outputPath} ({report.summary.totalSize} bytes)");
                EditorUtility.RevealInFinder(outputPath);
                return;
            }

            Debug.LogError($"Afterlight Windows build failed: {report.summary.result}, errors: {report.summary.totalErrors}");
        }

        /// <summary>AAB와 APK가 동일한 씬·서명·릴리스 옵션을 사용하도록 공통 빌드 절차를 수행합니다.</summary>
        private static void BuildAndroid(bool buildAppBundle, string outputFileName, string formatName)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            string outputDirectory = Path.Combine(projectRoot, OutputDirectory);
            string outputPath = Path.Combine(outputDirectory, outputFileName);

            Directory.CreateDirectory(outputDirectory);

            // 외부 설정 파일 갱신 시점과 무관하게 빌드 산출물에 의도한 버전을 확정한다.
            PlayerSettings.bundleVersion = ReleaseVersion;
            PlayerSettings.Android.bundleVersionCode = ReleaseVersionCode;

            // 같은 프로젝트 설정에서 제출용 AAB와 설치 테스트용 APK 형식만 전환합니다.
            EditorUserBuildSettings.buildAppBundle = buildAppBundle;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Afterlight {formatName} build succeeded: {outputPath} ({summary.totalSize} bytes)");
                EditorUtility.RevealInFinder(outputPath);
                return;
            }

            Debug.LogError($"Afterlight {formatName} build failed: {summary.result}, errors: {summary.totalErrors}");
        }

        /// <summary>Android와 PC가 항상 동일한 출시 씬 목록을 사용하도록 한 곳에서 제공한다.</summary>
        private static string[] EnabledScenes() => new[]
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/Gameplay.unity"
        };
    }
}
