using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WeatherAPI.Integration.Configuration;
using WeatherAPI.Integration.Interfaces;
using WeatherAPI.Integration.Models;

namespace WeatherAPI.Integration.Services;

public class WeatherStorageService : IWeatherStorageService
{
    private readonly TableServiceClient _tableServiceClient;
    private readonly AzureTableSettings _settings;
    private readonly ILogger<WeatherStorageService> _logger;
    private TableClient? _weatherTableClient;
    private TableClient? _rainyDayEventsTableClient;

    public WeatherStorageService(
        TableServiceClient tableServiceClient,
        IOptions<AzureTableSettings> settings,
        ILogger<WeatherStorageService> logger)
    {
        _tableServiceClient = tableServiceClient ?? throw new ArgumentNullException(nameof(tableServiceClient));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private async Task<TableClient> GetWeatherTableClientAsync()
    {
        if (_weatherTableClient == null)
        {
            _weatherTableClient = _tableServiceClient.GetTableClient(_settings.WeatherTableName);
            await _weatherTableClient.CreateIfNotExistsAsync();
        }
        return _weatherTableClient;
    }

    private async Task<TableClient> GetRainyDayEventsTableClientAsync()
    {
        if (_rainyDayEventsTableClient == null)
        {
            _rainyDayEventsTableClient = _tableServiceClient.GetTableClient(_settings.RainyDayEventsTableName);
            await _rainyDayEventsTableClient.CreateIfNotExistsAsync();
        }
        return _rainyDayEventsTableClient;
    }

    public async Task<WeatherData?> GetLatestWeatherDataAsync(string location)
    {
        try
        {
            var tableClient = await GetWeatherTableClientAsync();
            
            // Query the most recent weather data for the location
            var query = tableClient.Query<WeatherData>(w => w.PartitionKey == location)
                .OrderByDescending(w => w.Timestamp)
                .Take(1);

            return query.FirstOrDefault();
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Error retrieving weather data for {Location}", location);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving weather data for {Location}", location);
            return null;
        }
    }

    public async Task SaveWeatherDataAsync(WeatherData weatherData)
    {
        try
        {
            var tableClient = await GetWeatherTableClientAsync();
            await tableClient.UpsertEntityAsync(weatherData);
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Error saving weather data for {Location}", weatherData.LocationName);
            throw;
        }
    }

    public async Task SaveRainyDayEventAsync(RainyDayEvent rainyDayEvent)
    {
        try
        {
            var tableClient = await GetRainyDayEventsTableClientAsync();
            await tableClient.AddEntityAsync(rainyDayEvent);
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Error saving rainy day event for {Location}", rainyDayEvent.LocationName);
            throw;
        }
    }

    public async Task<IEnumerable<WeatherData>> GetWeatherHistoryAsync(string location, int days = 7)
    {
        try
        {
            var tableClient = await GetWeatherTableClientAsync();
            var cutoffDate = DateTimeOffset.UtcNow.AddDays(-days);
            
            var result = tableClient.Query<WeatherData>(w => 
                w.PartitionKey == location && 
                w.Timestamp >= cutoffDate);
                
            return result?.OrderBy(w => w.Timestamp) ?? Enumerable.Empty<WeatherData>();
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Error retrieving weather history for {Location}", location);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving weather history for {Location}", location);
            return Enumerable.Empty<WeatherData>();
        }
    }

    public async Task<IEnumerable<RainyDayEvent>> GetRainyDayEventsAsync(string location, int days = 30)
    {
        try
        {
            var tableClient = await GetRainyDayEventsTableClientAsync();
            var cutoffDate = DateTimeOffset.UtcNow.AddDays(-days);
            
            var result = tableClient.Query<RainyDayEvent>(e => 
                e.PartitionKey == location && 
                e.Timestamp >= cutoffDate);
                
            return result?.OrderByDescending(e => e.Timestamp) ?? Enumerable.Empty<RainyDayEvent>();
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Error retrieving rainy day events for {Location}", location);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving rainy day events for {Location}", location);
            return Enumerable.Empty<RainyDayEvent>();
        }
    }
}
