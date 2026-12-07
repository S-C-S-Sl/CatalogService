using CatalogService.Interactors.Requests;
using CatalogService.Interactors.Responses;

namespace CatalogService.Interactors.Interfaces;

public interface IChangeProductMetadataInteractor
{
    Task<ProductDto?> ExecuteAsync(Guid id, UpdateProductMetadataRequest request, CancellationToken cancellationToken = default);
}
