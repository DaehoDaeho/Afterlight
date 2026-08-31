using System.Text;
using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>누적 기록, 업적 해금과 발견한 적 도감을 표시하는 MainMenu UGUI 뷰다.</summary>
    public sealed class MetaProgressionView : MonoBehaviour
    {
        private static readonly string[] EnemyNames =
        {
            "SCRAP CRAWLER", "RUST RUNNER", "SHIELD HUSK", "SPARK SPITTER",
            "PATCH NODE", "OVERCLOCK HUSK", "ROOT NETWORK CORE"
        };

        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Text _recordsText;
        [SerializeField] private Text _achievementsText;
        [SerializeField] private Text _bestiaryText;

        private void OnEnable()
        {
            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
            _panel.SetActive(false);
        }

        private void OnDisable()
        {
            _openButton.onClick.RemoveListener(Open);
            _closeButton.onClick.RemoveListener(Close);
        }

        /// <summary>저장 서비스에서 최신 누적 데이터를 읽어 메타 패널을 연다.</summary>
        public void Open()
        {
            var service = GamePersistenceController.Instance;
            if (service == null) return;
            var profile = service.Data.Profile;
            var seconds = Mathf.FloorToInt(profile.BestSurvivalSeconds);
            _recordsText.text =
                $"RUNS  {profile.TotalRuns}     VICTORIES  {profile.Victories}\n" +
                $"TOTAL KILLS  {profile.TotalEnemiesDefeated}\n" +
                $"BEST TIME  {seconds / 60:00}:{seconds % 60:00}     BEST LEVEL  {profile.BestLevel}";
            _achievementsText.text = BuildAchievements(profile.AchievementMask);
            _bestiaryText.text = BuildBestiary(profile.DiscoveredEnemyMask);
            _panel.SetActive(true);
            _panel.transform.parent.SetAsLastSibling();
            _closeButton.Select();
        }

        public void Close() => _panel.SetActive(false);

        private static string BuildAchievements(int mask)
        {
            var builder = new StringBuilder("ACHIEVEMENTS\n");
            AppendAchievement(builder, mask, MetaAchievement.FirstRun, "BOOT SEQUENCE", "Complete one run");
            AppendAchievement(builder, mask, MetaAchievement.Survivor, "STILL ONLINE", "Survive 5 minutes");
            AppendAchievement(builder, mask, MetaAchievement.Hunter, "CLEANUP PROTOCOL", "Defeat 100 enemies");
            AppendAchievement(builder, mask, MetaAchievement.EliteBreaker, "OVERCLOCKED", "Defeat the elite");
            AppendAchievement(builder, mask, MetaAchievement.NetworkRestored, "AFTERLIGHT", "Restore the network");
            return builder.ToString();
        }

        private static void AppendAchievement(
            StringBuilder builder, int mask, MetaAchievement flag, string title, string condition)
        {
            var unlocked = (mask & (int)flag) != 0;
            builder.Append(unlocked ? "[UNLOCKED] " : "[LOCKED]   ")
                .Append(title).Append(" - ").Append(condition).Append('\n');
        }

        private static string BuildBestiary(int mask)
        {
            var builder = new StringBuilder("DISCOVERED HOSTILES\n");
            for (var index = 0; index < EnemyNames.Length; index++)
            {
                var discovered = (mask & (1 << index)) != 0;
                builder.Append(discovered ? "[DATA]     " : "[UNKNOWN]  ")
                    .Append(discovered ? EnemyNames[index] : "UNKNOWN SIGNAL")
                    .Append('\n');
            }
            return builder.ToString();
        }
    }
}
