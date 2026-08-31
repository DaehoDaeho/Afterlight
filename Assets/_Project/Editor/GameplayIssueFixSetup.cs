using UnityEditor;
using UnityEngine;

namespace Afterlight.Editor
{
    /// <summary>
    /// 플레이 테스트에서 확인된 UI 음량, 낙뢰 표현과 파열 파편 씬 연결을 한 번에 재적용한다.
    /// 개별 설정 도구의 책임은 유지하면서 실행 순서와 저장 누락을 방지하는 진입점이다.
    /// </summary>
    public static class GameplayIssueFixSetup
    {
        [MenuItem("Afterlight/Setup/Apply Gameplay Issue Fixes")]
        public static void Apply()
        {
            AreaWeaponUpgradeSetup.Setup();
            WeaponAudioSetup.Setup();
            // 생성된 전용 UI 클릭음을 두 씬에 연결해야 하므로 음원 생성 뒤 오디오 씬 설정을 적용한다.
            AudioSystemSetup.Setup();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_GAMEPLAY_ISSUE_FIXES_OK: UI audio, lightning VFX/SFX and scene visuals updated.");
        }
    }
}
