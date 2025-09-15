using System.ComponentModel.DataAnnotations;

namespace WeatherAPI.Integration.Models.Requests;

public class GetWeatherRequest
{
    [Required]
    public string Location { get; set; } = string.Empty;
    
    public bool ForceRefresh { get; set; } = false;
}
