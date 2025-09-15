# WeatherAPI Integration Service

A .NET 8 microservice that integrates with WeatherAPI.com to fetch and store weather data for CI&T office locations. The service provides endpoints to retrieve current weather conditions and detects rainy day events.

## Features

- Fetches current weather data for CI&T office locations
- Stores weather data in Azure Table Storage
- Detects and logs rainy day events
- Provides RESTful API endpoints for data retrieval
- Built with resilience patterns (retry, circuit breaker)
- Comprehensive logging and error handling
- OpenAPI/Swagger documentation

## Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Azure Storage Account](https://azure.microsoft.com/en-us/free/storage/)
- [WeatherAPI.com API Key](https://www.weatherapi.com/)

## Configuration

1. Clone the repository
2. Update `appsettings.json` with your configuration:
   ```json
   {
     "WeatherApi": {
       "BaseUrl": "http://api.weatherapi.com/v1",
       "ApiKey": "YOUR_WEATHERAPI_KEY",
       "TimeoutInSeconds": 30,
       "RetryCount": 3
     },
     "AzureTable": {
       "ConnectionString": "YOUR_AZURE_STORAGE_CONNECTION_STRING",
       "WeatherTableName": "WeatherData",
       "RainyDayEventsTableName": "RainyDayEvents"
     }
   }
   ```

## Running the Application

1. Navigate to the project directory:
   ```bash
   cd WeatherAPI.Integration
   ```

2. Restore NuGet packages:
   ```bash
   dotnet restore
   ```

3. Run the application:
   ```bash
   dotnet run
   ```

4. Open a web browser and navigate to `https://localhost:5001` or `http://localhost:5000` to access the Swagger UI.

## API Endpoints

### Get Current Weather

```
GET /api/weather?location={location}[&forceRefresh=false]
```

**Parameters:**
- `location` (required): The location to get weather for (e.g., "London,UK")
- `forceRefresh` (optional): If true, forces a fresh API call instead of using cached data

### Get Weather for All CI&T Offices

```
GET /api/weather/offices[?forceRefresh=false]
```

**Parameters:**
- `forceRefresh` (optional): If true, forces fresh API calls instead of using cached data

## CI&T Office Locations

The service is pre-configured with the following office locations:
- Medellín, Colombia
- Charleston, US
- London, UK
- Lisbon, Portugal
- Campinas, Brazil

## Rainy Day Detection

The service automatically detects rainy conditions based on:
- Precipitation amount (> 0mm)
- Weather condition text (containing "rain", "drizzle", or "shower")

Rainy day events are stored in Azure Table Storage with the following properties:
- Location details
- Precipitation amount
- Temperature
- Humidity
- Timestamp
- Heavy rain indicator (> 5mm precipitation)

## Error Handling

The service includes comprehensive error handling and logging. Errors are returned with appropriate HTTP status codes and descriptive messages.

## Logging

Logs are written to the console and can be configured in `appsettings.json`. The default log level is set to "Information".

## Testing

To run the unit tests:

```bash
dotnet test
```

## Deployment

The application can be deployed to any environment that supports .NET 8. For Azure deployment, consider using Azure App Service or Azure Container Apps.

## License

This project is licensed under the MIT License.
