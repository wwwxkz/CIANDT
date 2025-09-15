using System;
using Azure.Data.Tables;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;
using WeatherAPI.Integration.Configuration;
using WeatherAPI.Integration.Interfaces;
using WeatherAPI.Integration.Services;

namespace WeatherAPI.Integration.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWeatherApiIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        // Register configuration
        services.Configure<WeatherApiSettings>(configuration.GetSection(WeatherApiSettings.SectionName));
        services.Configure<AzureTableSettings>(configuration.GetSection(AzureTableSettings.SectionName));

        // Register HTTP clients with Polly policies
        services.AddHttpClient<IWeatherApiClient, WeatherApiClient>((serviceProvider, client) =>
        {
            var settings = serviceProvider.GetRequiredService<IOptions<WeatherApiSettings>>().Value;
            client.BaseAddress = new Uri(settings.BaseUrl);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
        .AddPolicyHandler((serviceProvider, _) =>
        {
            var settings = serviceProvider.GetRequiredService<IOptions<WeatherApiSettings>>().Value;
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .WaitAndRetryAsync(settings.RetryCount, retryAttempt => 
                    TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
        })
        .AddPolicyHandler(Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(30)));

        // Register Azure Table Storage client
        services.AddSingleton(serviceProvider =>
        {
            var settings = serviceProvider.GetRequiredService<IOptions<AzureTableSettings>>().Value;
            return new TableServiceClient(settings.ConnectionString);
        });

        // Register services
        services.AddScoped<IWeatherStorageService, WeatherStorageService>();
        services.AddScoped<IWeatherService, WeatherService>();

        return services;
    }
}
