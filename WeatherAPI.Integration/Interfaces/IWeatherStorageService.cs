using System.Collections.Generic;
using System.Threading.Tasks;
using WeatherAPI.Integration.Models;

namespace WeatherAPI.Integration.Interfaces;

public interface IWeatherStorageService
{
    Task<WeatherData?> GetLatestWeatherDataAsync(string location);
    Task SaveWeatherDataAsync(WeatherData weatherData);
    Task SaveRainyDayEventAsync(RainyDayEvent rainyDayEvent);
    Task<IEnumerable<WeatherData>> GetWeatherHistoryAsync(string location, int days = 7);
    Task<IEnumerable<RainyDayEvent>> GetRainyDayEventsAsync(string location, int days = 30);
}
