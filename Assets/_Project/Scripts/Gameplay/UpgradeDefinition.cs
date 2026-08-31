using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>레벨업 선택이 실행할 강화 종류를 식별한다.</summary>
    public enum UpgradeKind
    {
        PulseDamage,
        PulseCooling,
        PulseProjectile,
        OrbitUnlock,
        OrbitDamage,
        OrbitBlade,
        OrbitSpeed,
        ArcUnlock,
        ArcDamage,
        ArcCooling,
        ArcChain,
        ArcShock,
        MineUnlock,
        MineDamage,
        MineFrequency,
        MineRadius,
        MineCapacity,
        MineOverheat,
        Repair,
        // 기존 직렬화된 enum 번호를 보존하기 위해 신규 항목은 항상 목록 끝에 추가한다.
        PulsePiercing,
        FrostCoreUnlock,
        FrostCoreDamage,
        FrostCoreCooling,
        FrostCoreShards,
        // 기존 직렬화된 enum 번호를 보존하기 위해 공통 원거리 강화도 마지막에 추가한다.
        RangedReach,
        DeathShardUnlock,
        DeathShardDamage,
        DeathShardRange,
        LightningUnlock,
        LightningDamage,
        LightningCooling,
        LightningRadius
    }

    /// <summary>
    /// 레벨업 카드의 표시 문구, 효과 종류와 수치를 보관하는 제작 데이터다.
    /// UI와 선택 알고리즘은 이 자산을 읽고 실제 적용은 컨트롤러가 담당한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Afterlight/Progression/Upgrade Definition")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        [SerializeField] private UpgradeKind _kind;
        [SerializeField] private string _title;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private float _value;
        [SerializeField, Min(0.01f)] private float _weight = 1f;
        [SerializeField, Min(1)] private int _maximumRank = 1;

        public UpgradeKind Kind => _kind;
        public string Title => GameLocalization.UpgradeTitle(_kind, _title);
        public string Description => GameLocalization.UpgradeDescription(_kind, _description);
        public float Value => _value;
        public float Weight => _weight;
        public int MaximumRank => Mathf.Max(1, _maximumRank);
    }
}
