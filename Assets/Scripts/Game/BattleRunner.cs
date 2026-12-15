using System;
using System.Collections.Generic;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>Scene entry point: feeds events to the match in fixed steps and draws the result.</summary>
    public sealed class BattleRunner : MonoBehaviour
    {
        public const float Tick = 1f / 60f;

        [SerializeField] private GameConfig config;
        [SerializeField] private Camera stageCamera;

        private readonly List<ILiveEventSource> _sources = new List<ILiveEventSource>();
        private readonly List<LiveEvent> _events = new List<LiveEvent>();
        private UnitViews _units;
        private NameLabels _names;
        private Hud _hud;
        private Effects _effects;
        public Effects Effects => _effects;
        private float _pending;

        public Match Match { get; private set; }
        public FakeLiveEventSource Fake { get; private set; }
        public IReadOnlyList<ILiveEventSource> Sources => _sources;
        public int VisibleUnits => _units.VisibleUnits;
        public NameLabels Names => _names;

        public IReadOnlyList<Theme> Themes => config.themes;
        public Theme Theme { get; private set; }
        /// <summary>Picked during a round; it starts when that round is over.</summary>
        public Theme PendingTheme { get; private set; }
        /// <summary>False until the streamer picks the first theme. Events wait meanwhile and are not lost.</summary>
        public bool Started { get; private set; }

        /// <summary>Above 1 only in tests.</summary>
        public float Speed { get; set; } = 1f;

        private void Awake()
        {
            Application.runInBackground = true; // the streamer works in other windows
            if (!Application.isEditor)
            {
                // The stream shows 60 frames; more would only take power from OBS on the same computer.
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;
            }
            int seed = Environment.TickCount;
            Match = new Match(config.rules, seed);
            Fake = new FakeLiveEventSource(seed + 1);
            Match.RoundEnded += _ => Fake.ForgetSides();
            _sources.Add(Fake);
            _effects = new Effects(NewChild("Effects"), config.spriteMaterial);
            _hud = new Hud(NewChild("Hud"), config.spriteMaterial, Match, config.rules, _effects);
            _units = new UnitViews(NewChild("Units"), config.spriteMaterial, Match.Battle, _effects);
            _names = new NameLabels(NewChild("Names"), config.spriteMaterial, Match, config.nameStyle);
            ApplyTheme(config.themes[0]);
            Match.RoundEnded += _ =>
            {
                if (PendingTheme != null) ApplyTheme(PendingTheme);
            };
            gameObject.AddComponent<ThemeMenu>();
            // Tests and measurements have nobody to answer the menu.
            Started = Application.isBatchMode || FrameProbe.StartIfRequested(this);
        }

        /// <summary>Starts the first round with this theme, or switches between rounds: at once in the break, otherwise when the round ends.</summary>
        public void SelectTheme(Theme theme)
        {
            if (Started && !Match.InIntermission)
            {
                PendingTheme = theme == Theme ? null : theme;
                return;
            }
            if (theme != Theme) ApplyTheme(theme);
            Started = true;
        }

        private void ApplyTheme(Theme theme)
        {
            Theme = theme;
            PendingTheme = null;
            Palette.SetTeams(theme.bottom.color, theme.top.color);
            Match.ChangeSides(theme.ToSides());
            Fake.BlueWord = theme.bottom.words[0];
            Fake.RedWord = theme.top.words[0];
            Fake.ForgetSides();
            _units.Theme = _names.Theme = theme;
            _hud.ApplyTheme(theme);
        }

        private void Update()
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime) * Speed;
            if (Started) _pending += dt;
            while (_pending >= Tick)
            {
                _pending -= Tick;
                StepOnce();
            }
            _units.Sync(dt);
            _effects.Sync(dt);
            _names.Sync(dt);
            _hud.Sync(dt);
            FitCamera();
        }

        private void StepOnce()
        {
            foreach (ILiveEventSource source in _sources) source.Poll(Tick, _events);
            foreach (LiveEvent e in _events)
            {
                // One malformed event must not stop the stream.
                try { Match.Handle(e); }
                catch (Exception ex) { Debug.LogException(ex, this); }
            }
            _events.Clear();
            Match.Step(Tick);
        }

        // The whole stage stays visible in any window shape.
        private void FitCamera()
        {
            float half = Stage.Height / 2f / Stage.PixelsPerUnit;
            stageCamera.orthographicSize = Mathf.Max(half, Stage.Width / 2f / Stage.PixelsPerUnit / stageCamera.aspect);
        }

        private Transform NewChild(string childName)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            return go.transform;
        }
    }
}
