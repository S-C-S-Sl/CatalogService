using CatalogService.Interactors.Implementations;
using CatalogService.Interactors.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace CatalogService.Interactors;

public static class ProductInteractorServiceCollectionExtensions
{
    public static IServiceCollection AddProductInteractors(this IServiceCollection services)
    {
        services.AddSingleton<IProductQueryInteractor, ProductQueryInteractor>();
        services.AddSingleton<ICreateProductInteractor, CreateProductInteractor>();
        services.AddSingleton<IChangeProductMetadataInteractor, ChangeProductMetadataInteractor>();
        services.AddSingleton<IChangeProductPriceInteractor, ChangeProductPriceInteractor>();
        services.AddSingleton<IDeleteProductInteractor, DeleteProductInteractor>();

        return services;
    }
}
