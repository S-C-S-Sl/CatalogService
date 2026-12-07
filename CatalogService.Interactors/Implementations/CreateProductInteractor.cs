using CatalogService.Interactors.Interfaces;
using CatalogService.Interactors.Requests;
using CatalogService.Interactors.Responses;
using CatalogService.Logic;
using CatalogService.Resources;
using Mappify;
using Serilog;

namespace CatalogService.Interactors.Implementations;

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
