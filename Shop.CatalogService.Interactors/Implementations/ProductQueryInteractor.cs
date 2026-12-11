using Shop.CatalogService.Interactors.Interfaces;
using Shop.CatalogService.Interactors.Responses;
using Shop.CatalogService.Logic;
using Shop.CatalogService.Resources;
using Mappify;
using Serilog;

namespace Shop.CatalogService.Interactors.Implementations;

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

    public async Task<ProductDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Logger.Information("Produkt {ProductId} wird gelesen", id);
        var product = await productRepository.GetAsync(id, cancellationToken);

        return mappify.Map<ProductDto>(product);
    }
}
