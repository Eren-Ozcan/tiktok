using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MaviKirmizi
{
    public enum NameStyle
    {
        /// <summary>One name above every unit, wherever it lands.</summary>
        Plain,
        /// <summary>One name per unit, moved to the nearest free spot, with a line to its unit.</summary>
        Stacked,
        /// <summary>Units of one viewer that stand together share a name: "Ayşe x5".</summary>
        Grouped,
        /// <summary>New units, giants and the top three in big letters, everyone else small.</summary>
        Priority
    }

    /// <summary>Draws the senders' names. Every named unit is always covered by a label.</summary>
    public sealed class NameLabels
    {
        private const float LayoutSeconds = 1f / 15f;
        private const float GroupDistance = 170f;
        private const float NewUnitSeconds = 3f;
        private const float TopEdge = 320f, BottomEdge = 1380f;
        private const int CellWidth = 9, CellHeight = 6; // 120 columns fit two 64-bit masks

        private sealed class Label
        {
            public TextMeshPro Text;
            public SpriteRenderer Line;
            public string Shown;
            public float Size, Width; // stage pixels
            public int UnitId;
            public bool Fresh;
            public float HomeX, HomeY, UnitTop; // where it would sit without neighbours
            public float OffsetX, OffsetY, TargetX, TargetY;
            public int Rank;
            public bool Used;
            public Color Color;
        }

        private readonly Transform _root;
        private readonly Material _material;
        private readonly Match _match;
        private readonly Dictionary<Unit, Label> _labels = new Dictionary<Unit, Label>();
        private readonly Stack<Label> _free = new Stack<Label>();
        private readonly List<Label> _order = new List<Label>();
        private readonly List<Unit> _gone = new List<Unit>();
        private readonly List<Unit> _named = new List<Unit>();
        private readonly Dictionary<string, List<Group>> _groups = new Dictionary<string, List<Group>>();
        private readonly Stack<Group> _freeGroups = new Stack<Group>();
        private readonly ulong[] _left = new ulong[1920 / CellHeight], _right = new ulong[1920 / CellHeight]; // taken cells
        private readonly List<Vector2> _spots = new List<Vector2>();
        private float _layoutTimer, _glide;
        private NameStyle _style;

        private sealed class Group
        {
            public Unit Lead;
            public int Units, Count; // Count: units the viewer sent, so a merged one counts as many
            public float SumX, Top;
            public bool Giant;
        }

        public NameLabels(Transform root, Material material, Match match, NameStyle style)
        {
            _root = root;
            _material = material;
            _match = match;
            _style = style;
            // Free spots are tried from near to far; going up is cheaper than going sideways or down. Down matters at the top castle.
            for (int up = -12; up <= 14; up++)
                for (int side = -4; side <= 4; side++)
                    if (up != 0 || side != 0) _spots.Add(new Vector2(side * 0.5f, up));
            _spots.Sort((a, b) => Cost(a).CompareTo(Cost(b)));
            float Cost(Vector2 s) => Mathf.Abs(s.x) * 2.5f + (s.y >= 0 ? s.y : -s.y * 2.5f);
        }

        /// <summary>Tells how tall the units are, because names stand above their heads.</summary>
        public Theme Theme { get; set; }

        public NameStyle Style
        {
            get => _style;
            set
            {
                _style = value;
                Clear();
            }
        }

        public int Count => _labels.Count;

        /// <summary>Labels that found no free spot in the last layout and cover, or are covered by, another name.</summary>
        public int Overlapping { get; private set; }

        public bool Shows(string owner)
        {
            foreach (Unit u in _labels.Keys) if (u.Owner == owner) return true;
            return false;
        }

        public void Clear()
        {
            foreach (Label l in _labels.Values) Release(l);
            _labels.Clear();
            _layoutTimer = 0f;
        }

        public void Sync(float dt)
        {
            _glide = 1f - Mathf.Exp(-12f * dt);
            foreach (Label l in _labels.Values) l.Used = false;
            _named.Clear();
            foreach (Unit u in _match.Battle.Units) if (u.Owner != null) _named.Add(u);

            if (_style == NameStyle.Grouped) PlaceGroups();
            else foreach (Unit u in _named) PlaceUnit(u);

            _gone.Clear();
            foreach (KeyValuePair<Unit, Label> p in _labels) if (!p.Value.Used) _gone.Add(p.Key);
            foreach (Unit u in _gone)
            {
                Release(_labels[u]);
                _labels.Remove(u);
            }

            _layoutTimer -= dt;
            if (_layoutTimer <= 0f)
            {
                _layoutTimer = LayoutSeconds;
                Layout();
            }
            Draw(dt);
        }

        private void PlaceUnit(Unit u)
        {
            bool giant = u.Kind == UnitKind.Giant;
            float size = giant ? 34f : 24f;
            int rank = giant ? 1 : 2;
            Color color = Color.white;
            if (_style == NameStyle.Stacked) size = giant ? 30f : 21f;
            if (_style == NameStyle.Priority)
            {
                bool top = IsTopThree(u.Owner);
                bool big = giant || top || u.Age < NewUnitSeconds;
                size = giant ? 36f : big ? 28f : 16f;
                rank = top ? 0 : big ? 1 : 2;
                color = top ? Palette.Hex(0xffd84a) : big ? Color.white : new Color(1f, 1f, 1f, 0.85f);
            }
            Place(u, Stage.Shorten(u.Owner, 12) + (u.Size > 1 ? " x" + u.Size : ""), size, rank, color, u.X, TopOf(u));
        }

        private void PlaceGroups()
        {
            foreach (List<Group> list in _groups.Values)
            {
                foreach (Group g in list) _freeGroups.Push(g);
                list.Clear();
            }
            foreach (Unit u in _named)
            {
                if (!_groups.TryGetValue(u.Owner, out List<Group> list)) _groups[u.Owner] = list = new List<Group>();
                Group home = null;
                foreach (Group g in list)
                    if (g.Lead.Team == u.Team && Mathf.Abs(g.Lead.X - u.X) < GroupDistance && Mathf.Abs(g.Lead.Y - u.Y) < GroupDistance) { home = g; break; }
                if (home == null)
                {
                    home = _freeGroups.Count > 0 ? _freeGroups.Pop() : new Group();
                    home.Lead = u;
                    home.Units = home.Count = 0;
                    home.SumX = 0f;
                    home.Top = float.MaxValue;
                    home.Giant = false;
                    list.Add(home);
                }
                home.Units++;
                home.Count += u.Size;
                home.SumX += u.X;
                home.Top = Mathf.Min(home.Top, TopOf(u));
                home.Giant |= u.Kind == UnitKind.Giant;
            }
            foreach (List<Group> list in _groups.Values)
                foreach (Group g in list)
                {
                    string name = Stage.Shorten(g.Lead.Owner, 12);
                    Place(g.Lead, g.Count > 1 ? name + " x" + g.Count : name, g.Giant ? 34f : 26f, g.Giant ? 0 : 1, Color.white, g.SumX / g.Units, g.Top);
                }
        }

        private float TopOf(Unit u) => u.Y - Theme.Look(u.Team).TopOf(u.Kind, u.Stats.radius) * UnitViews.Growth(u);

        private bool IsTopThree(string owner)
        {
            for (int i = 0; i < 3 && i < _match.Ranking.Count; i++) if (_match.Ranking[i].Name == owner) return true;
            return false;
        }

        private void Place(Unit u, string text, float size, int rank, Color color, float x, float top)
        {
            if (!_labels.TryGetValue(u, out Label l))
            {
                _labels[u] = l = _free.Count > 0 ? _free.Pop() : Create();
                l.Text.gameObject.SetActive(true);
                l.UnitId = -1;
            }
            if (l.UnitId != u.Id)
            {
                l.UnitId = u.Id;
                l.Fresh = true;
                l.OffsetX = l.OffsetY = l.TargetX = l.TargetY = 0f;
            }
            if (l.Shown != text || l.Size != size)
            {
                l.Shown = text;
                l.Size = size;
                l.Text.fontSize = size / 10f;
                l.Text.text = text;
                l.Width = l.Text.GetPreferredValues(text).x * Stage.PixelsPerUnit + 6f;
            }
            if (l.Color != color) l.Text.color = l.Color = color;
            // A group's middle jumps when a member falls; the label glides there.
            float move = _style == NameStyle.Grouped && !l.Fresh ? _glide : 1f;
            l.HomeX += (x - l.HomeX) * move;
            l.UnitTop += (top - l.UnitTop) * move;
            l.HomeY = l.UnitTop - size * 0.7f;
            l.Rank = rank;
            l.Used = true;
        }

        // Important labels choose first, then older units. A label keeps its last spot while that is free, so names do not hop.
        private void Layout()
        {
            _order.Clear();
            _order.AddRange(_labels.Values);
            _order.Sort((a, b) => a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank) : a.UnitId.CompareTo(b.UnitId));
            System.Array.Clear(_left, 0, _left.Length);
            System.Array.Clear(_right, 0, _right.Length);
            Overlapping = 0;

            foreach (Label l in _order)
            {
                if (!TryTake(l, 0f, 0f) && !TryTake(l, l.TargetX, l.TargetY))
                {
                    bool found = false;
                    if (_style != NameStyle.Plain)
                        foreach (Vector2 s in _spots)
                            if (TryTake(l, s.x * l.Width, -s.y * l.Size * 1.05f)) { found = true; break; }
                    if (!found)
                    {
                        l.TargetX = l.TargetY = 0f;
                        Overlapping++;
                    }
                }
                if (!l.Fresh) continue;
                l.Fresh = false;
                l.OffsetX = l.TargetX;
                l.OffsetY = l.TargetY;
            }
        }

        private bool TryTake(Label l, float dx, float dy)
        {
            float x = l.HomeX + dx, y = l.HomeY + dy, half = l.Width / 2f;
            // Draw slides a label at its own unit inwards, so the side edges only rule out moved labels.
            if (dx == 0f && dy == 0f) x = Mathf.Clamp(x, half, Stage.Width - half);
            if (x - half < 0f || x + half > Stage.Width || y < TopEdge || y > BottomEdge) return false;

            int c0 = (int)((x - half) / CellWidth), c1 = Mathf.Min(119, (int)((x + half) / CellWidth));
            int r0 = (int)((y - l.Size / 2f) / CellHeight), r1 = (int)((y + l.Size / 2f) / CellHeight) - 1;
            ulong left = Mask(c0, c1), right = Mask(c0 - 60, c1 - 60);
            for (int r = r0; r <= r1; r++) if ((_left[r] & left) != 0 || (_right[r] & right) != 0) return false;
            for (int r = r0; r <= r1; r++)
            {
                _left[r] |= left;
                _right[r] |= right;
            }
            l.TargetX = dx;
            l.TargetY = dy;
            return true;
        }

        /// <summary>Bits from..to of one 60-column half; empty when the span lies outside it.</summary>
        private static ulong Mask(int from, int to)
        {
            from = Mathf.Max(from, 0);
            to = Mathf.Min(to, 59);
            return from > to ? 0UL : (ulong.MaxValue >> (63 - (to - from))) << from;
        }

        private void Draw(float dt)
        {
            foreach (Label l in _labels.Values)
            {
                l.OffsetX += (l.TargetX - l.OffsetX) * _glide;
                l.OffsetY += (l.TargetY - l.OffsetY) * _glide;
                float x = l.HomeX + l.OffsetX, y = l.HomeY + l.OffsetY;
                // A name wider than the space beside its unit slides inwards instead of leaving the screen.
                x = Mathf.Clamp(x, l.Width / 2f, Stage.Width - l.Width / 2f);
                l.Text.transform.localPosition = Stage.ToWorld(x, y);
                l.Text.sortingOrder = Stage.Names + 10 + (3 - l.Rank) * 10;

                float fromY = y + l.Size * 0.5f, dx = l.HomeX - x, dy = l.UnitTop - fromY;
                bool far = _style != NameStyle.Plain && Mathf.Abs(l.OffsetX) + Mathf.Abs(l.OffsetY) > l.Size * 1.2f && dy > 4f;
                l.Line.enabled = far;
                if (!far) continue;
                l.Line.transform.localPosition = Stage.ToWorld(x + dx / 2f, fromY + dy / 2f);
                l.Line.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-dy, dx) * Mathf.Rad2Deg);
                l.Line.transform.localScale = new Vector3(Mathf.Sqrt(dx * dx + dy * dy) / Stage.PixelsPerUnit, 0.02f, 1f);
            }
        }

        private Label Create()
        {
            var l = new Label
            {
                Text = Stage.Text(_root, "Name", 0, 0, 24, Color.white, Stage.Names),
                Line = Stage.Sprite(_root, _material, "Name line", SpriteFactory.Square, Stage.Names),
                Color = Color.white
            };
            l.Line.color = new Color(1f, 1f, 1f, 0.55f);
            return l;
        }

        private void Release(Label l)
        {
            l.Text.gameObject.SetActive(false);
            l.Line.enabled = false;
            _free.Push(l);
        }
    }
}
