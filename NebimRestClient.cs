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

        public NebimRestClient()
        {
            var handler = new HttpClientHandler
            {
                CookieContainer = new CookieContainer(),
                UseCookies = true
            };
            _client = new HttpClient(handler);
            // Default base until connected
            _currentBaseUrl = ConfigManager.Instance.NebimIntegratorUrl.TrimEnd('/');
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
                            return true;
                        }
                    }
                    
                    return true;
                }
                
                Logger.Log($"Nebim Connect Failed: {response.StatusCode}", Logger.LogType.Error);
                return false;
            }
            catch (Exception ex)
            {
                Logger.Log($"Nebim Connect Error: {ex.Message}", Logger.LogType.Error);
                return false;
            }
        }

        public async Task<string> RunProcAsync(string procName, object parameters)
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
                
                Logger.Log($"PostModel {modelType} Failed: {response.StatusCode}", Logger.LogType.Error);
                return null;
            }
            catch (Exception ex)
            {
                Logger.Log($"PostModel {modelType} Error: {ex.Message}", Logger.LogType.Error);
                return null;
            }
        }

    }
}
