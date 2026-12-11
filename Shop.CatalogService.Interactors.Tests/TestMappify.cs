using Shop.CatalogService.Interactors.Mapping;
using Shop.CatalogService.Resources;
using Mappify;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.CatalogService.Interactors.Tests;

internal static class TestMappify
{
    public static IMappify Create(IProductIdGenerator productIdGenerator)
    {
        var services = new ServiceCollection();
        services.AddSingleton(productIdGenerator);
        services.AddMappify();
        services.AddMappifyProfile<ProductMappingProfile>();

        return services.BuildServiceProvider().GetRequiredService<IMappify>();
    }
}
