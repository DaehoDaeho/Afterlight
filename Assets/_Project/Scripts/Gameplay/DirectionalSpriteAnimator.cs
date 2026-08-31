using System;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 이동 상태와 마지막 바라본 방향에 따라 4방향 Idle/Walk Sprite 시퀀스를 재생한다.
    /// Animator Controller 없이도 데이터 참조가 명시적이며 모바일에서 할당 없이 동작한다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(PlayerMovementController))]
    public sealed class DirectionalSpriteAnimator : MonoBehaviour
    {
        [Serializable]
        private sealed class DirectionalFrames
        {
            [SerializeField] private Sprite[] _front;
            [SerializeField] private Sprite[] _back;
            [SerializeField] private Sprite[] _left;
            [SerializeField] private Sprite[] _right;

            /// <summary>주어진 방향과 가장 가까운 방향 시퀀스를 반환한다.</summary>
            public Sprite[] Select(Vector2 direction)
            {
                if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
                {
                    return direction.x < 0f ? _left : _right;
                }

                return direction.y > 0f ? _back : _front;
            }
        }

        [SerializeField] private DirectionalFrames _idleFrames;
        [SerializeField] private DirectionalFrames _walkFrames;
        [SerializeField, Min(1f)] private float _idleFramesPerSecond = 5f;
        [SerializeField, Min(1f)] private float _walkFramesPerSecond = 9f;

        private SpriteRenderer _renderer;
        private PlayerMovementController _movement;
        private Vector2 _facingDirection = Vector2.down;
        private float _animationTime;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _movement = GetComponent<PlayerMovementController>();
        }

        private void Update()
        {
            if (_movement.IsMoving)
            {
                _facingDirection = _movement.MovementDirection;
            }

            var frames = (_movement.IsMoving ? _walkFrames : _idleFrames).Select(_facingDirection);
            if (frames == null || frames.Length == 0)
            {
                return;
            }

            var rate = _movement.IsMoving ? _walkFramesPerSecond : _idleFramesPerSecond;
            _animationTime += Time.deltaTime * rate;
            _renderer.sprite = frames[Mathf.FloorToInt(_animationTime) % frames.Length];
        }
    }
}
