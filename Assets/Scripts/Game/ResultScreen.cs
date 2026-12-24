using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>What viewers see between two rounds: the winner first, then in a tournament the table with the next match.</summary>
    public sealed class ResultScreen
    {
        // Covers the field and the lower castle, but not its health bar.
        private const float Top = 458f, Height = 696f;
        private const float PictureY = Top + 318f;
        private const int Rows = 8;
        private const float FirstRow = Top + 166f, RowStep = 56f;
        /// <summary>The table takes over for the last seconds of the break.</summary>
        private const float TableSeconds = 4.5f;

        private sealed class Row
        {
            public GameObject Root;
            public SpriteRenderer Frame;
            public readonly SpriteRenderer[] Plates = new SpriteRenderer[2];
            public readonly TextMeshPro[] Names = new TextMeshPro[2];
            public TextMeshPro Middle;
        }

        private readonly Match _match;
        private readonly GameObject _root, _winnerPage, _tablePage;
        private readonly SpriteRenderer _band, _picture;
        private readonly SpriteRenderer[] _rays = new SpriteRenderer[12];
        private readonly Transform _rayCentre;
        private readonly TextMeshPro _title, _hero, _next, _countdown, _tableTitle;
        private readonly Row[] _rows = new Row[Rows];
        private bool _hasTable;
        private float _age, _pageAge, _pictureScale;

        public ResultScreen(Transform parent, Material material, Match match)
        {
            _match = match;
            _root = Child(parent, "Result");
            Stage.Box(_root.transform, material, "Shade", 0, Top, 1080, Height, new Color(0.04f, 0.05f, 0.08f, 0.8f), Stage.Overlay);
            _band = Stage.Box(_root.transform, material, "Band", 0, Top, 1080, 10, Color.white, Stage.Overlay + 1);
            _countdown = Stage.Text(_root.transform, "Countdown", 540, Top + 654f, 40, Palette.Hex(0xffe9a8), Stage.Overlay + 6);

            _winnerPage = Child(_root.transform, "Winner");
            _rayCentre = Child(_winnerPage.transform, "Rays").transform;
            _rayCentre.localPosition = Stage.ToWorld(540, PictureY);
            for (int i = 0; i < _rays.Length; i++)
            {
                _rays[i] = Stage.Sprite(_rayCentre, material, "Ray", SpriteFactory.Square, Stage.Overlay + 1);
                float angle = i * 360f / _rays.Length;
                Quaternion turn = Quaternion.Euler(0f, 0f, angle);
                _rays[i].transform.localRotation = turn;
                _rays[i].transform.localPosition = turn * new Vector3(1.35f, 0f, 0f);
                _rays[i].transform.localScale = new Vector3(1.5f, 0.2f, 1f);
            }
            _picture = Stage.Sprite(_winnerPage.transform, material, "Winner picture", null, Stage.Overlay + 3);
            _title = Stage.Text(_winnerPage.transform, "Title", 540, Top + 84f, 92, Color.white, Stage.Overlay + 6);
            _hero = Stage.Text(_winnerPage.transform, "Hero", 540, Top + 520f, 44, Palette.Hex(0xffd84a), Stage.Overlay + 6);
            _next = Stage.Text(_winnerPage.transform, "Next", 540, Top + 588f, 44, Color.white, Stage.Overlay + 6);

            _tablePage = Child(_root.transform, "Table");
            _tableTitle = Stage.Text(_tablePage.transform, "Stage", 540, Top + 82f, 64, Color.white, Stage.Overlay + 6);
            for (int i = 0; i < Rows; i++) _rows[i] = BuildRow(material, i);
            _root.SetActive(false);
        }

        /// <summary>Called while the sides are still those of the finished round. The picture may be null.</summary>
        public void ShowResult(RoundResult result, Theme theme)
        {
            bool draw = result == RoundResult.Draw;
            Team winner = result == RoundResult.RedWins ? Team.Red : Team.Blue;
            Color color = draw ? Color.white : Palette.Of(winner);
            Hud.Fit(_title, draw ? "BERABERE" : _match.Sides[winner].UpperName + " KAZANDI", 92, 1000);
            _title.color = draw ? Color.white : Palette.Light(winner);
            _band.color = color;
            Hud.Fit(_next, "", 44, 1000);
            Hud.Fit(_hero, Hero(draw, winner), 44, 1000);

            _picture.sprite = draw || theme == null ? null : theme.Look(winner).giant.picture;
            bool shown = _picture.sprite != null;
            _rayCentre.gameObject.SetActive(shown);
            foreach (SpriteRenderer ray in _rays) ray.color = new Color(color.r, color.g, color.b, 0.4f);
            if (shown)
            {
                Rect r = _picture.sprite.rect;
                _pictureScale = Mathf.Min(320f / r.height, 460f / r.width) * _picture.sprite.pixelsPerUnit / Stage.PixelsPerUnit;
                // Pictures stand on their bottom edge.
                _picture.transform.localPosition = Stage.ToWorld(540, PictureY + r.height * _pictureScale * Stage.PixelsPerUnit / _picture.sprite.pixelsPerUnit / 2f);
            }
            _hasTable = false;
            _age = 0f;
        }

        // The viewer who gave most for the winning side; after a draw, for either side.
        private string Hero(bool draw, Team winner)
        {
            foreach (Contributor c in _match.Ranking)
                if (draw || c.Team == winner) return $"Raundun yıldızı: {Stage.Shorten(c.Name, 18)} ({c.Coins} jeton)";
            return "";
        }

        /// <summary>Replaces the title, for a tournament.</summary>
        public void SetTitle(string title) => Hud.Fit(_title, title, 92, 1000);

        /// <summary>A line above the countdown until the next round.</summary>
        public void SetNext(string line) => Hud.Fit(_next, line, 44, 1000);

        /// <summary>The stage that is being played, with the results so far. Null: no table in this break.</summary>
        public void SetTable(Cup cup, Tournament t)
        {
            _hasTable = cup != null;
            if (!_hasTable) return;
            Hud.Fit(_tableTitle, t.StageName.ToUpper(new System.Globalization.CultureInfo("tr-TR")), 64, 1000);
            var matches = new List<(Pairing Pair, int Winner)>(t.Stage());
            int current = t.MatchInStage - 1;
            // Long stages show the part around the next match.
            int first = Mathf.Clamp(current - 2, 0, Mathf.Max(0, matches.Count - Rows)), shown = Mathf.Min(Rows, matches.Count);
            float offset = (Rows - shown) * RowStep / 2f;
            for (int i = 0; i < Rows; i++)
            {
                Row row = _rows[i];
                row.Root.SetActive(i < shown);
                if (i >= shown) continue;
                row.Root.transform.localPosition = new Vector3(0f, -offset / Stage.PixelsPerUnit, 0f);
                (Pairing pair, int winner) = matches[first + i];
                bool now = first + i == current;
                row.Frame.enabled = now;
                Hud.Set(row.Middle, now ? "SIRADA" : winner < 0 ? "-" : winner == pair.Bottom ? "<" : ">");
                Fill(row, 0, cup, pair.Bottom, winner);
                Fill(row, 1, cup, pair.Top, winner);
            }
        }

        private static void Fill(Row row, int side, Cup cup, int contestant, int winner)
        {
            // Unknown opponents come from matches that are still open.
            bool known = contestant >= 0, lost = known && winner >= 0 && winner != contestant;
            Color c = known ? cup.looks[cup.contestants[contestant].look].bottom.color : Color.gray;
            c = Color.Lerp(c, Color.black, lost ? 0.75f : 0.25f);
            row.Plates[side].color = c;
            Hud.Fit(row.Names[side], known ? cup.contestants[contestant].name : "?", 34, 350);
            row.Names[side].color = lost ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
        }

        public void Sync(float dt)
        {
            bool visible = _match.InIntermission;
            if (_root.activeSelf != visible) _root.SetActive(visible);
            if (!visible) return;
            _age += dt;
            _pageAge += dt;
            bool table = _hasTable && _match.IntermissionLeft < TableSeconds;
            if (_tablePage.activeSelf != table || _winnerPage.activeSelf == table)
            {
                _tablePage.SetActive(table);
                _winnerPage.SetActive(!table);
                _pageAge = 0f;
            }
            Hud.Set(_countdown, "Yeni raund: " + Mathf.Max(0, Mathf.CeilToInt(_match.IntermissionLeft)));

            float into = Mathf.Clamp01(_pageAge / 0.25f);
            Vector3 pop = new Vector3(1f, 1f, 1f) * (0.9f + 0.1f * (1f - (1f - into) * (1f - into)));
            // Scaled around the middle of the shade, not of the stage.
            Vector3 middle = Stage.ToWorld(540, Top + Height / 2f);
            Transform page = (table ? _tablePage : _winnerPage).transform;
            page.localScale = pop;
            page.localPosition = middle - Vector3.Scale(middle, pop);

            if (table || _picture.sprite == null) return;
            _rayCentre.localRotation = Quaternion.Euler(0f, 0f, _age * 18f);
            float beat = 1f + 0.03f * Mathf.Sin(_age * 5f);
            _picture.transform.localScale = new Vector3(_pictureScale / beat, _pictureScale * beat, 1f);
        }

        private Row BuildRow(Material material, int index)
        {
            float y = FirstRow + index * RowStep;
            var row = new Row { Root = Child(_tablePage.transform, "Row " + (index + 1)) };
            Transform t = row.Root.transform;
            row.Frame = Stage.Panel(t, material, "Frame", 52, y - 28, 976, 56, Palette.Hex(0xffd84a), Stage.Overlay + 2);
            for (int side = 0; side < 2; side++)
            {
                float left = side == 0 ? 58 : 652;
                row.Plates[side] = Stage.Panel(t, material, "Plate", left, y - 23, 370, 46, Color.white, Stage.Overlay + 3);
                row.Names[side] = Stage.Text(t, "Name", left + 185, y, 34, Color.white, Stage.Overlay + 6);
            }
            row.Middle = Stage.Text(t, "Middle", 540, y, 34, Color.white, Stage.Overlay + 6);
            return row;
        }

        private static GameObject Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
