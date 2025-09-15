using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using WeatherAPI.Integration.Configuration;
using WeatherAPI.Integration.Interfaces;
using WeatherAPI.Integration.Models;

namespace WeatherAPI.Integration.Services;

public class WeatherApiClient : IWeatherApiClient
{
    private readonly HttpClient _httpClient;
    private readonly WeatherApiSettings _settings;
    private readonly ILogger<WeatherApiClient> _logger;
    private readonly AsyncRetryPolicy<HttpResponseMessage> _retryPolicy;

    public WeatherApiClient(
        HttpClient httpClient,
        IOptions<WeatherApiSettings> settings,
        ILogger<WeatherApiClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Configure retry policy
        _retryPolicy = Policy<HttpResponseMessage>
            .Handle<HttpRequestException>()
            .OrResult(x => (int)x.StatusCode >= 500 || x.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                _settings.RetryCount,
                retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, delay, retryAttempt, context) =>
                {
                    _logger.LogWarning(
                        "Attempt {RetryAttempt} of {RetryCount} with delay {Delay}ms due to: {Exception}",
                        retryAttempt,
                        _settings.RetryCount,
                        delay.TotalMilliseconds,
                        outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString());
                });
    }

    public async Task<WeatherApiResponse> GetCurrentWeatherAsync(string location)
    {
        try
        {
            var url = $"{_settings.BaseUrl}/current.json?key={_settings.ApiKey}&q={Uri.EscapeDataString(location)}&aqi=no";
            
            _logger.LogInformation("Fetching weather data for {Location}", location);
            
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_settings.TimeoutInSeconds));
            
            var response = await _retryPolicy.ExecuteAsync(async () => 
                await _httpClient.GetAsync(url, cts.Token));

            response.EnsureSuccessStatusCode();
            
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<WeatherApiResponse>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (result?.Error != null)
            {
                _logger.LogError("Weather API error: {Code} - {Message}", result.Error.Code, result.Error.Message);
                throw new ApplicationException($"Weather API error: {result.Error.Code} - {result.Error.Message}");
            }

            return result!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching weather data for {Location}", location);
            throw new ApplicationException($"Failed to fetch weather data for {location}", ex);
        }
    }
}
