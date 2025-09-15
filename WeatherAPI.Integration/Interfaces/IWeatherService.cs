using System.Threading.Tasks;
using WeatherAPI.Integration.Models.Responses;

namespace WeatherAPI.Integration.Interfaces;

public interface IWeatherService
{
    Task<WeatherResponse> GetWeatherAsync(string location, bool forceRefresh = false);
}
