using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>Ground, castles, scores, clock, how to join, the row above the chat and the result banner.</summary>
    public sealed class Hud
    {
        private readonly Match _match;
        private readonly GameRules _rules;
        private readonly Material _material;
        private readonly Transform _root;
        private readonly SpriteRenderer[] _bars = new SpriteRenderer[Teams.Count];
        private readonly TextMeshPro[] _health = new TextMeshPro[Teams.Count];
        private readonly TextMeshPro[] _wins = new TextMeshPro[Teams.Count];
        private readonly TextMeshPro[] _stand = new TextMeshPro[Teams.Count];
        private readonly TextMeshPro[] _boost = new TextMeshPro[Teams.Count];
        private readonly TextMeshPro[] _waiting = new TextMeshPro[Teams.Count];
        private readonly TextMeshPro[] _sideNames = new TextMeshPro[Teams.Count], _castleNames = new TextMeshPro[Teams.Count];
        private readonly List<SpriteRenderer>[] _mainParts = { new List<SpriteRenderer>(), new List<SpriteRenderer>() };
        private readonly List<SpriteRenderer>[] _placeholderCastle = { new List<SpriteRenderer>(), new List<SpriteRenderer>() };
        private readonly SpriteRenderer[] _walls = new SpriteRenderer[Teams.Count], _castlePictures = new SpriteRenderer[Teams.Count];
        private readonly SpriteRenderer _background;
        private readonly TextMeshPro _clock, _howToJoin;
        private readonly GuideRow _guide;
        private readonly ResultScreen _result;
        private Theme _theme;
        private bool _nextSides; // the castles already belong to the next match, which starts at full health
        private const float BlueNameX = 236f; // clear of TikTok's treasure box on the left corner
        private readonly SpriteRenderer[] _scorePlates = new SpriteRenderer[Teams.Count];
        private readonly Effects _effects;

        // Likes: the name of whoever repairs a castle shows on its health bar, away from the names of the units.
        private const float LikeSeconds = 1.3f;
        private const int MaxWaitingLikes = 12;
        private static readonly float[] LikePlaces = { 160f, 355f, 715f };
        private readonly TextMeshPro[,] _likeTexts = new TextMeshPro[Teams.Count, 3];
        private readonly float[,] _likeAge = new float[Teams.Count, 3];
        private readonly List<(string Name, int Likes)>[] _likes = { new List<(string, int)>(), new List<(string, int)>() };
        private readonly float[] _likeTimer = new float[Teams.Count];

        // Castles: shake and smoke.
        private readonly float[] _lastHealth = new float[Teams.Count], _shake = new float[Teams.Count], _smokeTimer = new float[Teams.Count];
        private readonly Vector3[] _castleHome = new Vector3[Teams.Count];

        // Entrance of a giant.
        private const float EntranceSeconds = 1.8f, EntranceY = 610f;
        private const int MaxEntrances = 4;
        private readonly Queue<(string Owner, Team Team, int Size)> _entrances = new Queue<(string, Team, int)>(); // units are reused after they fall
        private readonly GameObject _entrance;
        private readonly SpriteRenderer _entrancePlate;
        private readonly TextMeshPro _entranceName, _entranceUnit;
        private float _entranceAge = EntranceSeconds, _confettiLeft;
        private Color _confetti;

        public Hud(Transform root, Material material, Match match, GameRules rules, Effects effects)
        {
            _effects = effects;
            _root = root;
            _material = material;
            _match = match;
            _rules = rules;

            Stage.Box(root, material, "Ground", 0, 0, 1080, 1920, Palette.Hex(0x5d8f4b), Stage.Ground);
            for (int i = 0; i < 16; i += 2)
                Stage.Box(root, material, "Stripe", 0, i * 120, 1080, 120, Palette.Hex(0x669a53), Stage.Ground + 1);
            Stage.Box(root, material, "Middle line", 0, (Stage.RedCastleY + Stage.BlueCastleY) / 2f - 3f, 1080, 6, new Color(1, 1, 1, 0.18f), Stage.Ground + 2);

            _background = Stage.Sprite(root, material, "Background picture", null, Stage.Ground + 3);
            BuildCastle(Team.Red);
            BuildCastle(Team.Blue);
            for (int i = 0; i < Teams.Count; i++)
            {
                Stage.Panel(root, material, "Score frame", i == 0 ? 20 : 660, 132, 400, 70, new Color(1f, 1f, 1f, 0.9f), Stage.Hud - 2);
                _scorePlates[i] = Stage.Panel(root, material, "Score plate", i == 0 ? 24 : 664, 136, 392, 62, Color.white, Stage.Hud - 1);
            }
            Stage.Panel(root, material, "Clock plate", 445, 132, 190, 70, new Color(0.07f, 0.08f, 0.11f, 0.85f), Stage.Hud - 1);
            _wins[0] = Stage.Text(root, "Blue wins", 378, 167, 50, Color.white, Stage.Hud);
            _wins[1] = Stage.Text(root, "Red wins", 702, 167, 50, Color.white, Stage.Hud);
            _sideNames[0] = Stage.Text(root, "Blue name", BlueNameX, 167, 40, Color.white, Stage.Hud);
            _sideNames[1] = Stage.Text(root, "Red name", Stage.Width - BlueNameX, 167, 40, Color.white, Stage.Hud);
            _clock = Stage.Text(root, "Clock", 540, 167, 54, Color.white, Stage.Hud);
            _howToJoin = Stage.Text(root, "How to join", 540, 235, 38, Palette.Hex(0xffe9a8), Stage.Hud);
            _guide = new GuideRow(root, material, match, rules);

            _entrance = new GameObject("Entrance");
            _entrance.transform.SetParent(root, false);
            Vector3 middle = Stage.ToWorld(540, EntranceY);
            _entrance.transform.localPosition = middle;
            _entrancePlate = Stage.Panel(_entrance.transform, material, "Plate", 90, EntranceY - 70f, 900, 140, Color.white, Stage.Overlay - 4);
            _entranceName = Stage.Text(_entrance.transform, "Name", 540, EntranceY - 26f, 60, Color.white, Stage.Overlay - 3);
            _entranceUnit = Stage.Text(_entrance.transform, "Unit", 540, EntranceY + 34f, 40, Palette.Hex(0xffe27a), Stage.Overlay - 3);
            foreach (Transform child in _entrance.transform) child.localPosition -= middle;
            _entrance.SetActive(false);
            match.Battle.Spawned += OnSpawned;
            match.Battle.Cleared += _entrances.Clear;

            _result = new ResultScreen(root, material, match);

            match.Liked += OnLiked;
            match.RoundEnded += OnRoundEnded;
        }

        /// <summary>Repaints everything that belongs to a side. The match must already have the sides of the theme.</summary>
        public void ApplyTheme(Theme theme)
        {
            foreach (Team t in new[] { Team.Blue, Team.Red })
            {
                int i = (int)t;
                foreach (SpriteRenderer part in _mainParts[i]) part.color = Palette.Of(t);
                _walls[i].color = Palette.TeamDark[i];
                _scorePlates[i].color = Color.Lerp(Palette.Of(t), Color.black, 0.18f);
                Fit(_sideNames[i], _match.Sides[t].UpperName, 40, 220);
                Fit(_castleNames[i], _match.Sides[t].UpperName, 36, 168);

                Sprite castle = theme.Look(t).castle;
                foreach (SpriteRenderer part in _placeholderCastle[i]) part.enabled = castle == null;
                Fill(_castlePictures[i], castle, 960, 155);
            }
            Fill(_background, theme.background, Stage.Width, Stage.Height);
            // A legal notice has to stay in sight, and this is the only line that never changes and is never covered.
            string join = $"Yoruma \"{_match.Sides[Team.Blue].MainWord}\" veya \"{_match.Sides[Team.Red].MainWord}\" yaz, katıl";
            Fit(_howToJoin, string.IsNullOrEmpty(theme.notice) ? join : join + "  •  " + theme.notice, 38, 1040);
            _guide.ApplyTheme(theme);
            foreach (List<(string, int)> waiting in _likes) waiting.Clear();
            _theme = theme;
            _nextSides = _match.InIntermission;
            // During the break the screen still names the old winner, so say who fights next.
            if (_match.InIntermission) _result.SetNext($"Sıradaki: {_match.Sides[Team.Blue].UpperName} - {_match.Sides[Team.Red].UpperName}");
        }

        private static void Fill(SpriteRenderer r, Sprite picture, float width, float height)
        {
            r.sprite = picture;
            r.enabled = picture != null;
            if (picture != null) r.transform.localScale = new Vector3(width / Stage.PixelsPerUnit / picture.bounds.size.x, height / Stage.PixelsPerUnit / picture.bounds.size.y, 1f);
        }

        // Side names differ a lot in length, so long ones shrink instead of leaving their place.
        internal static void Fit(TextMeshPro t, string text, float size, float width)
        {
            t.text = text;
            t.fontSize = size / 10f;
            float wide = t.GetPreferredValues(text).x * Stage.PixelsPerUnit;
            if (wide > width) t.fontSize *= width / wide;
        }

        private void OnRoundEnded(RoundResult result)
        {
            bool draw = result == RoundResult.Draw;
            Team winner = result == RoundResult.RedWins ? Team.Red : Team.Blue;
            _result.ShowResult(result, _theme);
            _nextSides = false;
            _confetti = draw ? Color.white : Palette.Of(winner); // the theme may change right after this
            _confettiLeft = 5f;
        }

        /// <summary>Replaces the title of the result, for a tournament.</summary>
        public void ShowWinner(string title) => _result.SetTitle(title);

        /// <summary>A line above the countdown until the next round.</summary>
        public void ShowNext(string line) => _result.SetNext(line);

        /// <summary>The table of a tournament for the end of the break; null hides it.</summary>
        public void ShowTable(Cup cup, Tournament tournament) => _result.SetTable(cup, tournament);

        public void Sync(float dt)
        {
            SyncCastles(dt);
            SyncEntrance(dt);
            SyncLikes(dt);
            foreach (Team t in new[] { Team.Blue, Team.Red })
            {
                int i = (int)t;
                float health = _nextSides && _match.InIntermission ? _rules.castleHealth : _match.Battle.CastleHealth(t);
                float share = Mathf.Clamp01(health / _rules.castleHealth), width = 9.52f;
                _bars[i].transform.localScale = new Vector3(width * share, 0.26f, 1f);
                Vector3 p = _bars[i].transform.localPosition;
                p.x = -width * (1f - share) / 2f;
                _bars[i].transform.localPosition = p;
                Set(_health[i], Mathf.CeilToInt(health).ToString());
                Set(_wins[i], _match.Wins(t).ToString());
                int waiting = _match.Waiting(t);
                Set(_waiting[i], waiting > 0 ? "Sırada: " + waiting : "");

                // Support for the side that is behind is never hidden from the viewers.
                bool stand = _match.Battle.InLastStand(t);
                Set(_stand[i], stand ? "SON SAVUNMA" : "");
                if (stand) _stand[i].transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 8f));
                int percent = Mathf.RoundToInt((_match.Battle.Boost(t) - 1f) * 100f);
                Set(_boost[i], percent > 0 ? "Birlikler +%" + percent : "");
            }
            int seconds = Mathf.CeilToInt(_match.Battle.TimeLeft);
            Set(_clock, seconds / 60 + ":" + (seconds % 60).ToString("00"));
            // The lines of the result stand where the lower castle has its name.
            _castleNames[0].enabled = !_match.InIntermission;
            _guide.Sync(dt);
            _result.Sync(dt);
        }

        // A castle under attack trembles; below half health it smokes, close to the end it burns.
        private void SyncCastles(float dt)
        {
            foreach (Team t in new[] { Team.Blue, Team.Red })
            {
                int i = (int)t;
                float health = _match.Battle.CastleHealth(t), share = health / _rules.castleHealth;
                if (health < _lastHealth[i] - 0.5f) _shake[i] = 1f;
                _lastHealth[i] = health;
                _shake[i] = Mathf.MoveTowards(_shake[i], 0f, 5f * dt);
                float x = _shake[i] > 0f ? Mathf.Sin(Time.unscaledTime * 70f) * 4f * _shake[i] / Stage.PixelsPerUnit : 0f;
                _castlePictures[i].transform.localPosition = _castleHome[i] + new Vector3(x, 0f, 0f);
                _castlePictures[i].color = Color.Lerp(Color.white, new Color(1f, 0.75f, 0.7f), _shake[i]);

                if (share >= 0.5f || _match.InIntermission) continue;
                _smokeTimer[i] -= dt;
                // Several at once after a long frame, so the smoke is as thick on a slow computer.
                for (int n = 0; n < 6 && _smokeTimer[i] <= 0f; n++)
                {
                    _smokeTimer[i] += Mathf.Lerp(0.05f, 0.14f, share * 2f);
                    float at = Towers[Random.Range(0, Towers.Length)], y = Stage.CastleY(t);
                    _effects.Smoke(at + Random.Range(-30f, 30f), y - Random.Range(70f, 130f), Random.Range(60f, 105f), new Color(0.16f, 0.16f, 0.2f, 0.75f));
                    if (share < 0.35f) _effects.Smoke(at + Random.Range(-22f, 22f), y - Random.Range(40f, 80f), Random.Range(34f, 58f), Random.value < 0.5f ? new Color(1f, 0.5f, 0.12f, 0.95f) : new Color(1f, 0.8f, 0.3f, 0.95f));
                }
                _smokeTimer[i] = Mathf.Max(_smokeTimer[i], 0f);
            }
            if (_confettiLeft <= 0f) return;
            _confettiLeft -= dt;
            for (int n = 0; n < 2; n++) _effects.Confetti(Random.value < 0.25f ? Palette.Hex(0xffd84a) : Color.Lerp(_confetti, Color.white, Random.Range(0f, 0.5f)));
        }

        private static readonly float[] Towers = { 95f, 302f, 540f, 778f, 985f };

        private void OnSpawned(Unit u)
        {
            if (u.Kind != UnitKind.Giant || u.Owner == null) return;
            float y = Stage.FieldY(u.Y);
            _effects.Ring(u.X, y, 130f, Palette.Light(u.Team));
            _effects.Burst(u.X, y, 14, 30f, 480f, Palette.Of(u.Team));
            // The name already stands above the unit, so a long line of giants does not have to wait for its banners.
            if (_entrances.Count < MaxEntrances) _entrances.Enqueue((u.Owner, u.Team, u.Size));
        }

        // The biggest gift gets its moment: a plate with the viewer's name slides in.
        private void SyncEntrance(float dt)
        {
            _entranceAge += dt;
            if (_entranceAge >= EntranceSeconds)
            {
                bool show = _entrances.Count > 0 && !_match.InIntermission;
                if (_entrance.activeSelf != show) _entrance.SetActive(show);
                if (!show) return;
                (string Owner, Team Team, int Size) u = _entrances.Dequeue();
                _entranceAge = 0f;
                _entrancePlate.color = Color.Lerp(Palette.Of(u.Team), Color.black, 0.22f);
                Fit(_entranceName, Stage.Shorten(u.Owner, 20), 60, 840);
                Fit(_entranceUnit, _match.Sides[u.Team].UnitName(UnitKind.Giant) + (u.Size > 1 ? " x" + u.Size : "") + " savaşa katıldı!", 40, 840);
            }
            float into = Mathf.Clamp01(_entranceAge / 0.22f), outOf = Mathf.Clamp01((EntranceSeconds - _entranceAge) / 0.18f);
            _entrance.transform.localScale = new Vector3(1f, into * outOf, 1f) * (1f + 0.15f * (1f - into));
        }

        private void OnLiked(string name, Team team, int likes)
        {
            List<(string Name, int Likes)> waiting = _likes[(int)team];
            for (int i = 0; i < waiting.Count; i++)
            {
                if (waiting[i].Name != name) continue;
                waiting[i] = (name, waiting[i].Likes + likes);
                return;
            }
            if (waiting.Count == MaxWaitingLikes) waiting.RemoveAt(0); // in a storm of likes the newest matter
            waiting.Add((name, likes));
        }

        private void SyncLikes(float dt)
        {
            for (int team = 0; team < Teams.Count; team++)
            {
                _likeTimer[team] -= dt;
                for (int i = 0; i < LikePlaces.Length; i++)
                {
                    TextMeshPro t = _likeTexts[team, i];
                    _likeAge[team, i] += dt;
                    bool free = _likeAge[team, i] >= LikeSeconds;
                    if (free && _likeTimer[team] <= 0f && _likes[team].Count > 0)
                    {
                        (string name, int likes) = _likes[team][0];
                        _likes[team].RemoveAt(0);
                        Fit(t, $"{Stage.Shorten(name, 12)} ♥{likes}", 24, 180);
                        t.color = Color.white;
                        _likeAge[team, i] = 0f;
                        _likeTimer[team] = 0.2f;
                        free = false;
                    }
                    if (t.enabled == free) t.enabled = !free;
                    if (free) continue;
                    float age = _likeAge[team, i] / LikeSeconds;
                    t.transform.localPosition = Stage.ToWorld(LikePlaces[i], LikeY((Team)team) + 8f * Mathf.Clamp01(1f - age * 6f));
                    t.alpha = Mathf.Clamp01((1f - age) * 3f);
                }
            }
        }

        private static float LikeY(Team team) => Stage.CastleY(team) + (team == Team.Blue ? 75f : -111f);

        private void BuildCastle(Team team)
        {
            int i = (int)team;
            float y = Stage.CastleY(team);
            Color main = Palette.Of(team), dark = Palette.TeamDark[i];
            _walls[i] = Box("Wall", 60, y - 45, 960, 90, dark, 0);
            for (int k = 0; k < 12; k++) _mainParts[i].Add(Box("Merlon", 60 + k * 82, y - 65, 58, 40, main, 1));
            _mainParts[i].Add(Box("Gatehouse", 440, y - 90, 200, 135, main, 2));
            Box("Gate", 502, y - 20, 76, 65, Palette.Hex(0x1b1410), 3);

            _castlePictures[i] = Stage.Sprite(_root, _material, "Castle picture", null, Stage.Castles + 4);
            _castlePictures[i].transform.localPosition = Stage.ToWorld(540, y - 22.5f);
            _castleHome[i] = _castlePictures[i].transform.localPosition;
            _castleNames[i] = Stage.Text(_root, "Castle name", 540, y - 46, 36, Color.white, Stage.Castles + 5);

            for (int k = 0; k < LikePlaces.Length; k++)
            {
                _likeTexts[i, k] = Stage.Text(_root, "Like", LikePlaces[k], y, 24, Color.white, Stage.Hud + 3);
                _likeTexts[i, k].enabled = false;
                _likeAge[i, k] = LikeSeconds;
            }

            float barTop = team == Team.Blue ? y + 58 : y - 128;
            Stage.Box(_root, _material, "Health back", 58, barTop - 2, 964, 38, new Color(0.07f, 0.08f, 0.11f, 0.9f), Stage.Hud);
            Stage.Box(_root, _material, "Health shine", 64, barTop + 5, 952, 7, new Color(1f, 1f, 1f, 0.18f), Stage.Hud + 1).sortingOrder = Stage.Hud + 2;
            _bars[i] = Stage.Box(_root, _material, "Health", 64, barTop + 4, 952, 26, main, Stage.Hud + 1);
            _mainParts[i].Add(_bars[i]);
            _health[i] = Stage.Text(_root, "Health text", 540, barTop + 17, 26, Color.white, Stage.Hud + 2);
            _stand[i] = Stage.Text(_root, "Last stand", 250, y + 5, 46, Palette.Hex(0xffd84a), Stage.Hud);
            _boost[i] = Stage.Text(_root, "Boost", 830, y + 5, 40, Color.white, Stage.Hud);
            _waiting[i] = Stage.Text(_root, "Waiting", 910, barTop + 17, 24, Color.white, Stage.Hud + 2);

            SpriteRenderer Box(string name, float left, float top, float w, float h, Color c, int order)
            {
                SpriteRenderer part = Stage.Box(_root, _material, name, left, top, w, h, c, Stage.Castles + order);
                _placeholderCastle[i].Add(part);
                return part;
            }
        }

        // Rebuilding a text mesh costs time, so only do it when the text changes.
        internal static void Set(TextMeshPro t, string s)
        {
            if (t.text != s) t.text = s;
        }
    }
}
