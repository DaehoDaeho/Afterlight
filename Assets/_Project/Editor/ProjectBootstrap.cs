using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Afterlight.Editor
{
    public static class ProjectBootstrap
    {
        public static void ConfigureAndroid()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Android,
                BuildTarget.Android);

            PlayerSettings.companyName = "Independent";
            PlayerSettings.productName = "Afterlight";
            PlayerSettings.SetApplicationIdentifier(
                NamedBuildTarget.Android,
                "com.independent.afterlight");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Android,
                ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_BOOTSTRAP_OK: Android, Portrait, IL2CPP, ARM64, API 26");
        }
    }
}
