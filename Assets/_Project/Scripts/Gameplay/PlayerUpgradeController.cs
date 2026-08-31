using System;
using System.Collections.Generic;
using Afterlight.Combat;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>UGUI가 표시할 한 개 강화 선택지의 읽기 전용 데이터다.</summary>
    public readonly struct UpgradeChoiceData
    {
        public UpgradeChoiceData(string title, string description)
        {
            Title = title;
            Description = description;
        }

        public string Title { get; }
        public string Description { get; }
    }

    /// <summary>
    /// 데이터 자산에서 현재 적용 가능한 3개 선택지를 구성하고 강화 대상에 명령을 전달한다.
    /// 연속 레벨업을 대기열로 관리하며 UI 표시 중에는 게임 시간만 일시정지한다.
    /// </summary>
    public sealed class PlayerUpgradeController : MonoBehaviour
    {
        [SerializeField] private PlayerProgression _progression;
        [SerializeField] private PulseNeedleWeapon _pulseNeedle;
        [SerializeField] private OrbitCutterWeapon _orbitCutter;
        [SerializeField] private ArcRelayWeapon _arcRelay;
        [SerializeField] private AfterglowMineWeapon _afterglowMine;
        [SerializeField] private FrostCoreWeapon _frostCore;
        [SerializeField] private PlayerActor _player;
        [SerializeField] private RangedReachUpgradeController _rangedReach;
        [SerializeField] private DeathShardWeapon _deathShard;
        [SerializeField] private LightningStormWeapon _lightningStorm;
        [SerializeField] private UpgradeDefinition[] _upgradeCatalog;

        private readonly List<UpgradeDefinition> _eligible = new(16);
        private readonly UpgradeDefinition[] _presented = new UpgradeDefinition[3];
        private readonly UpgradeChoiceData[] _choiceData = new UpgradeChoiceData[3];
        private readonly Dictionary<UpgradeKind, int> _acquiredRanks = new();
        private int _pendingChoices;
        private int _presentedCount;
        private bool _isPresenting;

        public event Action<int, UpgradeChoiceData[]> ChoicesPresented;
        public event Action ChoicesClosed;

        /// <summary>적용된 강화 종류와 적용 후 랭크를 관찰 시스템에 전달한다.</summary>
        public event Action<UpgradeKind, int> UpgradeSelected;

        /// <summary>현재 강화 선택이 끝나기 전까지 게임 시간이 정지되어야 하는지 나타낸다.</summary>
        public bool IsPresenting => _isPresenting;

        private void OnEnable() => _progression.LevelGained += HandleLevelGained;
        private void OnDisable() => _progression.LevelGained -= HandleLevelGained;

        private void HandleLevelGained(int level)
        {
            _pendingChoices++;
            if (!_isPresenting)
            {
                Present(level);
            }
        }

        private void Present(int level)
        {
            BuildChoices(level);
            _isPresenting = true;
            Time.timeScale = 0f;
            ChoicesPresented?.Invoke(level, CreatePresentedChoiceData());
        }

        private void BuildChoices(int level)
        {
            _eligible.Clear();
            for (var index = 0; index < _upgradeCatalog.Length; index++)
            {
                if (IsApplicable(_upgradeCatalog[index]))
                {
                    _eligible.Add(_upgradeCatalog[index]);
                }
            }

            _presentedCount = 0;
            TryAddMilestoneUnlock(level, UpgradeKind.OrbitUnlock, 3, 5, _orbitCutter.IsUnlocked);
            TryAddMilestoneUnlock(level, UpgradeKind.ArcUnlock, 6, 8, _arcRelay.IsUnlocked);
            TryAddMilestoneUnlock(level, UpgradeKind.MineUnlock, 9, 11, _afterglowMine.IsUnlocked);
            TryAddMilestoneUnlock(level, UpgradeKind.FrostCoreUnlock, 12, 15, _frostCore.IsUnlocked);
            TryAddMilestoneUnlock(level, UpgradeKind.DeathShardUnlock, 16, 20, _deathShard.IsUnlocked);
            TryAddMilestoneUnlock(level, UpgradeKind.LightningUnlock, 21, 26, _lightningStorm.IsUnlocked);

            while (_presentedCount < 3 && _eligible.Count > 0)
            {
                var selectedIndex = SelectWeightedIndex(_eligible);
                var selected = _eligible[selectedIndex];
                _eligible.RemoveAt(selectedIndex);
                AddChoice(selected);
            }
        }

        private void AddChoice(UpgradeDefinition definition)
        {
            _presented[_presentedCount] = definition;
            _choiceData[_presentedCount] = new UpgradeChoiceData(
                definition.Title, definition.Description);
            _presentedCount++;
        }

        /// <summary>
        /// 지정 레벨 구간에 아직 얻지 못한 무기 해금 카드를 한 장 보장한다.
        /// 각 구간에서도 나머지 두 장은 가중치 추첨을 유지해 선택의 자유를 보존한다.
        /// </summary>
        private void TryAddMilestoneUnlock(
            int level,
            UpgradeKind kind,
            int minimumLevel,
            int maximumLevel,
            bool isUnlocked)
        {
            if (isUnlocked || !IsWithinUnlockMilestone(level, minimumLevel, maximumLevel))
            {
                return;
            }

            var unlock = _eligible.Find(item => item.Kind == kind);
            if (unlock == null)
            {
                return;
            }

            AddChoice(unlock);
            _eligible.Remove(unlock);
        }

        /// <summary>무기 해금 보장 규칙의 양 끝 레벨을 포함해 판정한다.</summary>
        public static bool IsWithinUnlockMilestone(int level, int minimumLevel, int maximumLevel) =>
            minimumLevel >= 1 && maximumLevel >= minimumLevel &&
            level >= minimumLevel && level <= maximumLevel;

        /// <summary>
        /// 실제로 구성된 카드 수만큼만 새 배열에 복사한다.
        /// 후보가 부족한 후반부에 이전 레벨업 카드가 UI에 다시 노출되는 것을 막는다.
        /// </summary>
        private UpgradeChoiceData[] CreatePresentedChoiceData()
        {
            var choices = new UpgradeChoiceData[_presentedCount];
            Array.Copy(_choiceData, choices, _presentedCount);
            return choices;
        }

        private static int SelectWeightedIndex(IReadOnlyList<UpgradeDefinition> candidates)
        {
            var total = 0f;
            for (var index = 0; index < candidates.Count; index++) total += candidates[index].Weight;
            var value = UnityEngine.Random.value * total;
            for (var index = 0; index < candidates.Count; index++)
            {
                value -= candidates[index].Weight;
                if (value <= 0f) return index;
            }
            return candidates.Count - 1;
        }

        private bool IsApplicable(UpgradeDefinition definition)
        {
            if (definition == null) return false;
            if (GetRank(definition.Kind) >= definition.MaximumRank) return false;
            switch (definition.Kind)
            {
                case UpgradeKind.PulseProjectile:
                    return _pulseNeedle.ProjectileCount < 3;
                case UpgradeKind.PulsePiercing:
                    return _pulseNeedle.PierceCount < 3;
                case UpgradeKind.OrbitUnlock:
                    return !_orbitCutter.IsUnlocked;
                case UpgradeKind.OrbitDamage:
                case UpgradeKind.OrbitSpeed:
                    return _orbitCutter.IsUnlocked;
                case UpgradeKind.OrbitBlade:
                    return _orbitCutter.IsUnlocked && _orbitCutter.ActiveBladeCount < 3;
                case UpgradeKind.ArcUnlock:
                    return !_arcRelay.IsUnlocked;
                case UpgradeKind.ArcDamage:
                case UpgradeKind.ArcCooling:
                    return _arcRelay.IsUnlocked;
                case UpgradeKind.ArcChain:
                    return _arcRelay.IsUnlocked && _arcRelay.ChainTargetCount < 7;
                case UpgradeKind.ArcShock:
                    return _arcRelay.IsUnlocked && !_arcRelay.ShockEnabled;
                case UpgradeKind.MineUnlock:
                    return !_afterglowMine.IsUnlocked;
                case UpgradeKind.MineDamage:
                case UpgradeKind.MineFrequency:
                case UpgradeKind.MineRadius:
                    return _afterglowMine.IsUnlocked;
                case UpgradeKind.MineCapacity:
                    return _afterglowMine.IsUnlocked && _afterglowMine.ActiveLimit < 8;
                case UpgradeKind.MineOverheat:
                    return _afterglowMine.IsUnlocked && !_afterglowMine.OverheatEnabled;
                case UpgradeKind.FrostCoreUnlock:
                    return !_frostCore.IsUnlocked;
                case UpgradeKind.FrostCoreDamage:
                case UpgradeKind.FrostCoreCooling:
                    return _frostCore.IsUnlocked;
                case UpgradeKind.FrostCoreShards:
                    return _frostCore.IsUnlocked && _frostCore.ShardCount < 7;
                case UpgradeKind.Repair:
                    return CanOfferRepair(_player.CurrentHealth, _player.MaximumHealth);
                case UpgradeKind.RangedReach:
                    return _rangedReach != null;
                case UpgradeKind.DeathShardUnlock:
                    return !_deathShard.IsUnlocked;
                case UpgradeKind.DeathShardDamage:
                case UpgradeKind.DeathShardRange:
                    return _deathShard.IsUnlocked;
                case UpgradeKind.LightningUnlock:
                    return !_lightningStorm.IsUnlocked;
                case UpgradeKind.LightningDamage:
                case UpgradeKind.LightningCooling:
                case UpgradeKind.LightningRadius:
                    return _lightningStorm.IsUnlocked;
                default:
                    return true;
            }
        }

        /// <summary>
        /// 실제 회복량이 생기는 상태에서만 회복 카드를 허용한다.
        /// 부동소수점 오차로 최대 체력 근처에서 카드가 나타나지 않도록 작은 허용치를 둔다.
        /// </summary>
        public static bool CanOfferRepair(float currentHealth, float maximumHealth) =>
            maximumHealth > 0f && currentHealth >= 0f && currentHealth < maximumHealth - 0.01f;

        /// <summary>선택한 데이터가 지시하는 강화 명령을 적용한다.</summary>
        public void Select(int index)
        {
            if (!_isPresenting || index < 0 || index >= _presentedCount)
            {
                return;
            }

            Apply(_presented[index]);
            _pendingChoices = Mathf.Max(0, _pendingChoices - 1);
            _isPresenting = false;
            ChoicesClosed?.Invoke();
            if (_pendingChoices > 0)
            {
                Present(_progression.Level - _pendingChoices + 1);
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        private void Apply(UpgradeDefinition definition)
        {
            switch (definition.Kind)
            {
                case UpgradeKind.PulseDamage: _pulseNeedle.UpgradeDamage(definition.Value); break;
                case UpgradeKind.PulseCooling: _pulseNeedle.UpgradeCooling(definition.Value); break;
                case UpgradeKind.PulseProjectile: _pulseNeedle.UpgradeProjectileCount(); break;
                case UpgradeKind.PulsePiercing: _pulseNeedle.UpgradePiercing(); break;
                case UpgradeKind.OrbitUnlock: _orbitCutter.Unlock(); break;
                case UpgradeKind.OrbitDamage: _orbitCutter.UpgradeDamage(definition.Value); break;
                case UpgradeKind.OrbitBlade: _orbitCutter.UpgradeBladeCount(); break;
                case UpgradeKind.OrbitSpeed: _orbitCutter.UpgradeRotationSpeed(definition.Value); break;
                case UpgradeKind.ArcUnlock: _arcRelay.Unlock(); break;
                case UpgradeKind.ArcDamage: _arcRelay.UpgradeDamage(definition.Value); break;
                case UpgradeKind.ArcCooling: _arcRelay.UpgradeCooling(definition.Value); break;
                case UpgradeKind.ArcChain: _arcRelay.UpgradeChainCount(); break;
                case UpgradeKind.ArcShock: _arcRelay.EnableShock(); break;
                case UpgradeKind.MineUnlock: _afterglowMine.Unlock(); break;
                case UpgradeKind.MineDamage: _afterglowMine.UpgradeDamage(definition.Value); break;
                case UpgradeKind.MineFrequency: _afterglowMine.UpgradeFrequency(definition.Value); break;
                case UpgradeKind.MineRadius: _afterglowMine.UpgradeRadius(definition.Value); break;
                case UpgradeKind.MineCapacity: _afterglowMine.UpgradeActiveLimit(Mathf.RoundToInt(definition.Value)); break;
                case UpgradeKind.MineOverheat: _afterglowMine.EnableOverheat(); break;
                case UpgradeKind.FrostCoreUnlock: _frostCore.Unlock(); break;
                case UpgradeKind.FrostCoreDamage: _frostCore.UpgradeDamage(definition.Value); break;
                case UpgradeKind.FrostCoreCooling: _frostCore.UpgradeCooling(definition.Value); break;
                case UpgradeKind.FrostCoreShards: _frostCore.UpgradeShardCount(); break;
                // 긴급 수리는 현재 손실량과 관계없이 한 번의 선택으로 최대 체력까지 복구한다.
                case UpgradeKind.Repair: _player.Heal(_player.MaximumHealth); break;
                case UpgradeKind.RangedReach: _rangedReach.Apply(definition.Value); break;
                case UpgradeKind.DeathShardUnlock: _deathShard.Unlock(); break;
                case UpgradeKind.DeathShardDamage: _deathShard.UpgradeDamage(definition.Value); break;
                case UpgradeKind.DeathShardRange: _deathShard.UpgradeTravelDistance(definition.Value); break;
                case UpgradeKind.LightningUnlock: _lightningStorm.Unlock(); break;
                case UpgradeKind.LightningDamage: _lightningStorm.UpgradeDamage(definition.Value); break;
                case UpgradeKind.LightningCooling: _lightningStorm.UpgradeCooling(definition.Value); break;
                case UpgradeKind.LightningRadius: _lightningStorm.UpgradeRadius(definition.Value); break;
            }
            _acquiredRanks[definition.Kind] = GetRank(definition.Kind) + 1;
            UpgradeSelected?.Invoke(definition.Kind, _acquiredRanks[definition.Kind]);
        }

        /// <summary>현재 런에서 해당 강화가 선택된 횟수를 반환한다.</summary>
        public int GetRank(UpgradeKind kind) =>
            _acquiredRanks.TryGetValue(kind, out var rank) ? rank : 0;

        /// <summary>
        /// 개발 프리셋이 레벨업 UGUI를 열지 않고 지정 강화를 한 랭크 적용한다.
        /// 실제 후보 규칙과 최대 랭크를 그대로 사용하므로 출시 규칙을 우회하지 않는다.
        /// </summary>
        public bool DebugApplyUpgrade(UpgradeKind kind)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var definition = Array.Find(_upgradeCatalog, item => item != null && item.Kind == kind);
            if (definition == null || !IsApplicable(definition)) return false;
            Apply(definition);
            return true;
#else
            return false;
#endif
        }

        private void OnDestroy()
        {
            if (_isPresenting) Time.timeScale = 1f;
        }
    }
}
