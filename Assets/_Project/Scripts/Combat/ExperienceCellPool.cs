using System.Collections.Generic;
using System.Linq;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>경험 셀을 사전 생성하고 필드 하드 상한을 240개로 제한한다.</summary>
    public sealed class ExperienceCellPool : MonoBehaviour, IObjectPool<ExperienceCellActor>
    {
        [SerializeField] private ExperienceCellActor _prefab;
        [SerializeField] private Transform _player;
        [SerializeField, Min(1)] private int _prewarmCount = 80;
        [SerializeField, Min(2)] private int _softLimit = 220;
        [SerializeField, Min(1)] private int _hardLimit = 240;

        private readonly Stack<ExperienceCellActor> _available = new();
        private readonly HashSet<ExperienceCellActor> _active = new();
        private readonly List<ExperienceCellActor> _mergeCandidates = new(16);
        private int _createdCount;
        public int CreatedCount => _createdCount;
        public int ActiveCount => _active.Count;
        public int SoftLimit => _softLimit;
        public int HardLimit => _hardLimit;

        /// <summary>현재 필드의 모든 구슬에 저장된 경험치 총합이다.</summary>
        public int ActiveExperienceValue => _active.Sum(cell => cell.Value);

        private void Awake()
        {
            for (var index = 0; index < _prewarmCount; index++)
            {
                _available.Push(CreateInstance());
            }
        }

        /// <summary>지정 위치에 경험 셀을 배치한다.</summary>
        public void Spawn(Vector3 position, int value)
        {
            // 새 처치 위치의 드롭을 항상 보여주기 위해 소프트 상한에서 기존 원거리 구슬을 먼저 압축한다.
            if (_active.Count >= Mathf.Min(_softLimit, _hardLimit - 1))
            {
                ConsolidateFarthestCells();
            }

            var cell = Rent();
            if (cell == null)
            {
                // 비정상 설정이나 순간 경합에서도 경험치를 버리지 않고 기존 대표 구슬에 보존한다.
                AddToFarthestCell(value);
                return;
            }

            cell.transform.position = position;
            cell.Configure(_player, value, Return);
        }

        public ExperienceCellActor Rent()
        {
            var cell = _available.Count > 0
                ? _available.Pop()
                : _createdCount < _hardLimit ? CreateInstance() : null;
            if (cell == null)
            {
                return null;
            }

            cell.gameObject.SetActive(true);
            cell.OnRent();
            _active.Add(cell);
            return cell;
        }

        public void Return(ExperienceCellActor instance)
        {
            if (instance == null || !instance.gameObject.activeSelf)
            {
                return;
            }

            instance.OnReturn();
            _active.Remove(instance);
            instance.gameObject.SetActive(false);
            instance.transform.SetParent(transform, false);
            _available.Push(instance);
        }

        private ExperienceCellActor CreateInstance()
        {
            var cell = Instantiate(_prefab, transform);
            cell.name = $"ExperienceCell_{_createdCount:000}";
            cell.gameObject.SetActive(false);
            _createdCount++;
            return cell;
        }

        /// <summary>
        /// 플레이어에게서 가장 먼 구슬 10개를 하나로 합쳐 9개의 풀 슬롯을 확보한다.
        /// 처치 지점의 신규 드롭은 그대로 유지하면서 화면 밖 오브젝트 수만 줄이는 정책이다.
        /// </summary>
        private void ConsolidateFarthestCells()
        {
            if (_active.Count < 2) return;

            _mergeCandidates.Clear();
            _mergeCandidates.AddRange(_active);
            var playerPosition = _player != null ? (Vector2)_player.position : Vector2.zero;
            _mergeCandidates.Sort((left, right) =>
                ((Vector2)right.transform.position - playerPosition).sqrMagnitude.CompareTo(
                    ((Vector2)left.transform.position - playerPosition).sqrMagnitude));

            var mergeCount = Mathf.Min(10, _mergeCandidates.Count);
            var representative = _mergeCandidates[0];
            var mergedValue = 0;
            for (var index = 1; index < mergeCount; index++)
            {
                var merged = _mergeCandidates[index];
                mergedValue += merged.Value;
                Return(merged);
            }

            representative.AddValue(mergedValue);
        }

        private void AddToFarthestCell(int value)
        {
            ExperienceCellActor farthest = null;
            var farthestDistance = float.MinValue;
            var playerPosition = _player != null ? (Vector2)_player.position : Vector2.zero;
            foreach (var cell in _active)
            {
                var distance = ((Vector2)cell.transform.position - playerPosition).sqrMagnitude;
                if (distance <= farthestDistance) continue;
                farthest = cell;
                farthestDistance = distance;
            }

            farthest?.AddValue(value);
        }
    }
}
