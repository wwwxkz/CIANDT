using System.Threading.Tasks;
using WeatherAPI.Integration.Models;

namespace WeatherAPI.Integration.Interfaces;

public interface IWeatherApiClient
{
    Task<WeatherApiResponse> GetCurrentWeatherAsync(string location);
}
