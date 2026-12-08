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

            // ---- ADD YOUR GAMEPLAY EVENTS HERE (use named methods so Dispose can unsubscribe) ----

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
        }
    }
}