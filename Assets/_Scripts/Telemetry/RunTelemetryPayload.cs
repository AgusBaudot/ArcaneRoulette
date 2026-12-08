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

        // --- Run summary ---
        public string endedAtUtc;       // ISO 8601
        public float durationSeconds;
        public int floorReached;

        // --- Accumulated by TelemetrySystem (extend freely) ---
        public int enemiesKilled;
        public int damageTaken;
        public int hitsTaken;
        public int hitsDealt;
        public int damageDealt;
        public List<string> runesCollected = new List<string>();
        public List<ElementalCombatEntry> elementalBreakdown = new();

        [Serializable]
        public sealed class ElementalCombatEntry
        {
            public string element;
            public string effectiveness;
            public int hits;
            public int totalDamage;
        }
        
        public string outcome = "abandoned";
    }
}