using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Afterlight.Editor
{
    /// <summary>
    /// 실행 중인 실제 Game View를 Google Play 스크린샷 후보로 저장한다.
    /// 합성 홍보 화면 대신 실제 플레이 상태만 기록하도록 Play Mode에서만 동작한다.
    /// </summary>
    public static class StoreScreenshotCapture
    {
        private const string MenuPath = "Afterlight/Capture Google Play Screenshot";

        /// <summary>현재 Game View를 프로젝트의 StoreAssets/Screenshots 폴더에 PNG로 저장한다.</summary>
        [MenuItem(MenuPath)]
        public static void Capture()
        {
            if (!Application.isPlaying)
                throw new InvalidOperationException("스토어 스크린샷은 Play Mode에서만 촬영할 수 있습니다.");

            var directory = Path.GetFullPath(
                Path.Combine(Application.dataPath, "..", "StoreAssets", "Screenshots"));
            Directory.CreateDirectory(directory);
            var filename = $"Afterlight_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            var path = Path.Combine(directory, filename);
            ScreenCapture.CaptureScreenshot(path, 1);
            Debug.Log($"AFTERLIGHT_STORE_SCREENSHOT_QUEUED: {path}");
        }

        /// <summary>Play Mode가 아닐 때 메뉴를 비활성화하여 잘못된 에디터 화면 저장을 막는다.</summary>
        [MenuItem(MenuPath, true)]
        private static bool ValidateCapture() => Application.isPlaying;
    }
}
