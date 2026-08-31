using Afterlight.Core;
using UnityEngine;
#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine.InputSystem;
#endif

namespace Afterlight.Gameplay
{
    /// <summary>
    /// 입력 공급자에서 방향을 읽어 플레이어를 이동시킨다.
    /// 구체적인 UGUI 조이스틱 형식에 의존하지 않아 다른 입력 구현으로 교체할 수 있다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMovementController : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour _movementInputSource;
        [SerializeField, Min(0f)] private float _moveSpeed = 3.8f;

        private IMovementInput _movementInput;
        private Rigidbody2D _rigidbody;

        /// <summary>애니메이션과 조준 표현에서 사용할 정규화된 현재 이동 방향이다.</summary>
        public Vector2 MovementDirection { get; private set; }

        /// <summary>플레이어가 데드존을 벗어난 입력으로 실제 이동 중인지 나타낸다.</summary>
        public bool IsMoving => MovementDirection.sqrMagnitude > 0.01f;

        private void Awake()
        {
            _movementInput = _movementInputSource as IMovementInput;
            _rigidbody = GetComponent<Rigidbody2D>();

            if (_movementInput == null)
            {
                Debug.LogError("이동 입력 공급자가 IMovementInput을 구현하지 않았습니다.", this);
                enabled = false;
            }
        }

        private void FixedUpdate()
        {
            if (_movementInput == null)
            {
                return;
            }

            var direction = _movementInput.Direction;
#if UNITY_EDITOR || UNITY_STANDALONE
            // 모바일 조이스틱은 그대로 유지하면서 에디터와 PC 빌드에서는 키보드 입력을 합성한다.
            // Android 빌드에는 키보드 전용 경로가 포함되지 않아 모바일 입력과 충돌하지 않는다.
            direction += ReadEditorKeyboardDirection(Keyboard.current);
#endif
            MovementDirection = NormalizeCombinedDirection(direction);
            _rigidbody.MovePosition(
                _rigidbody.position + MovementDirection * (_moveSpeed * Time.fixedDeltaTime));
        }

        /// <summary>조이스틱과 키보드를 동시에 사용할 때도 이동 속도가 1을 넘지 않도록 보정한다.</summary>
        public static Vector2 NormalizeCombinedDirection(Vector2 direction) =>
            Vector2.ClampMagnitude(direction, 1f);

#if UNITY_EDITOR || UNITY_STANDALONE
        /// <summary>에디터와 PC에서 방향키와 WASD의 현재 상태를 하나의 이동 방향으로 변환한다.</summary>
        private static Vector2 ReadEditorKeyboardDirection(Keyboard keyboard)
        {
            if (keyboard == null) return Vector2.zero;

            var horizontal = 0f;
            var vertical = 0f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;
            return new Vector2(horizontal, vertical);
        }
#endif
    }
}
