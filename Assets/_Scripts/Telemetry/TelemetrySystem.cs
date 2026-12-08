using System;
using System.Collections.Generic;
using UnityEngine;
using Foundation;

namespace ArcaneRoulette.Telemetry
{
    public interface ITelemetryContext
    {
        string PlayerId { get; }
        int RunNumber { get; }
        int MetaLevel { get; }
        void IncrementRunNumber();
    }

    public sealed class TelemetrySystem : IDisposable
    {
        private readonly TelemetryConfigSO _config;
        private readonly ITelemetryContext _ctx;
        private readonly TelemetryUploader _uploader;

        private RunTelemetryPayload _run;
        private float _runStartTime;
        private RunTelemetryPayload.RoomClearEntry _activeRoom;
        private float _roomStartTime;
        private List<RunTelemetryPayload.RuneCountEntry> _lastKnownRunes = new();

        #region Lifecycle

        public TelemetrySystem(TelemetryConfigSO config, ITelemetryContext ctx)
        {
            _config = config;
            _ctx = ctx;
            _uploader = new TelemetryUploader(config);

            GameStateManager.OnRunStateInitialized += OnRunInitialized;
            EventBus.Subscribe<EndRunRequestEvent>(OnEndRun);
            EventBus.Subscribe<FloorClearedEvent>(OnFloorCleared);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<RunWonEvent>(OnRunWon);

            //Gameplay Events
            EventBus.Subscribe<DamageDealtEvent>(OnDamageDealt);
            EventBus.Subscribe<RoomStartedEvent>(OnRoomStarted);
            EventBus.Subscribe<RoomClearEvent>(OnRoomClear);
            EventBus.Subscribe<DestructibleDestroyedEvent>(OnDestructibleDestroyed);
            EventBus.Subscribe<CurrencyChangedEvent>(OnCurrencyChanged);
            EventBus.Subscribe<PassiveRoomClearEvent>(OnPassiveRoomClear);
            EventBus.Subscribe<SpellUpdatedEvent>(OnSpellUpdated);

            // Catch runs that already initialized before TelemetrySystem was constructed
            if (GameStateManager.RunState != null)
            {
                BeginRun(GameStateManager.RunState);
            }

            _uploader.Flush();
        }

        void OnRunInitialized(VolatileRunState runState) => BeginRun(runState);

        public void BeginRun(VolatileRunState runState = null)
        {
            if (!_config.enabled) 
                return;

            _ctx.IncrementRunNumber();
            _run = new RunTelemetryPayload
            {
                runId = Guid.NewGuid().ToString("N"),
                playerId = _ctx.PlayerId,
                runNumber = _ctx.RunNumber,
                gameVersion = Application.version,
                metaprogressionLevel = _ctx.MetaLevel,
                floorReached = runState != null && runState.CurrentFloor > 0 ? runState.CurrentFloor : 1,
                outcome = "abandoned"
            };
            
            _activeRoom = null;
            _lastKnownRunes = null;
            _runStartTime = Time.time;
        }

        void OnFloorCleared(FloorClearedEvent e)
        {
            if (_run != null) _run.floorReached++;
        }

        void OnPlayerDied(PlayerDiedEvent e)
        {
            if (_run != null) _run.outcome = "death";
        }

        void OnRunWon(RunWonEvent e)
        {
            if (_run != null) _run.outcome = "victory";
        }

        void OnEndRun(EndRunRequestEvent e)
        {
            if (!_config.enabled || _run == null) return;
            
            RecordLoadoutSnapshot("end_run");

            _run.durationSeconds = Time.time - _runStartTime;
            _run.endedAtUtc = DateTime.UtcNow.ToString("o");
            _run.metaprogressionLevel = _ctx.MetaLevel;


            var finished = _run;
            _run = null;
            _activeRoom = null;
            _uploader.Enqueue(finished);
        }

        public void Dispose()
        {
            GameStateManager.OnRunStateInitialized -= OnRunInitialized;
            EventBus.Unsubscribe<EndRunRequestEvent>(OnEndRun);
            EventBus.Unsubscribe<FloorClearedEvent>(OnFloorCleared);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<RunWonEvent>(OnRunWon);
            
            EventBus.Unsubscribe<DamageDealtEvent>(OnDamageDealt);
            EventBus.Unsubscribe<RoomStartedEvent>(OnRoomStarted);
            EventBus.Unsubscribe<RoomClearEvent>(OnRoomClear);
            EventBus.Unsubscribe<DestructibleDestroyedEvent>(OnDestructibleDestroyed);
            EventBus.Unsubscribe<CurrencyChangedEvent>(OnCurrencyChanged);
            EventBus.Unsubscribe<PassiveRoomClearEvent>(OnPassiveRoomClear);
            EventBus.Unsubscribe<SpellUpdatedEvent>(OnSpellUpdated);
        }

