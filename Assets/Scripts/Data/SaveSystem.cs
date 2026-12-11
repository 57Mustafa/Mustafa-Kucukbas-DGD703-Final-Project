using System;
using System.IO;
using UnityEngine;

namespace ScrollMatching
{
    /// <summary>
    /// Local persistence: one JSON file with a rolling backup, written atomically.
    /// Changes are flushed at most every couple of seconds (and on pause/quit) and then mirrored to the backend.
    /// </summary>
    public static class SaveSystem
    {
        public static SaveData Data { get; private set; }
        public static event Action OnLoaded;

        static string FilePath { get { return Path.Combine(Application.persistentDataPath, "save.json"); } }
        static bool dirty;
        static float lastFlush;

        public static void Load()
        {
            Data = TryRead(FilePath) ?? TryRead(FilePath + ".bak");
            if (Data == null)
            {
                Data = new SaveData();
                MigrateFromPlayerPrefs(Data);
            }
            if (string.IsNullOrEmpty(Data.playerId)) Data.playerId = Guid.NewGuid().ToString("N").Substring(0, 12);
            if (string.IsNullOrEmpty(Data.cloudKey)) Data.cloudKey = Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(Data.playerName)) Data.playerName = "Player" + UnityEngine.Random.Range(100, 999);
            if (Data.boosters == null || Data.boosters.Length < 4) Data.boosters = new[] { 2, 2, 2, 2 };
            OnLoaded?.Invoke();
        }

        static SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e) { Debug.LogWarning("Save read failed: " + e.Message); return null; }
        }

        // Older builds kept progress in PlayerPrefs.
        static void MigrateFromPlayerPrefs(SaveData d)
        {
            if (PlayerPrefs.HasKey("level")) d.level = Mathf.Max(1, PlayerPrefs.GetInt("level", 1));
            if (PlayerPrefs.HasKey("coins")) d.coins = PlayerPrefs.GetInt("coins", d.coins);
            d.totalStars = PlayerPrefs.GetInt("stars", 0);
            d.dailyLast = PlayerPrefs.GetString("daily_last", "");
            d.dailyStreak = PlayerPrefs.GetInt("daily_streak", 0);
            for (int i = 1; i <= 4; i++) if (PlayerPrefs.GetInt("tip" + i, 0) == 1) d.tipsSeen |= 1 << i;
        }

        public static void MarkDirty()
        {
            if (Data == null) return;
            Data.updatedUtc = DateTime.UtcNow.Ticks;
            dirty = true;
        }

        public static void Tick()
        {
            if (dirty && Time.unscaledTime - lastFlush > 2f) Flush(false);
        }

        public static void Flush(bool force)
        {
            if (Data == null || (!dirty && !force)) return;
            string json = JsonUtility.ToJson(Data);
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".bak", true);
                File.Copy(tmp, FilePath, true);
                File.Delete(tmp);
            }
            catch (Exception e) { Debug.LogWarning("Save write failed: " + e.Message); }
            dirty = false;
            lastFlush = Time.unscaledTime;
        }
    }
}
