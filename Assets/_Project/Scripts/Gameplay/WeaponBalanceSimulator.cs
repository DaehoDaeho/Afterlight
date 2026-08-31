using System;
using System.Collections.Generic;

namespace Afterlight.Gameplay
{
    /// <summary>한 시뮬레이션 빌드가 선택한 강화 랭크를 보관한다.</summary>
    [Serializable]
    public sealed class CombatBuildRanks
    {
        public string Name;
        public int PulseDamage;
        public int PulseCooling;
        public int PulseProjectile;
        public int OrbitUnlock;
        public int OrbitDamage;
        public int OrbitBlade;
        public int OrbitSpeed;
        public int ArcUnlock;
        public int ArcDamage;
        public int ArcCooling;
        public int ArcChain;
        public int ArcShock;
        public int MineUnlock;
        public int MineDamage;
        public int MineFrequency;
        public int MineRadius;
        public int MineCapacity;
        public int MineOverheat;

        public int TotalRanks => PulseDamage + PulseCooling + PulseProjectile +
            OrbitUnlock + OrbitDamage + OrbitBlade + OrbitSpeed +
            ArcUnlock + ArcDamage + ArcCooling + ArcChain + ArcShock +
            MineUnlock + MineDamage + MineFrequency + MineRadius + MineCapacity + MineOverheat;
    }

    /// <summary>한 빌드의 무기별 및 합산 DPS와 보스 예상 처치 시간이다.</summary>
    public sealed class WeaponBalanceResult
    {
        public string BuildName;
        public int TotalRanks;
        public float PulseIdealDps;
        public float PulsePracticalDps;
        public float OrbitIdealDps;
        public float OrbitPracticalDps;
        public float ArcSingleIdealDps;
        public float ArcSinglePracticalDps;
        public float ArcSwarmIdealDps;
        public float MineSingleIdealDps;
        public float MineSinglePracticalDps;
        public float MineSwarmIdealDps;
        public float TotalBossPracticalDps;
        public float EstimatedBossTimeToKill;
    }

    /// <summary>
    /// 출시 밸런스의 기본값과 강화 공식을 사용해 무기 DPS를 계산한다.
    /// 실전 계수는 빗나감, 근접 유지와 지뢰 유도 손실을 명시적으로 분리한다.
    /// </summary>
    public sealed class WeaponBalanceSimulator
    {
        public const float BossHealth = 4800f;
        private const float PulseAccuracy = 0.85f;
        private const float OrbitBaseUptime = 0.55f;
        private const float MineTriggerEfficiency = 0.55f;
        private const float PlayerMoveSpeed = 3.8f;

