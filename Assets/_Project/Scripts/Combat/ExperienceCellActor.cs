using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 처치 위치에 생성되어 플레이어가 수집 반경에 들어오면 자석처럼 이동하는 경험 셀이다.
    /// 풀 수명 주기를 사용하여 전투 중 생성·삭제 할당을 피한다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ExperienceCellActor : MonoBehaviour, IPoolable
    {
        /// <summary>
        /// 경험치 구슬이 플레이어에게 실제로 전달된 순간을 알리는 전역 게임플레이 이벤트다.
        /// 오디오 같은 표현 계층이 구슬의 풀링 구현에 결합되지 않고 획득 피드백을 제공할 수 있게 한다.
        /// </summary>
        public static event Action ExperienceCollected;

        // 플레이어가 지나치게 가까이 붙지 않아도 경험 셀이 자연스럽게 따라오도록 흡입 시작 거리를 설정한다.
        [SerializeField, Min(0f)] private float _collectionRadius = 2f;
        [SerializeField, Min(0f)] private float _magnetSpeed = 10f;

        private SpriteRenderer _renderer;
        private Vector3 _baseScale;
        private Transform _target;
        private int _value;
        private Action<ExperienceCellActor> _returnToPool;

        /// <summary>이 구슬에 보존된 총 경험치다. 병합 후에도 값이 소실되지 않았는지 진단할 때 사용한다.</summary>
        public int Value => _value;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            if (_target == null)
            {
                return;
            }

            var offset = _target.position - transform.position;
            if (offset.sqrMagnitude <= _collectionRadius * _collectionRadius)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position, _target.position, _magnetSpeed * Time.deltaTime);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<IExperienceReceiver>(out var receiver))
            {
                return;
            }

            receiver.ReceiveExperience(_value);
            ExperienceCollected?.Invoke();
            _returnToPool?.Invoke(this);
        }

        /// <summary>대여 시 플레이어, 경험치 값과 반환 동작을 주입한다.</summary>
        public void Configure(
            Transform target,
            int value,
            Action<ExperienceCellActor> returnToPool)
        {
            _target = target;
            _value = Mathf.Max(1, value);
            _returnToPool = returnToPool;
            ApplyValueAppearance();
        }

        /// <summary>다른 구슬의 경험치를 대표 구슬에 합치고 시각적 등급을 즉시 갱신한다.</summary>
        public void AddValue(int amount)
        {
            _value += Mathf.Max(0, amount);
            ApplyValueAppearance();
        }

        public void OnRent()
        {
            _renderer ??= GetComponent<SpriteRenderer>();
            transform.localScale = _baseScale;
        }

        public void OnReturn()
        {
            _value = 0;
            _returnToPool = null;
            transform.localScale = _baseScale;
            if (_renderer != null) _renderer.color = Color.white;
        }

        /// <summary>누적 가치가 큰 구슬을 색상과 크기로 구분해 병합 사실을 플레이어가 알아볼 수 있게 한다.</summary>
        private void ApplyValueAppearance()
        {
            _renderer ??= GetComponent<SpriteRenderer>();
            if (_renderer == null) return;

            if (_value >= 25)
            {
                _renderer.color = new Color(1f, 0.30f, 0.34f, 1f);
                transform.localScale = _baseScale * 1.35f;
            }
            else if (_value >= 8)
            {
                _renderer.color = new Color(0.38f, 1f, 0.62f, 1f);
                transform.localScale = _baseScale * 1.18f;
            }
            else
            {
                _renderer.color = new Color(0.28f, 0.95f, 1f, 1f);
                transform.localScale = _baseScale;
            }
        }
    }
}
