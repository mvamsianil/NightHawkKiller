using System;
using System.IO;
using System.Text;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>
    /// Keeps progress in one file. A save is written beside the old one and then swapped in, and the old
    /// one is kept as a backup, so a crash at any moment leaves a readable file.
    /// </summary>
    public static class SaveStore
    {
        /// <summary>Tests point this somewhere else, away from the player's real progress.</summary>
        public static string Folder { get; set; }

        private static string Main => Path.Combine(Folder ?? Application.persistentDataPath, "progress.json");
        private static string Backup => Main + ".bak";

        public static GameProgress Load()
        {
            GameProgress progress = Read(Main) ?? Read(Backup) ?? new GameProgress();
            progress.Repair();
            return progress;
        }

        public static void Save(GameProgress progress)
        {
            try
            {
                string temporary = Main + ".tmp";
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(progress));
                using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (File.Exists(Main))
                {
                    File.Delete(Backup);
                    File.Move(Main, Backup);
                }
                File.Move(temporary, Main);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                // A full disk must not stop the game. The previous save is still there.
                Debug.LogWarning("[Save] " + problem.Message);
            }
        }

        private static GameProgress Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var progress = JsonUtility.FromJson<GameProgress>(File.ReadAllText(path));
                return progress != null && progress.version >= 1 && progress.version <= GameProgress.CurrentVersion ? progress : null;
            }
            catch (Exception problem) when (problem is IOException || problem is ArgumentException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Save] Unreadable " + Path.GetFileName(path) + ": " + problem.Message);
                return null;
            }
        }
    }
}
