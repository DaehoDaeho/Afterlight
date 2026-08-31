using System;
using System.IO;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>완료된 런 리포트를 저장하는 저장소 계약이다.</summary>
    public interface IRunTelemetryRepository
    {
        string Save(RunTelemetryReport report);
    }

    /// <summary>
    /// 각 런을 독립 JSON 파일로 저장한다. 임시 파일을 먼저 생성한 뒤 이동하여
    /// 앱 종료 시 불완전한 리포트가 정상 파일로 남을 가능성을 낮춘다.
    /// </summary>
    public sealed class JsonRunTelemetryRepository : IRunTelemetryRepository
    {
        private readonly string _directoryPath;

        public JsonRunTelemetryRepository(string directoryPath)
        {
            _directoryPath = directoryPath ?? throw new ArgumentNullException(nameof(directoryPath));
        }

        public string Save(RunTelemetryReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            Directory.CreateDirectory(_directoryPath);
            var safeSessionId = string.IsNullOrWhiteSpace(report.SessionId)
                ? Guid.NewGuid().ToString("N")
                : report.SessionId;
            var filePath = Path.Combine(_directoryPath, $"run-{safeSessionId}.json");
            var temporaryPath = filePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(report, true));
            if (File.Exists(filePath)) File.Delete(filePath);
            File.Move(temporaryPath, filePath);
            return filePath;
        }
    }
}
