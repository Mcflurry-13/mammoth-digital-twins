using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Mammoth.EditorTools
{
    public static class MammothLeaderboardReset
    {
        [MenuItem("Mammoth/Designed UI/Clear local playtest leaderboard")]
        public static void Clear()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before clearing records.");
            const string key = "mammoth.besttimes.v1";
            string folder = Path.GetFullPath("../../work/leaderboard-backups");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt"), PlayerPrefs.GetString(key, ""));
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            if (PlayerPrefs.HasKey(key)) throw new Exception("Leaderboard reset failed");
            Debug.Log("LEADERBOARD_RESET_OK: no saved runs. Other preferences unchanged.");
        }
    }
}
