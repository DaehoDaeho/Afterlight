using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 풀링되는 적에게 사용할 가벼운 Sprite 프레임 애니메이터다.
    /// 활성화될 때 시간을 초기화하여 재대여된 개체의 표현 상태가 일관되게 시작된다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class LoopingSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] _frames;
        [SerializeField, Min(1f)] private float _framesPerSecond = 7f;

        private SpriteRenderer _renderer;
        private float _animationTime;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        private void OnEnable() => _animationTime = 0f;

        private void Update()
        {
            if (_frames == null || _frames.Length == 0)
            {
                return;
            }

            _animationTime += Time.deltaTime * _framesPerSecond;
            _renderer.sprite = _frames[Mathf.FloorToInt(_animationTime) % _frames.Length];
        }

        /// <summary>풀에서 적 종류가 바뀔 때 재생할 프레임 묶음을 교체한다.</summary>
        public void SetFrames(Sprite[] frames)
        {
            _frames = frames;
            _animationTime = 0f;
            if (_renderer != null && frames != null && frames.Length > 0)
            {
                _renderer.sprite = frames[0];
            }
        }
    }
}
