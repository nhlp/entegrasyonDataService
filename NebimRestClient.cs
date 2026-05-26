using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;
using System.Net;

namespace NebimToUlustransIntegrator
{
    public class NebimRestClient
    {
        private readonly HttpClient _client;
        private string _currentBaseUrl;
        private readonly string _originalBaseUrl;
        private DateTime _lastConnectTime = DateTime.MinValue;
        private readonly TimeSpan _sessionTimeout = TimeSpan.FromMinutes(15);
        private bool _isConnected = false;

        public NebimRestClient()
        {
            var handler = new HttpClientHandler
            {
                CookieContainer = new CookieContainer(),
                UseCookies = true
            };
            _client = new HttpClient(handler);
            // Default base until connected
            _originalBaseUrl = ConfigManager.Instance.NebimIntegratorUrl.TrimEnd('/');
            _currentBaseUrl = _originalBaseUrl;
        }

        private bool IsSessionExpired()
        {
            if (!_isConnected) return true;
            return (DateTime.Now - _lastConnectTime) > _sessionTimeout;
        }

        private async Task EnsureConnectedAsync()
        {
            if (IsSessionExpired())
            {
                Logger.Log("Session expired or not connected. Reconnecting...", Logger.LogType.Warning);
                // Reset base URL to original before reconnecting
                _currentBaseUrl = _originalBaseUrl;
                bool connected = await ConnectAsync();
                if (!connected)
                {
                    throw new Exception("Failed to reconnect to Nebim IntegratorService.");
                }
            }
        }

        public async Task<bool> ConnectAsync()
        {
            try
            {
                string url = $"{_currentBaseUrl}/IntegratorService/connect";

                // Connect usually redirects or sets a cookie. 
                var response = await _client.GetAsync(url);
                
                if (response.IsSuccessStatusCode)
                {
                    string finalUrl = response.RequestMessage.RequestUri.ToString();
                    Logger.Log($"Nebim Connect Response URL: {finalUrl}", Logger.LogType.Info);
                    
                    // Extract Base Address with Session (e.g. http://localhost:1923/(S(...)) )
                    if (finalUrl.Contains("/(S("))
                    {
                        int index = finalUrl.IndexOf("/IntegratorService");
                        if (index > 0)
                        {
                            // Update our stored base URL
                            _currentBaseUrl = finalUrl.Substring(0, index);
                            Logger.Log($"Session Established. Base URL: {_currentBaseUrl}", Logger.LogType.Success);
                            _lastConnectTime = DateTime.Now;
                            _isConnected = true;
                            return true;
                        }
                    }
                    
                    _lastConnectTime = DateTime.Now;
                    _isConnected = true;
                    return true;
                }
                
                Logger.Log($"Nebim Connect Failed: {response.StatusCode}", Logger.LogType.Error);
                _isConnected = false;
                return false;
            }
            catch (Exception ex)
            {
                Logger.Log($"Nebim Connect Error: {ex.Message}", Logger.LogType.Error);
                _isConnected = false;
                return false;
            }
        }

        public async Task<string> RunProcAsync(string procName, object parameters)
        {
            // Ensure session is valid before making the call
            await EnsureConnectedAsync();

            string result = await RunProcInternalAsync(procName, parameters);

            // If result looks like a session error, retry once with a fresh session
            if (IsSessionErrorResponse(result))
            {
                Logger.Log($"RunProc '{procName}' returned session error. Reconnecting and retrying...", Logger.LogType.Warning);
                _isConnected = false;
                _currentBaseUrl = _originalBaseUrl;
                await EnsureConnectedAsync();
                result = await RunProcInternalAsync(procName, parameters);
            }

            return result;
        }

