using TMPro;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>The row between the lower castle and TikTok's chat: the stage of a tournament, gifts of one side, top three, gifts of the other side, likes.</summary>
    public sealed class GuideRow
    {
        private enum Page { Cup, BlueGifts, TopThree, RedGifts, Likes }

        private const float Y = 1240f, Height = 68f, PicturePixels = 60f;
        private const int Gifts = 4;
        private static readonly float[] Seconds = { 5f, 6f, 8f, 6f, 4f }; // by page
        private static readonly int[] Medals = { 0xe0a92e, 0x9aa5b4, 0xb5713a };
        private static readonly UnitKind[] Kinds = { UnitKind.Soldier, UnitKind.Archer, UnitKind.Knight, UnitKind.Giant };

        private readonly Match _match;
        private readonly GameObject _giftPage, _topPage, _likePage, _cupPage;
        private readonly TextMeshPro _cupLine;
        private readonly SpriteRenderer[] _giftPlates = new SpriteRenderer[Gifts], _pictures = new SpriteRenderer[Gifts], _podium = new SpriteRenderer[3];
        private readonly TextMeshPro[] _units = new TextMeshPro[Gifts], _top = new TextMeshPro[3];
        private Theme _theme;
        private Page _page;
        private float _left;

        public GuideRow(Transform root, Material material, Match match, GameRules rules)
        {
            _match = match;
            _giftPage = Child(root, "Gift guide");
            _topPage = Child(root, "Top three");
            _likePage = Child(root, "Like guide");
            int[] coins = { rules.soldier.minCoins, rules.archer.minCoins, rules.knight.minCoins, rules.giant.minCoins };
            for (int i = 0; i < Gifts; i++)
            {
                float left = 18f + i * 263f;
                _giftPlates[i] = Stage.Panel(_giftPage.transform, material, "Plate", left, Y - Height / 2f, 255, Height, Color.white, Stage.Hud - 1);
                _pictures[i] = Stage.Sprite(_giftPage.transform, material, "Picture", null, Stage.Hud);
                _pictures[i].transform.localPosition = Stage.ToWorld(left + 40f, Y);
                Stage.Text(_giftPage.transform, "Coins", left + 162f, Y - 16f, 28, Palette.Hex(0xffe27a), Stage.Hud).text = coins[i] + " jeton";
                _units[i] = Stage.Text(_giftPage.transform, "Unit", left + 162f, Y + 15f, 30, Color.white, Stage.Hud);
            }
            for (int i = 0; i < _top.Length; i++)
            {
                _podium[i] = Stage.Panel(_topPage.transform, material, "Podium", 18 + i * 352, Y - Height / 2f, 340, Height, Palette.Hex(Medals[i]) * new Color(0.62f, 0.62f, 0.62f, 1f), Stage.Hud - 1);
                _top[i] = Stage.Text(_topPage.transform, "Top " + (i + 1), 188 + i * 352, Y, 34, Color.white, Stage.Hud);
            }
            Stage.Panel(_likePage.transform, material, "Plate", 18, Y - Height / 2f, 1044, Height, new Color(0.07f, 0.08f, 0.11f, 0.85f), Stage.Hud - 1);
            Stage.Text(_likePage.transform, "Like", 540, Y, 40, Color.white, Stage.Hud).text = "Beğeni gönder ♥ kaleni onar";
            _cupPage = Child(root, "Tournament guide");
            Stage.Panel(_cupPage.transform, material, "Plate", 18, Y - Height / 2f, 1044, Height, new Color(0.07f, 0.08f, 0.11f, 0.85f), Stage.Hud - 1);
            _cupLine = Stage.Text(_cupPage.transform, "Tournament", 540, Y, 40, Palette.Hex(0xffe9a8), Stage.Hud);
            Show(Page.BlueGifts);
        }

        public void ApplyTheme(Theme theme)
        {
            _theme = theme;
            Hud.Fit(_cupLine, theme.cupLine ?? "", 40, 1010);
            Show(_cupLine.text == "" ? Page.BlueGifts : Page.Cup);
        }

        public void Sync(float dt)
        {
            _left -= dt;
            if (_left <= 0f)
            {
                Page next = (Page)(((int)_page + 1) % Seconds.Length);
                if (next == Page.Cup && _cupLine.text == "") next = Page.BlueGifts;
                if (next == Page.TopThree && _match.Ranking.Count == 0) next = Page.RedGifts;
                Show(next);
            }
            if (_page != Page.TopThree) return;
            for (int i = 0; i < _top.Length; i++)
            {
                bool any = i < _match.Ranking.Count;
                if (_podium[i].enabled != any) _podium[i].enabled = any;
                string line = any ? $"{i + 1}. {Stage.Shorten(_match.Ranking[i].Name, 14)}  {_match.Ranking[i].Coins}" : "";
                if (_top[i].text != line) Hud.Fit(_top[i], line, 34, 316);
                if (any) _top[i].color = Palette.Light(_match.Ranking[i].Team);
            }
        }

        private void Show(Page page)
        {
            _page = page;
            _left = Seconds[(int)page];
            bool gifts = page == Page.BlueGifts || page == Page.RedGifts;
            _giftPage.SetActive(gifts);
            _topPage.SetActive(page == Page.TopThree);
            _likePage.SetActive(page == Page.Likes);
            _cupPage.SetActive(page == Page.Cup);
            if (!gifts || _theme == null) return;
            Team side = page == Page.BlueGifts ? Team.Blue : Team.Red;
            for (int i = 0; i < Gifts; i++)
            {
                _giftPlates[i].color = Color.Lerp(Palette.Of(side), Color.black, 0.35f);
                Hud.Fit(_units[i], _match.Sides[side].UnitName(Kinds[i]), 30, 168);
                Sprite picture = _theme.Look(side).Picture(Kinds[i]);
                _pictures[i].sprite = picture;
                if (picture == null) continue;
                Vector3 size = picture.bounds.size;
                _pictures[i].transform.localScale = Vector3.one * (PicturePixels / Stage.PixelsPerUnit / Mathf.Max(size.x, size.y));
                // Not every picture turns around its middle.
                _pictures[i].transform.localPosition = Stage.ToWorld(18f + i * 263f + 40f, Y) - picture.bounds.center * _pictures[i].transform.localScale.x;
            }
        }

        private static GameObject Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
