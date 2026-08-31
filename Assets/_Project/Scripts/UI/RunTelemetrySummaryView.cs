using System.Linq;
using System.Text;
using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>개발 환경에서만 완료된 런의 핵심 밸런스 지표와 경고를 UGUI로 표시한다.</summary>
    public sealed class RunTelemetrySummaryView : MonoBehaviour
    {
        [SerializeField] private RunTelemetryRecorder _recorder;
        [SerializeField] private Text _summaryText;
        [SerializeField] private bool _visibleInDevelopment;

        private void Awake()
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            gameObject.SetActive(false);
#endif
        }

        private void OnEnable()
        {
            if (_recorder != null) _recorder.ReportCompleted += Show;
            if (_summaryText != null) _summaryText.enabled = false;
            if (_recorder != null && _recorder.HasCompletedReport)
            {
                Show(_recorder.CurrentReport);
            }
        }

        private void OnDisable()
        {
            if (_recorder != null) _recorder.ReportCompleted -= Show;
        }

        private void Show(RunTelemetryReport report)
        {
            if (_summaryText == null || report == null || !_visibleInDevelopment) return;
            _summaryText.text = RunTelemetrySummaryFormatter.Format(report);
            _summaryText.enabled = true;
        }
    }

    /// <summary>런 리포트를 개발자용 짧은 텍스트로 변환하는 표현 정책이다.</summary>
    public static class RunTelemetrySummaryFormatter
    {
        /// <summary>작은 세로 화면에서도 읽을 수 있도록 핵심 값과 우선 경고만 구성한다.</summary>
        public static string Format(RunTelemetryReport report)
        {
            if (report == null) return string.Empty;
            var levelAtThirty = RunTelemetryAnalyzer.FindLevelAtTime(report.LevelTimeline, 30f);
            var unlocks = report.UpgradeTimeline == null
                ? new string[0]
                : report.UpgradeTimeline
                    .Where(entry => entry != null && entry.Rank == 1 && entry.Kind.EndsWith("Unlock"))
                    .Select(entry => entry.Kind.Replace("Unlock", string.Empty).ToUpperInvariant())
                    .Distinct()
                    .ToArray();
            var builder = new StringBuilder()
                .Append("DEV  LV30 ").Append(levelAtThirty)
                .Append("  DAMAGE ").Append(report.DamageTaken.ToString("F0"))
                .Append("  WEAPONS ").Append(unlocks.Length > 0 ? string.Join("/", unlocks) : "PULSE")
                .AppendLine();

            if (levelAtThirty < 2) builder.Append("[WARN] EARLY GROWTH LOW  ");
            if (report.Duration < 330f) builder.Append("[WARN] ELITE NOT REACHED  ");
            else if (report.Duration >= 420f && !report.Victory) builder.Append("[CHECK] BOSS RUN FAILED  ");
            if (report.DamageTaken >= 80f) builder.Append("[WARN] HIGH DAMAGE  ");
            if (builder[builder.Length - 1] == '\n') builder.Append("BALANCE FLAGS: NONE");
            return builder.ToString().TrimEnd();
        }
    }
}
