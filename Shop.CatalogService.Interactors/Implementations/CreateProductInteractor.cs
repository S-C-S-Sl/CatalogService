using Shop.CatalogService.Interactors.Interfaces;
using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using Mappify;
using Serilog;

namespace Shop.CatalogService.Interactors.Implementations;

public sealed class CreateProductInteractor(IProductRepository productRepository, IProductEventPublisher productEventPublisher, IMappify mappify) : ICreateProductInteractor
{
    private static readonly ILogger Logger = Log.ForContext<CreateProductInteractor>();

    public async Task<ProductDto> ExecuteAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = mappify.Map<Product>(request);
        Logger.Information("Produkt {ProductId} wird angelegt", product.Id);
        await productRepository.AddAsync(product, cancellationToken);
        await productEventPublisher.PublishCreatedAsync(product);

        return mappify.Map<ProductDto>(product);
    }
}
