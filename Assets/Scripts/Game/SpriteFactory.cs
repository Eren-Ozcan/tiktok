using System;
using System.Collections.Generic;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>Placeholder art, painted once in code after the prototype. Replaced in milestone 5.</summary>
    public static class SpriteFactory
    {
        private const float Detail = 1.5f; // texture pixels per stage pixel
        private static Sprite _square, _ring, _shadow, _shard, _smoke, _panel;
        private static readonly Dictionary<(UnitKind, Team, Color), Sprite> UnitSprites = new Dictionary<(UnitKind, Team, Color), Sprite>();

        public static Sprite Square => _square != null ? _square : _square = Paint(4, 4, 4f, (p) => p.Fill((x, y) => -1f, Color.white));

        public static Sprite Ring => _ring != null ? _ring : _ring = Paint(128, 128, 128f, p =>
            p.Fill((x, y) => Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 56f) - 5f, Color.white));

        /// <summary>One world unit wide splinter.</summary>
        public static Sprite Shard => _shard != null ? _shard : _shard = Paint(48, 48, 48f, p =>
            p.Fill((x, y) => Triangle(x, y, -20f, 14f, 4f, -21f, 19f, 12f), Color.white));

        /// <summary>One world unit wide puff with six corners, to match the low poly art.</summary>
        public static Sprite Smoke => _smoke != null ? _smoke : _smoke = Paint(64, 64, 64f, p =>
            p.Fill((x, y) => Mathf.Max(Mathf.Abs(y), Mathf.Abs(x) * 0.866f + Mathf.Abs(y) * 0.5f) - 26f, Color.white));

        /// <summary>White plate with cut corners; draw it sliced.</summary>
        public static Sprite Panel
        {
            get
            {
                if (_panel != null) return _panel;
                Sprite s = Paint(64, 64, Stage.PixelsPerUnit, p =>
                    p.Fill((x, y) => Mathf.Max(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - 31f, (Mathf.Abs(x) + Mathf.Abs(y) - 48f) * 0.707f), Color.white));
                _panel = Sprite.Create(s.texture, s.rect, new Vector2(0.5f, 0.5f), Stage.PixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.one * 20f);
                _panel.hideFlags = HideFlags.DontSave;
                return _panel;
            }
        }

        /// <summary>One world unit wide soft ellipse.</summary>
        public static Sprite Shadow => _shadow != null ? _shadow : _shadow = Paint(128, 64, 128f, p =>
            p.Fill((x, y) => (Mathf.Sqrt(x * x / 3600f + y * y / 784f) - 1f) * 28f, new Color(0, 0, 0, 0.25f)));

        public static Sprite Unit(UnitKind kind, Team team, float radius)
        {
            var key = (kind, team, Palette.Of(team));
            return UnitSprites.TryGetValue(key, out Sprite s) && s != null ? s : UnitSprites[key] = PaintUnit(kind, team, radius);
        }

        private static Sprite PaintUnit(UnitKind kind, Team team, float radius)
        {
            float r = radius * Detail, forward = Battle.Forward(team);
            int size = Mathf.CeilToInt(r * 3.2f);
            Color body = kind == UnitKind.Guard ? Palette.TeamMuted[(int)team] : Palette.Of(team);
            Color dark = Palette.TeamDark[(int)team], steel = Palette.Hex(0xc9ced8);
            return Paint(size, size, Stage.PixelsPerUnit * Detail, p =>
            {
                float w = Mathf.Max(3f * Detail, r * 0.12f);
                if (kind == UnitKind.Archer)
                    p.Fill((x, y) => x < r * 1.0f ? 9f : Mathf.Abs(Length(x - r * 0.6f, y) - r * 0.8f) - w * 0.5f, Palette.Hex(0xf0dcb0));
                else
                    p.Fill((x, y) => Segment(x, y, r * 0.85f, 0f, r * 1.1f, forward * r * 1.3f) - w * 0.6f, Palette.Hex(0xe8e8e8));

                p.Fill((x, y) => Length(x, y) - r, dark);
                p.Fill((x, y) => Length(x, y) - (r - 4f * Detail), body);

                if (kind == UnitKind.Guard)
                {
                    // A closed helmet instead of a face: guards must not pass for a viewer's unit.
                    p.Fill((x, y) => Length(x, y) - r * 0.68f, Palette.Hex(0x7d8492));
                    p.Fill((x, y) => Mathf.Max(Mathf.Abs(x) - r * 0.45f, Mathf.Abs(y) - r * 0.1f), Palette.Hex(0x20242c));
                    return;
                }
                if (kind == UnitKind.Giant)
                    foreach (int side in new[] { -1, 1 })
                        p.Fill((x, y) => Triangle(x * side, y, r * 0.3f, -r * 0.8f, r * 0.95f, -r * 1.35f, r * 0.75f, -r * 0.45f), Palette.Hex(0xf5d58a));
                if (kind == UnitKind.Knight || kind == UnitKind.Giant)
                    p.Fill((x, y) => Mathf.Max(Length(x, y) - r * 0.74f, y), steel);
                foreach (int side in new[] { -1, 1 })
                {
                    p.Fill((x, y) => Length(x - side * r * 0.33f, y - r * 0.15f) - r * 0.2f, Color.white);
                    p.Fill((x, y) => Length(x - side * r * 0.33f, y - r * 0.15f - forward * r * 0.07f) - r * 0.1f, Palette.Hex(0x111111));
                }
            });
        }

        private static float Length(float x, float y) => Mathf.Sqrt(x * x + y * y);

        private static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            return Length(x - ax - dx * t, y - ay - dy * t);
        }

        private static float Triangle(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float Edge(float px, float py, float qx, float qy) =>
                ((x - px) * (qy - py) - (y - py) * (qx - px)) / Length(qx - px, qy - py);
            float a = Edge(ax, ay, bx, by), b = Edge(bx, by, cx, cy), c = Edge(cx, cy, ax, ay);
            return Mathf.Min(Mathf.Max(a, Mathf.Max(b, c)), -Mathf.Min(a, Mathf.Min(b, c)));
        }

        private static Sprite Paint(int width, int height, float pixelsPerUnit, Action<Painter> draw)
        {
            var painter = new Painter(width, height);
            draw(painter);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
                { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            texture.SetPixels(painter.Pixels);
            texture.Apply(true, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private sealed class Painter
        {
            public readonly Color[] Pixels;
            private readonly int _width, _height;

            public Painter(int width, int height)
            {
                _width = width;
                _height = height;
                Pixels = new Color[width * height];
            }

            /// <summary>Paints where the signed distance is negative. Origin in the middle, y down.</summary>
            public void Fill(Func<float, float, float> distance, Color color)
            {
                for (int row = 0; row < _height; row++)
                for (int col = 0; col < _width; col++)
                {
                    float cover = Mathf.Clamp01(0.5f - distance(col + 0.5f - _width / 2f, _height / 2f - row - 0.5f)) * color.a;
                    if (cover <= 0f) continue;
                    ref Color under = ref Pixels[row * _width + col];
                    float alpha = cover + under.a * (1f - cover);
                    Color mixed = (color * cover + under * (under.a * (1f - cover))) / alpha;
                    mixed.a = alpha;
                    under = mixed;
                }
            }
        }
    }
}
