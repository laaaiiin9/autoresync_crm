using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Configuration;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;

namespace AutoResync.Services.Api
{
    public sealed class ApiException : Exception
    {
        public HttpStatusCode StatusCode { get; }
        public string ErrorCode { get; }
        public string TraceId { get; }
        public IReadOnlyDictionary<string, string[]> FieldErrors { get; }

        public ApiException(
            HttpStatusCode statusCode,
            string message,
            string errorCode = null,
            string traceId = null,
            IReadOnlyDictionary<string, string[]> fieldErrors = null)
            : base(message)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode ?? string.Empty;
            TraceId = traceId ?? string.Empty;
            FieldErrors = fieldErrors ?? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Centralized HTTP client wrapper for communicating with AutoResync.api.
    /// Reads base URL from appsettings.json, parses RFC 9457 ProblemDetails, and supports CancellationToken.
    /// </summary>
    public sealed class ApiClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;

        public ApiClient()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(AppSettings.ApiBaseUrl + "/"),
                Timeout = TimeSpan.FromSeconds(AppSettings.ApiTimeoutSeconds)
            };

            _httpClient.DefaultRequestHeaders.Accept.Clear();
            _httpClient.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            _httpClient.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/problem+json"));

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        public void SetBearerToken(string accessToken)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
                return;
            }

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);
        }

        public Task<HttpResponseMessage> GetAsync(string relativeUrl, CancellationToken cancellationToken = default)
        {
            return _httpClient.GetAsync(relativeUrl.TrimStart('/'), cancellationToken);
        }

        public Task<HttpResponseMessage> PostJsonAsync<TRequest>(string relativeUrl, TRequest payload, CancellationToken cancellationToken = default)
        {
            string json = JsonSerializer.Serialize(payload, _jsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return _httpClient.PostAsync(relativeUrl.TrimStart('/'), content, cancellationToken);
        }

        public Task<HttpResponseMessage> GetRawHealthAsync(CancellationToken cancellationToken = default)
        {
            return _httpClient.GetAsync("api/health", cancellationToken);
        }

        public async Task ReplayRawAsync(string method, string relativeUrl, string payloadJson, CancellationToken cancellationToken = default)
        {
            string url = relativeUrl.TrimStart('/');
            string m = (method ?? "POST").ToUpperInvariant();
            HttpResponseMessage response;
            if (m == "PUT")
            {
                var content = new StringContent(payloadJson ?? "{}", Encoding.UTF8, "application/json");
                response = await _httpClient.PutAsync(url, content, cancellationToken);
            }
            else if (m == "DELETE")
            {
                response = await _httpClient.DeleteAsync(url, cancellationToken);
            }
            else
            {
                var content = new StringContent(payloadJson ?? "{}", Encoding.UTF8, "application/json");
                response = await _httpClient.PostAsync(url, content, cancellationToken);
            }
            await EnsureSuccessAsync(response);
        }

        private static bool IsOfflineSyncEligible(string relativeUrl)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl)) return false;
            string u = relativeUrl.TrimStart('/').ToLowerInvariant();
            if (u.StartsWith("api/auth/")
                || u.StartsWith("api/sync/")
                || u.StartsWith("api/synchronization/")
                || u.StartsWith("api/health")
                || u.StartsWith("api/installations/")
                || u.EndsWith("/convert-to-customer"))
                return false;
            return true;
        }

        private static bool ShouldSimulateOffline(string relativeUrl)
        {
            return CloudSyncManager.Current != null &&
                   CloudSyncManager.Current.SimulateOffline &&
                   IsOfflineSyncEligible(relativeUrl);
        }

        public async Task<TResponse> GetJsonAsync<TResponse>(string relativeUrl, CancellationToken cancellationToken = default)
        {
            string url = relativeUrl.TrimStart('/');
            if (ShouldSimulateOffline(url))
            {
                string cached = OfflineOutboxStore.TryLoadCachedResponse(UserSession.TenantId, url);
                if (!string.IsNullOrWhiteSpace(cached))
                    return JsonSerializer.Deserialize<TResponse>(cached, _jsonOptions);
                throw new ApiException(
                    HttpStatusCode.ServiceUnavailable,
                    "Offline mode is active and this view has not been cached yet. Connect to the internet once to load it.");
            }

            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken);
                string body = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    throw ParseApiException(response.StatusCode, body, response.ReasonPhrase);
                }
                if (IsOfflineSyncEligible(url) && !string.IsNullOrWhiteSpace(body))
                {
                    OfflineOutboxStore.SaveCachedResponse(UserSession.TenantId, url, body);
                }
                return string.IsNullOrWhiteSpace(body) ? default(TResponse) : JsonSerializer.Deserialize<TResponse>(body, _jsonOptions);
            }
            catch (HttpRequestException) when (IsOfflineSyncEligible(url))
            {
                string cached = OfflineOutboxStore.TryLoadCachedResponse(UserSession.TenantId, url);
                if (!string.IsNullOrWhiteSpace(cached))
                {
                    CloudSyncManager.Current?.NotifyOutboxChanged();
                    return JsonSerializer.Deserialize<TResponse>(cached, _jsonOptions);
                }
                CloudSyncManager.Current?.NotifyOutboxChanged();
                throw new ApiException(
                    HttpStatusCode.ServiceUnavailable,
                    "Server is unreachable (offline) and this view has not been cached yet. Connect to the internet once to load it.");
            }
        }

        public async Task<TResponse> PostJsonAsync<TRequest, TResponse>(string relativeUrl, TRequest payload, CancellationToken cancellationToken = default)
        {
            string url = relativeUrl.TrimStart('/');
            string json = JsonSerializer.Serialize(payload, _jsonOptions);

            if (ShouldSimulateOffline(url))
            {
                OfflineOutboxStore.Enqueue(UserSession.TenantId, "POST", url, json);
                CloudSyncManager.Current?.NotifyOutboxChanged();
                return default(TResponse);
            }

            try
            {
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = await _httpClient.PostAsync(url, content, cancellationToken);
                return await ReadResponseAsync<TResponse>(response);
            }
            catch (HttpRequestException) when (IsOfflineSyncEligible(url))
            {
                OfflineOutboxStore.Enqueue(UserSession.TenantId, "POST", url, json);
                CloudSyncManager.Current?.NotifyOutboxChanged();
                return default(TResponse);
            }
        }

        public async Task<TResponse> PutJsonAsync<TRequest, TResponse>(string relativeUrl, TRequest payload, CancellationToken cancellationToken = default)
        {
            string url = relativeUrl.TrimStart('/');
            string json = JsonSerializer.Serialize(payload, _jsonOptions);

            if (ShouldSimulateOffline(url))
            {
                OfflineOutboxStore.Enqueue(UserSession.TenantId, "PUT", url, json);
                CloudSyncManager.Current?.NotifyOutboxChanged();
                return default(TResponse);
            }

            try
            {
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = await _httpClient.PutAsync(url, content, cancellationToken);
                return await ReadResponseAsync<TResponse>(response);
            }
            catch (HttpRequestException) when (IsOfflineSyncEligible(url))
            {
                OfflineOutboxStore.Enqueue(UserSession.TenantId, "PUT", url, json);
                CloudSyncManager.Current?.NotifyOutboxChanged();
                return default(TResponse);
            }
        }

        public async Task PostEmptyAsync(string relativeUrl, CancellationToken cancellationToken = default)
        {
            string url = relativeUrl.TrimStart('/');
            if (ShouldSimulateOffline(url))
            {
                OfflineOutboxStore.Enqueue(UserSession.TenantId, "POST", url, "{}");
                CloudSyncManager.Current?.NotifyOutboxChanged();
                return;
            }

            try
            {
                var content = new StringContent("{}", Encoding.UTF8, "application/json");
                HttpResponseMessage response = await _httpClient.PostAsync(url, content, cancellationToken);
                await EnsureSuccessAsync(response);
            }
            catch (HttpRequestException) when (IsOfflineSyncEligible(url))
            {
                OfflineOutboxStore.Enqueue(UserSession.TenantId, "POST", url, "{}");
                CloudSyncManager.Current?.NotifyOutboxChanged();
            }
        }

        public async Task DeleteAsync(string relativeUrl, CancellationToken cancellationToken = default)
        {
            string url = relativeUrl.TrimStart('/');
            if (ShouldSimulateOffline(url))
            {
                OfflineOutboxStore.Enqueue(UserSession.TenantId, "DELETE", url, "{}");
                CloudSyncManager.Current?.NotifyOutboxChanged();
                return;
            }

            try
            {
                HttpResponseMessage response = await _httpClient.DeleteAsync(url, cancellationToken);
                await EnsureSuccessAsync(response);
            }
            catch (HttpRequestException) when (IsOfflineSyncEligible(url))
            {
                OfflineOutboxStore.Enqueue(UserSession.TenantId, "DELETE", url, "{}");
                CloudSyncManager.Current?.NotifyOutboxChanged();
            }
        }

        public T Deserialize<T>(string json)
        {
            return JsonSerializer.Deserialize<T>(json, _jsonOptions);
        }

        private async Task<TResponse> ReadResponseAsync<TResponse>(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw ParseApiException(response.StatusCode, body, response.ReasonPhrase);
            }

            return string.IsNullOrWhiteSpace(body) ? default(TResponse) : JsonSerializer.Deserialize<TResponse>(body, _jsonOptions);
        }

        private async Task EnsureSuccessAsync(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            string body = await response.Content.ReadAsStringAsync();
            throw ParseApiException(response.StatusCode, body, response.ReasonPhrase);
        }

        private static ApiException ParseApiException(HttpStatusCode statusCode, string json, string fallback)
        {
            string message = string.IsNullOrWhiteSpace(fallback) ? "Request failed." : fallback;
            string errorCode = null;
            string traceId = null;
            var fieldErrors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        JsonElement root = doc.RootElement;
                        if (root.ValueKind == JsonValueKind.Object)
                        {
                            if (root.TryGetProperty("detail", out JsonElement detail) && detail.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(detail.GetString()))
                                message = detail.GetString();
                            else if (root.TryGetProperty("message", out JsonElement msg) && msg.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(msg.GetString()))
                                message = msg.GetString();
                            else if (root.TryGetProperty("title", out JsonElement title) && title.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(title.GetString()))
                                message = title.GetString();

                            if (root.TryGetProperty("errorCode", out JsonElement codeEl) && codeEl.ValueKind == JsonValueKind.String)
                                errorCode = codeEl.GetString();

                            if (root.TryGetProperty("traceId", out JsonElement traceEl) && traceEl.ValueKind == JsonValueKind.String)
                                traceId = traceEl.GetString();

                            if (root.TryGetProperty("errors", out JsonElement errorsEl) && errorsEl.ValueKind == JsonValueKind.Object)
                            {
                                foreach (JsonProperty prop in errorsEl.EnumerateObject())
                                {
                                    if (prop.Value.ValueKind == JsonValueKind.Array)
                                    {
                                        var list = new List<string>();
                                        foreach (JsonElement item in prop.Value.EnumerateArray())
                                        {
                                            if (item.ValueKind == JsonValueKind.String)
                                                list.Add(item.GetString());
                                        }
                                        if (list.Count > 0)
                                            fieldErrors[prop.Name] = list.ToArray();
                                    }
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // Fall back to reason phrase
                }
            }

            return new ApiException(statusCode, message, errorCode, traceId, fieldErrors);
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
