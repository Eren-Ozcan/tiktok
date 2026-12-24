using System.Collections.Generic;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>Pooled pictures of the units and how they move, hit and fall.</summary>
    public sealed class UnitViews
    {
        private sealed class View
        {
            public GameObject Root;
            public SpriteRenderer Body, Shadow, BarBack, BarFill;
            public float Ground;      // of the picture, below the middle of the unit
            public float Walk, LastX, LastY; // Walk: 0 standing, 1 walking
            public float Scale, Hurt, LastHealth, LastLunge;
        }

        /// <summary>A merged unit looks bigger: ten in one are about 1.6 times as large.</summary>
        public static float Growth(Unit u) => u.Size > 1 ? Mathf.Pow(u.Size, 0.2f) : 1f;

        private const float PopSeconds = 0.28f;
        private static readonly Color HurtColor = new Color(1f, 0.45f, 0.4f);

        private readonly Transform _root;
        private readonly Material _material;
        private readonly Battle _battle;
        private readonly Dictionary<Unit, View> _views = new Dictionary<Unit, View>();
        private readonly Stack<View> _freeViews = new Stack<View>();
        private readonly Effects _effects;

        public UnitViews(Transform root, Material material, Battle battle, Effects effects)
        {
            _effects = effects;
            _root = root;
            _material = material;
            _battle = battle;
            battle.Spawned += OnSpawned;
            battle.Died += OnDied;
            battle.ShotFired += OnShot;
            battle.Cleared += OnCleared;
        }

        /// <summary>Gives the pictures of units that come out from now on.</summary>
        public Theme Theme { get; set; }

        public int VisibleUnits => _views.Count;

        /// <summary>A unit without a bow lands a blow.</summary>
        public event System.Action<Unit> Struck;

        public void Sync(float dt)
        {
            foreach (Unit u in _battle.Units) if (_views.TryGetValue(u, out View v)) Place(u, v, dt);
        }

        private void Place(Unit u, View v, float dt)
        {
            float r = u.Stats.radius;
            float lunge = u.Lunge * Battle.Forward(u.Team) * r * 0.35f;
            v.Root.transform.localPosition = Stage.ToWorld(u.X, Stage.FieldY(u.Y));
            float hop = 0f, lean = 0f;
            if (v.Ground > 0f && dt > 0f)
            {
                // Pictures have no walk frames: a hop and a lean from foot to foot is enough at this size.
                bool moves = Mathf.Abs(u.X - v.LastX) + Mathf.Abs(u.Y - v.LastY) > 10f * dt;
                v.Walk = Mathf.MoveTowards(v.Walk, moves ? 1f : 0f, 6f * dt);
                v.LastX = u.X;
                v.LastY = u.Y;
            }
            if (v.Walk > 0f)
            {
                bool giant = u.Kind == UnitKind.Giant;
                float step = Mathf.Sin(u.Age * (giant ? 6f : 11f) + u.Id);
                hop = v.Walk * Mathf.Abs(step) * r * (giant ? 0.06f : 0.18f);
                lean = v.Walk * step * (giant ? 2f : 6f);
            }
            v.Body.transform.localPosition = new Vector3(0f, (hop - v.Ground - lunge) / Stage.PixelsPerUnit, 0f);
            // A blow swings the body towards the enemy.
            lean -= u.Lunge * Battle.Forward(u.Team) * (u.Kind == UnitKind.Giant ? 5f : 12f);
            v.Body.transform.localRotation = Quaternion.Euler(0f, 0f, lean);

            if (u.Lunge > v.LastLunge + 0.3f) Strike(u);
            v.LastLunge = u.Lunge;
            if (u.Health < v.LastHealth - 0.01f) v.Hurt = 1f;
            v.LastHealth = u.Health;
            v.Hurt = Mathf.MoveTowards(v.Hurt, 0f, 7f * dt);
            v.Body.color = Color.Lerp(Color.white, HurtColor, v.Hurt);

            // Coming out: grows past its size and settles.
            float pop = u.Age >= PopSeconds ? 1f : 1f + 1.7f * Mathf.Pow(u.Age / PopSeconds - 1f, 3f) + 0.7f * Mathf.Pow(u.Age / PopSeconds - 1f, 2f);
            float squash = 0.07f * v.Hurt + (v.Walk > 0f ? 0.05f * v.Walk * (1f - Mathf.Clamp01(hop / (r * 0.09f))) : 0f);
            v.Body.transform.localScale = new Vector3(v.Scale * pop * (1f + squash), v.Scale * pop * (1f - squash), 1f);
            // Lower on the screen is nearer to the viewer.
            int depth = Mathf.Clamp((int)u.Y, 0, 1900);
            v.Body.sortingOrder = Stage.Units + depth;

            bool hurt = u.Health < u.MaxHealth;
            v.BarBack.enabled = v.BarFill.enabled = hurt;
            if (!hurt) return;
            float width = 2f * r / Stage.PixelsPerUnit, share = Mathf.Clamp01(u.Health / u.MaxHealth);
            v.BarFill.transform.localScale = new Vector3(width * share, 0.06f, 1f);
            v.BarFill.transform.localPosition = new Vector3(-width * (1f - share) / 2f, v.BarBack.transform.localPosition.y, 0f);
        }

        private void OnSpawned(Unit u)
        {
            View v = _freeViews.Count > 0 ? _freeViews.Pop() : CreateView();
            _views[u] = v;
            float r = u.Stats.radius;
            Sprite picture = Theme != null ? Theme.Look(u.Team).Picture(u.Kind) : null;
            v.Body.sprite = picture != null ? picture : SpriteFactory.Unit(u.Kind, u.Team, r);
            v.Scale = (picture != null ? MaviKirmizi.Theme.SideLook.Scale(picture) * r : 1f) * Growth(u);
            // Pictures stand on their bottom edge, placeholders are drawn around the middle.
            v.Ground = picture != null ? MaviKirmizi.Theme.Feet * r : 0f;
            v.Walk = v.Hurt = v.LastLunge = 0f;
            v.LastHealth = u.Health;
            v.LastX = u.X;
            v.LastY = u.Y;
            v.Shadow.transform.localPosition = new Vector3(0f, -r * 0.85f / Stage.PixelsPerUnit, 0f);
            v.Shadow.transform.localScale = Vector3.one * (2.1f * r * Growth(u) / Stage.PixelsPerUnit);
            // Across the feet and in the colour of the side, so it is clear whose health it is.
            v.BarBack.transform.localPosition = new Vector3(0f, -(MaviKirmizi.Theme.Feet * r - 2f) / Stage.PixelsPerUnit, 0f);
            v.BarBack.transform.localScale = new Vector3((2f * r + 4f) / Stage.PixelsPerUnit, 0.1f, 1f);
            v.BarFill.color = Color.Lerp(Palette.Of(u.Team), Color.white, 0.35f);
            v.Root.SetActive(true);
            Place(u, v, 0f);
        }

        private View CreateView()
        {
            var root = new GameObject("Unit");
            root.transform.SetParent(_root, false);
            var v = new View
            {
                Root = root,
                Shadow = Stage.Sprite(root.transform, _material, "Shadow", SpriteFactory.Shadow, Stage.Shadows),
                Body = Stage.Sprite(root.transform, _material, "Body", null, Stage.Units),
                BarBack = Stage.Sprite(root.transform, _material, "Bar back", SpriteFactory.Square, Stage.Bars),
                BarFill = Stage.Sprite(root.transform, _material, "Bar fill", SpriteFactory.Square, Stage.Bars + 1)
            };
            v.BarBack.color = Color.black;
            return v;
        }

        private void Release(Unit u)
        {
            if (!_views.Remove(u, out View v)) return;
            v.Root.SetActive(false);
            _freeViews.Push(v);
        }

        private void OnDied(Unit u)
        {
            Release(u);
            bool giant = u.Kind == UnitKind.Giant;
            Color c = u.Kind == UnitKind.Guard ? Palette.TeamMuted[(int)u.Team] : Palette.Of(u.Team);
            float y = Stage.FieldY(u.Y);
            _effects.Ring(u.X, y, u.Stats.radius, c);
            _effects.Burst(u.X, y, giant ? 16 : 5, giant ? 34f : 17f, giant ? 420f : 230f, c);
            _effects.Smoke(u.X, y, u.Stats.radius * 2f, new Color(1f, 1f, 1f, 0.55f));
        }

        private void OnShot(Shot s) => _effects.Arrow(s);

        private void Strike(Unit u)
        {
            if (u.Kind != UnitKind.Archer) Struck?.Invoke(u);
            float r = u.Stats.radius, y = Stage.FieldY(u.Y) + Battle.Forward(u.Team) * r * 1.2f;
            if (u.Stats.splashRadius > 0f)
            {
                _effects.Ring(u.X, y, u.Stats.splashRadius * 0.55f, new Color(1f, 0.9f, 0.6f, 0.8f));
                _effects.Burst(u.X, y, 6, 22f, 330f, Palette.Hex(0xffc04a));
            }
            else if (u.Kind != UnitKind.Archer) _effects.Burst(u.X, y, 2, 12f, 200f, Palette.Hex(0xfff0b0));
        }

        private void OnCleared()
        {
            foreach (View v in _views.Values)
            {
                v.Root.SetActive(false);
                _freeViews.Push(v);
            }
            _views.Clear();
        }
    }
}
