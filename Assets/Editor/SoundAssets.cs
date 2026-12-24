using UnityEditor;
using UnityEngine;

namespace MaviKirmizi.EditorTools
{
    /// <summary>Links the sounds of Assets/Audio to the config. Fields that already hold a sound are left alone.</summary>
    internal static class SoundAssets
    {
        private const string Path = "Assets/Settings/Sounds.asset";

        public static void AddMissing(GameConfig config)
        {
            var set = AssetDatabase.LoadAssetAtPath<SoundSet>(Path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SoundSet>();
                AssetDatabase.CreateAsset(set, Path);
            }
            Find(ref set.sword, "sword");
            Find(ref set.arrow, "arrow");
            Find(ref set.appear, "appear");
            Find(ref set.fall, "fall");
            Find(ref set.giant, "giant");
            Find(ref set.castle, "castle");
            Find(ref set.alarm, "alarm");
            Find(ref set.start, "start");
            Find(ref set.win, "win");
            Find(ref set.draw, "draw");
            Find(ref set.join, "join");
            EditorUtility.SetDirty(set);
            if (config.sounds == null) config.sounds = set;
            EditorUtility.SetDirty(config);
        }

        private static void Find(ref AudioClip field, string name)
        {
            if (field == null) field = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + name + ".wav");
        }
    }
}
