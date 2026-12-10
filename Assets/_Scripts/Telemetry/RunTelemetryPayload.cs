using System;
using System.Collections.Generic;

namespace ArcaneRoulette.Telemetry
{
    /// <summary>
    /// One JSON document per finished run. JsonUtility serializes public fields
    /// (and Lists of [Serializable] classes), but NOT Dictionary.
    /// Bump schemaVersion whenever you change the shape so Python/R can branch on it.
    /// </summary>
    [Serializable]
    public sealed class RunTelemetryPayload
    {
        public int schemaVersion = 1;

        // --- Required identity block ---
        public string runId;            // unique per run; also the DB key (makes retries idempotent)
        public string playerId;         // anonymous GUID
        public int runNumber;
        public string gameVersion;
        public int metaprogressionLevel;

        #region Run summary

        public string endedAtUtc;       // ISO 8601
        public float durationSeconds;
        public int floorReached;

        #endregion

        #region Combat

        public int enemiesKilled;
        public int damageTaken;
        public int hitsTaken;
        public int hitsDealt;
        public int damageDealt;
        public List<string> runesCollected = new List<string>();
        public List<ElementalCombatEntry> elementalBreakdown = new();

        #endregion
        
        #region Economy & Pacing

        public int currencyEarned;
        public int currencySpent;
        public int destructiblesDestroyed;
        public List<RoomClearEntry> roomsCleared = new();

        #endregion

        #region Spells & Loadout

        public List<LoadoutSnapshotEntry> loadoutSnapshots = new();
        public List<SpellUpdateEntry> spellUpdates = new();

        #endregion

        #region Shop

        public List<ShopVisitEntry> shopVisits = new();

        #endregion

        #region Enemies

        public List<EnemyTypeStatsEntry> enemyStats = new();
        public int healerHealTicks;
        public float healerAttemptedHeal;
        public float healerActualHeal;
        public int meleeCombosTotal;
        public int meleeCombosHit;
        public int rangedBlocksTotal;
        public int rangedBlocksSuccessful;
        public int rangedProjectilesBlocked;
        public int bruteChargesTotal;
        public int bruteChargesHitPlayer;
        public int bruteChargesBlockedByShield;
        public int bruteChargesHitObstacle;

        #endregion
        
        public string outcome = "abandoned";

        #region Data Structures

        [Serializable]
        public sealed class ElementalCombatEntry
        {
            public string element;
            public string effectiveness;
            public int hits;
            public int totalDamage;
        }

        [Serializable]
        public sealed class RoomClearEntry
        {
            public int floor;
            public int roomIndex;
            public string roomType;
            public float durationSeconds;
            public int damageTaken;
            public int destructiblesDestroyed;
            public int destructiblesTotal;

        }

        [Serializable]
        public sealed class RuneCountEntry
        {
            public int runeId;
            public string runeName;
            public int owned;
            public int allocated;
            public int available;
        }

        [Serializable]
        public sealed class LoadoutSnapshotEntry
        {
            public string trigger;
            public int floor;
            public List<RuneCountEntry> runes = new();
        }

        [Serializable]
        public sealed class SpellUpdateEntry
        {
            public int floor;
            public List<Foundation.SpellSlotSnapshot> slots = new();
        }

        [Serializable]
        public sealed class EnemyTypeStatsEntry
        {
            public string enemyType;
            public int spawned;
            public int killed;
            public float totalTimeToKillSeconds;
            public int attacksTotal;
            public int attacksHit;
        }

        [Serializable]
        public sealed class ShopVisitEntry
        {
            public int floor;
            public int roomIndex;
            public int entryCrystalBalance;
            public int purchaseCount;
            public bool madePurchase;
            public int rerollCount;
        }

        #endregion
    }
}