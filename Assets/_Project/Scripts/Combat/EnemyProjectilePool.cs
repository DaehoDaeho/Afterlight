using System.Collections.Generic;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>원거리 적 탄환을 사전 생성하고 화면 내 하드 상한을 보장한다.</summary>
    public sealed class EnemyProjectilePool : MonoBehaviour, IObjectPool<EnemyProjectileActor>
    {
        [SerializeField] private EnemyProjectileActor _prefab;
        [SerializeField, Min(1)] private int _prewarmCount = 32;
        [SerializeField, Min(1)] private int _hardLimit = 120;

        private readonly Stack<EnemyProjectileActor> _available = new();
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

        public EnemyProjectileActor Rent()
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

        public void Return(EnemyProjectileActor instance)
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

        private EnemyProjectileActor CreateInstance()
        {
            var instance = Instantiate(_prefab, transform);
            instance.name = $"EnemyProjectile_{_createdCount:000}";
            instance.gameObject.SetActive(false);
            _createdCount++;
            return instance;
        }
    }
}
