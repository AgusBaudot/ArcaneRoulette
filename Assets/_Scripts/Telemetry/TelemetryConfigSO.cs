using UnityEngine;

namespace ArcaneRoulette.Telemetry
{
    [CreateAssetMenu(menuName = "Arcane Roulette/Telemetry Config")]
    public sealed class TelemetryConfigSO : ScriptableObject
    {
        public bool enabled = true;

        [Tooltip("Realtime Database URL, no trailing slash. e.g. https://my-project-default-rtdb.firebaseio.com")]
        public string databaseUrl = "";

        [Tooltip("Firebase Project settings > General > Web API Key. Not a secret: security comes from the DB rules.")]
        public string webApiKey = "";

        public string runsPath = "runs";
    }
}