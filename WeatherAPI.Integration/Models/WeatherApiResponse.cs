using System.Text.Json.Serialization;

namespace WeatherAPI.Integration.Models;

public class WeatherApiResponse
{
    [JsonPropertyName("location")]
    public Location? Location { get; set; }
    
    [JsonPropertyName("current")]
    public CurrentWeather? Current { get; set; }
    
    [JsonPropertyName("error")]
    public WeatherApiError? Error { get; set; }
}

public class Location
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
    
    [JsonPropertyName("region")]
    public string? Region { get; set; }
    
    [JsonPropertyName("country")]
    public string? Country { get; set; }
    
    [JsonPropertyName("lat")]
    public double Latitude { get; set; }
    
    [JsonPropertyName("lon")]
    public double Longitude { get; set; }
    
    [JsonPropertyName("localtime")]
    public string? LocalTime { get; set; }
}

public class CurrentWeather
{
    [JsonPropertyName("last_updated_epoch")]
    public long LastUpdatedEpoch { get; set; }
    
    [JsonPropertyName("last_updated")]
    public string? LastUpdated { get; set; }
    
    [JsonPropertyName("temp_c")]
    public double TemperatureC { get; set; }
    
    [JsonPropertyName("temp_f")]
    public double TemperatureF { get; set; }
    
    [JsonPropertyName("condition")]
    public WeatherCondition? Condition { get; set; }
    
    [JsonPropertyName("wind_mph")]
    public double WindMph { get; set; }
    
    [JsonPropertyName("wind_kph")]
    public double WindKph { get; set; }
    
    [JsonPropertyName("wind_degree")]
    public int WindDegree { get; set; }
    
    [JsonPropertyName("wind_dir")]
    public string? WindDirection { get; set; }
    
    [JsonPropertyName("pressure_mb")]
    public double PressureMb { get; set; }
    
    [JsonPropertyName("pressure_in")]
    public double PressureIn { get; set; }
    
    [JsonPropertyName("precip_mm")]
    public double PrecipitationMm { get; set; }
    
    [JsonPropertyName("precip_in")]
    public double PrecipitationIn { get; set; }
    
    [JsonPropertyName("humidity")]
    public int Humidity { get; set; }
    
    [JsonPropertyName("cloud")]
    public int Cloud { get; set; }
    
    [JsonPropertyName("feelslike_c")]
    public double FeelsLikeC { get; set; }
    
    [JsonPropertyName("feelslike_f")]
    public double FeelsLikeF { get; set; }
    
    [JsonPropertyName("vis_km")]
    public double VisibilityKm { get; set; }
    
    [JsonPropertyName("vis_miles")]
    public double VisibilityMiles { get; set; }
    
    [JsonPropertyName("uv")]
    public double UvIndex { get; set; }
    
    [JsonPropertyName("gust_mph")]
    public double GustMph { get; set; }
    
    [JsonPropertyName("gust_kph")]
    public double GustKph { get; set; }
}

public class WeatherCondition
{
    [JsonPropertyName("text")]
    public string? Text { get; set; }
    
    [JsonPropertyName("icon")]
    public string? Icon { get; set; }
    
    [JsonPropertyName("code")]
    public int Code { get; set; }
}

public class WeatherApiError
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string? Message { get; set; }
}
