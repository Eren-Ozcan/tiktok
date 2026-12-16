using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>Buttons for trying the game without a stream. H shows or hides it; a build starts with it hidden.</summary>
    [RequireComponent(typeof(BattleRunner))]
    public sealed class TestPanel : MonoBehaviour
    {
        private static readonly (UnitKind kind, int coins, int count)[] Gifts =
        {
            (UnitKind.Soldier, 1, 1), (UnitKind.Soldier, 1, 10), (UnitKind.Archer, 5, 1), (UnitKind.Knight, 20, 1), (UnitKind.Giant, 100, 1)
        };

        private BattleRunner _runner;
        private bool _visible;

        private void Awake()
        {
            _runner = GetComponent<BattleRunner>();
            _visible = Application.isEditor && !Application.isBatchMode;
        }

        private void OnGUI()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.H)
            {
                _visible = !_visible;
                Event.current.Use();
            }
            if (!_visible) return;

            float scale = Mathf.Max(0.5f, Screen.height / 1100f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUILayout.BeginArea(new Rect(8, 8, 210, 620), GUI.skin.box);
            foreach (ILiveEventSource s in _runner.Sources) GUILayout.Label(s.Status);
            TeamButtons(Team.Blue);
            TeamButtons(Team.Red);
            GUILayout.Label("Test");
            if (GUILayout.Button(_runner.Fake.Status)) _runner.Fake.AudienceOn = !_runner.Fake.AudienceOn;
            foreach (Team t in new[] { Team.Blue, Team.Red })
                if (GUILayout.Button(_runner.Match.Sides[t].Name + " kazansın") && !_runner.Match.InIntermission) _runner.Match.Battle.GiveUp(Teams.Other(t));
            if (GUILayout.Button("Raundu yeniden başlat")) _runner.Match.RestartRound();
            GUILayout.Label("H: panel, M: tema menüsü");
            GUILayout.EndArea();
        }

        private void TeamButtons(Team team)
        {
            Side side = _runner.Match.Sides[team];
            string title = side.Name, user = "test_" + team, comment = side.MainWord;
            GUILayout.Label(title);
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = Color.Lerp(Palette.Of(team), Color.white, 0.3f);
            string nickname = "Test " + title;
            if (GUILayout.Button("Yorum: " + comment)) _runner.Fake.Push(LiveEvent.Chat(user, nickname, comment));
            foreach ((UnitKind kind, int coins, int count) in Gifts)
            {
                string label = $"{coins} jeton{(count > 1 ? " x" + count : "")}: {side.UnitName(kind)}";
                if (!GUILayout.Button(label)) continue;
                if (!_runner.Match.TryGetTeam(user, out _)) _runner.Fake.Push(LiveEvent.Chat(user, nickname, comment));
                _runner.Fake.Push(LiveEvent.Gift(user, nickname, coins + " jeton", coins, count));
            }
            if (GUILayout.Button("100 beğeni")) _runner.Fake.Push(LiveEvent.Like(user, nickname, 100));
            GUI.backgroundColor = old;
        }
    }
}
