using CatalogService.Interactors.Interfaces;
using CatalogService.Interactors.Responses;
using CatalogService.Logic;
using CatalogService.Resources;
using Mappify;
using Serilog;

namespace CatalogService.Interactors.Implementations;

public sealed class ProductQueryInteractor(IProductRepository productRepository, IMappify mappify) : IProductQueryInteractor
{
    private static readonly ILogger Logger = Log.ForContext<ProductQueryInteractor>();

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
}
