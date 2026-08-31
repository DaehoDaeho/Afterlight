using System;
using System.IO;
using UnityEngine;

namespace Afterlight.Gameplay
{
    /// <summary>저장 데이터의 읽기와 쓰기를 추상화한다.</summary>
    public interface IGameSaveRepository
    {
        GameSaveData Load();
        void Save(GameSaveData data);
    }

    /// <summary>
    /// persistentDataPath에 JSON을 저장한다. 임시 파일을 먼저 작성한 후 교체하여
    /// 저장 도중 앱이 종료되어도 기존 파일이 손상될 가능성을 낮춘다.
    /// </summary>
    public sealed class JsonGameSaveRepository : IGameSaveRepository
    {
        private readonly string _filePath;

        public JsonGameSaveRepository(string filePath)
        {
            _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        }

        public GameSaveData Load()
        {
            try
            {
                if (!File.Exists(_filePath)) return CreateDefault();
                var data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(_filePath));
                if (data == null) return CreateDefault();
                data.Sanitize();
                return data;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Save data could not be loaded; defaults will be used. {exception.Message}");
                return CreateDefault();
            }
        }

        public void Save(GameSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            data.Sanitize();
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var temporaryPath = _filePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
            if (File.Exists(_filePath)) File.Delete(_filePath);
            File.Move(temporaryPath, _filePath);
        }

        private static GameSaveData CreateDefault()
        {
            var data = new GameSaveData();
            data.Sanitize();
            return data;
        }
    }
}
