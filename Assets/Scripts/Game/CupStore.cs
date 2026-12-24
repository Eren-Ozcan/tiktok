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

        private const string Previous = ".old", Damaged = ".bad";
        // Files that could not be read. Saving over one of them must not push it onto the good previous version.
        private static readonly System.Collections.Generic.HashSet<string> Unreadable = new System.Collections.Generic.HashSet<string>();

        /// <summary>
        /// The stored tournament, or null when there is none that fits. An unreadable file is set aside, and the version
        /// before it, which is one match older, takes its place.
        /// </summary>
        public static Tournament Load(Cup cup)
        {
            string path = PathOf(cup);
            if (TryRead(cup, path, out Tournament t)) return t;
            if (File.Exists(path))
            {
                Unreadable.Add(path);
                try { File.Copy(path, path + Damaged, true); }
                catch (Exception ex) { Debug.LogWarning(ex.Message); }
            }
            return TryRead(cup, path + Previous, out t) ? t : null;
        }

        private static bool TryRead(Cup cup, string path, out Tournament t)
        {
            t = null;
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    if (!File.Exists(path)) return false;
                    var saved = JsonUtility.FromJson<Saved>(File.ReadAllText(path));
                    if (saved?.contestants == null || !saved.contestants.SequenceEqual(Names(cup))) throw new ArgumentException("The contestants have changed.");
                    t = new Tournament(cup.contestants.Length, saved.state);
                    return true;
                }
                catch (IOException) when (attempt < 4)
                {
                    System.Threading.Thread.Sleep(50); // a virus scanner or a backup holds the file for a moment
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"Tournament {path} cannot be continued: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>Writes a new file first, so a crash in the middle leaves the old one. The previous version stays beside it.</summary>
        public static void Save(Cup cup, Tournament t)
        {
            string path = PathOf(cup), fresh = path + ".new";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(fresh, JsonUtility.ToJson(new Saved { contestants = Names(cup), state = t.State }, true));
                if (File.Exists(path)) File.Replace(fresh, path, Unreadable.Remove(path) ? null : path + Previous);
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
