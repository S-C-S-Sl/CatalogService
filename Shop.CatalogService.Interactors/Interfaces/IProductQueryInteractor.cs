using Shop.CatalogService.Interactors.Responses;

namespace Shop.CatalogService.Interactors.Interfaces;

public interface IProductQueryInteractor
{
    IAsyncEnumerable<ProductDto> GetAllAsync(CancellationToken cancellationToken = default);

    /// <returns>Das Produkt oder <see cref="ProductDto.None"/>, wenn es nicht existiert.</returns>
    Task<ProductDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
}
