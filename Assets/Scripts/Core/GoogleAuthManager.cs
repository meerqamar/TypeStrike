using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace TypeStrike.Core
{
    [Serializable]
    [UnityEngine.Scripting.Preserve]
    public class GoogleUserProfile
    {
        public string sub;
        public string name;
        public string email;
        public string picture;

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(name)) return name;
                if (!string.IsNullOrWhiteSpace(email)) return email;
                return "Pilot";
            }
        }
    }

    [Serializable]
    [UnityEngine.Scripting.Preserve]
    internal class GoogleTokenResponse
    {
        public string access_token;
        public string id_token;
        public string refresh_token;
        public string token_type;
        public int expires_in;
        public string error;
        public string error_description;
    }

    [Serializable]
    [UnityEngine.Scripting.Preserve]
    internal class GoogleInstalledCredentials
    {
        public string client_id;
        public string client_secret;
    }

    [Serializable]
    [UnityEngine.Scripting.Preserve]
    internal class GoogleOAuthFileWrapper
    {
        public GoogleInstalledCredentials installed;
        public string client_id;
        public string client_secret;
    }

    /// <summary>
    /// Pure C# OAuth 2.0 + PKCE helpers for Google Desktop Loopback authentication.
    /// Zero Unity dependencies so it can be 100% unit tested in EditMode.
    /// </summary>
    public static class GoogleAuthLogic
    {
        public const string AuthEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
        public const string TokenEndpoint = "https://oauth2.googleapis.com/token";
        public const string UserInfoEndpoint = "https://openidconnect.googleapis.com/v1/userinfo";
        public const string DefaultScope = "openid profile email";

        public static string Base64UrlEncode(byte[] data)
        {
            if (data == null || data.Length == 0)
                return string.Empty;

            return Convert.ToBase64String(data)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        public static string GenerateCodeVerifier()
        {
            byte[] bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return Base64UrlEncode(bytes);
        }

        public static string ComputeCodeChallenge(string codeVerifier)
        {
            if (string.IsNullOrEmpty(codeVerifier))
                return string.Empty;

            using (var sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.ASCII.GetBytes(codeVerifier));
                return Base64UrlEncode(hash);
            }
        }

        public static string GenerateState()
        {
            byte[] bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return Base64UrlEncode(bytes);
        }

        public static string BuildAuthorizationUrl(string clientId, string redirectUri, string state, string codeChallenge)
        {
            return $"{AuthEndpoint}" +
                   $"?client_id={Uri.EscapeDataString(clientId ?? string.Empty)}" +
                   $"&redirect_uri={Uri.EscapeDataString(redirectUri ?? string.Empty)}" +
                   $"&response_type=code" +
                   $"&scope={Uri.EscapeDataString(DefaultScope)}" +
                   $"&state={Uri.EscapeDataString(state ?? string.Empty)}" +
                   $"&code_challenge={Uri.EscapeDataString(codeChallenge ?? string.Empty)}" +
                   $"&code_challenge_method=S256" +
                   $"&prompt=select_account";
        }

        public static bool ParseCallbackQuery(string query, string expectedState, out string code, out string error)
        {
            code = null;
            error = null;

            if (string.IsNullOrWhiteSpace(query))
            {
                error = "Empty callback query received.";
                return false;
            }

            string trimmed = query.TrimStart('?');
            string[] pairs = trimmed.Split('&');
            string receivedState = null;
            string receivedError = null;

            for (int i = 0; i < pairs.Length; i++)
            {
                if (string.IsNullOrEmpty(pairs[i])) continue;

                int eqIndex = pairs[i].IndexOf('=');
                string rawKey = eqIndex >= 0 ? pairs[i].Substring(0, eqIndex) : pairs[i];
                string rawVal = eqIndex >= 0 ? pairs[i].Substring(eqIndex + 1) : string.Empty;

                string key = Uri.UnescapeDataString(rawKey.Replace('+', ' '));
                string val = Uri.UnescapeDataString(rawVal.Replace('+', ' '));

                if (key == "code") code = val;
                else if (key == "state") receivedState = val;
                else if (key == "error") receivedError = val;
            }

            if (!string.IsNullOrEmpty(receivedError))
            {
                error = $"Google Sign-In failed: {receivedError}";
                return false;
            }

            if (!string.Equals(receivedState, expectedState, StringComparison.Ordinal))
            {
                error = "OAuth state mismatch. Please try signing in again.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                error = "No authorization code returned by Google.";
                return false;
            }

            return true;
        }

        public static bool TryParseCredentialsJson(string json, out string clientId, out string clientSecret)
        {
            clientId = string.Empty;
            clientSecret = string.Empty;

            if (string.IsNullOrWhiteSpace(json))
                return false;

            try
            {
                var parsed = JsonUtility.FromJson<GoogleOAuthFileWrapper>(json);
                if (parsed == null)
                    return false;

                if (parsed.installed != null && !string.IsNullOrWhiteSpace(parsed.installed.client_id))
                {
                    clientId = parsed.installed.client_id.Trim();
                    clientSecret = parsed.installed.client_secret != null ? parsed.installed.client_secret.Trim() : string.Empty;
                    return true;
                }

                if (!string.IsNullOrWhiteSpace(parsed.client_id))
                {
                    clientId = parsed.client_id.Trim();
                    clientSecret = parsed.client_secret != null ? parsed.client_secret.Trim() : string.Empty;
                    return true;
                }
            }
            catch
            {
                return false;
            }

            return false;
        }
    }

    /// <summary>
    /// Persists the signed-in Google pilot session and per-user Personal Best high scores in PlayerPrefs.
    /// </summary>
    public static class PlayerProfileStore
    {
        private const string PrefSub = "TypeStrike_Google_Sub";
        private const string PrefName = "TypeStrike_Google_Name";
        private const string PrefEmail = "TypeStrike_Google_Email";
        private const string PrefBestPrefix = "TypeStrike_BestScore_";

        public static void SaveSession(GoogleUserProfile profile)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.sub))
                return;

            PlayerPrefs.SetString(PrefSub, profile.sub);
            PlayerPrefs.SetString(PrefName, profile.DisplayName);
            PlayerPrefs.SetString(PrefEmail, profile.email ?? string.Empty);
            PlayerPrefs.Save();
        }

        public static GoogleUserProfile LoadSession()
        {
            string sub = PlayerPrefs.GetString(PrefSub, string.Empty);
            if (string.IsNullOrWhiteSpace(sub))
                return null;

            return new GoogleUserProfile
            {
                sub = sub,
                name = PlayerPrefs.GetString(PrefName, "Pilot"),
                email = PlayerPrefs.GetString(PrefEmail, string.Empty)
            };
        }

        public static void ClearSession()
        {
            PlayerPrefs.DeleteKey(PrefSub);
            PlayerPrefs.DeleteKey(PrefName);
            PlayerPrefs.DeleteKey(PrefEmail);
            PlayerPrefs.Save();
        }

        public static int GetBestScore(string sub)
        {
            if (string.IsNullOrWhiteSpace(sub))
                return 0;

            return PlayerPrefs.GetInt(PrefBestPrefix + sub, 0);
        }

        public static bool TryUpdateBestScore(string sub, int newScore)
        {
            if (string.IsNullOrWhiteSpace(sub) || newScore <= 0)
                return false;

            int currentBest = GetBestScore(sub);
            if (newScore > currentBest)
            {
                PlayerPrefs.SetInt(PrefBestPrefix + sub, newScore);
                PlayerPrefs.Save();
                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Runtime singleton handling Google OAuth 2.0 Sign-In (Desktop Loopback + PKCE)
    /// for Windows Standalone builds and Unity Editor.
    /// </summary>
    public class GoogleAuthManager : MonoBehaviour
    {
        public static GoogleAuthManager Instance { get; private set; }

        [Header("Google OAuth 2.0 Credentials (Desktop App)")]
        [Tooltip("Optional: Paste your Google Cloud Desktop OAuth Client ID here, or place google_oauth.json inside Assets/StreamingAssets/.")]
        [SerializeField] private string clientId = "";

        [Tooltip("Optional: Client Secret from your Google Cloud Desktop OAuth Client.")]
        [SerializeField] private string clientSecret = "";

        [SerializeField] private int authTimeoutSeconds = 180;

        public static event Action<GoogleUserProfile> OnSignedIn;
        public static event Action OnSignedOut;
        public static event Action<string> OnAuthStatusChanged;
        public static event Action<string> OnAuthError;

        private CancellationTokenSource _signInCts;
        private TcpListener _activeTcpListener;

        public GoogleUserProfile CurrentUser { get; private set; }
        public bool IsSignedIn => CurrentUser != null && !string.IsNullOrWhiteSpace(CurrentUser.sub);
        public bool IsSigningIn { get; private set; }

        public int PersonalBestScore => IsSignedIn ? PlayerProfileStore.GetBestScore(CurrentUser.sub) : 0;

        public bool HasCredentials
        {
            get
            {
                ResolveCredentials(out string id, out _);
                return !string.IsNullOrWhiteSpace(id);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            // CRITICAL for Windows Standalone builds: keep Unity alive while the user signs in via Chrome/Edge!
            Application.runInBackground = true;
            CurrentUser = PlayerProfileStore.LoadSession();
        }

        private void OnDestroy()
        {
            CancelSignIn();
        }

        public void BeginSignIn()
        {
            if (IsSigningIn) return;
            _ = SignInAsync();
        }

        /// <summary>
        /// Allows players in public/offline release builds (where google_oauth.json is not bundled)
        /// to enter the game immediately as Pilot Echo with local Personal Best tracking.
        /// </summary>
        public void SignInAsGuest()
        {
            CancelSignIn();
            var guest = new GoogleUserProfile
            {
                sub = "guest_pilot_local",
                name = "Pilot Echo",
                email = string.Empty
            };
            CurrentUser = guest;
            PlayerProfileStore.SaveSession(guest);
            OnAuthStatusChanged?.Invoke("Signed in as Pilot Echo (Guest)");
            OnSignedIn?.Invoke(guest);
        }

        public void CancelSignIn()
        {
            if (_signInCts != null && !_signInCts.IsCancellationRequested)
            {
                _signInCts.Cancel();
            }

            StopActiveListener();
        }

        public void SignOut()
        {
            CancelSignIn();
            PlayerProfileStore.ClearSession();
            CurrentUser = null;
            OnSignedOut?.Invoke();
            OnAuthStatusChanged?.Invoke("Signed out.");
        }

        public bool RecordRunScore(int score)
        {
            if (!IsSignedIn) return false;
            return PlayerProfileStore.TryUpdateBestScore(CurrentUser.sub, score);
        }

        private void ResolveCredentials(out string resolvedId, out string resolvedSecret)
        {
            resolvedId = clientId != null ? clientId.Trim() : string.Empty;
            resolvedSecret = clientSecret != null ? clientSecret.Trim() : string.Empty;

            if (!string.IsNullOrWhiteSpace(resolvedId))
                return;

            try
            {
                string jsonPath = Path.Combine(Application.streamingAssetsPath, "google_oauth.json");
                if (File.Exists(jsonPath))
                {
                    string json = File.ReadAllText(jsonPath);
                    GoogleAuthLogic.TryParseCredentialsJson(json, out resolvedId, out resolvedSecret);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GoogleAuthManager] Failed reading StreamingAssets/google_oauth.json: {ex.Message}");
            }
        }

        private async Task SignInAsync()
        {
            ResolveCredentials(out string effectiveClientId, out string effectiveClientSecret);
            if (string.IsNullOrWhiteSpace(effectiveClientId))
            {
                const string missingMsg = "Google OAuth Client ID missing. Set it on GameManager > GoogleAuthManager or Assets/StreamingAssets/google_oauth.json.";
                Debug.LogWarning($"[GoogleAuthManager] {missingMsg}");
                OnAuthError?.Invoke(missingMsg);
                return;
            }

            IsSigningIn = true;
            _signInCts?.Dispose();
            _signInCts = new CancellationTokenSource(TimeSpan.FromSeconds(Mathf.Max(30, authTimeoutSeconds)));
            CancellationToken ct = _signInCts.Token;

            try
            {
                _activeTcpListener = new TcpListener(IPAddress.Loopback, 0);
                _activeTcpListener.Start();
                int port = ((IPEndPoint)_activeTcpListener.LocalEndpoint).Port;
                string redirectUri = $"http://127.0.0.1:{port}/";

                string state = GoogleAuthLogic.GenerateState();
                string verifier = GoogleAuthLogic.GenerateCodeVerifier();
                string challenge = GoogleAuthLogic.ComputeCodeChallenge(verifier);
                string authUrl = GoogleAuthLogic.BuildAuthorizationUrl(effectiveClientId, redirectUri, state, challenge);

                Debug.Log($"[GoogleAuthManager] Starting OAuth loopback listener on {redirectUri}");
                OnAuthStatusChanged?.Invoke("Opening browser for Google Sign-In...");
                Application.OpenURL(authUrl);

                string callbackQuery = await WaitForTcpCallbackAsync(_activeTcpListener, state, ct);
                StopActiveListener();

                if (string.IsNullOrEmpty(callbackQuery))
                {
                    OnAuthError?.Invoke("Sign-in cancelled or timed out.");
                    return;
                }

                bool parsed = GoogleAuthLogic.ParseCallbackQuery(
                    callbackQuery,
                    state,
                    out string authCode,
                    out string callbackError
                );

                if (!parsed)
                {
                    Debug.LogWarning($"[GoogleAuthManager] OAuth callback error: {callbackError}");
                    OnAuthError?.Invoke(callbackError);
                    return;
                }

                Debug.Log("[GoogleAuthManager] OAuth authorization code received. Exchanging for token...");
                OnAuthStatusChanged?.Invoke("Verifying Google account...");
                var tokenResult = await ExchangeCodeForTokenAsync(effectiveClientId, effectiveClientSecret, authCode, redirectUri, verifier, ct);
                if (tokenResult == null || string.IsNullOrWhiteSpace(tokenResult.access_token))
                {
                    string errMsg = tokenResult != null && !string.IsNullOrWhiteSpace(tokenResult.error_description)
                        ? tokenResult.error_description
                        : (tokenResult != null && !string.IsNullOrWhiteSpace(tokenResult.error) ? tokenResult.error : "Token exchange failed.");
                    Debug.LogWarning($"[GoogleAuthManager] Token exchange failed: {errMsg}");
                    OnAuthError?.Invoke(errMsg);
                    return;
                }

                GoogleUserProfile profile = await FetchUserProfileAsync(tokenResult.access_token, ct);
                if (profile == null || string.IsNullOrWhiteSpace(profile.sub))
                {
                    Debug.LogWarning("[GoogleAuthManager] Could not load Google user profile.");
                    OnAuthError?.Invoke("Could not load Google user profile.");
                    return;
                }

                CurrentUser = profile;
                PlayerProfileStore.SaveSession(profile);
                Debug.Log($"[GoogleAuthManager] Signed in as {profile.DisplayName} ({profile.email})");

                OnAuthStatusChanged?.Invoke($"Signed in as {profile.DisplayName}");
                OnSignedIn?.Invoke(profile);
            }
            catch (OperationCanceledException)
            {
                OnAuthError?.Invoke("Sign-in cancelled.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GoogleAuthManager] Sign-in error: {ex.Message}");
                OnAuthError?.Invoke($"Sign-in failed: {ex.Message}");
            }
            finally
            {
                StopActiveListener();
                IsSigningIn = false;
            }
        }

        /// <summary>
        /// Pure TcpListener loopback HTTP receiver (requires zero Windows admin/URLACL privileges
        /// and ignores /favicon.ico requests until the real OAuth ?code= or ?error= callback arrives).
        /// </summary>
        private static async Task<string> WaitForTcpCallbackAsync(TcpListener listener, string expectedState, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                Task<TcpClient> acceptTask = listener.AcceptTcpClientAsync();
                TaskCompletionSource<bool> cancelTcs = new TaskCompletionSource<bool>();
                using (ct.Register(() => cancelTcs.TrySetResult(true)))
                {
                    Task completed = await Task.WhenAny(acceptTask, cancelTcs.Task);
                    if (completed != acceptTask)
                    {
                        return null;
                    }
                }

                using (TcpClient client = await acceptTask)
                using (NetworkStream stream = client.GetStream())
                {
                    client.ReceiveTimeout = 5000;
                    byte[] buf = new byte[4096];
                    int bytesRead = await stream.ReadAsync(buf, 0, buf.Length, ct);
                    if (bytesRead <= 0)
                        continue;

                    string requestText = Encoding.UTF8.GetString(buf, 0, bytesRead);
                    int lineEnd = requestText.IndexOf('\n');
                    string requestLine = lineEnd > 0 ? requestText.Substring(0, lineEnd).Trim() : requestText.Trim();
                    string[] parts = requestLine.Split(' ');
                    string rawPath = parts.Length >= 2 ? parts[1] : "/";

                    // Ignore browser favicon or empty pre-connect hits without closing the OAuth wait
                    if (rawPath.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase) || !rawPath.Contains("?"))
                    {
                        byte[] noContent = Encoding.UTF8.GetBytes("HTTP/1.1 204 No Content\r\nConnection: close\r\n\r\n");
                        await stream.WriteAsync(noContent, 0, noContent.Length, ct);
                        continue;
                    }

                    int qIdx = rawPath.IndexOf('?');
                    string query = rawPath.Substring(qIdx);
                    bool ok = GoogleAuthLogic.ParseCallbackQuery(query, expectedState, out _, out string err);
                    SendTcpBrowserResponse(stream, ok, ok
                        ? "Signed in to TypeStrike! You can close this tab and return to the game."
                        : err);
                    return query;
                }
            }

            return null;
        }

        private static void SendTcpBrowserResponse(NetworkStream stream, bool success, string message)
        {
            try
            {
                string heading = success ? "Welcome to TypeStrike!" : "Sign-In Incomplete";
                string accent = success ? "#38BDF8" : "#F43F5E";
                string html =
                    "<!DOCTYPE html><html><head><meta charset='utf-8'><title>TypeStrike Sign-In</title></head>" +
                    "<body style='margin:0;height:100vh;display:flex;align-items:center;justify-content:center;" +
                    "background:linear-gradient(135deg,#140A3E,#3A1880,#1E429E);font-family:Segoe UI,sans-serif;color:#fff;'>" +
                    "<div style='background:rgba(16,10,48,0.88);padding:36px 44px;border-radius:18px;text-align:center;" +
                    $"border:2px solid {accent};max-width:460px;'>" +
                    $"<h1 style='margin:0 0 12px;color:{accent};font-size:28px;'>{heading}</h1>" +
                    $"<p style='margin:0;font-size:16px;line-height:1.5;color:#E2E8F0;'>{WebUtility.HtmlEncode(message)}</p>" +
                    "</div></body></html>";

                byte[] bodyBytes = Encoding.UTF8.GetBytes(html);
                string headers =
                    "HTTP/1.1 200 OK\r\n" +
                    "Content-Type: text/html; charset=utf-8\r\n" +
                    $"Content-Length: {bodyBytes.Length}\r\n" +
                    "Connection: close\r\n\r\n";
                byte[] headerBytes = Encoding.UTF8.GetBytes(headers);

                stream.Write(headerBytes, 0, headerBytes.Length);
                stream.Write(bodyBytes, 0, bodyBytes.Length);
                stream.Flush();
            }
            catch
            {
                // Ignore browser socket close exceptions
            }
        }

        private void StopActiveListener()
        {
            if (_activeTcpListener == null) return;

            try
            {
                _activeTcpListener.Stop();
            }
            catch
            {
                // Ignore cleanup exceptions
            }
            finally
            {
                _activeTcpListener = null;
            }
        }

        private static async Task<GoogleTokenResponse> ExchangeCodeForTokenAsync(
            string clientId, string clientSecret, string code, string redirectUri, string codeVerifier, CancellationToken ct)
        {
            var form = new WWWForm();
            form.AddField("code", code);
            form.AddField("client_id", clientId);
            if (!string.IsNullOrWhiteSpace(clientSecret))
            {
                form.AddField("client_secret", clientSecret);
            }
            form.AddField("redirect_uri", redirectUri);
            form.AddField("grant_type", "authorization_code");
            form.AddField("code_verifier", codeVerifier);

            using (var request = UnityWebRequest.Post(GoogleAuthLogic.TokenEndpoint, form))
            {
                var op = request.SendWebRequest();
                while (!op.isDone)
                {
                    ct.ThrowIfCancellationRequested();
                    await Task.Yield();
                }

                string body = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                if (!string.IsNullOrWhiteSpace(body))
                {
                    return JsonUtility.FromJson<GoogleTokenResponse>(body);
                }

                return new GoogleTokenResponse { error = request.error };
            }
        }

        private static async Task<GoogleUserProfile> FetchUserProfileAsync(string accessToken, CancellationToken ct)
        {
            using (var request = UnityWebRequest.Get(GoogleAuthLogic.UserInfoEndpoint))
            {
                request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
                var op = request.SendWebRequest();
                while (!op.isDone)
                {
                    ct.ThrowIfCancellationRequested();
                    await Task.Yield();
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[GoogleAuthManager] UserInfo request failed: {request.error}");
                    return null;
                }

                string body = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                return !string.IsNullOrWhiteSpace(body) ? JsonUtility.FromJson<GoogleUserProfile>(body) : null;
            }
        }
    }
}
