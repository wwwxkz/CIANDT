using System;
using System.Linq.Expressions;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using WeatherAPI.Integration.Configuration;
using WeatherAPI.Integration.Interfaces;
using WeatherAPI.Integration.Models;
using WeatherAPI.Integration.Models.Responses;
using WeatherAPI.Integration.Services;
using Xunit;

namespace WeatherAPI.Integration.Tests.Services
{
    public class WeatherApiClientTests
    {
        private readonly Mock<HttpMessageHandler> _mockHttpMessageHandler;
        private readonly HttpClient _httpClient;
        private readonly Mock<ILogger<WeatherApiClient>> _mockLogger;
        private readonly WeatherApiSettings _apiSettings;
        private readonly IWeatherApiClient _weatherApiClient;

        public WeatherApiClientTests()
        {
            _mockHttpMessageHandler = new Mock<HttpMessageHandler>();
            _httpClient = new HttpClient(_mockHttpMessageHandler.Object);
            _mockLogger = new Mock<ILogger<WeatherApiClient>>();
            
            _apiSettings = new WeatherApiSettings
            {
                BaseUrl = "https://api.weatherapi.com/v1",
                ApiKey = "test_key",
                TimeoutInSeconds = 30,
                RetryCount = 3
            };
            
            var mockOptions = new Mock<IOptions<WeatherApiSettings>>();
            mockOptions.Setup(o => o.Value).Returns(_apiSettings);
            
            _weatherApiClient = new WeatherApiClient(_httpClient, mockOptions.Object, _mockLogger.Object);
        }

        [Fact]
        public async Task GetCurrentWeatherAsync_ReturnsWeatherData_WhenApiCallIsSuccessful()
        {
            // Arrange
            var location = "London,UK";
            var expectedResponse = new WeatherApiResponse
            {
                Location = new Location 
                { 
                    Name = "London",
                    Region = "Greater London",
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
                    LastUpdated = DateTime.UtcNow.ToString("o")
                }
            };

            var responseContent = JsonSerializer.Serialize(expectedResponse);
            var httpResponse = new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
            };

            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => 
                        req.Method == HttpMethod.Get &&
                        req.RequestUri.ToString().Contains($"q={Uri.EscapeDataString(location)}")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(httpResponse);

            // Act
            var result = await _weatherApiClient.GetCurrentWeatherAsync(location);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("London", result.Location?.Name);
            Assert.Equal(15.5, result.Current?.TemperatureC);
            Assert.Equal("Partly cloudy", result.Current?.Condition?.Text);
        }

        [Fact]
        public async Task GetCurrentWeatherAsync_ThrowsHttpRequestException_WhenApiReturnsError()
        {
            // Arrange
            var location = "InvalidLocation";
            
            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.BadRequest,
                    Content = new StringContent("{\"error\":{\"code\":1006,\"message\":\"No matching location found.\"}}", 
                        Encoding.UTF8, "application/json")
                });

            // Act & Assert
            await Assert.ThrowsAsync<ApplicationException>(
                () => _weatherApiClient.GetCurrentWeatherAsync(location));
        }

        [Fact]
        public async Task GetCurrentWeatherAsync_Retries_WhenTransientFailureOccurs()
        {
            // Arrange
            var location = "London,UK";
            var callCount = 0;
            
            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(() =>
                {
                    callCount++;
                    if (callCount <= 2) // Fail the first two times
                    {
                        return new HttpResponseMessage
                        {
                            StatusCode = HttpStatusCode.GatewayTimeout
                        };
                    }
                    
                    // Succeed on the third try
                    var expectedResponse = new WeatherApiResponse
                    {
                        Location = new Location { Name = "London" },
                        Current = new CurrentWeather { TemperatureC = 15.5 }
                    };
                    
                    return new HttpResponseMessage
                    {
                        StatusCode = HttpStatusCode.OK,
                        Content = new StringContent(
                            JsonSerializer.Serialize(expectedResponse), 
                            Encoding.UTF8, 
                            "application/json")
                    };
                });

            // Act
            var result = await _weatherApiClient.GetCurrentWeatherAsync(location);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, callCount); // Should have retried twice
        }

        [Fact]
        public async Task GetCurrentWeatherAsync_ThrowsAfterMaxRetries_WhenApiContinuesToFail()
        {
            // Arrange
            var location = "London,UK";
            var maxRetries = _apiSettings.RetryCount;
            var callCount = 0;
            
            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(() =>
                {
                    callCount++;
                    return new HttpResponseMessage
                    {
                        StatusCode = HttpStatusCode.GatewayTimeout
                    };
                });

            // Act & Assert
            await Assert.ThrowsAsync<ApplicationException>(
                () => _weatherApiClient.GetCurrentWeatherAsync(location));
                
            // Should be initial call + number of retries
            Assert.Equal(maxRetries + 1, callCount);
        }
    }
}
