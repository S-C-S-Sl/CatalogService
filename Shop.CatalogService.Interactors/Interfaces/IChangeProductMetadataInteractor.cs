using Shop.CatalogService.Interactors.Requests;
using Shop.CatalogService.Interactors.Responses;

namespace Shop.CatalogService.Interactors.Interfaces;

public interface IChangeProductMetadataInteractor
{
    Task<ProductDto> ExecuteAsync(Guid id, UpdateProductMetadataRequest request, CancellationToken cancellationToken = default);
}
