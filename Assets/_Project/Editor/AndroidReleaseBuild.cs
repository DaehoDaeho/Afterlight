using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Afterlight.Editor
{
    /// <summary>
    /// Google Play 업로드용 서명 AAB를 재현 가능하게 생성한다.
    /// 비밀번호는 프로젝트에 저장하지 않고 프로세스 환경변수에서만 읽어 빌드 직후 메모리 설정을 초기화한다.
    /// </summary>
    public static class AndroidReleaseBuild
    {
        private const string PackageName = "com.relayer.afterlight";
        private const string ProductName = "Afterlight";
        private const string OutputPath = "Builds/Android/Release/Afterlight.aab";
        private const string KeystorePathVariable = "AFTERLIGHT_KEYSTORE_PATH";
        private const string KeystorePasswordVariable = "AFTERLIGHT_KEYSTORE_PASSWORD";
        private const string KeyAliasVariable = "AFTERLIGHT_KEY_ALIAS";
        private const string KeyAliasPasswordVariable = "AFTERLIGHT_KEY_ALIAS_PASSWORD";
        private const string VersionNameVariable = "AFTERLIGHT_VERSION_NAME";
        private const string VersionCodeVariable = "AFTERLIGHT_VERSION_CODE";

        public static readonly string[] ReleaseScenes =
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/Gameplay.unity"
        };

        /// <summary>키스토어가 없어도 실행 가능한 공개 Android 출시 설정 검사를 수행한다.</summary>
        [MenuItem("Afterlight/Build/Validate Android Release Settings")]
        public static void ValidateSettings()
        {
            ConfigurePublicPlayerSettings();
            CombatSandboxValidation.Validate();
            ValidatePublicSettings();
            Debug.Log("AFTERLIGHT_ANDROID_RELEASE_SETTINGS_OK: API 36, IL2CPP, ARM64 and package identity validated.");
        }

        /// <summary>환경변수로 전달된 업로드 키를 사용하여 Google Play용 AAB를 만든다.</summary>
        [MenuItem("Afterlight/Build/Android Signed Release AAB")]
        public static void Build()
        {
            ConfigurePublicPlayerSettings();
            CombatSandboxValidation.Validate();
            ValidatePublicSettings();
            var signing = ReadSigningEnvironment();
            var previousKeystoreName = PlayerSettings.Android.keystoreName;
            var previousAlias = PlayerSettings.Android.keyaliasName;
            var previousUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;

            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = signing.KeystorePath;
                PlayerSettings.Android.keystorePass = signing.KeystorePassword;
                PlayerSettings.Android.keyaliasName = signing.Alias;
                PlayerSettings.Android.keyaliasPass = signing.AliasPassword;
                EditorUserBuildSettings.buildAppBundle = true;
                EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

                var absoluteOutput = Path.GetFullPath(OutputPath);
                Directory.CreateDirectory(Path.GetDirectoryName(absoluteOutput));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = ReleaseScenes,
                    locationPathName = absoluteOutput,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
                RequireSuccessfulBuild(report, absoluteOutput, "signed release AAB");
            }
            finally
            {
                // 민감한 비밀번호가 Unity 편집기 상태에 남지 않도록 항상 제거한다.
                PlayerSettings.Android.keystorePass = string.Empty;
                PlayerSettings.Android.keyaliasPass = string.Empty;
                PlayerSettings.Android.keystoreName = previousKeystoreName;
                PlayerSettings.Android.keyaliasName = previousAlias;
                PlayerSettings.Android.useCustomKeystore = previousUseCustomKeystore;
            }
        }

        /// <summary>개발 APK와 Release AAB가 공유하는 공개 PlayerSettings를 일관되게 적용한다.</summary>
        public static void ConfigurePublicPlayerSettings()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;

            var versionName = Environment.GetEnvironmentVariable(VersionNameVariable);
            if (!string.IsNullOrWhiteSpace(versionName)) PlayerSettings.bundleVersion = versionName.Trim();
            var versionCode = Environment.GetEnvironmentVariable(VersionCodeVariable);
            if (!string.IsNullOrWhiteSpace(versionCode))
            {
                if (!int.TryParse(versionCode, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed < 1)
                    throw new InvalidOperationException($"{VersionCodeVariable} must be a positive integer.");
                PlayerSettings.Android.bundleVersionCode = parsed;
            }
            AssetDatabase.SaveAssets();
        }

        private static void ValidatePublicSettings()
        {
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != PackageName)
                throw new InvalidOperationException($"Android package name must be {PackageName}.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
                throw new InvalidOperationException("Android release must use IL2CPP.");
            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                throw new InvalidOperationException("Android release must target ARM64 only.");
            if (PlayerSettings.Android.targetSdkVersion != AndroidSdkVersions.AndroidApiLevel36)
                throw new InvalidOperationException("Android release must explicitly target API 36.");
            if (PlayerSettings.Android.bundleVersionCode < 1)
                throw new InvalidOperationException("Android version code must be positive.");
        }

        private static SigningEnvironment ReadSigningEnvironment()
        {
            var path = RequiredEnvironment(KeystorePathVariable);
            path = Path.GetFullPath(path);
            if (!File.Exists(path)) throw new FileNotFoundException("Release keystore was not found.", path);
            return new SigningEnvironment(
                path,
                RequiredEnvironment(KeystorePasswordVariable),
                RequiredEnvironment(KeyAliasVariable),
                RequiredEnvironment(KeyAliasPasswordVariable));
        }

        private static string RequiredEnvironment(string name)
        {
            var value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"Required release environment variable is missing: {name}");
            return value;
        }

        /// <summary>빌드 결과물의 존재와 크기를 검사하고 SHA-256을 로그에 남긴다.</summary>
        public static void RequireSuccessfulBuild(BuildReport report, string outputPath, string label)
        {
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(
                    $"Android {label} failed: {report.summary.result}, errors={report.summary.totalErrors}");
            var file = new FileInfo(outputPath);
            if (!file.Exists || file.Length <= 0) throw new InvalidOperationException($"Android {label} output is empty.");
            using var stream = file.OpenRead();
            using var sha = SHA256.Create();
            var hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
            Debug.Log($"AFTERLIGHT_ANDROID_BUILD_OK: type={label}, path={file.FullName}, size={file.Length}, sha256={hash}");
        }

        private readonly struct SigningEnvironment
        {
            public SigningEnvironment(string keystorePath, string keystorePassword, string alias, string aliasPassword)
            {
                KeystorePath = keystorePath;
                KeystorePassword = keystorePassword;
                Alias = alias;
                AliasPassword = aliasPassword;
            }
            public string KeystorePath { get; }
            public string KeystorePassword { get; }
            public string Alias { get; }
            public string AliasPassword { get; }
        }
    }
}
