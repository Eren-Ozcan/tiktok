using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>The sounds of the game. Written by Tools/Sounds/make.py, so all of them are our own.</summary>
    [CreateAssetMenu(menuName = "Mavi Kirmizi/Sound Set")]
    public sealed class SoundSet : ScriptableObject
    {
        public AudioClip sword, arrow, appear, fall, giant, castle, alarm, start, win, draw, join;
    }
}
