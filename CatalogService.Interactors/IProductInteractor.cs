namespace CatalogService.Interactors;

public interface IProductInteractor
{
    IAsyncEnumerable<ProductDto> GetAllAsync(CancellationToken cancellationToken = default);

    /// <returns>Das Produkt oder <c>null</c>, wenn es nicht existiert.</returns>
    Task<ProductDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);

    /// <returns>Das geänderte Produkt oder <c>null</c>, wenn es nicht existiert.</returns>
    Task<ProductDto?> ChangeMetadataAsync(Guid id, UpdateProductMetadataRequest request, CancellationToken cancellationToken = default);

    /// <returns>Das geänderte Produkt oder <c>null</c>, wenn es nicht existiert.</returns>
    Task<ProductDto?> ChangePriceAsync(Guid id, ChangeProductPriceRequest request, CancellationToken cancellationToken = default);

    /// <returns><c>false</c>, wenn das Produkt nicht existiert.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}