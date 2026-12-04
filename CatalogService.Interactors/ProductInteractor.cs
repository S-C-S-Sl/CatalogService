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

    public async Task<ProductDto?> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        Logger.Information("Produkt {ProductId} wird ersetzt", id);
        var product = mappify.Map<Product>(new ReplaceProductCommand(id, request));
        var wasReplaced = await productRepository.ReplaceAsync(product, cancellationToken);

        if (!wasReplaced)
        {
            Logger.Information("Produkt {ProductId} wurde nicht gefunden und nicht ersetzt", id);
        }

        return wasReplaced ? mappify.Map<ProductDto>(product) : null;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Logger.Information("Produkt {ProductId} wird gelöscht", id);

        return await productRepository.DeleteAsync(id, cancellationToken);
    }
}
