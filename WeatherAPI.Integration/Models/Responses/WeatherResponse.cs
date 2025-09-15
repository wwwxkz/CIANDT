namespace WeatherAPI.Integration.Models.Responses;

public class WeatherResponse
{
    public string Location { get; set; } = string.Empty;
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
    public bool IsRaining { get; set; }
    public RainyDayEventResponse? RainyDayEvent { get; set; }
}

public class RainyDayEventResponse
{
    public string Location { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public double PrecipitationMm { get; set; }
    public string? WeatherCondition { get; set; }
    public double TemperatureC { get; set; }
    public double Humidity { get; set; }
    public DateTime EventTime { get; set; }
    public bool IsHeavyRain { get; set; }
}
