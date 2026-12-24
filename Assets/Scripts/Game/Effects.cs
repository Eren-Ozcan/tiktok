using System.Collections.Generic;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>Pooled short-lived pictures: arrows, rings, shards and smoke. They only decorate, so a full pool simply skips new ones.</summary>
    public sealed class Effects
    {
        private enum Kind { Ring, Arrow, Shard, Smoke }

        private sealed class Effect
        {
            public SpriteRenderer Renderer;
            public Kind Kind;
            public float Age, Life, Size, Spin, Fall; // Size in stage pixels
            public Vector3 From, To; // To: target of an arrow, speed of a shard or smoke
            public Color Color;
        }

        private const int Limit = 320, ShardLimit = 220;
        private const float ArrowSeconds = 0.15f, RingSeconds = 0.4f;

        private readonly Transform _root;
        private readonly Material _material;
        private readonly List<Effect> _active = new List<Effect>();
        private readonly Stack<Effect> _free = new Stack<Effect>();

        public Effects(Transform root, Material material)
        {
            _root = root;
            _material = material;
        }

        public int Count => _active.Count;

        /// <summary>Off only while FrameProbe measures what the effects cost.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>A shot comes in heights of the rules; everything else here takes stage pixels.</summary>
        public void Arrow(Shot s) =>
            Add(Kind.Arrow, Stage.ToWorld(s.FromX, Stage.FieldY(s.FromY) - 20f), Stage.ToWorld(s.ToX, Stage.FieldY(s.ToY) - 15f), s.FromCastle ? 7f : 5f,
                s.FromCastle ? 2f * ArrowSeconds : ArrowSeconds, Palette.Hex(s.FromCastle ? 0xffd84a : 0xfff3c4), 0f, 0f);

        public void Ring(float x, float y, float radius, Color color) => Add(Kind.Ring, Stage.ToWorld(x, y), Vector3.zero, radius, RingSeconds, color, 0f, 0f);

        /// <summary>Splinters that fly up and fall down again.</summary>
        public void Burst(float x, float y, int count, float size, float speed, Color color)
        {
            for (int i = 0; i < count && _active.Count < ShardLimit; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f), v = speed * Random.Range(0.5f, 1f) / Stage.PixelsPerUnit;
                Color c = Color.Lerp(color, i % 3 == 0 ? Color.white : Color.black, Random.Range(0f, 0.3f));
                Add(Kind.Shard, Stage.ToWorld(x, y), new Vector3(Mathf.Cos(angle) * v, Mathf.Abs(Mathf.Sin(angle)) * v * 1.3f, 0f),
                    size * Random.Range(0.6f, 1.2f), Random.Range(0.35f, 0.6f), c, Random.Range(-500f, 500f), 9f);
            }
        }

        public void Smoke(float x, float y, float size, Color color) =>
            Add(Kind.Smoke, Stage.ToWorld(x, y), new Vector3(Random.Range(-0.15f, 0.25f), Random.Range(0.4f, 0.8f), 0f), size, Random.Range(0.7f, 1.2f), color, Random.Range(-60f, 60f), 0f);

        /// <summary>One piece of confetti from the top of the stage.</summary>
        public void Confetti(Color color)
        {
            if (_active.Count >= ShardLimit) return;
            Add(Kind.Shard, Stage.ToWorld(Random.Range(20f, 1060f), Random.Range(-40f, 240f)), new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-3f, -1.5f), 0f),
                Random.Range(16f, 30f), Random.Range(2.2f, 3.2f), color, Random.Range(-360f, 360f), 1f);
        }

        public void Clear()
        {
            foreach (Effect e in _active) Release(e);
            _active.Clear();
        }

        public void Sync(float dt)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Effect e = _active[i];
                e.Age += dt;
                if (e.Age < e.Life) { Draw(e); continue; }
                Release(e);
                _active[i] = _active[_active.Count - 1];
                _active.RemoveAt(_active.Count - 1);
            }
        }

        private void Release(Effect e)
        {
            e.Renderer.enabled = false;
            _free.Push(e);
        }

        private void Add(Kind kind, Vector3 from, Vector3 to, float size, float life, Color color, float spin, float fall)
        {
            if (!Enabled || _active.Count >= Limit) return;
            Effect e = _free.Count > 0 ? _free.Pop() : new Effect { Renderer = Stage.Sprite(_root, _material, "Effect", null, Stage.Effects) };
            e.Kind = kind;
            e.Age = 0f;
            e.Life = life;
            e.Size = size;
            e.From = from;
            e.To = to;
            e.Color = color;
            e.Spin = spin;
            e.Fall = fall;
            e.Renderer.sprite = kind == Kind.Arrow ? SpriteFactory.Square : kind == Kind.Ring ? SpriteFactory.Ring : kind == Kind.Shard ? SpriteFactory.Shard : SpriteFactory.Smoke;
            e.Renderer.enabled = true;
            _active.Add(e);
            Draw(e);
        }

        private static void Draw(Effect e)
        {
            float t = Mathf.Clamp01(e.Age / e.Life);
            Transform tr = e.Renderer.transform;
            Color c = e.Color;
            switch (e.Kind)
            {
                case Kind.Arrow:
                    Vector3 tail = Vector3.Lerp(e.From, e.To, t * 0.7f), head = Vector3.Lerp(e.From, e.To, Mathf.Max(t, 0.15f)), d = head - tail;
                    tr.localPosition = (tail + head) / 2f;
                    tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    tr.localScale = new Vector3(d.magnitude, e.Size / Stage.PixelsPerUnit, 1f);
                    break;
                case Kind.Ring:
                    tr.localPosition = e.From;
                    tr.localRotation = Quaternion.identity;
                    tr.localScale = Vector3.one * (e.Size * (1f + t) * 2f / Stage.PixelsPerUnit);
                    c.a *= 1f - t;
                    break;
                case Kind.Shard:
                    tr.localPosition = e.From + e.To * e.Age + Vector3.down * (0.5f * e.Fall * e.Age * e.Age);
                    tr.localRotation = Quaternion.Euler(0f, 0f, e.Spin * e.Age);
                    tr.localScale = Vector3.one * (e.Size * (1f - t * t) / Stage.PixelsPerUnit);
                    break;
                case Kind.Smoke:
                    tr.localPosition = e.From + e.To * e.Age;
                    tr.localRotation = Quaternion.Euler(0f, 0f, e.Spin * e.Age);
                    tr.localScale = Vector3.one * (e.Size * (0.6f + t) / Stage.PixelsPerUnit);
                    c.a *= 1f - t;
                    break;
            }
            e.Renderer.color = c;
        }
    }
}
