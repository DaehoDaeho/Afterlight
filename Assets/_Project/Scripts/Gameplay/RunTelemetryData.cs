using System;
using System.Collections.Generic;

namespace Afterlight.Gameplay
{
    /// <summary>특정 레벨에 도달한 런 시간을 보관하는 직렬화 데이터다.</summary>
    [Serializable]
    public sealed class LevelTelemetryEntry
    {
        public int Level;
        public float Time;
    }

    /// <summary>플레이어가 선택한 강화와 당시 런 시간을 보관하는 직렬화 데이터다.</summary>
    [Serializable]
    public sealed class UpgradeTelemetryEntry
    {
        public string Kind;
        public int Rank;
        public float Time;
    }

    /// <summary>한 종류의 적에 대한 처치 수를 보관하는 직렬화 데이터다.</summary>
    [Serializable]
    public sealed class EnemyKillTelemetryEntry
    {
        public string Kind;
        public int Count;
    }

    /// <summary>한 무기가 이번 런에서 적에게 실제 적용한 누적 피해를 보관한다.</summary>
    [Serializable]
    public sealed class WeaponDamageTelemetryEntry
    {
        public string Weapon;
        public float Damage;
    }

    /// <summary>
    /// 한 번의 런에서 밸런스 판단에 필요한 값만 기록한다.
    /// 사용자·기기 식별 정보와 네트워크 관련 정보는 포함하지 않는다.
    /// </summary>
    [Serializable]
    public sealed class RunTelemetryReport
    {
        public const int CurrentSchemaVersion = 2;

        public int SchemaVersion = CurrentSchemaVersion;
        public string SessionId;
        public string StartedAtUtc;
        public bool Victory;
        public float Duration;
        public int FinalLevel = 1;
        public int TotalKills;
        public float DamageTaken;
        public string FinalDamageSource = "NONE";
        public List<LevelTelemetryEntry> LevelTimeline = new();
        public List<UpgradeTelemetryEntry> UpgradeTimeline = new();
        public List<EnemyKillTelemetryEntry> KillsByEnemy = new();
        public List<WeaponDamageTelemetryEntry> DamageByWeapon = new();
    }
}
