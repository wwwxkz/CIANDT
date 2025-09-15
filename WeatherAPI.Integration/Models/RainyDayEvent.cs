using Azure;
using Azure.Data.Tables;
using System;

namespace WeatherAPI.Integration.Models;

public class RainyDayEvent : ITableEntity
{
    // PartitionKey: Location (e.g., "Medellin,CO")
    // RowKey: Timestamp in ticks
    
    public string PartitionKey { get; set; } = string.Empty;
    public string RowKey { get; set; } = string.Empty;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }
    
    // Event data
    public string LocationName { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public double PrecipitationMm { get; set; }
    public string? WeatherCondition { get; set; }
    public double TemperatureC { get; set; }
    public double Humidity { get; set; }
    public DateTime EventTime { get; set; }
    public bool IsHeavyRain { get; set; }
}
