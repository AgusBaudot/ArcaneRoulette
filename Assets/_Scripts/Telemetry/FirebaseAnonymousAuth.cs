using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ArcaneRoulette.Telemetry
{
    /// <summary>
    /// Anonymous Firebase Auth over REST (no SDK). Signs up once, stores the refresh token,
    /// and hands out valid ID tokens. Callback gets null if offline/failed.
    /// </summary>
    public sealed class FirebaseAnonymousAuth
    {
        const string PrefKey = "ar_telemetry_auth_v1";

        [Serializable] class Session { public string idToken; public string refreshToken; public long expiresAtUnix; }
        [Serializable] class SignUpResponse { public string idToken; public string refreshToken; public string expiresIn; }
        [Serializable] class RefreshResponse { public string id_token; public string refresh_token; public string expires_in; }

        readonly string _apiKey;
        readonly List<Action<string>> _waiters = new List<Action<string>>();
        Session _session;
        bool _busy;

        public FirebaseAnonymousAuth(string apiKey)
        {
            _apiKey = apiKey;
            var saved = PlayerPrefs.GetString(PrefKey, "");
            if (!string.IsNullOrEmpty(saved))
            {
                try { _session = JsonUtility.FromJson<Session>(saved); } catch { _session = null; }
            }
        }

        /// <summary>Call after a 401 so the next GetIdToken forces a refresh.</summary>
        public void Invalidate()
        {
            if (_session != null) _session.expiresAtUnix = 0;
        }

        public void GetIdToken(Action<string> callback)
        {
            if (_session != null && !string.IsNullOrEmpty(_session.idToken) && Now() < _session.expiresAtUnix - 60)
            {
                callback(_session.idToken);
                return;
            }

            _waiters.Add(callback);
            if (_busy) return;
            _busy = true;

            if (_session != null && !string.IsNullOrEmpty(_session.refreshToken)) Refresh();
            else SignUp();
        }

        void SignUp()
        {
            string url = "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=" + _apiKey;
            var req = new UnityWebRequest(url, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"returnSecureToken\":true}")),
                downloadHandler = new DownloadHandlerBuffer()
            };
            req.SetRequestHeader("Content-Type", "application/json");
            req.SendWebRequest().completed += _ =>
            {
                try
                {
                    if (req.result != UnityWebRequest.Result.Success) { Finish(null); return; }
                    var r = JsonUtility.FromJson<SignUpResponse>(req.downloadHandler.text);
                    Store(r.idToken, r.refreshToken, r.expiresIn);
                    Finish(_session.idToken);
                }
                catch (Exception e) { Debug.LogWarning("[Telemetry] Auth sign-up failed: " + e.Message); Finish(null); }
                finally { req.Dispose(); }
            };
        }

        void Refresh()
        {
            string url = "https://securetoken.googleapis.com/v1/token?key=" + _apiKey;
            string body = "grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(_session.refreshToken);
            var req = new UnityWebRequest(url, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer()
            };
            req.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
            req.SendWebRequest().completed += _ =>
            {
                try
                {
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        var r = JsonUtility.FromJson<RefreshResponse>(req.downloadHandler.text);
                        Store(r.id_token, r.refresh_token, r.expires_in);
                        Finish(_session.idToken);
                    }
                    else if (req.result == UnityWebRequest.Result.ProtocolError)
                    {
                        // Refresh token rejected (e.g. user deleted): start a fresh anonymous session.
                        _session = null;
                        PlayerPrefs.DeleteKey(PrefKey);
                        SignUp();
                    }
                    else Finish(null); // offline
                }
                catch (Exception e) { Debug.LogWarning("[Telemetry] Auth refresh failed: " + e.Message); Finish(null); }
                finally { req.Dispose(); }
            };
        }

        void Store(string idToken, string refreshToken, string expiresInSeconds)
        {
            long.TryParse(expiresInSeconds, out long secs);
            _session = new Session { idToken = idToken, refreshToken = refreshToken, expiresAtUnix = Now() + secs };
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(_session));
            PlayerPrefs.Save();
        }

        void Finish(string token)
        {
            _busy = false;
            var copy = new List<Action<string>>(_waiters);
            _waiters.Clear();
            foreach (var w in copy) w(token);
        }

        static long Now() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}