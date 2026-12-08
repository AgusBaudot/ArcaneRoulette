using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ArcaneRoulette.Telemetry
{
    /// <summary>
    /// Local outbox + HTTP PUT to Firebase Realtime Database.
    /// Every payload is written to disk FIRST, deleted only after the server confirms.
    /// PUT to runs/{runId}.json is idempotent, so a retry never creates duplicates.
    /// No MonoBehaviour and no Update needed: UnityWebRequest completion callbacks drive everything.
    /// </summary>
    public sealed class TelemetryUploader
    {
        readonly TelemetryConfigSO _config;
        readonly FirebaseAnonymousAuth _auth;
        readonly string _outboxDir;
        bool _flushing;

        public TelemetryUploader(TelemetryConfigSO config)
        {
            _config = config;
            _auth = new FirebaseAnonymousAuth(config.webApiKey);
            _outboxDir = Path.Combine(Application.persistentDataPath, "telemetry_outbox");
        }

        public void Enqueue(RunTelemetryPayload payload)
        {
            try
            {
                Directory.CreateDirectory(_outboxDir);
                File.WriteAllText(Path.Combine(_outboxDir, payload.runId + ".json"), JsonUtility.ToJson(payload));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Telemetry] Could not write outbox file: " + e.Message);
                return;
            }
            Flush();
        }

        /// <summary>Call at boot too, to resend runs that failed in earlier sessions.</summary>
        public void Flush()
        {
            if (_flushing || !_config.enabled || !Directory.Exists(_outboxDir)) return;
            string[] files = Directory.GetFiles(_outboxDir, "*.json");
            if (files.Length == 0) return;

            _flushing = true;
            SendNext(new Queue<string>(files));
        }

        void SendNext(Queue<string> queue)
        {
            if (queue.Count == 0) { _flushing = false; return; }

            string path = queue.Dequeue();
            string json;
            try { json = File.ReadAllText(path); }
            catch { SendNext(queue); return; }

            string runId = Path.GetFileNameWithoutExtension(path);

            _auth.GetIdToken(token =>
            {
                if (token == null) { _flushing = false; return; } // offline: keep files, retry next flush

                Put(runId, json, token, ok =>
                {
                    if (ok)
                    {
                        try { File.Delete(path); } catch { }
                        SendNext(queue);
                    }
                    else _flushing = false; // keep file; retry on next Flush()
                });
            });
        }

        void Put(string runId, string json, string idToken, Action<bool> done)
        {
            string url = $"{_config.databaseUrl}/{_config.runsPath}/{runId}.json?auth={idToken}";
            var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPUT)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 15
            };
            req.SetRequestHeader("Content-Type", "application/json");

            req.SendWebRequest().completed += _ =>
            {
                bool ok = req.result == UnityWebRequest.Result.Success;
                if (!ok)
                {
                    if (req.responseCode == 401) _auth.Invalidate(); // token expired or rules rejected it
                    Debug.LogWarning($"[Telemetry] Upload failed ({req.responseCode}): {req.error} {req.downloadHandler?.text}");
                }
                req.Dispose();
                done(ok);
            };
        }
    }
}