using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using WeatherAPI.Integration.Interfaces;
using WeatherAPI.Integration.Models.Requests;
using WeatherAPI.Integration.Models.Responses;

namespace WeatherAPI.Integration.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WeatherController : ControllerBase
{
    private readonly IWeatherService _weatherService;
    private readonly ILogger<WeatherController> _logger;

    public WeatherController(
        IWeatherService weatherService,
        ILogger<WeatherController> logger)
    {
        _weatherService = weatherService ?? throw new ArgumentNullException(nameof(weatherService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets the current weather for the specified location
    /// </summary>
    /// <param name="location">The location to get weather for</param>
    /// <param name="forceRefresh">Whether to force a refresh from the weather API</param>
    /// <returns>Current weather data</returns>
    [HttpGet]
    [ProducesResponseType(typeof(WeatherResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<WeatherResponse>> GetWeather(
        [FromQuery] string location, 
        [FromQuery] bool forceRefresh = false)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(location))
            {
                return BadRequest("Location is required");
            }

            var weather = await _weatherService.GetWeatherAsync(location, forceRefresh);
            return Ok(weather);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid location: {Location}", location);
            return BadRequest(ex.Message);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error calling weather API for {Location}", location);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Weather service is currently unavailable");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving weather data for {Location}", location);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving weather data");
        }
    }

    /// <summary>
    /// Gets the list of CI&T office locations with their current weather
    /// </summary>
    /// <param name="forceRefresh">Whether to force a refresh of the weather data</param>
    /// <returns>List of office locations with weather data</returns>
    [HttpGet("offices")]
    [ProducesResponseType(typeof(IEnumerable<WeatherResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<WeatherResponse>>> GetOfficeWeathers([FromQuery] bool forceRefresh = false)
    {
        var officeLocations = new[]
        {
            "Medellin,Colombia",
            "Charleston,US",
            "London,UK",
            "Lisbon,Portugal",
            "Campinas,Brazil"
        };

        var weatherTasks = new List<Task<WeatherResponse>>();
        
        foreach (var location in officeLocations)
        {
            weatherTasks.Add(GetWeatherForOffice(location, forceRefresh));
        }

        try
        {
            var results = await Task.WhenAll(weatherTasks);
            return Ok(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting office weather data");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    private async Task<WeatherResponse> GetWeatherForOffice(string location, bool forceRefresh)
    {
        try
        {
            return await _weatherService.GetWeatherAsync(location, forceRefresh);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting weather for office {Location}", location);
            return new WeatherResponse
            {
                Location = location,
                Condition = "Error fetching weather data"
            };
        }
    }
}
