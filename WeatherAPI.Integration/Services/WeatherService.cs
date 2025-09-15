using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using WeatherAPI.Integration.Interfaces;
using WeatherAPI.Integration.Models;
using WeatherAPI.Integration.Models.Responses;

namespace WeatherAPI.Integration.Services;

public class WeatherService : IWeatherService
{
    private readonly IWeatherApiClient _weatherApiClient;
    private readonly IWeatherStorageService _storageService;
    private readonly ILogger<WeatherService> _logger;

    public WeatherService(
        IWeatherApiClient weatherApiClient,
        IWeatherStorageService storageService,
        ILogger<WeatherService> logger)
    {
        _weatherApiClient = weatherApiClient ?? throw new ArgumentNullException(nameof(weatherApiClient));
        _storageService = storageService ?? throw new ArgumentNullException(nameof(storageService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<WeatherResponse> GetWeatherAsync(string location, bool forceRefresh = false)
    {
        try
        {
            // Try to get cached data first if not forcing refresh
            if (!forceRefresh)
            {
                var cachedData = await _storageService.GetLatestWeatherDataAsync(location);
                if (cachedData != null && (DateTimeOffset.UtcNow - cachedData.Timestamp)?.TotalMinutes < 30)
                {
                    _logger.LogInformation("Returning cached weather data for {Location}", location);
                    return MapToWeatherResponse(cachedData, null);
                }
            }

            // Fetch fresh data from the API
            var apiResponse = await _weatherApiClient.GetCurrentWeatherAsync(location);
            
            if (apiResponse.Location == null || apiResponse.Current == null)
            {
                throw new ApplicationException("Invalid response from weather API");
            }

            // Map and save the weather data
            var weatherData = MapToWeatherData(apiResponse);
            await _storageService.SaveWeatherDataAsync(weatherData);

            // Check for rainy day event
            RainyDayEvent? rainyDayEvent = null;
            if (IsRaining(apiResponse))
            {
                rainyDayEvent = CreateRainyDayEvent(apiResponse);
                await _storageService.SaveRainyDayEventAsync(rainyDayEvent);
            }

            return MapToWeatherResponse(weatherData, rainyDayEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting weather data for {Location}", location);
            throw;
        }
    }

    private bool IsRaining(WeatherApiResponse apiResponse)
    {
        // Check if there's precipitation or if the condition text suggests rain
        var current = apiResponse.Current;
        if (current == null) return false;

        // Check precipitation amount
        bool hasPrecipitation = current.PrecipitationMm > 0;
        
        // Check weather condition text for rain-related keywords
        bool hasRainCondition = current.Condition?.Text != null && 
                               (current.Condition.Text.Contains("rain", StringComparison.OrdinalIgnoreCase) ||
                                current.Condition.Text.Contains("drizzle", StringComparison.OrdinalIgnoreCase) ||
                                current.Condition.Text.Contains("shower", StringComparison.OrdinalIgnoreCase));
        
        return hasPrecipitation || hasRainCondition;
    }

    private RainyDayEvent CreateRainyDayEvent(WeatherApiResponse apiResponse)
    {
        if (apiResponse.Location == null || apiResponse.Current == null)
        {
            throw new ArgumentException("Invalid API response");
        }

        var now = DateTimeOffset.UtcNow;
        var locationKey = $"{apiResponse.Location.Name},{apiResponse.Location.Country}";
        
        return new RainyDayEvent
        {
            PartitionKey = locationKey,
            RowKey = now.Ticks.ToString(),
            Timestamp = now,
            LocationName = apiResponse.Location.Name ?? "Unknown",
            Region = apiResponse.Location.Region ?? "",
            Country = apiResponse.Location.Country ?? "",
            PrecipitationMm = apiResponse.Current.PrecipitationMm,
            WeatherCondition = apiResponse.Current.Condition?.Text,
            TemperatureC = apiResponse.Current.TemperatureC,
            Humidity = apiResponse.Current.Humidity,
            EventTime = now.UtcDateTime,
            IsHeavyRain = apiResponse.Current.PrecipitationMm > 5 // Consider more than 5mm as heavy rain
        };
    }

    private WeatherData MapToWeatherData(WeatherApiResponse apiResponse)
    {
        if (apiResponse.Location == null || apiResponse.Current == null)
        {
            throw new ArgumentException("Invalid API response");
        }

        var now = DateTimeOffset.UtcNow;
        var locationKey = $"{apiResponse.Location.Name},{apiResponse.Location.Country}";
        
        return new WeatherData
        {
            PartitionKey = locationKey,
            RowKey = now.Ticks.ToString(),
            Timestamp = now,
            LocationName = apiResponse.Location.Name ?? "Unknown",
            Region = apiResponse.Location.Region ?? "",
            Country = apiResponse.Location.Country ?? "",
            Latitude = apiResponse.Location.Latitude,
            Longitude = apiResponse.Location.Longitude,
            TemperatureC = apiResponse.Current.TemperatureC,
            TemperatureF = apiResponse.Current.TemperatureF,
            Condition = apiResponse.Current.Condition?.Text,
            Icon = apiResponse.Current.Condition?.Icon,
            WindKph = apiResponse.Current.WindKph,
            WindDirection = apiResponse.Current.WindDirection,
            PressureMb = apiResponse.Current.PressureMb,
            PrecipitationMm = apiResponse.Current.PrecipitationMm,
            Humidity = apiResponse.Current.Humidity,
            Cloud = apiResponse.Current.Cloud,
            FeelsLikeC = apiResponse.Current.FeelsLikeC,
            VisibilityKm = apiResponse.Current.VisibilityKm,
            UvIndex = apiResponse.Current.UvIndex,
            GustKph = apiResponse.Current.GustKph,
            LocalTime = DateTime.TryParse(apiResponse.Location.LocalTime, out var localTime) 
                ? localTime 
                : now.UtcDateTime
        };
    }

    private WeatherResponse MapToWeatherResponse(WeatherData weatherData, RainyDayEvent? rainyDayEvent)
    {
        return new WeatherResponse
        {
            Location = weatherData.LocationName,
            Region = weatherData.Region,
            Country = weatherData.Country,
            Latitude = weatherData.Latitude,
            Longitude = weatherData.Longitude,
            TemperatureC = weatherData.TemperatureC,
            TemperatureF = weatherData.TemperatureF,
            Condition = weatherData.Condition,
            Icon = weatherData.Icon,
            WindKph = weatherData.WindKph,
            WindDirection = weatherData.WindDirection,
            PressureMb = weatherData.PressureMb,
            PrecipitationMm = weatherData.PrecipitationMm,
            Humidity = weatherData.Humidity,
            Cloud = weatherData.Cloud,
            FeelsLikeC = weatherData.FeelsLikeC,
            VisibilityKm = weatherData.VisibilityKm,
            UvIndex = weatherData.UvIndex,
            GustKph = weatherData.GustKph,
            LocalTime = weatherData.LocalTime,
            IsRaining = rainyDayEvent != null,
            RainyDayEvent = rainyDayEvent != null ? new RainyDayEventResponse
            {
                Location = rainyDayEvent.LocationName,
                Region = rainyDayEvent.Region,
                Country = rainyDayEvent.Country,
                PrecipitationMm = rainyDayEvent.PrecipitationMm,
                WeatherCondition = rainyDayEvent.WeatherCondition,
                TemperatureC = rainyDayEvent.TemperatureC,
                Humidity = rainyDayEvent.Humidity,
                EventTime = rainyDayEvent.EventTime,
                IsHeavyRain = rainyDayEvent.IsHeavyRain
            } : null
        };
    }
}
