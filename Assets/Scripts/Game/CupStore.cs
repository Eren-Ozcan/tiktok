using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>Keeps tournaments on disk, so 80 matches can be spread over many streams.</summary>
    public static class CupStore
    {
        [Serializable]
        private sealed class Saved
        {
            public string[] contestants; // the indices in the state only mean something with this list
            public TournamentState state;
        }

        /// <summary>Tests write somewhere else.</summary>
        public static string Folder { get; set; }

        public static string PathOf(Cup cup) => Path.Combine(Folder ?? Path.Combine(Application.persistentDataPath, "Tournaments"), cup.name + ".json");

        /// <summary>The stored tournament, or null when there is none that fits. An unreadable file is set aside, not lost.</summary>
        public static Tournament Load(Cup cup)
        {
            string path = PathOf(cup);
            try
            {
                if (!File.Exists(path)) return null;
                var saved = JsonUtility.FromJson<Saved>(File.ReadAllText(path));
                if (saved?.contestants == null || !saved.contestants.SequenceEqual(Names(cup))) throw new ArgumentException("The contestants have changed.");
                return new Tournament(cup.contestants.Length, saved.state);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Tournament {path} cannot be continued: {ex.Message}");
                try { File.Copy(path, path + ".bad", true); }
                catch (Exception copy) { Debug.LogWarning(copy.Message); }
                return null;
            }
        }

        /// <summary>Writes a new file first, so a crash in the middle leaves the old one. The previous version stays as ".old".</summary>
        public static void Save(Cup cup, Tournament t)
        {
            string path = PathOf(cup), fresh = path + ".new";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(fresh, JsonUtility.ToJson(new Saved { contestants = Names(cup), state = t.State }, true));
                if (File.Exists(path)) File.Replace(fresh, path, path + ".old");
                else File.Move(fresh, path);
            }
            catch (Exception ex)
            {
                // The stream goes on; only the place in the tournament would be lost.
                Debug.LogWarning($"Tournament {path} was not saved: {ex.Message}");
            }
        }

        private static string[] Names(Cup cup) => cup.contestants.Select(c => c.name).ToArray();
    }
}
