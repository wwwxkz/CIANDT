using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using WeatherAPI.Integration.Configuration;
using WeatherAPI.Integration.Interfaces;
using WeatherAPI.Integration.Models;
using WeatherAPI.Integration.Services;
using Xunit;

namespace WeatherAPI.Integration.Tests.Services
{
    public class WeatherServiceTests
    {
        private readonly Mock<IWeatherApiClient> _mockApiClient;
        private readonly Mock<IWeatherStorageService> _mockStorageService;
        private readonly Mock<ILogger<WeatherService>> _mockLogger;
        private readonly WeatherService _weatherService;

        public WeatherServiceTests()
        {
            _mockApiClient = new Mock<IWeatherApiClient>();
            _mockStorageService = new Mock<IWeatherStorageService>();
            _mockLogger = new Mock<ILogger<WeatherService>>();
            
            _weatherService = new WeatherService(
                _mockApiClient.Object, 
                _mockStorageService.Object, 
                _mockLogger.Object);
        }

        [Fact]
        public async Task GetWeatherAsync_WithValidLocation_ReturnsWeatherData()
        {
            // Arrange
            var location = "London,UK";
            var expectedWeather = new WeatherApiResponse
            {
                Location = new Location 
                { 
                    Name = "London",
                    Region = "City of London, Greater London",
                    Country = "UK",
                    Latitude = 51.51,
                    Longitude = -0.13
                },
                Current = new CurrentWeather
                {
                    TemperatureC = 15.5,
                    TemperatureF = 59.9,
                    Condition = new WeatherCondition 
                    { 
                        Text = "Partly cloudy",
                        Icon = "//cdn.weatherapi.com/weather/64x64/day/116.png"
                    },
                    WindKph = 16.9,
                    WindDirection = "SSW",
                    PressureMb = 1012.0,
                    PrecipitationMm = 0.1,
                    Humidity = 82,
                    Cloud = 75,
                    FeelsLikeC = 14.2,
                    VisibilityKm = 10.0,
                    UvIndex = 4.0,
                    GustKph = 24.1,
                    LastUpdated = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
                }
            };

            var weatherData = new WeatherData
            {
                LocationName = expectedWeather.Location.Name,
                Region = expectedWeather.Location.Region,
                Country = expectedWeather.Location.Country,
                Latitude = expectedWeather.Location.Latitude,
                Longitude = expectedWeather.Location.Longitude,
                TemperatureC = expectedWeather.Current.TemperatureC,
                TemperatureF = expectedWeather.Current.TemperatureF,
                Condition = expectedWeather.Current.Condition.Text,
                Icon = expectedWeather.Current.Condition.Icon,
                WindKph = expectedWeather.Current.WindKph,
                WindDirection = expectedWeather.Current.WindDirection,
                PressureMb = expectedWeather.Current.PressureMb,
                PrecipitationMm = expectedWeather.Current.PrecipitationMm,
                Humidity = expectedWeather.Current.Humidity,
                Cloud = expectedWeather.Current.Cloud,
                FeelsLikeC = expectedWeather.Current.FeelsLikeC,
                VisibilityKm = expectedWeather.Current.VisibilityKm,
                UvIndex = expectedWeather.Current.UvIndex,
                GustKph = expectedWeather.Current.GustKph,
                LocalTime = DateTime.Parse(expectedWeather.Current.LastUpdated, null, System.Globalization.DateTimeStyles.RoundtripKind)
            };

            _mockApiClient.Setup(x => x.GetCurrentWeatherAsync(location))
                .ReturnsAsync(expectedWeather);

            _mockStorageService.Setup(x => x.GetLatestWeatherDataAsync(It.IsAny<string>()))
                .ReturnsAsync((WeatherData)null);

            _mockStorageService.Setup(x => x.SaveWeatherDataAsync(It.Is<WeatherData>(w => 
                w.LocationName == location &&
                w.TemperatureC == expectedWeather.Current.TemperatureC &&
                w.Condition == expectedWeather.Current.Condition.Text &&
                w.Icon == expectedWeather.Current.Condition.Icon &&
                w.WindKph == expectedWeather.Current.WindKph &&
                w.WindDirection == expectedWeather.Current.WindDirection &&
                w.PressureMb == expectedWeather.Current.PressureMb &&
                w.PrecipitationMm == expectedWeather.Current.PrecipitationMm &&
                w.Humidity == expectedWeather.Current.Humidity &&
                w.Cloud == expectedWeather.Current.Cloud &&
                w.FeelsLikeC == expectedWeather.Current.FeelsLikeC &&
                w.VisibilityKm == expectedWeather.Current.VisibilityKm &&
                w.UvIndex == expectedWeather.Current.UvIndex &&
                w.GustKph == expectedWeather.Current.GustKph &&
                w.LocalTime == DateTime.Parse(expectedWeather.Current.LastUpdated, null, System.Globalization.DateTimeStyles.RoundtripKind)
            ))).Returns(Task.CompletedTask);

            // Act
            var result = await _weatherService.GetWeatherAsync(location);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(weatherData.LocationName, result.Location);
            Assert.Equal(weatherData.Region, result.Region);
            Assert.Equal(weatherData.Country, result.Country);
            Assert.Equal(weatherData.TemperatureC, result.TemperatureC);
            Assert.Equal(weatherData.Condition, result.Condition);
            Assert.Equal(weatherData.Icon, result.Icon);
            Assert.Equal(weatherData.WindKph, result.WindKph);
            Assert.Equal(weatherData.WindDirection, result.WindDirection);
            Assert.Equal(weatherData.PressureMb, result.PressureMb);
            Assert.Equal(weatherData.PrecipitationMm, result.PrecipitationMm);
            Assert.Equal(weatherData.Humidity, result.Humidity);
            Assert.Equal(weatherData.Cloud, result.Cloud);
            Assert.Equal(weatherData.FeelsLikeC, result.FeelsLikeC);
            Assert.Equal(weatherData.VisibilityKm, result.VisibilityKm);
            Assert.Equal(weatherData.UvIndex, result.UvIndex);
            Assert.Equal(weatherData.GustKph, result.GustKph);
            
            _mockStorageService.Verify(
                x => x.SaveWeatherDataAsync(It.Is<WeatherData>(w => 
                    w.LocationName == expectedWeather.Location.Name &&
                    w.TemperatureC == expectedWeather.Current.TemperatureC)),
                Times.Once);
        }

