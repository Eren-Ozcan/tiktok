using System.Collections.Generic;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>
    /// Plays the sounds of the battle. With 240 units dozens of things happen in every frame, so each sound has a shortest
    /// distance to its last one and the voices are limited: a crowd sounds busy, not loud.
    /// </summary>
    public sealed class Sounds
    {
        private const int Voices = 14;
        private const string VolumeKey = "volume";

        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private readonly Dictionary<AudioClip, float> _last = new Dictionary<AudioClip, float>();
        private readonly SoundSet _set;
        private readonly Match _match;
        private readonly float _castleHealth;
        private readonly float[] _health = new float[Teams.Count];
        private readonly bool[] _stood = new bool[Teams.Count];
        private int _round = -1, _next;
        private float _volume;

        public Sounds(GameObject owner, SoundSet set, Match match, UnitViews units, float castleHealth)
        {
            _set = set;
            _match = match;
            _castleHealth = castleHealth;
            _volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.6f));
            if (set == null) return;
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = owner.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
                _voices[i].spatialBlend = 0f;
            }
            match.Battle.Spawned += u =>
            {
                if (u.Owner == null) return; // guards come out in silence, viewers' units are heard
                if (u.Kind == UnitKind.Giant) Play(set.giant, 0.9f, 1.2f);
                else Play(set.appear, 0.45f, 0.09f);
            };
            match.Battle.Died += u => Play(set.fall, u.Kind == UnitKind.Giant ? 0.9f : 0.35f, 0.1f);
            match.Battle.ShotFired += s => Play(set.arrow, s.FromCastle ? 0.5f : 0.3f, 0.09f);
            units.Struck += u => Play(set.sword, u.Kind == UnitKind.Giant ? 0.6f : 0.3f, 0.07f);
            match.RoundEnded += r => Play(r == RoundResult.Draw ? set.draw : set.win, 1f, 0f);
            match.Announced += (_, __) => Play(set.join, 0.4f, 0.25f);
        }

        /// <summary>0 is silent. Kept for the next start of the game.</summary>
        public float Volume
        {
            get => _volume;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(value, _volume)) return;
                _volume = value;
                PlayerPrefs.SetFloat(VolumeKey, value);
            }
        }

        /// <summary>How many sounds were started; for tests.</summary>
        public int Started { get; private set; }

        public void Sync()
        {
            if (_set == null) return;
            if (_match.Round != _round && !_match.InIntermission)
            {
                _round = _match.Round;
                Play(_set.start, 0.8f, 0f);
            }
            for (int i = 0; i < Teams.Count; i++)
            {
                float health = _match.Battle.CastleHealth((Team)i);
                if (health < _health[i] - 0.5f && !_match.InIntermission) Play(_set.castle, 0.5f, 0.22f);
                _health[i] = health;
                bool stands = _match.Battle.InLastStand((Team)i);
                // Likes can lift a castle over the line and back many times.
                if (stands && !_stood[i]) Play(_set.alarm, 0.9f, 8f);
                _stood[i] = stands;
            }
        }

        private void Play(AudioClip clip, float loudness, float pause)
        {
            if (clip == null || _volume <= 0f) return;
            float now = Time.unscaledTime;
            if (_last.TryGetValue(clip, out float last) && now - last < pause) return;
            AudioSource free = null;
            for (int i = 0; i < Voices && free == null; i++)
            {
                AudioSource v = _voices[(_next + i) % Voices];
                if (!v.isPlaying) free = v;
            }
            if (free == null)
            {
                if (loudness < 0.8f) return;
                free = _voices[_next]; // the big moments are always heard
            }
            _next = (_next + 1) % Voices;
            _last[clip] = now;
            free.clip = clip;
            free.volume = loudness * _volume;
            free.pitch = loudness < 0.8f ? Random.Range(0.9f, 1.12f) : 1f;
            free.Play();
            Started++;
        }
    }
}
