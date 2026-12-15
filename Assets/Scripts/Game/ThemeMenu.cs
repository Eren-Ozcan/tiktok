using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>The streamer picks the theme here. Open at the start; M shows or hides it later.</summary>
    [RequireComponent(typeof(BattleRunner))]
    public sealed class ThemeMenu : MonoBehaviour
    {
        private BattleRunner _runner;
        private bool _visible;

        private void Awake() => _runner = GetComponent<BattleRunner>();

        private void OnGUI()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.M)
            {
                _visible = !_visible;
                Event.current.Use();
            }
            if (_runner.Started && !_visible) return;

            float scale = Mathf.Max(0.5f, Screen.height / 1100f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            // Beside the test panel, which takes the left edge.
            GUILayout.BeginArea(new Rect(226, 8, 300, 90 + _runner.Themes.Count * 40), GUI.skin.box);
            GUILayout.Label(!_runner.Started ? "Tema seç, savaş başlasın"
                : _runner.PendingTheme != null ? "Raund bitince: " + _runner.PendingTheme.title
                : "Şu anki tema: " + _runner.Theme.title);
            foreach (Theme theme in _runner.Themes)
            {
                Color old = GUI.backgroundColor;
                if (_runner.Started && theme == (_runner.PendingTheme != null ? _runner.PendingTheme : _runner.Theme)) GUI.backgroundColor = Color.green;
                if (GUILayout.Button(theme.title, GUILayout.Height(34)))
                {
                    _runner.SelectTheme(theme);
                    _visible = false;
                }
                GUI.backgroundColor = old;
            }
            if (_runner.Started) GUILayout.Label("M: menüyü gizle / göster");
            GUILayout.EndArea();
        }
    }
}
