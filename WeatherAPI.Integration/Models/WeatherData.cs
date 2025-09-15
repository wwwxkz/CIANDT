using Azure;
using Azure.Data.Tables;
using System;

namespace WeatherAPI.Integration.Models;

public class WeatherData : ITableEntity
{
    // PartitionKey: Location (e.g., "Medellin,CO")
    // RowKey: Timestamp in ticks
    
    public string PartitionKey { get; set; } = string.Empty;
    public string RowKey { get; set; } = string.Empty;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }
    
    // Weather data
    public string LocationName { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double TemperatureC { get; set; }
    public double TemperatureF { get; set; }
    public string? Condition { get; set; }
    public string? Icon { get; set; }
    public double WindKph { get; set; }
    public string? WindDirection { get; set; }
    public double PressureMb { get; set; }
    public double PrecipitationMm { get; set; }
    public int Humidity { get; set; }
    public int Cloud { get; set; }
    public double FeelsLikeC { get; set; }
    public double VisibilityKm { get; set; }
    public double UvIndex { get; set; }
    public double GustKph { get; set; }
    public DateTime LocalTime { get; set; }
}
