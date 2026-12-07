using CatalogService.Logic;
using CatalogService.Resources;
using Mappify;
using Serilog;

namespace CatalogService.Interactors;

public sealed class ProductInteractor(IProductRepository productRepository, IProductEventPublisher productEventPublisher, IMappify mappify) : IProductInteractor
{
    private static readonly ILogger Logger = Log.ForContext<ProductInteractor>();

    public IAsyncEnumerable<ProductDto> GetAllAsync(CancellationToken cancellationToken = default)
    {
        Logger.Information("Alle Produkte werden gelesen");

        return productRepository
            .GetAllAsync(cancellationToken)
            .Select(product => mappify.Map<ProductDto>(product));
    }

    public async Task<ProductDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Logger.Information("Produkt {ProductId} wird gelesen", id);
        var product = await productRepository.GetAsync(id, cancellationToken);

        return product is null ? null : mappify.Map<ProductDto>(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = mappify.Map<Product>(request);
        Logger.Information("Produkt {ProductId} wird angelegt", product.Id);
        await productRepository.AddAsync(product, cancellationToken);
        await productEventPublisher.PublishCreatedAsync(product);

        return mappify.Map<ProductDto>(product);
    }

    public async Task<ProductDto?> ChangeMetadataAsync(Guid id, UpdateProductMetadataRequest request, CancellationToken cancellationToken = default)
    {
        Logger.Information("Changing the metadata of product {ProductId}", id);

        return await ChangeAsync(id, product => product.ChangeMetadata(request.Name, request.Description), cancellationToken);
    }

    public async Task<ProductDto?> ChangePriceAsync(Guid id, ChangeProductPriceRequest request, CancellationToken cancellationToken = default)
    {
        Logger.Information("Changing the price of product {ProductId}", id);
        var newPrice = mappify.Map<Price>(request);

        return await ChangeAsync(id, product => product.ChangePrice(newPrice), cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Logger.Information("Produkt {ProductId} wird gelöscht", id);

        return await productRepository.DeleteAsync(id, cancellationToken);
    }

    private async Task<ProductDto?> ChangeAsync(Guid id, Action<Product> change, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetAsync(id, cancellationToken);

        if (product is null)
        {
            Logger.Information("Product {ProductId} was not found and stays unchanged", id);

            return null;
        }

        change(product);
        var wasReplaced = await productRepository.ReplaceAsync(product, cancellationToken);

        return wasReplaced ? mappify.Map<ProductDto>(product) : null;
    }
}
