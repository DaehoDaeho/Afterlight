using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 플레이어 주변에 사전 배치된 칼날을 회전시켜 근접 방어 영역을 만든다.
    /// 칼날 생성은 에디터에서 끝나며 런타임에는 활성 수와 위치만 갱신한다.
    /// </summary>
    public sealed class OrbitCutterWeapon : MonoBehaviour
    {
        [SerializeField] private OrbitBladeActor[] _blades;
        [SerializeField] private CombatFeedbackEmitter _feedback;
        [SerializeField] private bool _isUnlocked;
        [SerializeField, Min(0f)] private float _damage = 8f;
        [SerializeField, Min(1)] private int _activeBladeCount = 1;
        [SerializeField, Min(0f)] private float _rotationSpeed = 150f;
        [SerializeField, Min(0f)] private float _orbitRadius = 1.8f;
        [SerializeField, Min(0.05f)] private float _rehitInterval = 0.45f;

        private float _angle;

        public bool IsUnlocked => _isUnlocked;
        public float Damage => _damage;
        public int ActiveBladeCount => _activeBladeCount;
        public float RotationSpeed => _rotationSpeed;

        private void Awake() => RefreshBlades();

        private void Update()
        {
            if (!_isUnlocked)
            {
                return;
            }

            _angle = Mathf.Repeat(_angle + _rotationSpeed * Time.deltaTime, 360f);
            for (var index = 0; index < _activeBladeCount; index++)
            {
                var bladeAngle = (_angle + 360f * index / _activeBladeCount) * Mathf.Deg2Rad;
                _blades[index].transform.localPosition = new Vector3(
                    Mathf.Cos(bladeAngle), Mathf.Sin(bladeAngle)) * _orbitRadius;
                _blades[index].transform.localRotation = Quaternion.Euler(0f, 0f, -_angle);
            }
        }

        /// <summary>신규 무기 선택 시 첫 칼날을 활성화한다.</summary>
        public void Unlock()
        {
            _isUnlocked = true;
            RefreshBlades();
        }

        public void UpgradeDamage(float amount)
        {
            _damage = Mathf.Max(0f, _damage + amount);
            RefreshBlades();
        }

        public void UpgradeBladeCount()
        {
            _activeBladeCount = Mathf.Min(_blades.Length, _activeBladeCount + 1);
            RefreshBlades();
        }

        /// <summary>강화된 네 번의 속도 증가가 모두 적용되도록 출시 랭크에 맞춘 상한까지 증가시킨다.</summary>
        public void UpgradeRotationSpeed(float amount) =>
            _rotationSpeed = Mathf.Min(410f, _rotationSpeed + Mathf.Max(0f, amount));

        private void RefreshBlades()
        {
            if (_blades == null)
            {
                return;
            }

            _activeBladeCount = Mathf.Clamp(_activeBladeCount, 1, Mathf.Max(1, _blades.Length));
            for (var index = 0; index < _blades.Length; index++)
            {
                _blades[index].Configure(_damage, _rehitInterval, _feedback);
                _blades[index].gameObject.SetActive(_isUnlocked && index < _activeBladeCount);
            }
        }
    }
}
