using System;
using System.Net.Http;
using System.Threading.Tasks;
using AutoResync.DTOs.Auth;
using AutoResync.Services.Api;
using AutoResync.Services.Errors;
using AutoResync.Services.Session;

namespace AutoResync.ApiClients
{
    public sealed class AuthLoginResult
    {
        public bool Succeeded { get; set; }
        public string ErrorMessage { get; set; }
        public AuthResponseDto Response { get; set; }
    }

    /// <summary>
    /// Typed HTTP API client for the Authentication module using client DTOs.
    /// </summary>
    public sealed class AuthApiClient
    {
        private readonly ApiClient _apiClient;

        public AuthApiClient(ApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<AuthLoginResult> LoginAsync(string email, string password, bool rememberMe)
        {
            try
            {
                var request = new LoginRequestDto
                {
                    Email = (email ?? string.Empty).Trim(),
                    Password = password ?? string.Empty,
                    RememberMe = rememberMe
                };

                AuthResponseDto response = await _apiClient.PostJsonAsync<LoginRequestDto, AuthResponseDto>("api/auth/login", request);
                if (response == null || string.IsNullOrWhiteSpace(response.AccessToken))
                {
                    return new AuthLoginResult
                    {
                        Succeeded = false,
                        ErrorMessage = "Authentication server returned an invalid response."
                    };
                }

                ApplyAuthResponse(response, isOfflineMode: false);
                SecureTokenStore.SaveOfflineProfile(response, password ?? string.Empty);

                if (rememberMe)
                {
                    SecureTokenStore.Save(response.Email, response.AccessToken, response.RefreshToken);
                }
                else
                {
                    SecureTokenStore.Clear();
                }

                return new AuthLoginResult
                {
                    Succeeded = true,
                    Response = response
                };
            }
            catch (Exception ex) when (IsNetworkUnavailable(ex))
            {
                // Server unreachable (no Wi-Fi / offline): allow DPAPI-verified offline sign-in
                AuthResponseDto cached = SecureTokenStore.TryOfflineLogin(email, password);
                if (cached != null)
                {
                    ApplyAuthResponse(cached, isOfflineMode: true);
                    return new AuthLoginResult
                    {
                        Succeeded = true,
                        Response = cached
                    };
                }

                return new AuthLoginResult
                {
                    Succeeded = false,
                    ErrorMessage = "You appear to be offline and no cached session was found for this account on this PC. Connect to the internet once to sign in, then offline login will work automatically."
                };
            }
            catch (Exception ex)
            {
                return new AuthLoginResult
                {
                    Succeeded = false,
                    ErrorMessage = UserMessageService.FormatUserMessage(ex, isLoginContext: true)
                };
            }
        }

        private static bool IsNetworkUnavailable(Exception ex)
        {
            if (ex is HttpRequestException || ex is TaskCanceledException) return true;
            if (ex.InnerException != null) return IsNetworkUnavailable(ex.InnerException);
            return false;
        }

        public async Task<bool> TryRestoreSessionAsync()
        {
            SavedSessionToken saved = SecureTokenStore.Load();
            if (saved == null || string.IsNullOrWhiteSpace(saved.RefreshToken) || string.IsNullOrWhiteSpace(saved.AccessToken))
            {
                return false;
            }

            try
            {
                _apiClient.SetBearerToken(saved.AccessToken);
                AuthResponseDto refreshed = await _apiClient.PostJsonAsync<RefreshTokenRequestDto, AuthResponseDto>(
                    "api/auth/refresh",
                    new RefreshTokenRequestDto { RefreshToken = saved.RefreshToken });

                if (refreshed == null || string.IsNullOrWhiteSpace(refreshed.AccessToken))
                {
                    _apiClient.SetBearerToken(null);
                    return false;
                }

                ApplyAuthResponse(refreshed);
                SecureTokenStore.Save(refreshed.Email, refreshed.AccessToken, refreshed.RefreshToken);
                return true;
            }
            catch
            {
                _apiClient.SetBearerToken(null);
                return false;
            }
        }

        public string GetRememberedEmail()
        {
            SavedSessionToken saved = SecureTokenStore.Load();
            return saved != null ? (saved.Email ?? string.Empty) : string.Empty;
        }

        private void ApplyAuthResponse(AuthResponseDto response, bool isOfflineMode = false)
        {
            _apiClient.SetBearerToken(response.AccessToken);
            UserSession.SetSession(response, isOfflineMode);
        }

        public async Task AcceptTermsAsync(int termsVersionId)
        {
            await _apiClient.PostJsonAsync<AcceptTermsRequestDto, object>(
                "api/auth/terms/accept",
                new AcceptTermsRequestDto { TermsVersionId = termsVersionId });
            UserSession.ClearPendingTerms();
        }

        public void Logout()
        {
            _apiClient.SetBearerToken(null);
            SecureTokenStore.Clear();
            UserSession.Clear();
        }
    }
}
