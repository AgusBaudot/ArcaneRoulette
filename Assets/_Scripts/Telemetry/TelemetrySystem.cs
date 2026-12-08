using System;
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
        readonly TelemetryConfigSO _config;
        readonly ITelemetryContext _ctx;
        readonly TelemetryUploader _uploader;

        RunTelemetryPayload _run;
        float _runStartTime;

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
            if (!_config.enabled) return;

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

            _run.durationSeconds = Time.time - _runStartTime;
            _run.endedAtUtc = DateTime.UtcNow.ToString("o");
            _run.metaprogressionLevel = _ctx.MetaLevel;

            var finished = _run;
            _run = null;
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
                return;
            }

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

        #endregion
    }
}