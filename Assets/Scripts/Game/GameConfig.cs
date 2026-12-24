using UnityEngine;

namespace MaviKirmizi
{
    [CreateAssetMenu(menuName = "Mavi Kirmizi/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public GameRules rules = new GameRules();
        [Tooltip("The first theme is used when nobody can choose, as in tests.")]
        public Theme[] themes = new Theme[0];
        [Tooltip("Knockout tournaments, offered in the menu below the themes.")]
        public Cup[] cups = new Cup[0];
        public NameStyle nameStyle = NameStyle.Grouped;
        [Tooltip("Unlit sprite material; the stage has no 2D lights.")]
        public Material spriteMaterial;
        public SoundSet sounds;
        [Tooltip("Runs the game above ordinary programs, so a busy computer does not slow the stream down. Other programs may get slower.")]
        public bool raisePriority = true;
    }
}
