using System;
using System.IO;
using FleetDuel.Application;
using UnityEngine;

namespace FleetDuel.Infrastructure
{
    /// <summary>Bot-mode statistics in a local JSON file (GAME_DESIGN.md §7).</summary>
    public sealed class StatisticsService
    {
        private readonly string _path;

        public StatisticsService()
        {
            _path = Path.Combine(UnityEngine.Application.persistentDataPath, "statistics.json");
            Current = Load();
        }

        public PlayerStatistics Current { get; private set; }

        public void RecordBotMatch(MatchView view)
        {
            Current.Bot.Record(view);
            Save();
        }

        public void RecordOnlineMatch(MatchView view)
        {
            Current.Online.Record(view);
            Save();
        }

        public void Reset()
        {
            Current = new PlayerStatistics();
            Save();
        }

        private PlayerStatistics Load()
        {
            try
            {
                if (File.Exists(_path))
                {
                    return JsonUtility.FromJson<PlayerStatistics>(File.ReadAllText(_path)) ?? new PlayerStatistics();
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Statistics] Could not read {_path}, starting fresh. {exception.Message}");
            }

            return new PlayerStatistics();
        }

        private void Save()
        {
            try
            {
                // Write to a temp file first so a crash mid-write cannot corrupt the saved statistics.
                string temp = _path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(Current));
                if (File.Exists(_path))
                {
                    File.Delete(_path);
                }

                File.Move(temp, _path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Statistics] Could not save statistics. {exception.Message}");
            }
        }
    }
}
