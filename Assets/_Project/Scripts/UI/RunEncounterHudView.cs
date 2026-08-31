using Afterlight.Combat;
using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>런 타이머, 보스 체력과 최종 승패를 표시하는 UGUI 전용 뷰다.</summary>
    public sealed class RunEncounterHudView : MonoBehaviour
    {
        [SerializeField] private RunEncounterDirector _director;
        [SerializeField] private Text _timerText;
        [SerializeField] private GameObject _bossPanel;
        [SerializeField] private Slider _bossHealth;
        [SerializeField] private GameObject _resultPanel;
        [SerializeField] private Text _resultText;
        [SerializeField] private Text _resultStatsText;

        private EnemyActor _boss;

        private void OnEnable()
        {
            _director.TimeChanged += HandleTimeChanged;
            _director.BossSpawned += HandleBossSpawned;
            _director.RunFinished += HandleRunFinished;
            _bossPanel.SetActive(false);
            _resultPanel.SetActive(false);
        }

        private void OnDisable()
        {
            _director.TimeChanged -= HandleTimeChanged;
            _director.BossSpawned -= HandleBossSpawned;
            _director.RunFinished -= HandleRunFinished;
            if (_boss != null) _boss.HealthChanged -= HandleBossHealthChanged;
        }

        private void HandleTimeChanged(float elapsed)
        {
            var totalSeconds = Mathf.FloorToInt(elapsed);
            _timerText.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        }

        private void HandleBossSpawned(EnemyActor boss)
        {
            _boss = boss;
            _boss.HealthChanged += HandleBossHealthChanged;
            HandleBossHealthChanged(boss.CurrentHealth, boss.MaximumHealth);
            _bossPanel.SetActive(true);
        }

        private void HandleBossHealthChanged(float current, float maximum)
        {
            _bossHealth.maxValue = Mathf.Max(1f, maximum);
            _bossHealth.value = current;
        }

        private void HandleRunFinished(bool victory)
        {
            _bossPanel.SetActive(false);
            _resultText.text = GameLocalization.Text(
                victory ? "SYSTEM RESTORED\nVICTORY" : "CORE FAILURE\nRUN ENDED");
            var seconds = Mathf.FloorToInt(_director.ElapsedTime);
            _resultStatsText.text = GameLocalization.ResultStats(
                seconds, _director.DefeatedEnemies, _director.FinalLevel);
            _resultPanel.SetActive(true);
        }
    }
}
