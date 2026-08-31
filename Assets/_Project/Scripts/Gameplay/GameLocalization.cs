using System;
using System.Collections.Generic;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>사용자가 선택할 수 있는 표시 언어다. System은 기기 언어를 따른다.</summary>
    public enum GameLanguage { System = 0, Korean = 1, English = 2 }

    /// <summary>모든 플레이어 노출 문자열과 언어 변경 알림을 관리하는 경량 로컬라이제이션 서비스다.</summary>
    public static class GameLocalization
    {
        private static readonly Dictionary<string, string> Korean = new(StringComparer.Ordinal)
        {
            ["START RUN"]="작전 시작", ["SETTINGS"]="설정", ["CLOSE"]="닫기", ["PAUSED"]="일시정지",
            ["RESUME"]="계속하기", ["RESTART RUN"]="다시 시작", ["MAIN MENU"]="메인 메뉴", ["QUIT"]="게임 종료",
            ["NETWORK ARCHIVE"]="네트워크 기록", ["MASTER VOLUME"]="전체 음량", ["MUSIC VOLUME"]="음악 음량",
            ["EFFECTS VOLUME"]="효과음 음량", ["VIBRATION"]="진동", ["REPLAY TUTORIAL"]="튜토리얼 다시 보기",
            ["TUTORIAL READY"]="튜토리얼 준비 완료", ["NEXT"]="다음", ["SKIP"]="건너뛰기",
            ["AFTERLIGHT // FIELD GUIDE"]="애프터라이트 // 현장 안내", ["WARNING\nROOT NETWORK CORE"]="경고\n루트 네트워크 코어",
            ["SYSTEM RESTORED\nVICTORY"]="시스템 복구 완료\n승리", ["CORE FAILURE\nRUN ENDED"]="코어 손상\n작전 종료",
            ["RESTORE THE FALLEN NETWORK"]="붕괴한 네트워크를 복구하라", ["NO RUN DATA"]="작전 기록 없음", ["60 FPS"]="60 FPS"
            , ["LANGUAGE"]="언어", ["ACHIEVEMENTS"]="업적", ["DISCOVERED HOSTILES"]="발견한 적", ["CLOSE ARCHIVE"]="기록 닫기",
            ["RECORDS / ARCHIVE"]="기록 보관소", ["PLAY AGAIN"]="다시 플레이", ["BOSS"]="보스", ["ELITE"]="정예",
            ["ROOT NETWORK CORE"]="루트 네트워크 코어", ["VICTORY"]="승리", ["WARNING"]="경고",
            ["LEVEL UP — 회로 강화"]="레벨 업 — 회로 강화", ["DESCRIPTION"]="설명", ["VERSION 1.0"]="버전 1.0"
        };

        private static GameLanguage _selection = GameLanguage.System;
        public static event Action LanguageChanged;
        public static GameLanguage Selection => _selection;
        public static GameLanguage ResolvedLanguage => Resolve(_selection);
        public static bool IsKorean => ResolvedLanguage == GameLanguage.Korean;

        /// <summary>저장된 선택을 적용하고 실제 표시 언어가 변경되면 구독 UI에 알린다.</summary>
        public static void SetLanguage(GameLanguage language)
        {
            if (!Enum.IsDefined(typeof(GameLanguage), language)) language = GameLanguage.System;
            var previous = ResolvedLanguage;
            _selection = language;
            if (previous != ResolvedLanguage) LanguageChanged?.Invoke();
        }

        /// <summary>미지원 기기 언어는 영어로 안전하게 대체한다.</summary>
        public static GameLanguage Resolve(GameLanguage language)
        {
            if (language != GameLanguage.System) return language;
            return Application.systemLanguage == SystemLanguage.Korean ? GameLanguage.Korean : GameLanguage.English;
        }

        public static string Text(string english) => IsKorean && Korean.TryGetValue(english, out var value) ? value : english;
        public static string LanguageOption(GameLanguage language) => IsKorean
            ? language switch { GameLanguage.System=>"시스템 설정", GameLanguage.Korean=>"한국어", _=>"영어" }
            : language switch { GameLanguage.System=>"System", GameLanguage.Korean=>"Korean", _=>"English" };
        public static string LevelUpHeading(int level) => IsKorean ? $"레벨 {level}  —  강화를 선택하세요" : $"LEVEL {level}  —  SELECT AN UPGRADE";
        public static string Profile(int runs, int wins, int seconds) => IsKorean
            ? $"작전  {runs}회\n승리  {wins}회\n최고 기록  {seconds/60:00}:{seconds%60:00}" : $"RUNS  {runs}\nVICTORIES  {wins}\nBEST  {seconds/60:00}:{seconds%60:00}";
        public static string ResultStats(int seconds, int kills, int level) => IsKorean
            ? $"시간  {seconds/60:00}:{seconds%60:00}    처치  {kills}    레벨  {level}" : $"TIME  {seconds/60:00}:{seconds%60:00}    KILLS  {kills}    LEVEL  {level}";

        public static string TutorialTitle(int i) => IsKorean ? new[]{"이동","자동 공격","성장","생존"}[i] : new[]{"MOVE","AUTO FIRE","GROW","SURVIVE"}[i];
        public static string TutorialDescription(int i) => IsKorean
            ? new[]{"왼쪽 조작 영역을 드래그해 이동하세요. 계속 움직이며 안전한 공간을 확보해야 합니다.","무기는 가까운 적을 자동으로 공격합니다. 위치 선정과 회피에 집중하세요.","에너지 셀을 모아 레벨을 올리세요. 최대 세 가지 강화 중 하나를 선택할 수 있습니다.","정예: 05:30  코어: 07:00\n08:30 전에 코어를 파괴해 네트워크를 복구하세요."}[i]
            : new[]{"Drag inside the left control zone to move. Keep moving to create space.","Weapons target nearby enemies automatically. Focus on positioning and dodging.","Collect energy cells to level up. Choose one of up to three upgrades.","Elite: 05:30  Core: 07:00\nDestroy the Core before 08:30 to restore the network."}[i];

        public static string UpgradeTitle(UpgradeKind kind, string english) => !IsKorean ? english : kind switch
        {
            UpgradeKind.PulseDamage=>"펄스 니들 증폭", UpgradeKind.PulseCooling=>"펄스 니들 냉각", UpgradeKind.PulseProjectile=>"펄스 니들 다중 발사", UpgradeKind.PulsePiercing=>"펄스 니들 관통",
            UpgradeKind.OrbitUnlock=>"오비트 커터 해금", UpgradeKind.OrbitDamage=>"오비트 커터 증폭", UpgradeKind.OrbitBlade=>"오비트 커터 추가", UpgradeKind.OrbitSpeed=>"오비트 커터 가속",
            UpgradeKind.ArcUnlock=>"아크 릴레이 해금", UpgradeKind.ArcDamage=>"아크 릴레이 증폭", UpgradeKind.ArcCooling=>"아크 릴레이 냉각", UpgradeKind.ArcChain=>"아크 릴레이 연쇄", UpgradeKind.ArcShock=>"아크 릴레이 충격",
            UpgradeKind.MineUnlock=>"애프터글로우 지뢰 해금", UpgradeKind.MineDamage=>"애프터글로우 지뢰 증폭", UpgradeKind.MineFrequency=>"애프터글로우 지뢰 가속", UpgradeKind.MineRadius=>"애프터글로우 지뢰 범위", UpgradeKind.MineCapacity=>"애프터글로우 지뢰 용량", UpgradeKind.MineOverheat=>"애프터글로우 과열",
            UpgradeKind.FrostCoreUnlock=>"빙결 코어 해금", UpgradeKind.FrostCoreDamage=>"빙결 코어 증폭", UpgradeKind.FrostCoreCooling=>"빙결 코어 냉각", UpgradeKind.FrostCoreShards=>"빙결 코어 파편 증가",
            UpgradeKind.Repair=>"긴급 수리", UpgradeKind.RangedReach=>"장거리 조준",
            UpgradeKind.DeathShardUnlock=>"파열 파편 해금", UpgradeKind.DeathShardDamage=>"파열 파편 증폭", UpgradeKind.DeathShardRange=>"파편 추진력",
            UpgradeKind.LightningUnlock=>"낙뢰 폭풍 해금", UpgradeKind.LightningDamage=>"낙뢰 과충전", UpgradeKind.LightningCooling=>"낙뢰 충전 단축", UpgradeKind.LightningRadius=>"낙뢰 전도 범위", _=>english
        };

        public static string UpgradeDescription(UpgradeKind kind, string english) => !IsKorean ? english : kind switch
        {
            UpgradeKind.PulseDamage=>"펄스 니들 피해량 +7", UpgradeKind.PulseCooling=>"펄스 니들 발사 간격 -22%", UpgradeKind.PulseProjectile=>"펄스 니들 투사체 +1 (최대 3발)", UpgradeKind.PulsePiercing=>"투사체가 적을 1명 더 관통합니다. (최대 3명)",
            UpgradeKind.OrbitUnlock=>"주위를 회전하며 적을 베는 오비트 커터를 활성화합니다.", UpgradeKind.OrbitDamage=>"오비트 커터 피해량 +7", UpgradeKind.OrbitBlade=>"오비트 커터 칼날 +1 (최대 3개)", UpgradeKind.OrbitSpeed=>"오비트 커터 회전 속도 +65도/초",
            UpgradeKind.ArcUnlock=>"2명의 적에게 연쇄되는 아크 릴레이를 활성화합니다.", UpgradeKind.ArcDamage=>"아크 릴레이 피해량 +7", UpgradeKind.ArcCooling=>"아크 릴레이 공격 간격 -22%", UpgradeKind.ArcChain=>"아크 릴레이 연쇄 대상 +1 (최대 7명)", UpgradeKind.ArcShock=>"공격이 2초간 중첩 가능한 감전을 부여합니다.",
            UpgradeKind.MineUnlock=>"이동 경로에 폭발 지뢰를 설치합니다.", UpgradeKind.MineDamage=>"애프터글로우 지뢰 피해량 +12", UpgradeKind.MineFrequency=>"지뢰 설치 거리 -0.6", UpgradeKind.MineRadius=>"지뢰 폭발 반경 +0.45", UpgradeKind.MineCapacity=>"동시 유지 지뢰 +1 (최대 8개)", UpgradeKind.MineOverheat=>"폭발이 3초간 과열 피해를 부여합니다.",
            UpgradeKind.FrostCoreUnlock=>"전진하며 냉기 파편을 방출하고 마지막에 폭발하는 빙결 코어를 활성화합니다.", UpgradeKind.FrostCoreDamage=>"빙결 코어의 냉기 파편 피해량 +5", UpgradeKind.FrostCoreCooling=>"빙결 코어 발사 간격 -22%", UpgradeKind.FrostCoreShards=>"한 번에 공격하는 대상 +1 (최대 7명)",
            UpgradeKind.Repair=>"체력을 즉시 완전히 회복합니다.", UpgradeKind.RangedReach=>"모든 발사형 무기의 사거리 +15%, 시야 +8% (최대 3단계)",
            UpgradeKind.DeathShardUnlock=>"적이 사망할 때 서로 다른 3방향으로 파편을 발사합니다.", UpgradeKind.DeathShardDamage=>"사망 파편의 피해량 +8", UpgradeKind.DeathShardRange=>"사망 파편의 비행 거리 +25%",
            UpgradeKind.LightningUnlock=>"플레이어 주변의 적 무리에 주기적으로 낙뢰를 떨어뜨립니다.", UpgradeKind.LightningDamage=>"낙뢰 피해량 +12", UpgradeKind.LightningCooling=>"낙뢰 발동 간격 -20%", UpgradeKind.LightningRadius=>"낙뢰 피해 반경 +0.35", _=>english
        };
    }
}
