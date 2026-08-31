using System.Collections.Generic;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>펄스 니들 투사체를 미리 생성하고 재사용하는 전용 풀이다.</summary>
    public sealed class ProjectilePool : MonoBehaviour, IObjectPool<ProjectileActor>
    {
        [SerializeField] private ProjectileActor _prefab;
        [SerializeField, Min(1)] private int _prewarmCount = 48;
        [SerializeField, Min(1)] private int _hardLimit = 256;

        private readonly Stack<ProjectileActor> _available = new();
        private int _createdCount;
        public int CreatedCount => _createdCount;
        public int ActiveCount => _createdCount - _available.Count;
        public int HardLimit => _hardLimit;

        private void Awake()
        {
            for (var index = 0; index < _prewarmCount; index++)
            {
                _available.Push(CreateInstance());
            }
        }

        /// <inheritdoc />
        public ProjectileActor Rent()
        {
            var instance = _available.Count > 0
                ? _available.Pop()
                : _createdCount < _hardLimit ? CreateInstance() : null;

            if (instance == null)
            {
                return null;
            }

            instance.gameObject.SetActive(true);
            instance.OnRent();
            return instance;
        }

        /// <inheritdoc />
        public void Return(ProjectileActor instance)
        {
            if (instance == null || !instance.gameObject.activeSelf)
            {
                return;
            }

            instance.OnReturn();
            instance.gameObject.SetActive(false);
            instance.transform.SetParent(transform, false);
            _available.Push(instance);
        }

        private ProjectileActor CreateInstance()
        {
            var instance = Instantiate(_prefab, transform);
            instance.name = $"Projectile_{_createdCount:000}";
            instance.gameObject.SetActive(false);
            _createdCount++;
            return instance;
        }
    }
}
