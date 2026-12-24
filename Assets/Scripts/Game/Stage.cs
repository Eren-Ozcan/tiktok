using TMPro;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>Maps stage pixels (1080x1920, y down) to world units (100 pixels each, origin in the middle).</summary>
    public static class Stage
    {
        public const float Width = 1080f, Height = 1920f, PixelsPerUnit = 100f;

        // Sorting orders, back to front.
        public const int Ground = 0, Castles = 10, Shadows = 50, Units = 100, Bars = 2050, Effects = 2100, Names = 2200, Hud = 4300, Overlay = 4400;

        // TikTok draws its chips over the top and the chat over the lower third (docs/tiktok-live-layout.md), so the castles
        // are drawn closer together than the rules have them. Only the drawing knows about it.
        public const float RedCastleY = 398f, BlueCastleY = 1106f;
        /// <summary>Nothing a viewer needs may be drawn above or below these lines.</summary>
        public const float SafeTop = 130f, SafeBottom = 1280f;

        /// <summary>Where a height of the rules is drawn.</summary>
        public static float FieldY(float y) =>
            RedCastleY + (y - Battle.RedCastleY) * (BlueCastleY - RedCastleY) / (Battle.BlueCastleY - Battle.RedCastleY);

        public static float CastleY(Team team) => team == Team.Blue ? BlueCastleY : RedCastleY;

        public static Vector3 ToWorld(float x, float y) =>
            new Vector3((x - Width / 2f) / PixelsPerUnit, (Height / 2f - y) / PixelsPerUnit, 0f);

        public static SpriteRenderer Box(Transform parent, Material material, string name, float left, float top, float width, float height, Color color, int order)
        {
            SpriteRenderer r = Sprite(parent, material, name, SpriteFactory.Square, order);
            r.color = color;
            r.transform.localPosition = ToWorld(left + width / 2f, top + height / 2f);
            r.transform.localScale = new Vector3(width / PixelsPerUnit, height / PixelsPerUnit, 1f);
            return r;
        }

        /// <summary>A plate with cut corners, for example behind a score.</summary>
        public static SpriteRenderer Panel(Transform parent, Material material, string name, float left, float top, float width, float height, Color color, int order)
        {
            SpriteRenderer r = Sprite(parent, material, name, SpriteFactory.Panel, order);
            r.drawMode = SpriteDrawMode.Sliced;
            r.size = new Vector2(width / PixelsPerUnit, height / PixelsPerUnit);
            r.color = color;
            r.transform.localPosition = ToWorld(left + width / 2f, top + height / 2f);
            return r;
        }

        public static SpriteRenderer Sprite(Transform parent, Material material, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = material;
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        public static TextMeshPro Text(Transform parent, string name, float x, float y, float pixelSize, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = ToWorld(x, y);
            var t = go.AddComponent<TextMeshPro>();
            t.font = GameFonts.Font;
            t.fontSharedMaterial = GameFonts.Outlined;
            t.fontSize = pixelSize / 10f;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            // Names and gift titles come from strangers: never read them as markup.
            t.richText = false;
            t.parseCtrlCharacters = false;
            t.rectTransform.sizeDelta = new Vector2(Width / PixelsPerUnit, pixelSize * 1.4f / PixelsPerUnit);
            t.sortingOrder = order;
            return t;
        }

        /// <summary>One line, at most <paramref name="max"/> characters, never cutting an emoji in half.</summary>
        public static string Shorten(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace('\n', ' ').Replace('\r', ' ');
            if (s.Length <= max) return s;
            int cut = max - 1;
            if (char.IsHighSurrogate(s[cut - 1])) cut--;
            return s.Substring(0, cut) + "…";
        }
    }

    public static class Palette
    {
        public static readonly Color[] Team = new Color[Teams.Count];
        public static readonly Color[] TeamDark = new Color[Teams.Count];
        public static readonly Color[] TeamLight = new Color[Teams.Count];
        public static readonly Color[] TeamMuted = new Color[Teams.Count];

        static Palette() => SetTeams(Hex(0x2f7df6), Hex(0xea4040));

        /// <summary>The theme gives one colour per side; the shades follow from it.</summary>
        public static void SetTeams(Color blue, Color red)
        {
            Color[] main = { blue, red };
            for (int i = 0; i < main.Length; i++)
            {
                Team[i] = main[i];
                TeamDark[i] = Color.Lerp(main[i], Color.black, 0.46f);
                TeamLight[i] = Color.Lerp(main[i], Color.white, 0.78f);
                TeamMuted[i] = Color.Lerp(main[i], Hex(0x8c8c8c), 0.55f);
            }
        }

        public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static Color Of(Team t) => Team[(int)t];
        public static Color Light(Team t) => TeamLight[(int)t];
    }
}
