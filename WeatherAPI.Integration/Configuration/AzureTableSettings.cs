namespace WeatherAPI.Integration.Configuration;

public class AzureTableSettings
{
    public const string SectionName = "AzureTable";
    
    public string ConnectionString { get; set; } = string.Empty;
    public string WeatherTableName { get; set; } = "WeatherData";
    public string RainyDayEventsTableName { get; set; } = "RainyDayEvents";
}
