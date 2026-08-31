using System.Collections.Generic;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 활성 적을 명시적으로 등록해 자동 무기가 전역 검색 없이 표적을 찾도록 한다.
    /// 현재 수직 슬라이스는 선형 탐색으로 충분하며, 성능 측정 후 공간 해시로 교체할 수 있다.
    /// </summary>
    public sealed class EnemyTargetRegistry : MonoBehaviour
    {
        private readonly List<EnemyActor> _activeEnemies = new(256);

        /// <summary>활성 적을 중복 없이 등록한다.</summary>
        public void Register(EnemyActor enemy)
        {
            if (enemy != null && !_activeEnemies.Contains(enemy))
            {
                _activeEnemies.Add(enemy);
            }
        }

        /// <summary>비활성화되거나 사망한 적을 표적 목록에서 제거한다.</summary>
        public void Unregister(EnemyActor enemy) => _activeEnemies.Remove(enemy);

        /// <summary>지원 노드 주변의 생존 적에게 제한 시간 강화 효과를 적용한다.</summary>
        public void BuffNearby(
            Vector2 origin,
            float radius,
            EnemyActor source,
            float speedBonus,
            float damageBonus,
            float duration)
        {
            var radiusSquared = radius * radius;
            for (var index = 0; index < _activeEnemies.Count; index++)
            {
                var candidate = _activeEnemies[index];
                if (candidate == null || candidate == source || !candidate.IsAlive)
                {
                    continue;
                }

                if (((Vector2)candidate.transform.position - origin).sqrMagnitude <= radiusSquared)
                {
                    candidate.ApplySupportBuff(speedBonus, damageBonus, duration);
                }
            }
        }

        /// <summary>원점에서 가장 가까운 생존 적을 찾는다.</summary>
        public bool TryGetNearest(Vector2 origin, out EnemyActor target)
            => TryGetNearest(origin, float.PositiveInfinity, out target);

        /// <summary>지정 반경 안에서 가장 가까운 생존 적을 찾는다.</summary>
        public bool TryGetNearest(Vector2 origin, float radius, out EnemyActor target)
        {
            target = null;
            var bestDistanceSquared = radius >= float.MaxValue
                ? float.PositiveInfinity
                : Mathf.Max(0f, radius) * Mathf.Max(0f, radius);

            for (var index = _activeEnemies.Count - 1; index >= 0; index--)
            {
                var candidate = _activeEnemies[index];
                if (candidate == null || !candidate.IsAlive || !candidate.gameObject.activeInHierarchy)
                {
                    _activeEnemies.RemoveAt(index);
                    continue;
                }

                var distanceSquared = ((Vector2)candidate.transform.position - origin).sqrMagnitude;
                if (distanceSquared > bestDistanceSquared)
                {
                    continue;
                }

                bestDistanceSquared = distanceSquared;
                target = candidate;
            }

            return target != null;
        }

        /// <summary>
        /// 지정 반경과 카메라의 안전한 화면 영역을 모두 만족하는 가장 가까운 적을 찾는다.
        /// 세로 화면의 긴 위아래 사거리를 활용하면서 좁은 좌우 화면 밖 공격을 방지한다.
        /// </summary>
        public bool TryGetNearestVisible(
            Vector2 origin,
            float radius,
            Camera targetCamera,
            float viewportPadding,
            out EnemyActor target)
        {
            if (targetCamera == null) return TryGetNearest(origin, radius, out target);

            target = null;
            var bestDistanceSquared = Mathf.Max(0f, radius) * Mathf.Max(0f, radius);
            var padding = Mathf.Clamp(viewportPadding, 0f, 0.2f);
            for (var index = _activeEnemies.Count - 1; index >= 0; index--)
            {
                var candidate = _activeEnemies[index];
                if (candidate == null || !candidate.IsAlive || !candidate.gameObject.activeInHierarchy)
                {
                    _activeEnemies.RemoveAt(index);
                    continue;
                }

                var distanceSquared = ((Vector2)candidate.transform.position - origin).sqrMagnitude;
                if (distanceSquared > bestDistanceSquared) continue;

                var viewport = targetCamera.WorldToViewportPoint(candidate.transform.position);
                if (viewport.z <= 0f || viewport.x < padding || viewport.x > 1f - padding ||
                    viewport.y < padding || viewport.y > 1f - padding)
                {
                    continue;
                }

                bestDistanceSquared = distanceSquared;
                target = candidate;
            }

            return target != null;
        }

        /// <summary>
        /// 지정 반경 안에서 이미 선택된 대상을 제외한 가장 가까운 생존 적을 찾는다.
        /// 호출자가 제공한 고정 배열을 사용하므로 연쇄 공격 중 컬렉션 할당이 발생하지 않는다.
        /// </summary>
        public bool TryGetNearestExcluding(
            Vector2 origin,
            float radius,
            EnemyActor[] excluded,
            int excludedCount,
            out EnemyActor target)
        {
            target = null;
            var bestDistanceSquared = radius * radius;
            for (var index = _activeEnemies.Count - 1; index >= 0; index--)
            {
                var candidate = _activeEnemies[index];
                if (candidate == null || !candidate.IsAlive || !candidate.gameObject.activeInHierarchy)
                {
                    _activeEnemies.RemoveAt(index);
                    continue;
                }

                var isExcluded = false;
                for (var excludedIndex = 0; excludedIndex < excludedCount; excludedIndex++)
                {
                    if (excluded[excludedIndex] == candidate)
                    {
                        isExcluded = true;
                        break;
                    }
                }

                if (isExcluded)
                {
                    continue;
                }

                var distanceSquared = ((Vector2)candidate.transform.position - origin).sqrMagnitude;
                if (distanceSquared > bestDistanceSquared)
                {
                    continue;
                }

                bestDistanceSquared = distanceSquared;
                target = candidate;
            }

            return target != null;
        }

        /// <summary>반경 안의 생존 적을 호출자가 제공한 고정 배열에 채우고 개수를 반환한다.</summary>
        public int FillNearby(Vector2 origin, float radius, EnemyActor[] results)
        {
            var count = 0;
            var radiusSquared = radius * radius;
            for (var index = 0; index < _activeEnemies.Count && count < results.Length; index++)
            {
                var candidate = _activeEnemies[index];
                if (candidate == null || !candidate.IsAlive || !candidate.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (((Vector2)candidate.transform.position - origin).sqrMagnitude <= radiusSquared)
                {
                    results[count++] = candidate;
                }
            }

            return count;
        }
    }
}
