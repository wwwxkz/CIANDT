using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using WeatherAPI.Integration.Configuration;
using WeatherAPI.Integration.Models;
using WeatherAPI.Integration.Services;
using Xunit;

namespace WeatherAPI.Integration.Tests.Services
{
    public class SimpleWeatherStorageServiceTests
    {
        private readonly Mock<TableServiceClient> _mockTableServiceClient;
        private readonly WeatherStorageService _storageService;
        private readonly IOptions<AzureTableSettings> _options;
        private readonly ILogger<WeatherStorageService> _logger;
        private readonly List<WeatherData> _weatherData = new();
        private readonly List<RainyDayEvent> _rainyDayEvents = new();

        public SimpleWeatherStorageServiceTests()
        {
            _mockTableServiceClient = new Mock<TableServiceClient>();
            _options = Options.Create(new AzureTableSettings
            {
                WeatherTableName = "WeatherData",
                RainyDayEventsTableName = "RainyDayEvents"
            });
            _logger = Mock.Of<ILogger<WeatherStorageService>>();
            
            // Setup mock table clients
            var mockWeatherTable = new Mock<TableClient>();
            var mockEventsTable = new Mock<TableClient>();
            
            _mockTableServiceClient
                .Setup(x => x.GetTableClient("WeatherData"))
                .Returns(mockWeatherTable.Object);
                
            _mockTableServiceClient
                .Setup(x => x.GetTableClient("RainyDayEvents"))
                .Returns(mockEventsTable.Object);
            
            // Helper method to create Pageable from enumerable
            Pageable<T> CreatePageable<T>(IEnumerable<T> items) where T : class, ITableEntity, new()
            {
                var page = Page<T>.FromValues(
                    items.ToList(),
                    null,
                    new Mock<Response>().Object);
                return Pageable<T>.FromPages(new[] { page });
            }

            // Setup query responses with Pageable return type
            mockWeatherTable
                .Setup(x => x.Query<WeatherData>(
                    It.IsAny<System.Linq.Expressions.Expression<Func<WeatherData, bool>>>(), 
                    It.IsAny<int?>(), 
                    It.IsAny<IEnumerable<string>>(), 
                    It.IsAny<CancellationToken>()))
                .Returns((System.Linq.Expressions.Expression<Func<WeatherData, bool>> filter, int? _, IEnumerable<string> __, CancellationToken ___) => 
                    CreatePageable(_weatherData.Where(filter.Compile())));
                    
            mockEventsTable
                .Setup(x => x.Query<RainyDayEvent>(
                    It.IsAny<System.Linq.Expressions.Expression<Func<RainyDayEvent, bool>>>(), 
                    It.IsAny<int?>(), 
                    It.IsAny<IEnumerable<string>>(), 
                    It.IsAny<CancellationToken>()))
                .Returns((System.Linq.Expressions.Expression<Func<RainyDayEvent, bool>> filter, int? _, IEnumerable<string> __, CancellationToken ___) => 
                    CreatePageable(_rainyDayEvents.Where(filter.Compile())));
            
            _storageService = new WeatherStorageService(_mockTableServiceClient.Object, _options, _logger);
        }

        [Fact]
        public async Task GetLatestWeatherDataAsync_ReturnsLatestWeatherData()
        {
            // Arrange
            var location = "London,UK";
            var now = DateTimeOffset.UtcNow;
            
            _weatherData.Add(new WeatherData 
            { 
                PartitionKey = location,
                RowKey = now.AddHours(-1).Ticks.ToString(),
                LocationName = "London",
                TemperatureC = 15.5,
                Timestamp = now.AddHours(-1).UtcDateTime
            });
            
            _weatherData.Add(new WeatherData 
            { 
                PartitionKey = location,
                RowKey = now.Ticks.ToString(),
                LocationName = "London",
                TemperatureC = 16.0,
                Timestamp = now.UtcDateTime
            });

            // Act
            var result = await _storageService.GetLatestWeatherDataAsync(location);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(16.0, result.TemperatureC);
            // Compare DateTime values with a small tolerance for test execution time
            var timeDifference = now.UtcDateTime - result.Timestamp;
            Assert.True(timeDifference.HasValue);
            Assert.True(timeDifference.Value.Duration() < TimeSpan.FromSeconds(1));
        }

        [Fact]
        public async Task GetRainyDayEventsAsync_ReturnsEventsForLocationAndTimeframe()
        {
            // Arrange
            var location = "London,UK";
            var now = DateTimeOffset.UtcNow;
            var eventTime = now.AddDays(-1);
            
            // Add an event within the time range
            _rainyDayEvents.Add(new RainyDayEvent
            {
                PartitionKey = location,
                RowKey = eventTime.Ticks.ToString(),
                LocationName = location, // Use the full location format "London,UK"
                EventTime = eventTime.UtcDateTime,
                Timestamp = eventTime.UtcDateTime,
                IsHeavyRain = true
            });
            
            // Add an event for a different location
            _rainyDayEvents.Add(new RainyDayEvent
            {
                PartitionKey = "OtherLocation",
                RowKey = eventTime.Ticks.ToString(),
                LocationName = "OtherLocation",
                EventTime = eventTime.UtcDateTime,
                Timestamp = eventTime.UtcDateTime,
                IsHeavyRain = true
            });

            // Add an event that's too old
            _rainyDayEvents.Add(new RainyDayEvent
            {
                PartitionKey = location,
                RowKey = now.AddDays(-10).Ticks.ToString(),
                LocationName = "London",
                EventTime = now.AddDays(-10).UtcDateTime,
                Timestamp = now.AddDays(-10).UtcDateTime,
                IsHeavyRain = true
            });

            // Act
            var result = await _storageService.GetRainyDayEventsAsync(location, 7);
            var events = result.ToList();

            // Debug output
            Console.WriteLine($"Found {events.Count} events for {location} in the last 7 days");
            foreach (var evt in events)
            {
                Console.WriteLine($"Event: {evt.LocationName} at {evt.EventTime}");
            }

            // Assert
            Assert.Single(events);
            Assert.Equal(location, events[0].LocationName);
            Assert.True(events[0].EventTime >= now.AddDays(-7).UtcDateTime);
        }
    }
}
