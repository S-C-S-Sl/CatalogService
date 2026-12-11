using Mappify;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.CatalogService.Resources.RabbitMq.Tests;

public static class TestMappify
{
    public static IMappify Create()
    {
        var services = new ServiceCollection();
        services.AddMappify();
        services.AddMappifyProfile<ProductMessageMappingProfile>();

        return services.BuildServiceProvider().GetRequiredService<IMappify>();
    }
}
