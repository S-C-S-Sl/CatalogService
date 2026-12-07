namespace CatalogService.Interactors;

public interface IChangeProductMetadataInteractor
{
    Task<ProductDto?> ExecuteAsync(Guid id, UpdateProductMetadataRequest request, CancellationToken cancellationToken = default);
}