        [Fact]
        public async Task GetWeatherAsync_WithRainyCondition_LogsRainyDayEvent()
        {
            // Arrange
            var location = "London,UK";
            var rainyWeather = new WeatherApiResponse
            {
                Location = new Location 
                { 
                    Name = "London",
                    Region = "City of London, Greater London",
                    Country = "UK",
                    Latitude = 51.51,
                    Longitude = -0.13
                },
                Current = new CurrentWeather
                {
                    TemperatureC = 12.0,
                    TemperatureF = 53.6,
                    Condition = new WeatherCondition 
                    { 
                        Text = "Moderate rain",
                        Icon = "//cdn.weatherapi.com/weather/64x64/rain.png"
                    },
                    WindKph = 15.0,
                    WindDirection = "SW",
                    PressureMb = 1005.0,
                    PrecipitationMm = 7.5,
                    Humidity = 90,
                    Cloud = 95,
                    FeelsLikeC = 10.5,
                    LastUpdated = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
                }
            };

            _mockApiClient.Setup(x => x.GetCurrentWeatherAsync(location))
                .ReturnsAsync(rainyWeather);

            // Act
            var result = await _weatherService.GetWeatherAsync(location);

            // Assert
            _mockStorageService.Verify(
                x => x.SaveRainyDayEventAsync(It.Is<RainyDayEvent>(e => 
                    e.LocationName == rainyWeather.Location.Name &&
                    e.PrecipitationMm == rainyWeather.Current.PrecipitationMm &&
                    e.IsHeavyRain == true)),
                Times.Once);
        }

        [Fact]
        public async Task GetWeatherAsync_WithApiError_ThrowsException()
        {
            // Arrange
            var location = "InvalidLocation";
            var errorMessage = "API request failed";
            
            _mockApiClient.Setup(x => x.GetCurrentWeatherAsync(location))
                .ThrowsAsync(new HttpRequestException(errorMessage));

            // Act & Assert
            var exception = await Assert.ThrowsAsync<HttpRequestException>(
                () => _weatherService.GetWeatherAsync(location));
                
            Assert.Equal(errorMessage, exception.Message);
        }

        // Note: GetWeatherForOfficesAsync is not implemented in IWeatherService
    }
}
