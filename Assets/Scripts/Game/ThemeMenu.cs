using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>The streamer picks the theme here. Open at the start; M shows or hides it later.</summary>
    [RequireComponent(typeof(BattleRunner))]
    public sealed class ThemeMenu : MonoBehaviour
    {
        private BattleRunner _runner;
        private bool _visible, _askDraw;
        private Vector2 _scroll;

        private void Awake() => _runner = GetComponent<BattleRunner>();

        private void OnGUI()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.M)
            {
                _visible = !_visible;
                Event.current.Use();
            }
            if (_runner.Started && !_visible)
            {
                _askDraw = false; // the second click must follow the first
                return;
            }

            float scale = Mathf.Max(0.5f, Screen.height / 1100f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            // Beside the test panel, which takes the left edge.
            GUILayout.BeginArea(new Rect(226, 8, 300, 150 + (_runner.Themes.Count + _runner.Cups.Count) * 40 + (_runner.Cup != null ? 300 : 0)), GUI.skin.box);
            GUILayout.Label(!_runner.Started ? "Tema seç, savaş başlasın"
                : _runner.PendingTheme != null ? "Raund bitince: " + _runner.PendingTheme.title
                : _runner.PendingCup != null ? "Raund bitince: " + _runner.PendingCup.title
                : _runner.Cup != null ? "Şu an: " + _runner.Cup.title
                : "Şu anki tema: " + _runner.Theme.title);
            foreach (Theme theme in _runner.Themes)
            {
                Color old = GUI.backgroundColor;
                if (_runner.Started && _runner.PendingCup == null && theme == (_runner.PendingTheme != null ? _runner.PendingTheme : _runner.Theme)) GUI.backgroundColor = Color.green;
                if (GUILayout.Button(theme.title, GUILayout.Height(34)))
                {
                    _runner.SelectTheme(theme);
                    _visible = false;
                }
                GUI.backgroundColor = old;
            }
            foreach (Cup cup in _runner.Cups)
            {
                Color old = GUI.backgroundColor;
                if (_runner.Started && _runner.PendingTheme == null && cup == (_runner.PendingCup != null ? _runner.PendingCup : _runner.Cup)) GUI.backgroundColor = Color.green;
                if (GUILayout.Button(cup.title, GUILayout.Height(34)))
                {
                    _runner.SelectCup(cup);
                    _visible = false;
                }
                GUI.backgroundColor = old;
            }
            if (_runner.Cup != null) Table();
            GUILayout.Label($"Ses: %{Mathf.RoundToInt(_runner.Sounds.Volume * 100f)}");
            _runner.Sounds.Volume = GUILayout.HorizontalSlider(_runner.Sounds.Volume, 0f, 1f);
            if (_runner.Started) GUILayout.Label("M: menüyü gizle / göster");
            GUILayout.EndArea();
        }

        private void Table()
        {
            Tournament t = _runner.Tournament;
            GUILayout.Label($"{t.StageName}: {t.MatchInStage}. maç / {t.MatchesInStage}");
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(210));
            foreach ((Pairing pair, int winner) in t.Stage())
            {
                string bottom = _runner.Cup.contestants[pair.Bottom].name, top = _runner.Cup.contestants[pair.Top].name;
                GUILayout.Label(winner < 0 ? $"{bottom} - {top}" : $"{bottom} - {top}: {_runner.Cup.contestants[winner].name}");
            }
            GUILayout.EndScrollView();
            // Asked twice, because the results so far are lost.
            if (GUILayout.Button(_askDraw ? "Emin misin? Sonuçlar silinir" : "Yeni kura çek"))
            {
                if (_askDraw) _runner.DrawAgain();
                _askDraw = !_askDraw;
            }
        }
    }
}
