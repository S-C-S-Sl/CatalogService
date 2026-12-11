using Shop.CatalogService.Interactors.Implementations;
using Shop.CatalogService.Interactors.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.CatalogService.Interactors;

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
