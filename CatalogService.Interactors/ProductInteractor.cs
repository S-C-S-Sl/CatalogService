using CatalogService.Logic;
using CatalogService.Resources;
using Mappify;
using Microsoft.Extensions.Logging;

namespace CatalogService.Interactors;

public sealed class ProductInteractor(
    IProductRepository productRepository,
    IMappify mappify,
    ILogger<ProductInteractor> logger) : IProductInteractor
{
    public IAsyncEnumerable<ProductDto> GetAllAsync(CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Alle Produkte werden gelesen");

        return productRepository
            .GetAllAsync(cancellationToken)
            .Select(product => mappify.Map<ProductDto>(product));
    }

    public async Task<ProductDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Produkt {ProductId} wird gelesen", id);
        var product = await productRepository.GetAsync(id, cancellationToken);

        return product is null ? null : mappify.Map<ProductDto>(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = mappify.Map<Product>(request);
        logger.LogInformation("Produkt {ProductId} wird angelegt", product.Id);
        await productRepository.AddAsync(product, cancellationToken);

        return mappify.Map<ProductDto>(product);
    }

    public async Task<ProductDto?> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Produkt {ProductId} wird ersetzt", id);
        var product = mappify.Map<Product>(new ReplaceProductCommand(id, request));
        var wasReplaced = await productRepository.ReplaceAsync(product, cancellationToken);

        if (!wasReplaced)
        {
            logger.LogInformation("Produkt {ProductId} wurde nicht gefunden und nicht ersetzt", id);
        }

        return wasReplaced ? mappify.Map<ProductDto>(product) : null;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Produkt {ProductId} wird gelöscht", id);

        return await productRepository.DeleteAsync(id, cancellationToken);
    }
}
