using Mappify;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace CatalogService.Resources.RabbitMq;

public static class RabbitMqServiceCollectionExtensions
{
    public static IServiceCollection AddRabbitMqResources(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.SectionName))
            .ValidateDataAnnotations();

        services.AddSingleton<IConnectionFactory>(CreateConnectionFactory);
        services.AddMappifyProfile<ProductMessageMappingProfile>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IEventIdGenerator, GuidEventIdGenerator>();
        services.AddSingleton<PublisherChannelInitializer>();
        services.AddSingleton<IPublisherChannelSource>(serviceProvider => serviceProvider.GetRequiredService<PublisherChannelInitializer>());
        services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<PublisherChannelInitializer>());
        services.AddSingleton<IProductEventPublisher, RabbitMqProductEventPublisher>();
        services.AddHealthChecks()
            .AddCheck<RabbitMqHealthCheck>("rabbitmq", HealthStatus.Unhealthy, ["ready"]);

        return services;
    }

    private static ConnectionFactory CreateConnectionFactory(IServiceProvider serviceProvider)
    {
        var options = serviceProvider.GetRequiredService<IOptions<RabbitMqOptions>>().Value;

        return new ConnectionFactory
        {
            HostName = options.Host,
            Port = options.Port,
            VirtualHost = options.VirtualHost,
            UserName = options.UserName,
            Password = options.Password,
            ClientProvidedName = "CatalogService",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(options.ConnectionTimeoutSeconds)
        };
    }
}
