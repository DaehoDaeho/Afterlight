using System;
using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>플레이어의 경험치, 레벨과 연속 레벨업 대기 횟수를 관리한다.</summary>
    public sealed class PlayerProgression : MonoBehaviour, IExperienceReceiver
    {
        private int _currentExperience;
        private int _requiredExperience;

        public event Action<int, int, int> ProgressChanged;
        public event Action<int> LevelGained;

        public int Level { get; private set; } = 1;
        public int CurrentExperience => _currentExperience;
        public int RequiredExperience => _requiredExperience;

        private void Awake() => _requiredExperience = CalculateRequiredExperience(Level);

        private void Start() =>
            ProgressChanged?.Invoke(Level, _currentExperience, _requiredExperience);

        /// <summary>셀의 경험치를 더하고 필요하면 여러 레벨을 순차적으로 올린다.</summary>
        public void ReceiveExperience(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            _currentExperience += amount;
            while (_currentExperience >= _requiredExperience)
            {
                _currentExperience -= _requiredExperience;
                Level++;
                _requiredExperience = CalculateRequiredExperience(Level);
                LevelGained?.Invoke(Level);
            }

            ProgressChanged?.Invoke(Level, _currentExperience, _requiredExperience);
        }

        /// <summary>기획식 XP(L) = round(5 + 2.2L + 0.38L²)를 계산한다.</summary>
        public static int CalculateRequiredExperience(int level)
        {
            var safeLevel = Mathf.Max(1, level);
            return Mathf.RoundToInt(5f + 2.2f * safeLevel + 0.38f * safeLevel * safeLevel);
        }
    }
}
