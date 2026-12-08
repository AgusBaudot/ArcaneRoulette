using System;
using System.IO;
using ArcaneRoulette.Telemetry;
using UnityEngine;

namespace Meta
{
    [Serializable]
    public class TelemetrySaveData
    {
        public string PlayerId;
        public int RunNumber;
    }

    public sealed class TelemetryContext : ITelemetryContext
    {
        private string FilePath => Path.Combine(Application.persistentDataPath, "telemetry_vault.json");
        private readonly TelemetrySaveData _data;

        public string PlayerId => _data.PlayerId;
        public int RunNumber => _data.RunNumber;
        public int MetaLevel => 0; // Mocked until MetaProgression is implemented

        public TelemetryContext()
        {
            _data = LoadOrCreate();
        }

        public void IncrementRunNumber()
        {
            _data.RunNumber++;
            Save();
        }

        private TelemetrySaveData LoadOrCreate()
        {
            TelemetrySaveData data = null;

            if (File.Exists(FilePath))
            {
                try
                {
                    data = JsonUtility.FromJson<TelemetrySaveData>(File.ReadAllText(FilePath));
                }
                catch (Exception e)
                {
                    Debug.LogError($"[TelemetryContext] Failed to read telemetry vault: {e.Message}");
                }
            }

            bool dirty = false;
            if (data == null)
            {
                data = new TelemetrySaveData();
                dirty = true;
            }

            if (string.IsNullOrEmpty(data.PlayerId))
            {
                data.PlayerId = Guid.NewGuid().ToString("N");
                dirty = true;
            }

            if (data.RunNumber < 0)
            {
                data.RunNumber = 0;
                dirty = true;
            }

            if (dirty) Save();
            return data;
        }

        private void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(_data, true));
            }
            catch (Exception e)
            {
                Debug.LogError($"[TelemetryContext] Failed to write telemetry vault: {e.Message}");
            }
        }
    }
}