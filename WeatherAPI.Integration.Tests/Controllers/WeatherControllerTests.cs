using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using WeatherAPI.Integration.Configuration;
using WeatherAPI.Integration.Controllers;
using WeatherAPI.Integration.Interfaces;
using WeatherAPI.Integration.Models.Requests;
using WeatherAPI.Integration.Models.Responses;
using Xunit;

namespace WeatherAPI.Integration.Tests.Controllers
{
    public class WeatherControllerTests
    {
        private readonly Mock<IWeatherService> _mockWeatherService;
        private readonly Mock<ILogger<WeatherController>> _mockLogger;
        private readonly WeatherController _controller;

        public WeatherControllerTests()
        {
            _mockWeatherService = new Mock<IWeatherService>();
            _mockLogger = new Mock<ILogger<WeatherController>>();
            
            _controller = new WeatherController(_mockWeatherService.Object, _mockLogger.Object);
            
            // Setup controller context to simulate HTTP requests
            var httpContext = new DefaultHttpContext();
            _controller.ControllerContext = new ControllerContext()
            {
                HttpContext = httpContext,
            };
        }

        [Fact]
        public async Task GetWeather_WithValidLocation_ReturnsOkResult()
        {
            // Arrange
            var location = "London,UK";
            var expectedResponse = new WeatherResponse
            {
                Location = "London",
                Region = "Greater London",
                Country = "UK",
                Latitude = 51.51,
                Longitude = -0.13,
                TemperatureC = 15.5,
                TemperatureF = 59.9,
                Condition = "Partly cloudy",
                Icon = "//cdn.weatherapi.com/weather/64x64/day/116.png",
                WindKph = 10.5,
                WindDirection = "SSW",
                PressureMb = 1012.0,
                PrecipitationMm = 0.1,
                Humidity = 82,
                Cloud = 75,
                FeelsLikeC = 14.2,
                VisibilityKm = 10.0,
                UvIndex = 4.0,
                GustKph = 24.1,
                LocalTime = DateTime.UtcNow,
                IsRaining = false
            };

            _mockWeatherService.Setup(x => x.GetWeatherAsync(location, false))
                .ReturnsAsync(expectedResponse);

            // Act
            var result = await _controller.GetWeather(location);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnValue = Assert.IsType<WeatherResponse>(okResult.Value);
            Assert.Equal(expectedResponse.Location, returnValue.Location);
            Assert.Equal(expectedResponse.TemperatureC, returnValue.TemperatureC);
        }

        [Fact]
        public async Task GetWeather_WithInvalidLocation_ReturnsBadRequest()
        {
            // Arrange
            var location = "InvalidLocation";
            var errorMessage = "Invalid location provided";
            
            _mockWeatherService.Setup(x => x.GetWeatherAsync(location, false))
                .ThrowsAsync(new ArgumentException(errorMessage));

            // Act
            var result = await _controller.GetWeather(location);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Equal(errorMessage, badRequestResult.Value);
        }

        [Fact]
        public async Task GetWeather_WithServiceUnavailable_ReturnsServiceUnavailable()
        {
            // Arrange
            var location = "London,UK";
            var errorMessage = "Weather service is unavailable";
            
            _mockWeatherService.Setup(x => x.GetWeatherAsync(location, false))
                .ThrowsAsync(new HttpRequestException(errorMessage));

            // Act
            var result = await _controller.GetWeather(location);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status503ServiceUnavailable, statusCodeResult.StatusCode);
        }

        // Note: Removed GetWeatherForOffices tests as the method doesn't exist in IWeatherService
    }
}
