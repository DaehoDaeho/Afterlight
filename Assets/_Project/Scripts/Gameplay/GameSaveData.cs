using System;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>반복 플레이 중 조건을 달성하면 영구 표시되는 업적 플래그다.</summary>
    [Flags]
    public enum MetaAchievement
    {
        None = 0,
        FirstRun = 1 << 0,
        Survivor = 1 << 1,
        Hunter = 1 << 2,
        EliteBreaker = 1 << 3,
        NetworkRestored = 1 << 4
    }

    /// <summary>사용자가 변경할 수 있는 로컬 게임 설정을 보관한다.</summary>
    [Serializable]
    public sealed class GameSettingsData
    {
        [Range(0f, 1f)] public float MasterVolume = 1f;
        [Range(0f, 1f)] public float MusicVolume = 0.8f;
        [Range(0f, 1f)] public float EffectsVolume = 1f;
        public bool VibrationEnabled = true;
        public int TargetFrameRate = 60;
        public GameLanguage Language = GameLanguage.System;

        /// <summary>이전 버전이나 외부 수정으로 잘못된 값을 안전한 범위로 보정한다.</summary>
        public void Sanitize()
        {
            MasterVolume = Mathf.Clamp01(MasterVolume);
            MusicVolume = Mathf.Clamp01(MusicVolume);
            EffectsVolume = Mathf.Clamp01(EffectsVolume);
            TargetFrameRate = TargetFrameRate <= 30 ? 30 : 60;
            if (!Enum.IsDefined(typeof(GameLanguage), Language)) Language = GameLanguage.System;
        }
    }

    /// <summary>런을 반복하면서 누적되는 플레이 기록을 보관한다.</summary>
    [Serializable]
    public sealed class PlayerProfileData
    {
        public int TotalRuns;
        public int Victories;
        public float BestSurvivalSeconds;
        public int TotalEnemiesDefeated;
        public int BestLevel;
        public int DiscoveredEnemyMask;
        public int AchievementMask;
        public bool TutorialCompleted;

        /// <summary>한 번의 런 결과를 누적 기록에 반영한다.</summary>
        public void RecordRun(bool victory, float survivalSeconds)
        {
            RecordRun(victory, survivalSeconds, 0, 1, 0);
        }

        /// <summary>상세 런 결과와 새 발견을 누적하고 달성 조건을 다시 계산한다.</summary>
        public void RecordRun(
            bool victory, float survivalSeconds, int defeatedEnemies, int level, int discoveredMask)
        {
            TotalRuns = Mathf.Max(0, TotalRuns) + 1;
            if (victory) Victories = Mathf.Max(0, Victories) + 1;
            BestSurvivalSeconds = Mathf.Max(BestSurvivalSeconds, survivalSeconds);
            TotalEnemiesDefeated = Mathf.Max(0, TotalEnemiesDefeated) + Mathf.Max(0, defeatedEnemies);
            BestLevel = Mathf.Max(BestLevel, Mathf.Max(1, level));
            DiscoveredEnemyMask |= discoveredMask;
            AchievementMask |= (int)MetaAchievement.FirstRun;
            if (BestSurvivalSeconds >= 300f) AchievementMask |= (int)MetaAchievement.Survivor;
            if (TotalEnemiesDefeated >= 100) AchievementMask |= (int)MetaAchievement.Hunter;
            if ((DiscoveredEnemyMask & (1 << 5)) != 0) AchievementMask |= (int)MetaAchievement.EliteBreaker;
            if (Victories > 0) AchievementMask |= (int)MetaAchievement.NetworkRestored;
        }

        /// <summary>저장 파일의 비정상적인 음수 값을 제거한다.</summary>
        public void Sanitize()
        {
            TotalRuns = Mathf.Max(0, TotalRuns);
            Victories = Mathf.Clamp(Victories, 0, TotalRuns);
            BestSurvivalSeconds = Mathf.Max(0f, BestSurvivalSeconds);
            TotalEnemiesDefeated = Mathf.Max(0, TotalEnemiesDefeated);
            BestLevel = Mathf.Max(0, BestLevel);
            DiscoveredEnemyMask &= 0x7F;
            AchievementMask &= 0x1F;
        }
    }

    /// <summary>버전이 포함된 Afterlight 로컬 저장 파일의 루트 모델이다.</summary>
    [Serializable]
    public sealed class GameSaveData
    {
        public const int CurrentVersion = 4;

        public int Version = CurrentVersion;
        public GameSettingsData Settings = new GameSettingsData();
        public PlayerProfileData Profile = new PlayerProfileData();

        /// <summary>누락된 하위 데이터와 값 범위를 현재 버전에 맞게 복구한다.</summary>
        public void Sanitize()
        {
            Version = CurrentVersion;
            Settings ??= new GameSettingsData();
            Profile ??= new PlayerProfileData();
            Settings.Sanitize();
            Profile.Sanitize();
        }
    }
}