        private async Task<string> RunProcInternalAsync(string procName, object parameters)
        {
            try
            {
                var payload = new
                {
                    ProcName = procName,
                    Parameters = parameters
                };

                string json = JsonSerializer.Serialize(payload);
                
                // Construct URL using _currentBaseUrl
                // Try POST
                string postUrl = $"{_currentBaseUrl}/IntegratorService/RunProc";
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _client.PostAsync(postUrl, content);

                if (response.StatusCode == HttpStatusCode.MethodNotAllowed || response.StatusCode == HttpStatusCode.NotFound) 
                {
                    // Fallback to GET
                   Logger.Log("POST RunProc failed, trying GET pattern...", Logger.LogType.Warning);
                   string getUrl = $"{_currentBaseUrl}/IntegratorService/RunProc?{json}";
                   response = await _client.GetAsync(getUrl);
                }

                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsStringAsync();
                }

                Logger.Log($"RunProc Failed: {response.StatusCode} - {await response.Content.ReadAsStringAsync()}", Logger.LogType.Error);
                return null;
            }
            catch (Exception ex)
            {
                Logger.Log($"RunProc Error: {ex.Message}", Logger.LogType.Error);
                return null;
            }
        }

        public async Task<string> PostModelAsync(int modelType, object modelData)
        {
            // Ensure session is valid before making the call
            await EnsureConnectedAsync();

            string result = await PostModelInternalAsync(modelType, modelData);

            // If result looks like a session error, retry once with a fresh session
            if (IsSessionErrorResponse(result))
            {
                Logger.Log($"PostModel {modelType} returned session error. Reconnecting and retrying...", Logger.LogType.Warning);
                _isConnected = false;
                _currentBaseUrl = _originalBaseUrl;
                await EnsureConnectedAsync();
                result = await PostModelInternalAsync(modelType, modelData);
            }

            return result;
        }

        private async Task<string> PostModelInternalAsync(int modelType, object modelData)
        {
            try
            {
                string json = JsonSerializer.Serialize(modelData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                
                // Use _currentBaseUrl
                string postUrl = $"{_currentBaseUrl}/IntegratorService/Post";
                var response = await _client.PostAsync(postUrl, content);
                
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsStringAsync();
                }
                
                string errorContent = await response.Content.ReadAsStringAsync();
                Logger.Log($"PostModel {modelType} Failed: {response.StatusCode}. Response: {errorContent}", Logger.LogType.Error);
                
                // Hata kontrolü: Sadece "Miktar Yetersiz" vb. durumlarda başarıyla işlenmiş (STAT=1) sayılması istendi
                string errLower = errorContent.ToLowerInvariant();
                
                // Miktar yetersiz kontrolü
                if (errLower.Contains("miktar") || errLower.Contains("yetersiz") || errLower.Contains("eksiye düşemez"))
                {
                     // Kullanıcı talebi: "bunun sadece miktar yetersiz olanlarda yapılması gerekiyor"
                     Logger.Log($"[QUANTITY ERROR DETECTED] Insufficient quantity! Treating as successfully handled to update STAT=1.", Logger.LogType.Warning);
                     return "QUANTITY-HANDLED";
                }

                // Önceden var olan kayıt kontrolü ("mevcut" kelimesi miktar hatalarında da geçtiği için kaldırıldı veya daraltıldı)
                if (errLower.Contains("zaten var") || errLower.Contains("daha önce eklendi"))
                {
                     Logger.Log($"[DUPLICATE DETECTED] This record already exists in Nebim! Treating as successfully handled.", Logger.LogType.Warning);
                     return "DUPLICATE-HANDLED";
                }

                return null;
            }
            catch (Exception ex)
            {
                Logger.Log($"PostModel {modelType} Error: {ex.Message}", Logger.LogType.Error);
                return null;
            }
        }

        /// <summary>
        /// Detects if a response indicates a session expiration or authentication issue.
        /// Nebim typically returns empty results, HTML login pages, or specific error messages
        /// when the session has expired.
        /// </summary>
        private bool IsSessionErrorResponse(string response)
        {
            if (response == null) return true; // null response usually means connection issue
            
            // Check for HTML response (session redirected to login page)
            if (response.TrimStart().StartsWith("<", StringComparison.Ordinal) &&
                (response.Contains("html", StringComparison.OrdinalIgnoreCase) || 
                 response.Contains("login", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            // Check for common session error messages
            if (response.Contains("session", StringComparison.OrdinalIgnoreCase) &&
                (response.Contains("expired", StringComparison.OrdinalIgnoreCase) ||
                 response.Contains("invalid", StringComparison.OrdinalIgnoreCase) ||
                 response.Contains("timeout", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            return false;
        }

    }
}
