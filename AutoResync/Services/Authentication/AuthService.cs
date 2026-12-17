using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using AutoResync.DTOs.Auth;
using AutoResync.Services.Api;
using AutoResync.Services.Session;

namespace AutoResync.Services.Authentication
{
    public sealed class AuthResult
    {
        public bool Succeeded { get; set; }
        public string ErrorMessage { get; set; }
        public AuthResponseDto Response { get; set; }
    }

    public sealed class AuthService
    {
        private readonly ApiClient _apiClient;

        public AuthService(ApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<AuthResult> LoginAsync(string email, string password, bool rememberMe)
        {
            try
            {
                var request = new LoginRequestDto
                {
                    Email = email,
                    Password = password,
                    RememberMe = rememberMe,
                    DeviceName = Environment.MachineName
                };

                HttpResponseMessage response = await _apiClient.PostJsonAsync("api/auth/login", request);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    string message = ExtractErrorMessage(body) ?? "Invalid email or password.";
                    return new AuthResult { Succeeded = false, ErrorMessage = message };
                }

                AuthResponseDto authResponse = _apiClient.Deserialize<AuthResponseDto>(body);
                _apiClient.SetBearerToken(authResponse.AccessToken);
                UserSession.SetSession(authResponse, false);

                return new AuthResult
                {
                    Succeeded = true,
                    Response = authResponse
                };
            }
            catch (HttpRequestException)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    ErrorMessage = "Unable to reach the AutoResync server. Check your network connection or API URL."
                };
            }
            catch (TaskCanceledException)
            {
                return new AuthResult
                {
                    Succeeded = false,
                    ErrorMessage = "The login request timed out. Please try again."
                };
            }
        }

        private string ExtractErrorMessage(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                var dict = _apiClient.Deserialize<Dictionary<string, object>>(json);
                if (dict != null)
                {
                    object detail;
                    if (dict.TryGetValue("detail", out detail) && detail != null)
                    {
                        return detail.ToString();
                    }

                    object message;
                    if (dict.TryGetValue("message", out message) && message != null)
                    {
                        return message.ToString();
                    }
                }
            }
            catch
            {
                // Ignore non-JSON error payloads
            }

            return null;
        }
    }
}
