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
        private readonly Dictionary<int, float> _enemySpawnTimes = new();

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
            EventBus.Subscribe<EnemyActivatedEvent>(OnEnemyActivated);
            EventBus.Subscribe<EnemyDeathEvent>(OnEnemyDeath);
            EventBus.Subscribe<HealerHealTickEvent>(OnHealerHealTick);
            EventBus.Subscribe<EnemyAttackResolvedEvent>(OnEnemyAttackResolved);
            EventBus.Subscribe<MeleeComboResolvedEvent>(OnMeleeComboResolved);
            EventBus.Subscribe<RangedBlockResolvedEvent>(OnRangedBlockResolved);
            EventBus.Subscribe<BruteChargeResolvedEvent>(OnBruteChargeResolved);
            EventBus.Subscribe<ShopRoomEnteredEvent>(OnShopRoomEntered);
            EventBus.Subscribe<ShopPurchaseEvent>(OnShopPurchase);
            EventBus.Subscribe<ShopRerollEvent>(OnShopReroll);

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
            _enemySpawnTimes.Clear();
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
            _enemySpawnTimes.Clear();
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
            EventBus.Unsubscribe<EnemyActivatedEvent>(OnEnemyActivated);
            EventBus.Unsubscribe<EnemyDeathEvent>(OnEnemyDeath);
            EventBus.Unsubscribe<HealerHealTickEvent>(OnHealerHealTick);
            EventBus.Unsubscribe<EnemyAttackResolvedEvent>(OnEnemyAttackResolved);
            EventBus.Unsubscribe<MeleeComboResolvedEvent>(OnMeleeComboResolved);
            EventBus.Unsubscribe<RangedBlockResolvedEvent>(OnRangedBlockResolved);
            EventBus.Unsubscribe<BruteChargeResolvedEvent>(OnBruteChargeResolved);
            EventBus.Unsubscribe<ShopRoomEnteredEvent>(OnShopRoomEntered);
            EventBus.Unsubscribe<ShopPurchaseEvent>(OnShopPurchase);
            EventBus.Unsubscribe<ShopRerollEvent>(OnShopReroll);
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
        
        private void OnEnemyActivated(EnemyActivatedEvent e)
        {
            if (_run == null) return;

            _enemySpawnTimes[e.EnemyId] = Time.time;
            GetOrCreateEnemyStats(e.EnemyType).spawned++;
        }

        private void OnEnemyDeath(EnemyDeathEvent e)
        {
            if (_run == null) return;

            _run.enemiesKilled++;
            var stats = GetOrCreateEnemyStats(e.EnemyType);
            stats.killed++;

            if (_enemySpawnTimes.TryGetValue(e.EnemyId, out float spawnTime))
            {
                stats.totalTimeToKillSeconds += Time.time - spawnTime;
                _enemySpawnTimes.Remove(e.EnemyId);
            }
        }

        private void OnHealerHealTick(HealerHealTickEvent e)
        {
            if (_run == null) return;

            _run.healerHealTicks++;
            _run.healerAttemptedHeal += e.AttemptedHeal;
            _run.healerActualHeal += e.ActualHeal;
        }

        private RunTelemetryPayload.EnemyTypeStatsEntry GetOrCreateEnemyStats(string enemyType)
        {
            for (int i = 0; i < _run.enemyStats.Count; i++)
            {
                if (_run.enemyStats[i].enemyType == enemyType)
                    return _run.enemyStats[i];
            }

            var entry = new RunTelemetryPayload.EnemyTypeStatsEntry { enemyType = enemyType };
            _run.enemyStats.Add(entry);
            return entry;
        }
        
        private void OnEnemyAttackResolved(EnemyAttackResolvedEvent e)
        {
            if (_run == null) return;
            var stats = GetOrCreateEnemyStats(e.EnemyType);
            stats.attacksTotal++;
            if (e.HitPlayer) stats.attacksHit++;
        }

        private void OnMeleeComboResolved(MeleeComboResolvedEvent e)
        {
            if (_run == null) return;
            _run.meleeCombosTotal++;
            if (e.HitPlayer) _run.meleeCombosHit++;
        }

        private void OnRangedBlockResolved(RangedBlockResolvedEvent e)
        {
            if (_run == null) return;
            _run.rangedBlocksTotal++;
            if (e.BlockedAny) _run.rangedBlocksSuccessful++;
            _run.rangedProjectilesBlocked += e.ProjectilesBlocked;
        }

        private void OnBruteChargeResolved(BruteChargeResolvedEvent e)
        {
            if (_run == null) return;
            _run.bruteChargesTotal++;
            if (e.HitPlayer) _run.bruteChargesHitPlayer++;
            if (e.BlockedByShield) _run.bruteChargesBlockedByShield++;
            if (e.HitObstacle) _run.bruteChargesHitObstacle++;
        }
        
        private void OnShopRoomEntered(ShopRoomEnteredEvent e)
        {
            if (_run == null) return;
            GetOrCreateShopVisit(e.RoomIndex, e.CrystalBalance);
        }

        private void OnShopPurchase(ShopPurchaseEvent e)
        {
            if (_run == null) return;
            var visit = GetOrCreateShopVisit(e.RoomIndex, 0);
            visit.purchaseCount++;
            visit.madePurchase = true;
        }

        private void OnShopReroll(ShopRerollEvent e)
        {
            if (_run == null) return;
            GetOrCreateShopVisit(e.RoomIndex, 0).rerollCount++;
        }

        private RunTelemetryPayload.ShopVisitEntry GetOrCreateShopVisit(int roomIndex, int entryBalance)
        {
            for (int i = 0; i < _run.shopVisits.Count; i++)
            {
                var v = _run.shopVisits[i];
                if (v.floor == _run.floorReached && v.roomIndex == roomIndex)
                    return v;
            }

            var entry = new RunTelemetryPayload.ShopVisitEntry
            {
                floor = _run.floorReached,
                roomIndex = roomIndex,
                entryCrystalBalance = entryBalance
            };
            _run.shopVisits.Add(entry);
            return entry;
        }

        #endregion
    }
}