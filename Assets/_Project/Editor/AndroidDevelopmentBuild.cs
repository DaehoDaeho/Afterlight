using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEngine;

namespace Afterlight.Editor
{
    /// <summary>현재 소스를 실기기에서 확인할 Android IL2CPP ARM64 개발 APK로 빌드한다.</summary>
    public static class AndroidDevelopmentBuild
    {
        private const string OutputPath = "Builds/Android/Afterlight-Development.apk";

        [MenuItem("Afterlight/Build/Android Development APK")]
        public static void Build()
        {
            AndroidReleaseBuild.ConfigurePublicPlayerSettings();
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            CombatSandboxValidation.Validate();

            var absoluteOutput = Path.GetFullPath(OutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteOutput));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = AndroidReleaseBuild.ReleaseScenes,
                locationPathName = absoluteOutput,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });

            AndroidReleaseBuild.RequireSuccessfulBuild(report, absoluteOutput, "development APK");
        }
    }
}
