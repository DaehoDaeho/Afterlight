using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 데이터로 지정된 다섯 적 역할의 공통 생명 주기와 행동을 실행한다.
    /// 생성·표적 관리·탄환 풀은 협력 객체에 위임하고 개체 상태만 소유한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
    public sealed class EnemyActor : MonoBehaviour, IDamageable, IPoolable
    {
#if UNITY_EDITOR
        /// <summary>소크 테스트가 8분까지 진행되도록 보스 피해만 차단하는 에디터 전용 스위치다.</summary>
        public static bool SuppressBossDamageForTests { get; set; }
#endif
        [SerializeField, Min(0.05f)] private float _contactInterval = 0.6f;

        private Health _health;
        private EnemyDefinition _definition;
        private Transform _target;
        private EnemyTargetRegistry _registry;
        private EnemyProjectilePool _projectilePool;
        private SpriteRenderer _renderer;
        private Action<EnemyActor> _returnToPool;
        private Action<EnemyActor, int, Vector3> _killed;
        private Action<EnemyActor, float, Vector3, GameObject> _damaged;
        private Action<EnemyDefinition, Vector3> _spawnRequest;
        private Vector2 _facingDirection = Vector2.down;
        private Vector2 _previousTargetPosition;
        private float _healthMultiplier;
        private float _damageMultiplier;
        private float _speedMultiplier;
        private float _nextContactTime;
        private float _nextShotTime;
        private float _predictionUntil;
        private float _nextSupportTime;
        private float _nextReplicationTime;
        private float _buffUntil;
        private float _buffSpeedBonus;
        private float _buffDamageBonus;
        private int _replicationCycles;
        private bool _isTelegraphing;
        private float _shockUntil;
        private int _shockStacks;
        private float _overheatUntil;
        private float _overheatDamagePerSecond;
        private GameObject _overheatSource;
        private int _overheatStacks;
        private float _nextDashTime;
        private float _dashTelegraphUntil;
        private Vector2 _dashDirection;
        private bool _isDashing;
        private float _nextBossVolleyTime;
        private float _nextBossNodeTime;
        private float _hitFlashUntil;

        public bool IsAlive => _health != null && _health.IsAlive;
        public EnemyKind Kind => _definition != null ? _definition.Kind : EnemyKind.ScrapCrawler;
        public int ShockStacks => Time.time < _shockUntil ? _shockStacks : 0;
        public int OverheatStacks => Time.time < _overheatUntil ? _overheatStacks : 0;
        public float CurrentHealth => _health?.Current ?? 0f;
        public float MaximumHealth => _health?.Maximum ?? 0f;
        public event Action<float, float> HealthChanged;

        private void FixedUpdate()
        {
            if (!IsAlive || _target == null || _definition == null)
            {
                return;
            }

            TickOverheat();
            if (!IsAlive)
            {
                return;
            }

            var targetPosition = (Vector2)_target.position;
            var toTarget = targetPosition - (Vector2)transform.position;
            var distance = toTarget.magnitude;
            var direction = distance > 0.001f ? toTarget / distance : Vector2.zero;

            UpdateBuffVisual();
            if (_definition.Kind == EnemyKind.RustRunner && Time.time < _predictionUntil)
            {
                var targetVelocity = (targetPosition - _previousTargetPosition) / Time.fixedDeltaTime;
                direction = (targetPosition + targetVelocity * 0.5f - (Vector2)transform.position).normalized;
            }
            else if (_definition.Kind == EnemyKind.SparkSpitter)
            {
                direction = CalculateSpitterMovement(direction, distance);
                TryShoot(toTarget.normalized);
            }
            else if (_definition.Kind == EnemyKind.PatchNode)
            {
                TrySupportAndReplicate();
            }
            else if (_definition.Kind == EnemyKind.OverclockHusk)
            {
                direction = CalculateEliteMovement(direction);
            }
            else if (_definition.Kind == EnemyKind.RootNetworkCore)
            {
                TryBossPatterns(direction);
            }

            if (direction.sqrMagnitude > 0f)
            {
                _facingDirection = direction;
                var buff = Time.time < _buffUntil ? 1f + _buffSpeedBonus : 1f;
                transform.position += (Vector3)(direction *
                    (_definition.MoveSpeed * _speedMultiplier * buff * Time.fixedDeltaTime));
            }

            _previousTargetPosition = targetPosition;
        }

        private Vector2 CalculateEliteMovement(Vector2 chaseDirection)
        {
            if (_isDashing)
            {
                if (Time.time >= _dashTelegraphUntil + 0.65f)
                {
                    _isDashing = false;
                    _dashTelegraphUntil = 0f;
                    _nextDashTime = Time.time + 5f;
                }
                return _dashDirection * 3.2f;
            }

            if (_dashTelegraphUntil > Time.time)
            {
                _renderer.color = new Color(1f, 0.25f, 0.15f);
                return Vector2.zero;
            }

            if (_dashTelegraphUntil > 0f)
            {
                _isDashing = true;
                _dashDirection = chaseDirection;
                return _dashDirection * 3.2f;
            }

            if (Time.time >= _nextDashTime)
            {
                _dashTelegraphUntil = Time.time + 1.1f;
                _renderer.color = new Color(1f, 0.25f, 0.15f);
                return Vector2.zero;
            }

            return chaseDirection;
        }

        private void TryBossPatterns(Vector2 directionToPlayer)
        {
            if (Time.time >= _nextBossVolleyTime && _projectilePool != null)
            {
                const int projectileCount = 12;
                for (var index = 0; index < projectileCount; index++)
                {
                    var angle = index * Mathf.PI * 2f / projectileCount;
                    var projectile = _projectilePool.Rent();
                    if (projectile == null) break;
                    projectile.transform.position = transform.position;
                    projectile.Launch(
                        new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
                        _definition.ShotDamage * _damageMultiplier,
                        _projectilePool.Return);
                }
                _nextBossVolleyTime = Time.time + 4f;
            }

            if (Time.time >= _nextBossNodeTime && _definition.ReplicationDefinition != null)
            {
                var perpendicular = new Vector3(-directionToPlayer.y, directionToPlayer.x);
                _spawnRequest?.Invoke(_definition.ReplicationDefinition, transform.position + perpendicular * 2f);
                _spawnRequest?.Invoke(_definition.ReplicationDefinition, transform.position - perpendicular * 2f);
                _nextBossNodeTime = Time.time + 12f;
            }
        }

        private Vector2 CalculateSpitterMovement(Vector2 towardTarget, float distance)
        {
            if (distance < _definition.PreferredMinimumRange)
            {
                return -towardTarget;
            }

            return distance > _definition.PreferredMaximumRange ? towardTarget : Vector2.zero;
        }

        private void TryShoot(Vector2 direction)
        {
            if (_projectilePool == null)
            {
                return;
            }

            if (Time.time < _nextShotTime)
            {
                if (!_isTelegraphing && _nextShotTime - Time.time <= 0.45f)
                {
                    _isTelegraphing = true;
                    _renderer.color = new Color(1f, 0.35f, 0.3f);
                }

                return;
            }

            var projectile = _projectilePool.Rent();
            if (projectile != null)
            {
                projectile.transform.position = transform.position;
                projectile.Launch(
                    direction,
                    _definition.ShotDamage * _damageMultiplier,
                    _projectilePool.Return);
            }

            _nextShotTime = Time.time + _definition.ShotInterval;
            _isTelegraphing = false;
            _renderer.color = Color.white;
        }

        /// <summary>지원 강화가 끝나면 강조 색을 원래 값으로 되돌린다.</summary>
        private void UpdateBuffVisual()
        {
            if (Time.unscaledTime < _hitFlashUntil)
            {
                _renderer.color = new Color(1f, 1f, 0.75f);
                return;
            }
            if (_definition.Kind == EnemyKind.SparkSpitter && _isTelegraphing)
            {
                return;
            }

            if (Time.time >= _shockUntil)
            {
                _shockStacks = 0;
            }

            _renderer.color = ShockStacks > 0
                ? new Color(0.55f, 0.65f, 1f)
                : OverheatStacks > 0
                    ? new Color(1f, 0.55f, 0.2f)
                : Time.time < _buffUntil
                    ? new Color(0.45f, 1f, 0.85f)
                    : Color.white;
        }

        private void TrySupportAndReplicate()
        {
            if (Time.time >= _nextSupportTime)
            {
                _registry.BuffNearby(
                    transform.position,
                    _definition.SupportRadius,
                    this,
                    _definition.SupportSpeedBonus,
                    _definition.SupportDamageBonus,
                    _definition.SupportDuration);
                _nextSupportTime = Time.time + _definition.SupportInterval;
            }

            if (Time.time < _nextReplicationTime ||
                _replicationCycles >= _definition.MaximumReplications ||
                _definition.ReplicationDefinition == null)
            {
                return;
            }

            for (var index = 0; index < _definition.ReplicationCount; index++)
            {
                var angle = index * Mathf.PI * 2f / _definition.ReplicationCount;
                var offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.8f;
                _spawnRequest?.Invoke(_definition.ReplicationDefinition, transform.position + offset);
            }

            _replicationCycles++;
            _nextReplicationTime = Time.time + _definition.ReplicationInterval;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!IsAlive || Time.time < _nextContactTime ||
                !other.TryGetComponent<IPlayerDamageable>(out var damageable))
            {
                return;
            }

            var buff = Time.time < _buffUntil ? 1f + _buffDamageBonus : 1f;
            damageable.TakeDamage(_definition.ContactDamage * _damageMultiplier * buff, gameObject);
            _nextContactTime = Time.time + _contactInterval;
        }

        /// <summary>풀이 모든 런타임 협력 객체를 한 번 주입한다.</summary>
        public void Configure(
            Transform target,
            EnemyTargetRegistry registry,
            EnemyProjectilePool projectilePool,
            Action<EnemyActor> returnToPool,
            Action<EnemyActor, int, Vector3> killed,
            Action<EnemyActor, float, Vector3, GameObject> damaged,
            Action<EnemyDefinition, Vector3> spawnRequest)
        {
            _target = target;
            _registry = registry;
            _projectilePool = projectilePool;
            _returnToPool = returnToPool;
            _killed = killed;
            _damaged = damaged;
            _spawnRequest = spawnRequest;
        }

        /// <summary>대여 시 적 종류와 해당 웨이브의 능력치 배율을 스냅샷으로 적용한다.</summary>
        public void Initialize(
            EnemyDefinition definition,
            float healthMultiplier,
            float damageMultiplier,
            float speedMultiplier)
        {
            _definition = definition;
            _renderer ??= GetComponent<SpriteRenderer>();
            _healthMultiplier = healthMultiplier;
            _damageMultiplier = damageMultiplier;
            _speedMultiplier = speedMultiplier;
            _health = new Health(definition.MaximumHealth * healthMultiplier);
            transform.localScale = new Vector3(
                definition.VisualScale.x, definition.VisualScale.y, 1f);
            GetComponent<LoopingSpriteAnimator>().SetFrames(definition.AnimationFrames);
            name = definition.Kind.ToString();
        }

        /// <summary>지원 노드의 강화 효과를 남은 시간이 긴 값으로 갱신한다.</summary>
        public void ApplySupportBuff(float speedBonus, float damageBonus, float duration)
        {
            _buffSpeedBonus = Mathf.Max(_buffSpeedBonus, speedBonus);
            _buffDamageBonus = Mathf.Max(_buffDamageBonus, damageBonus);
            _buffUntil = Mathf.Max(_buffUntil, Time.time + duration);
        }

        /// <summary>
        /// 현재 감전 중첩으로 증폭된 전격 피해를 적용하고 선택적으로 새 중첩을 추가한다.
        /// 중첩당 다음 전격 피해가 8% 증가하며 최대 3중첩이다.
        /// </summary>
        public void TakeArcDamage(float amount, GameObject source, bool applyShock, float duration)
        {
            var amplifiedDamage = amount * (1f + ShockStacks * 0.08f);
            TakeDamage(amplifiedDamage, source);
            if (applyShock && IsAlive)
            {
                _shockStacks = Mathf.Min(3, ShockStacks + 1);
                _shockUntil = Time.time + Mathf.Max(0.1f, duration);
            }
        }

        /// <summary>과열 지속 피해를 최대 3중첩으로 추가하고 지속시간을 갱신한다.</summary>
        public void ApplyOverheat(float damagePerSecond, float duration, GameObject source)
        {
            _overheatStacks = Mathf.Min(3, OverheatStacks + 1);
            _overheatDamagePerSecond = Mathf.Max(_overheatDamagePerSecond, damagePerSecond);
            _overheatUntil = Time.time + Mathf.Max(0.1f, duration);
            _overheatSource = source;
        }

        private void TickOverheat()
        {
            if (OverheatStacks <= 0)
            {
                _overheatStacks = 0;
                return;
            }

            TakeDamage(
                _overheatDamagePerSecond * OverheatStacks * Time.fixedDeltaTime,
                _overheatSource != null ? _overheatSource : gameObject);
        }

        public void TakeDamage(float amount, GameObject source)
        {
#if UNITY_EDITOR
            if (SuppressBossDamageForTests && _definition != null &&
                _definition.Kind == EnemyKind.RootNetworkCore) return;
#endif
            if (_definition.Kind == EnemyKind.ShieldHusk && source != null)
            {
                var incomingDirection = ((Vector2)source.transform.position -
                                         (Vector2)transform.position).normalized;
                if (Vector2.Dot(_facingDirection, incomingDirection) > Mathf.Cos(55f * Mathf.Deg2Rad))
                {
                    amount *= 0.45f;
                }
            }

            var appliedDamage = _health.ApplyDamage(amount);
            if (appliedDamage > 0f)
            {
                _hitFlashUntil = Time.unscaledTime + 0.07f;
                _renderer.color = new Color(1f, 1f, 0.75f);
                _damaged?.Invoke(this, appliedDamage, transform.position, source);
            }

            if (appliedDamage <= 0f || _health.IsAlive)
            {
                HealthChanged?.Invoke(_health.Current, _health.Maximum);
                return;
            }

            HealthChanged?.Invoke(0f, _health.Maximum);
            _registry.Unregister(this);
            _killed?.Invoke(this, _definition.Experience, transform.position);
        }

        public void OnRent()
        {
            _health.Reset();
            _nextContactTime = 0f;
            _nextShotTime = Time.time + 0.5f;
            _predictionUntil = Time.time + 0.5f;
            _nextSupportTime = Time.time + _definition.SupportInterval;
            _nextReplicationTime = Time.time + _definition.ReplicationInterval;
            _previousTargetPosition = _target.position;
            _buffUntil = 0f;
            _buffSpeedBonus = 0f;
            _buffDamageBonus = 0f;
            _replicationCycles = 0;
            _isTelegraphing = false;
            _shockUntil = 0f;
            _shockStacks = 0;
            _overheatUntil = 0f;
            _overheatDamagePerSecond = 0f;
            _overheatSource = null;
            _overheatStacks = 0;
            _nextDashTime = Time.time + 5f;
            _dashTelegraphUntil = 0f;
            _isDashing = false;
            _nextBossVolleyTime = Time.time + 2f;
            _nextBossNodeTime = Time.time + 8f;
            _hitFlashUntil = 0f;
            _renderer.color = Color.white;
            _registry.Register(this);
            HealthChanged?.Invoke(_health.Current, _health.Maximum);
        }

        public void OnReturn()
        {
            _registry?.Unregister(this);
            _definition = null;
        }
    }
}
