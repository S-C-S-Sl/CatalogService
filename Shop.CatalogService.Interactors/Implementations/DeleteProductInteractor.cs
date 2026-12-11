using Shop.CatalogService.Interactors.Interfaces;
using Shop.CatalogService.Resources;
using Serilog;

namespace Shop.CatalogService.Interactors.Implementations;

public sealed class DeleteProductInteractor(IProductRepository productRepository) : IDeleteProductInteractor
{
    private static readonly ILogger Logger = Log.ForContext<DeleteProductInteractor>();

    public async Task<bool> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Logger.Information("Produkt {ProductId} wird gelöscht", id);

        return await productRepository.DeleteAsync(id, cancellationToken);
    }
}
