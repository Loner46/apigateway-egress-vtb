using Microsoft.Extensions.Options;
using PsVTBOutService.Configuration;
using PsVTBOutService.Exceptions;
using PsVTBOutService.Models.Common;
using System.Text.Json;

namespace PsVTBOutService.Services
{
    public interface IVTBTokenService
    {
        Task<string> GetAccessTokenAsync();
    }
    /// <summary>
    /// VTB OAuth2 token service with automatic caching
    /// </summary>
    public class VTBTokenService(
            HttpClient _httpClient,
            ITokenCache _tokenCache,
            IOptions<VTBOptions> _options,
            ILogger<VTBTokenService> _logger) : IVTBTokenService
    {
        public async Task<string> GetAccessTokenAsync()
        {
            var config = _options.Value;

            var cachedToken = await _tokenCache.GetTokenAsync();
            if (!string.IsNullOrEmpty(cachedToken))
            {
                return cachedToken;
            }

            _logger.LogInformation("Requesting new access token from VTB");

            var requestBody = new Dictionary<string, string>
            {
                { "grant_type", "client_credentials" },
                { "client_id", config.ClientId },
                { "client_secret", config.ClientSecret }
            };

            var request = new HttpRequestMessage(HttpMethod.Post, config.TokenUrl)
            {
                Content = new FormUrlEncodedContent(requestBody)
            };

            try
            {
                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Token request failed with status {StatusCode}", response.StatusCode);
                    throw new VTBIntegrationException(
                        "Failed to obtain access token from VTB",
                        (int)response.StatusCode);
                }

                var jsonResponse = await response.Content.ReadAsStringAsync();
                var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(jsonResponse,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (string.IsNullOrEmpty(tokenResponse?.AccessToken))
                {
                    _logger.LogError("Invalid token response from VTB - empty access token");
                    throw new VTBIntegrationException("Invalid token response from VTB");
                }

                await _tokenCache.SetTokenAsync(tokenResponse.AccessToken, config.ExpireCacheTimeSeconds);

                _logger.LogInformation(
                    "Access token obtained successfully - Expires in: {ExpiresIn}s",
                    config.ExpireCacheTimeSeconds);

                return tokenResponse.AccessToken;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP request failed while obtaining token");
                throw new VTBIntegrationException(
                    "Network error while obtaining token",
                    0,
                    ex.Message);
            }
        }
    }
}
