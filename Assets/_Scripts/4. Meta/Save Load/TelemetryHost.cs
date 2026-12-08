using ArcaneRoulette.Telemetry;
using UnityEngine;

namespace Meta
{
    public sealed class TelemetryHost : MonoBehaviour
    {
        private static TelemetryHost _instance;
        private TelemetrySystem _telemetry;

        private void Awake()
        {
            if (_instance != null)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            var config = Resources.Load<TelemetryConfigSO>("TelemetryConfig");
            if (config == null)
            {
                Debug.LogWarning("[TelemetryHost] TelemetryConfigSO not found at Resources/TelemetryConfig. Telemetry disabled.");
                return;
            }

            _telemetry = new TelemetrySystem(config, new TelemetryContext());
        }

        private void OnDestroy()
        {
            if (_instance != this) return;
            _telemetry?.Dispose();
            _instance = null;
        }
    }
}