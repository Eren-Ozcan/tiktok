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
        public Sounds Sounds { get; private set; }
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

        public IReadOnlyList<Cup> Cups => config.cups;
        /// <summary>The running tournament, or null.</summary>
        public Cup Cup { get; private set; }
        public Cup PendingCup { get; private set; }
        public Tournament Tournament { get; private set; }
        private Theme _matchTheme; // of the current tournament match, made while playing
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
            if (ShouldRaisePriority(config, Application.isEditor)) GamePriority.Raise();
            int seed = Environment.TickCount;
            Match = new Match(config.rules, seed);
            Fake = new FakeLiveEventSource(seed + 1);
            Match.RoundEnded += _ => Fake.ForgetSides();
            _sources.Add(Fake);
            _effects = new Effects(NewChild("Effects"), config.spriteMaterial);
            _hud = new Hud(NewChild("Hud"), config.spriteMaterial, Match, config.rules, _effects);
            _units = new UnitViews(NewChild("Units"), config.spriteMaterial, Match.Battle, _effects);
            _names = new NameLabels(NewChild("Names"), config.spriteMaterial, Match, config.nameStyle);
            Sounds = new Sounds(gameObject, config.sounds, Match, _units, config.rules.castleHealth);
            ApplyTheme(config.themes[0]);
            Match.RoundEnded += result =>
            {
                // Finishing a tournament match dresses the next one, which forgets what is pending.
                Theme theme = PendingTheme;
                Cup cup = PendingCup;
                if (Cup != null) FinishMatch(result);
                if (theme != null) LeaveCupFor(theme);
                else if (cup != null) StartCup(cup);
            };
            gameObject.AddComponent<ThemeMenu>();
            // Tests and measurements have nobody to answer the menu.
            Started = Application.isBatchMode || FrameProbe.StartIfRequested(this);
        }

        /// <summary>Only a build is raised; the editor would take the processor from the developer's other programs.</summary>
        public static bool ShouldRaisePriority(GameConfig config, bool inEditor) => config.raisePriority && !inEditor;

        /// <summary>Starts the first round with this theme, or switches between rounds: at once in the break, otherwise when the round ends.</summary>
        public void SelectTheme(Theme theme)
        {
            if (Started && !Match.InIntermission)
            {
                PendingTheme = theme == Theme ? null : theme;
                PendingCup = null;
                return;
            }
            if (theme != Theme) LeaveCupFor(theme);
            Started = true;
        }

        /// <summary>Starts a tournament or continues the stored one, with the same timing as SelectTheme.</summary>
        public void SelectCup(Cup cup)
        {
            if (Started && !Match.InIntermission)
            {
                PendingCup = cup == Cup ? null : cup;
                PendingTheme = null;
                return;
            }
            if (cup != Cup) StartCup(cup);
            Started = true;
        }

        /// <summary>Forgets the results of the running tournament and draws again. The current round is dropped.</summary>
        public void DrawAgain()
        {
            if (Cup == null) return;
            Tournament = NewTournament(Cup);
            if (!Match.InIntermission) Match.RestartRound();
            ApplyMatchTheme();
        }

        private void LeaveCupFor(Theme theme)
        {
            Cup = null;
            Tournament = null;
            ApplyTheme(theme);
            _hud.ShowTable(null, null);
        }

        private void StartCup(Cup cup)
        {
            Cup = cup;
            Tournament = CupStore.Load(cup);
            if (Tournament == null || Tournament.IsOver) Tournament = NewTournament(cup);
            ApplyMatchTheme();
        }

        private static Tournament NewTournament(Cup cup)
        {
            var t = new Tournament(cup.contestants.Length, new System.Random(Guid.NewGuid().GetHashCode()));
            CupStore.Save(cup, t);
            return t;
        }

        private void FinishMatch(RoundResult result)
        {
            if (result == RoundResult.Draw)
            {
                _hud.ShowNext("Aynı maç tekrar oynanır");
                _hud.ShowTable(Cup, Tournament);
                return;
            }
            Pairing p = Tournament.Current;
            int winner = result == RoundResult.BlueWins ? p.Bottom : p.Top;
            Tournament.Report(winner);
            bool champion = Tournament.IsOver;
            _hud.ShowWinner(Match.Sides[result == RoundResult.BlueWins ? Team.Blue : Team.Red].UpperName + (champion ? " ŞAMPİYON" : " TUR ATLADI"));
            // The next tournament follows by itself, so the stream never stops at a finished one.
            if (champion) Tournament = NewTournament(Cup);
            else CupStore.Save(Cup, Tournament);
            ApplyMatchTheme();
        }

        private void ApplyMatchTheme()
        {
            Theme old = _matchTheme;
            _matchTheme = Cup.MakeTheme(Tournament);
            ApplyTheme(_matchTheme);
            _hud.ShowTable(Cup, Tournament);
            if (old != null) Destroy(old);
        }

        private void ApplyTheme(Theme theme)
        {
            Theme = theme;
            PendingTheme = null;
            PendingCup = null;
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
            if (Started) Sounds.Sync();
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