        #endregion

        #region Gameplay events

        private void OnDamageDealt(DamageDealtEvent e)
        {
            if (_run == null)
                return;

            if (e.TargetIsPlayer)
            {
                _run.damageTaken += e.FinalDamage;
                _run.hitsTaken++;

                if (_activeRoom != null)
                {
                    _activeRoom.damageTaken += e.FinalDamage;
                }
                
                return;
            }

            if (e.IsHazard)
                return;

            _run.damageDealt += e.FinalDamage;
            _run.hitsDealt++;

            string elem = e.AttackerElement.ToString();
            string eff = e.Effectiveness.ToString();

            for (int i = 0; i < _run.elementalBreakdown.Count; i++)
            {
                var entry = _run.elementalBreakdown[i];
                if (entry.element == elem && entry.effectiveness == eff)
                {
                    entry.hits++;
                    entry.totalDamage += e.FinalDamage;
                    return;
                }
            }
            
            _run.elementalBreakdown.Add(new RunTelemetryPayload.ElementalCombatEntry
            {
                element = elem,
                effectiveness = eff,
                hits = 1,
                totalDamage = e.FinalDamage
            });
        }

        private void OnRoomStarted(RoomStartedEvent e)
        {
            if (_run == null)
                return;

            _activeRoom = new RunTelemetryPayload.RoomClearEntry
            {
                floor = _run.floorReached,
                roomIndex = e.RoomIndex,
                roomType = e.RoomType,
                destructiblesTotal = e.DestructiblesTotal
            };
            _roomStartTime = Time.time;
        }

        private void OnRoomClear(RoomClearEvent e)
        {
            if (_run == null)
                return;

            if (_activeRoom != null)
            {
                _activeRoom.durationSeconds = Time.time - _roomStartTime;
                _run.roomsCleared.Add(_activeRoom);
                _activeRoom = null;
            }

            RecordLoadoutSnapshot("room_clear");
        }

        private void OnDestructibleDestroyed(DestructibleDestroyedEvent e)
        {
            if (_run == null)
                return;

            _run.destructiblesDestroyed++;
            if (_activeRoom != null)
            {
                _activeRoom.destructiblesDestroyed++;
            }
        }

        private void OnCurrencyChanged(CurrencyChangedEvent e)
        {
            if (_run == null)
                return;

            if (e.Delta > 0)
            {
                _run.currencyEarned += e.Delta;
            }
            else if (e.Delta < 0)
            {
                _run.currencySpent += -e.Delta;
            }
        }

        private void OnPassiveRoomClear(PassiveRoomClearEvent e)
        {
            if (_run == null)
                return;
            
            RecordLoadoutSnapshot("passive_room_clear");
        }

        private void OnSpellUpdated(SpellUpdatedEvent e)
        {
            if (_run == null)
                return;
            
            _run.spellUpdates.Add(new RunTelemetryPayload.SpellUpdateEntry
            {
                floor = e.Floor,
                slots = e.Slots
            });

            _lastKnownRunes = BuildRuneCounts(GameStateManager.RunState);
        }

        private void RecordLoadoutSnapshot(string trigger)
        {
            var runes = BuildRuneCounts(GameStateManager.RunState) ?? _lastKnownRunes;
            if (runes == null) return;

            _lastKnownRunes = runes;
            _run.loadoutSnapshots.Add(new RunTelemetryPayload.LoadoutSnapshotEntry
            {
                trigger = trigger,
                floor = _run.floorReached,
                runes = runes
            });
        }

        private static List<RunTelemetryPayload.RuneCountEntry> BuildRuneCounts(VolatileRunState runState)
        {
            if (runState == null) 
                return null;

            var list = new List<RunTelemetryPayload.RuneCountEntry>();
            foreach (var kvp in runState.RuneInventory)
            {
                if (kvp.Key == null) 
                    continue;

                runState.RuneAllocated.TryGetValue(kvp.Key, out int allocated);
                list.Add(new RunTelemetryPayload.RuneCountEntry
                {
                    runeId = kvp.Key.ID,
                    runeName = kvp.Key.Name,
                    owned = kvp.Value,
                    allocated = allocated,
                    available = runState.AvailableCount(kvp.Key)
                });
            }
            return list;
        }

        #endregion
    }
}