using CatalogService.Interactors.Responses;

namespace CatalogService.Interactors.Interfaces;

public interface IProductQueryInteractor
{
    IAsyncEnumerable<ProductDto> GetAllAsync(CancellationToken cancellationToken = default);

    /// <returns>Das Produkt oder <c>null</c>, wenn es nicht existiert.</returns>
    Task<ProductDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
}
