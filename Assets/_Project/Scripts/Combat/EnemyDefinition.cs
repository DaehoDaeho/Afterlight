using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>적의 전투 역할을 식별하며 웨이브 그룹과 행동 전략을 연결한다.</summary>
    public enum EnemyKind
    {
        ScrapCrawler,
        RustRunner,
        ShieldHusk,
        SparkSpitter,
        PatchNode,
        OverclockHusk,
        RootNetworkCore
    }

    /// <summary>
    /// 적 한 종류의 기본 능력치, 표현과 특수 행동 수치를 보관하는 불변 제작 데이터다.
    /// 런타임 개체는 이 자산을 참조하되 자산 값을 변경하지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Afterlight/Combat/Enemy Definition")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private EnemyKind _kind;
        [SerializeField] private Sprite[] _animationFrames;
        [SerializeField] private Vector2 _visualScale = Vector2.one;

        [Header("Base Stats")]
        [SerializeField, Min(1f)] private float _maximumHealth = 18f;
        [SerializeField, Min(0f)] private float _moveSpeed = 1.55f;
        [SerializeField, Min(0f)] private float _contactDamage = 8f;
        [SerializeField, Min(0)] private int _experience = 1;

        [Header("Ranged")]
        [SerializeField, Min(0f)] private float _preferredMinimumRange = 5f;
        [SerializeField, Min(0f)] private float _preferredMaximumRange = 7f;
        [SerializeField, Min(0.1f)] private float _shotInterval = 1.8f;
        [SerializeField, Min(0f)] private float _shotDamage = 10f;

        [Header("Support")]
        [SerializeField, Min(0.1f)] private float _supportInterval = 4f;
        [SerializeField, Min(0f)] private float _supportRadius = 3.5f;
        [SerializeField, Min(0f)] private float _supportDuration = 2.5f;
        [SerializeField, Min(0f)] private float _supportSpeedBonus = 0.18f;
        [SerializeField, Min(0f)] private float _supportDamageBonus = 0.15f;
        [SerializeField, Min(0.1f)] private float _replicationInterval = 6f;
        [SerializeField, Min(0)] private int _replicationCount = 3;
        [SerializeField, Min(0)] private int _maximumReplications = 2;
        [SerializeField] private EnemyDefinition _replicationDefinition;

        public EnemyKind Kind => _kind;
        public Sprite[] AnimationFrames => _animationFrames;
        public Vector2 VisualScale => _visualScale;
        public float MaximumHealth => _maximumHealth;
        public float MoveSpeed => _moveSpeed;
        public float ContactDamage => _contactDamage;
        public int Experience => _experience;
        public float PreferredMinimumRange => _preferredMinimumRange;
        public float PreferredMaximumRange => _preferredMaximumRange;
        public float ShotInterval => _shotInterval;
        public float ShotDamage => _shotDamage;
        public float SupportInterval => _supportInterval;
        public float SupportRadius => _supportRadius;
        public float SupportDuration => _supportDuration;
        public float SupportSpeedBonus => _supportSpeedBonus;
        public float SupportDamageBonus => _supportDamageBonus;
        public float ReplicationInterval => _replicationInterval;
        public int ReplicationCount => _replicationCount;
        public int MaximumReplications => _maximumReplications;
        public EnemyDefinition ReplicationDefinition => _replicationDefinition;
    }
}
