namespace WeatherAPI.Integration.Configuration;

public class WeatherApiSettings
{
    public const string SectionName = "WeatherApi";
    
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutInSeconds { get; set; } = 30;
    public int RetryCount { get; set; } = 3;
}
