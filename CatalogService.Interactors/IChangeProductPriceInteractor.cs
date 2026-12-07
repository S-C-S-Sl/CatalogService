namespace CatalogService.Interactors;

public interface IChangeProductPriceInteractor
{
    Task<ProductDto?> ExecuteAsync(Guid id, ChangeProductPriceRequest request, CancellationToken cancellationToken = default);
}
