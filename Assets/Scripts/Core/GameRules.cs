using System;

namespace MaviKirmizi
{
    public enum Team { Blue = 0, Red = 1 }

    public enum UnitKind { Guard = 0, Soldier = 1, Archer = 2, Knight = 3, Giant = 4 }

    public static class Teams
    {
        public const int Count = 2;
        public static Team Other(Team t) => t == Team.Blue ? Team.Red : Team.Blue;
    }

    /// <summary>Speed, range and radius are in stage pixels (1080x1920).</summary>
    [Serializable]
    public class UnitStats
    {
        public int minCoins;
        public float health;
        public float damage;
        public float speed;
        public float range;
        public float attackInterval;
        public float radius;
        /// <summary>0 means the unit hits one target only.</summary>
        public float splashRadius;
        public float splashDamageFactor;
    }

    /// <summary>Every balance number. Edited through the GameConfig asset.</summary>
    [Serializable]
    public class GameRules
    {
        public float castleHealth = 7500f;
        public float roundSeconds = 240f;
        public float intermissionSeconds = 8f;
        public float healthPerLike = 0.2f;
        public int maxUnitsPerTeam = 120;
        /// <summary>Per team and per simulation tick, so a big gift pours out instead of popping in at once.</summary>
        public int maxSpawnsPerTick = 2;
        /// <summary>
        /// When a side is full and more units than this still wait, waiting units of one viewer and kind come out
        /// as one unit with their health and damage added up. 0 turns it off.
        /// </summary>
        public int mergeAboveWaiting = 120;
        /// <summary>At most this many units in one.</summary>
        public int mergeLimit = 10;
        public float aggroRange = 320f;

        public UnitStats soldier = new UnitStats { minCoins = 1, health = 50, damage = 9, speed = 100, range = 36, attackInterval = 0.7f, radius = 21 };
        public UnitStats archer = new UnitStats { minCoins = 5, health = 60, damage = 16, speed = 75, range = 260, attackInterval = 1f, radius = 23 };
        public UnitStats knight = new UnitStats { minCoins = 20, health = 220, damage = 26, speed = 85, range = 50, attackInterval = 0.8f, radius = 34 };
        public UnitStats giant = new UnitStats { minCoins = 100, health = 900, damage = 60, speed = 45, range = 80, attackInterval = 1.1f, radius = 62, splashRadius = 110, splashDamageFactor = 0.5f };

        /// <summary>Unnamed guards that keep a quiet stage alive.</summary>
        public UnitStats guard = new UnitStats { health = 35, damage = 6, speed = 90, range = 36, attackInterval = 0.8f, radius = 18 };
        public float guardWaveSeconds = 5f;
        public int guardsPerWave = 3;
        public int maxGuardsPerTeam = 9;
        /// <summary>Waves shrink as viewers join and stop at this many active viewers.</summary>
        public int guardsGoneAtViewers = 12;
        /// <summary>A viewer counts as active for this long after their last event.</summary>
        public float viewerActiveSeconds = 90f;

        // Support for the side that is behind. Always shown on screen.

        /// <summary>
        /// Units of the side with fewer active viewers come out stronger. 0 turns it off,
        /// 1 scales health and damage each with the full viewer ratio.
        /// </summary>
        public float underdogPower = 0.6f;
        public float underdogMaxBoost = 2f;
        /// <summary>Added to both sides before comparing, which softens the ratio in tiny crowds.</summary>
        public float underdogSmoothing = 0.5f;

        /// <summary>Below this share of its health a castle makes its last stand and shoots back. 0 turns it off.</summary>
        public float lastStandShare = 0.5f;
        public float lastStandRange = 420f;
        public float lastStandInterval = 0.5f;
        /// <summary>
        /// Share of the attackers in range hit by each volley, when the last stand begins and when the castle is
        /// about to fall. A share, not a count, so it works for a quiet stream and a crowded one alike.
        /// </summary>
        public float lastStandShareHitMin = 0.2f;
        public float lastStandShareHitMax = 0.6f;
        public float lastStandDamage = 12f;

        public UnitStats Stats(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Soldier: return soldier;
                case UnitKind.Archer: return archer;
                case UnitKind.Knight: return knight;
                case UnitKind.Giant: return giant;
                default: return guard;
            }
        }

        public UnitKind KindForCoins(int coins)
        {
            if (coins >= giant.minCoins) return UnitKind.Giant;
            if (coins >= knight.minCoins) return UnitKind.Knight;
            if (coins >= archer.minCoins) return UnitKind.Archer;
            return UnitKind.Soldier;
        }
    }
}