        /// <summary>강화 랭크를 실제 런타임 상한으로 제한해 결과를 계산한다.</summary>
        public WeaponBalanceResult Simulate(CombatBuildRanks source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            // 실제 UpgradeDefinition과 동일한 상향 수치를 사용해 밸런스 보고서가 런타임과 어긋나지 않게 한다.
            var pulseDamage = 10f + 7f * Clamp(source.PulseDamage, 0, 4);
            var pulseInterval = Math.Max(0.25f,
                0.75f * Pow(0.78f, Clamp(source.PulseCooling, 0, 4)));
            var pulseProjectiles = 1 + Clamp(source.PulseProjectile, 0, 2);
            var pulseIdeal = pulseDamage * pulseProjectiles / pulseInterval;

            var orbitUnlocked = source.OrbitUnlock > 0;
            var orbitDamage = 8f + 7f * Clamp(source.OrbitDamage, 0, 4);
            var orbitBlades = 1 + Clamp(source.OrbitBlade, 0, 2);
            var orbitIdeal = orbitUnlocked ? orbitDamage * orbitBlades / 0.45f : 0f;
            var orbitSpeedRanks = Clamp(source.OrbitSpeed, 0, 4);
            var orbitUptime = Math.Min(0.75f, OrbitBaseUptime + orbitSpeedRanks * 0.05f);

            var arcUnlocked = source.ArcUnlock > 0;
            var arcDamage = 9f + 7f * Clamp(source.ArcDamage, 0, 4);
            var arcInterval = Math.Max(0.45f,
                1.35f * Pow(0.78f, Clamp(source.ArcCooling, 0, 4)));
            var arcTargets = 2 + Clamp(source.ArcChain, 0, 5);
            var shockMultiplier = source.ArcShock > 0 ? 1.24f : 1f;
            var arcSingleIdeal = arcUnlocked ? arcDamage * shockMultiplier / arcInterval : 0f;

            var mineUnlocked = source.MineUnlock > 0;
            var mineDamage = 20f + 12f * Clamp(source.MineDamage, 0, 4);
            var placementDistance = Math.Max(1.1f,
                3.5f - 0.6f * Clamp(source.MineFrequency, 0, 4));
            var mineDeployments = PlayerMoveSpeed / placementDistance;
            var overheatDps = source.MineOverheat > 0 ? 12f : 0f;
            var mineSingleIdeal = mineUnlocked ? mineDamage * mineDeployments + overheatDps : 0f;
            var mineSwarmTargets = 1 + Clamp(source.MineRadius, 0, 4);

            var result = new WeaponBalanceResult
            {
                BuildName = string.IsNullOrWhiteSpace(source.Name) ? "UNNAMED" : source.Name,
                TotalRanks = source.TotalRanks,
                PulseIdealDps = pulseIdeal,
                PulsePracticalDps = pulseIdeal * PulseAccuracy,
                OrbitIdealDps = orbitIdeal,
                OrbitPracticalDps = orbitIdeal * orbitUptime,
                ArcSingleIdealDps = arcSingleIdeal,
                ArcSinglePracticalDps = arcSingleIdeal * 0.9f,
                ArcSwarmIdealDps = arcSingleIdeal * arcTargets,
                MineSingleIdealDps = mineSingleIdeal,
                MineSinglePracticalDps = mineSingleIdeal * MineTriggerEfficiency,
                MineSwarmIdealDps = mineUnlocked
                    ? (mineDamage * mineDeployments + overheatDps) * mineSwarmTargets
                    : 0f
            };
            result.TotalBossPracticalDps = result.PulsePracticalDps + result.OrbitPracticalDps +
                                           result.ArcSinglePracticalDps + result.MineSinglePracticalDps;
            result.EstimatedBossTimeToKill = result.TotalBossPracticalDps > 0f
                ? BossHealth / result.TotalBossPracticalDps
                : float.PositiveInfinity;
            return result;
        }

        /// <summary>출시 밸런스를 비교하기 위한 대표 전문화 및 18선택 빌드를 반환한다.</summary>
        public static IReadOnlyList<CombatBuildRanks> CreateReleaseBuilds() => new[]
        {
            new CombatBuildRanks { Name = "STARTING PULSE" },
            new CombatBuildRanks
            {
                Name = "PULSE SPECIALIST", PulseDamage = 4, PulseCooling = 4, PulseProjectile = 2
            },
            new CombatBuildRanks
            {
                Name = "ORBIT SPECIALIST", OrbitUnlock = 1, OrbitDamage = 4,
                OrbitBlade = 2, OrbitSpeed = 4
            },
            new CombatBuildRanks
            {
                Name = "ARC SPECIALIST", ArcUnlock = 1, ArcDamage = 4,
                ArcCooling = 4, ArcChain = 5, ArcShock = 1
            },
            new CombatBuildRanks
            {
                Name = "MINE SPECIALIST", MineUnlock = 1, MineDamage = 4,
                MineFrequency = 4, MineRadius = 4, MineCapacity = 3, MineOverheat = 1
            },
            new CombatBuildRanks
            {
                Name = "BALANCED 18 PICKS",
                PulseDamage = 2, PulseCooling = 2, PulseProjectile = 1,
                OrbitUnlock = 1, OrbitDamage = 2, OrbitBlade = 1, OrbitSpeed = 1,
                ArcUnlock = 1, ArcDamage = 2, ArcCooling = 1, ArcShock = 1,
                MineUnlock = 1, MineDamage = 1, MineOverheat = 1
            }
        };

        private static int Clamp(int value, int minimum, int maximum) =>
            Math.Max(minimum, Math.Min(maximum, value));

        private static float Pow(float value, int power) => (float)Math.Pow(value, power);
    }
}
